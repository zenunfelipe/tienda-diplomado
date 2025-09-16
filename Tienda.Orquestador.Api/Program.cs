using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Http.Json;
using Polly;
using Polly.Contrib.WaitAndRetry;
using Polly.Timeout;
using Microsoft.AspNetCore.OpenApi;


var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<JsonOptions>(o =>
{
    o.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
});

// HttpClient base para llamadas
builder.Services.AddHttpClient("orq")
    .ConfigureHttpClient(c =>
    {
        c.Timeout = TimeSpan.FromSeconds(builder.Configuration.GetValue<int>("Http:TimeoutSeconds", 5));
        c.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
    });

builder.Services.AddSingleton<SagaOrchestrator>();
builder.Services.AddTransient<ValidarProductoStep>();
builder.Services.AddTransient<CobrarStep>();
builder.Services.AddTransient<DespacharStep>();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// ---------- Endpoint SAGA: Checkout ----------
app.MapPost("/checkout", async (CheckoutRequest req, HttpContext ctx, SagaOrchestrator orchestrator, CancellationToken ct) =>
{
    // Correlation ID
    var correlationId = ctx.Request.Headers.TryGetValue("X-Correlation-ID", out var cid)
        ? cid.ToString()
        : Guid.NewGuid().ToString();

    var result = await orchestrator.RunAsync(
        new SagaContext(correlationId, req.PedidoId)
        {
            Items = req.Items
        },
        // pipeline de pasos
        sp => new ISagaStep[]
        {
            sp.GetRequiredService<ValidarProductoStep>(),
            sp.GetRequiredService<CobrarStep>(),
            sp.GetRequiredService<DespacharStep>()
        },
        ct
    );

    return result.IsSuccess
        ? Results.Ok(new { status = "confirmado", correlationId, pedidoId = req.PedidoId })
        : Results.Problem(
            title: "SagaFailed",
            detail: result.ErrorMessage,
            statusCode: 409,
            extensions: new Dictionary<string, object?> { ["correlationId"] = correlationId, ["pedidoId"] = req.PedidoId });
})
.WithOpenApi()
.WithTags("Checkout");


app.MapGet("/externo/productos/{id:int}", async (int id, IHttpClientFactory httpf, CancellationToken ct) =>
{
    var client = httpf.CreateClient("orq");
    var retry = Policies.HttpRetryPolicy();
    var timeout = Policies.HttpTimeoutPolicy(TimeSpan.FromSeconds(5));

    var url = $"https://dummyjson.com/products/{id}"; 
    var req = new HttpRequestMessage(HttpMethod.Get, url);

    var res = await Policy.WrapAsync(retry, timeout)
        .ExecuteAsync(c => client.SendAsync(req, c), ct);

    if (!res.IsSuccessStatusCode)
        return Results.Problem(title: "ExternalCallFailed", detail: $"GET {url} → {(int)res.StatusCode}", statusCode: 502);

    using var stream = await res.Content.ReadAsStreamAsync(ct);
    var json = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
    return Results.Ok(json.RootElement);
})
.WithOpenApi()
.WithTags("Externo");

app.UseSwagger();
app.UseSwaggerUI();

app.Run();

// ====== Modelos ======
public record CheckoutRequest(string PedidoId, List<CheckoutItem> Items);
public record CheckoutItem(Guid ProductoId, int Unidades);

// ====== Infra: Policies helper ======
public static class Policies
{
    public static IAsyncPolicy<HttpResponseMessage> HttpRetryPolicy(int retries = 3)
        => Policy<HttpResponseMessage>
            .Handle<HttpRequestException>()
            .Or<TimeoutRejectedException>()
            .OrResult(r => (int)r.StatusCode >= 500)
            .WaitAndRetryAsync(Backoff.DecorrelatedJitterBackoffV2(TimeSpan.FromMilliseconds(200), retries));

    public static IAsyncPolicy<HttpResponseMessage> HttpTimeoutPolicy(TimeSpan? timeout = null)
        => Policy.TimeoutAsync<HttpResponseMessage>(timeout ?? TimeSpan.FromSeconds(5));
}

// ====== Saga infra ======
public interface ISagaStep
{
    string Name { get; }
    Task ExecuteAsync(SagaContext ctx, CancellationToken ct);
    Task CompensateAsync(SagaContext ctx, CancellationToken ct);
}

public sealed class SagaContext
{
    public SagaContext(string correlationId, string pedidoId)
    {
        CorrelationId = correlationId;
        PedidoId = pedidoId;
    }
    public string CorrelationId { get; }
    public string PedidoId { get; }
    public Dictionary<string, object> Bag { get; } = new();
    public List<CheckoutItem> Items { get; set; } = new();
}

public sealed class SagaResult
{
    public bool IsSuccess { get; init; }
    public string? ErrorMessage { get; init; }
    public static SagaResult Success() => new() { IsSuccess = true };
    public static SagaResult Fail(string message) => new() { IsSuccess = false, ErrorMessage = message };
}

public sealed class SagaOrchestrator
{
    private readonly IServiceProvider _sp;
    public SagaOrchestrator(IServiceProvider sp) => _sp = sp;

    public async Task<SagaResult> RunAsync(SagaContext ctx, Func<IServiceProvider, ISagaStep[]> stepsFactory, CancellationToken ct)
    {
        var executed = new Stack<ISagaStep>();
        var steps = stepsFactory(_sp);

        try
        {
            foreach (var step in steps)
            {
                await step.ExecuteAsync(ctx, ct);
                executed.Push(step);
            }
            return SagaResult.Success();
        }
        catch (Exception ex)
        {
            // compensación en orden inverso
            while (executed.Count > 0)
            {
                var s = executed.Pop();
                try { await s.CompensateAsync(ctx, ct); } catch { /* log opcional */ }
            }
            return SagaResult.Fail(ex.Message);
        }
    }
}

// ====== Steps ======

// Paso 1: ValidarProducto 
public sealed class ValidarProductoStep : ISagaStep
{
    private readonly IHttpClientFactory _http;
    private readonly IConfiguration _cfg;
    public ValidarProductoStep(IHttpClientFactory http, IConfiguration cfg) { _http = http; _cfg = cfg; }
    public string Name => "ValidarProducto";

    public async Task ExecuteAsync(SagaContext ctx, CancellationToken ct)
    {
        if (ctx.Items.Count == 0) throw new InvalidOperationException("No hay items en el pedido.");

        var baseUrl = _cfg["Servicios:ProductosApiBaseUrl"]!.TrimEnd('/');
        var client = _http.CreateClient("orq");
        var retry = Policies.HttpRetryPolicy();
        var timeout = Policies.HttpTimeoutPolicy();

        foreach (var item in ctx.Items)
        {
            var url = $"{baseUrl}/productos/{item.ProductoId}";
            var req = new HttpRequestMessage(HttpMethod.Get, url);
            req.Headers.Add("X-Correlation-ID", ctx.CorrelationId);

            var res = await Policy.WrapAsync(retry, timeout).ExecuteAsync(c => client.SendAsync(req, c), ct);
            if (!res.IsSuccessStatusCode)
                throw new InvalidOperationException($"Producto {item.ProductoId} inválido o no encontrado.");
        }

        // si quieres, guarda los detalles de producto en ctx.Bag para pasos siguientes
    }

    public Task CompensateAsync(SagaContext ctx, CancellationToken ct)
    {
        // Nada que compensar por validación
        return Task.CompletedTask;
    }
}

// Paso 2: Cobrar (simulado con un 200 de httpbin)
public sealed class CobrarStep : ISagaStep
{
    private readonly IHttpClientFactory _http;
    public CobrarStep(IHttpClientFactory http) { _http = http; }
    public string Name => "Cobrar";

    public async Task ExecuteAsync(SagaContext ctx, CancellationToken ct)
    {
        var client = _http.CreateClient("orq");
        var retry = Policies.HttpRetryPolicy();
        var timeout = Policies.HttpTimeoutPolicy();

        var req = new HttpRequestMessage(HttpMethod.Post, "https://httpbin.org/status/200")
        {
            Content = new StringContent(JsonSerializer.Serialize(new { ctx.PedidoId }), Encoding.UTF8, "application/json")
        };
        req.Headers.Add("X-Correlation-ID", ctx.CorrelationId);

        var res = await Policy.WrapAsync(retry, timeout).ExecuteAsync(c => client.SendAsync(req, c), ct);
        if (!res.IsSuccessStatusCode)
            throw new InvalidOperationException("Fallo cobro");

        // guardamos pagoId simulado para compensación
        ctx.Bag["pagoId"] = Guid.NewGuid().ToString();
    }

    public async Task CompensateAsync(SagaContext ctx, CancellationToken ct)
    {
        // Reembolso simulado
        var client = _http.CreateClient("orq");
        var req = new HttpRequestMessage(HttpMethod.Post, "https://httpbin.org/anything/refund")
        {
            Content = new StringContent(JsonSerializer.Serialize(new { pagoId = ctx.Bag.GetValueOrDefault("pagoId") }), Encoding.UTF8, "application/json")
        };
        req.Headers.Add("X-Correlation-ID", ctx.CorrelationId);
        _ = await client.SendAsync(req, ct);
    }
}

// Paso 3: Despachar (puedes forzar 200 o 500 según quieras probar)
public sealed class DespacharStep : ISagaStep
{
    private readonly IHttpClientFactory _http;
    public DespacharStep(IHttpClientFactory http) { _http = http; }
    public string Name => "Despachar";

    public async Task ExecuteAsync(SagaContext ctx, CancellationToken ct)
    {
        var client = _http.CreateClient("orq");
        var retry = Policies.HttpRetryPolicy();
        var timeout = Policies.HttpTimeoutPolicy();

        // Cambia 500->200 para ver éxito/fallo
        var url = "https://httpbin.org/status/200";
        var req = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = new StringContent(JsonSerializer.Serialize(new { ctx.PedidoId }), Encoding.UTF8, "application/json")
        };
        req.Headers.Add("X-Correlation-ID", ctx.CorrelationId);

        var res = await Policy.WrapAsync(retry, timeout).ExecuteAsync(c => client.SendAsync(req, c), ct);
        if (!res.IsSuccessStatusCode) throw new InvalidOperationException("Fallo despacho");
    }

    public Task CompensateAsync(SagaContext ctx, CancellationToken ct)
    {
        // No-op (supón que con reembolso basta); podrías notificar cancelación de despacho si hace falta.
        return Task.CompletedTask;
    }
}
