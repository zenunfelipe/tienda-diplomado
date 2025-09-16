using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;
using Polly;
using Polly.Contrib.WaitAndRetry;
using Polly.Timeout;
using Tienda.Bff.Api.Models;
using Tienda.Bff.Api.Mapping;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.AspNetCore.OpenApi;           
using Microsoft.OpenApi.Models;


var builder = WebApplication.CreateBuilder(args);

builder.Services.ConfigureHttpJsonOptions(o =>
{
    o.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
    o.SerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
});

builder.Services.AddHttpClient("productos", (sp, c) =>
{
    var cfg = sp.GetRequiredService<IConfiguration>();
    c.BaseAddress = new Uri(cfg["Apis:ProductosBaseUrl"] ?? "http://localhost:5000");
    c.Timeout = TimeSpan.FromSeconds(cfg.GetValue("Http:TimeoutSeconds", 5));
    c.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
});

IAsyncPolicy<HttpResponseMessage> Retry() =>
    Policy<HttpResponseMessage>
        .Handle<HttpRequestException>()
        .Or<TimeoutRejectedException>()
        .OrResult(r => (int)r.StatusCode >= 500)
        .WaitAndRetryAsync(Backoff.DecorrelatedJitterBackoffV2(TimeSpan.FromMilliseconds(200), 3));

IAsyncPolicy<HttpResponseMessage> TimeoutPol(TimeSpan? t = null) =>
    Policy.TimeoutAsync<HttpResponseMessage>(t ?? TimeSpan.FromSeconds(5));

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

static void ForwardAuth(HttpRequest req, HttpRequestMessage http)
{
    if (req.Headers.TryGetValue("Authorization", out var auth))
        http.Headers.TryAddWithoutValidation("Authorization", (string)auth!);
}

// GET transformado: catálogo
app.MapGet("/bff/catalogo", async (int page, int size, string? q,
    IHttpClientFactory httpf, HttpContext ctx, CancellationToken ct) =>
{
    if (page <= 0) page = 1;
    if (size <= 0 || size > 100) size = 20;

    var client = httpf.CreateClient("productos");
    var req = new HttpRequestMessage(HttpMethod.Get, "/productos");
    ForwardAuth(ctx.Request, req);

   
    var res = await Policy.WrapAsync(Retry(), TimeoutPol())
    .ExecuteAsync(c =>
        client.SendAsync(
            BuildReq(HttpMethod.Get, "/productos", ctx.Request),
            c),
        ct);

    if (!res.IsSuccessStatusCode)
        return Results.Problem(title: "ProductosApiError",
                               detail: $"GET /productos → {(int)res.StatusCode}",
                               statusCode: 502);

    using var stream = await res.Content.ReadAsStreamAsync(ct);
    var productos = await JsonSerializer.DeserializeAsync<List<ProductoDto>>(stream, cancellationToken: ct)
                    ?? new List<ProductoDto>();

    if (!string.IsNullOrWhiteSpace(q))
        productos = productos.Where(p => p.Nombre.Contains(q, StringComparison.OrdinalIgnoreCase)).ToList();

    productos = productos.OrderBy(p => p.Nombre).ToList();

    var total = productos.Count;
    var items = productos.Skip((page - 1) * size).Take(size).Select(p => p.ToVm()).ToList();

    return Results.Ok(new { page, size, total, hasMore = page * size < total, items });
})
.WithOpenApi()
.WithTags("BFF");

// GET transformado: detalle
app.MapGet("/bff/productos/{id:guid}", async (Guid id, IHttpClientFactory httpf, HttpContext ctx, CancellationToken ct) =>
{
    var client = httpf.CreateClient("productos");
    var req = new HttpRequestMessage(HttpMethod.Get, $"/productos/{id}");
    ForwardAuth(ctx.Request, req);

    var res = await Policy.WrapAsync(Retry(), TimeoutPol())
    .ExecuteAsync(c =>
        client.SendAsync(
            BuildReq(HttpMethod.Get, $"/productos/{id}", ctx.Request),
            c),
        ct);

    if (res.StatusCode == System.Net.HttpStatusCode.NotFound)
        return Results.NotFound(new { type = "urn:bff:producto:not-found", title = "No encontrado", status = 404, detail = $"Producto {id} no existe" });

    if (!res.IsSuccessStatusCode)
        return Results.Problem(title: "ProductosApiError",
                               detail: $"GET /productos/{id} → {(int)res.StatusCode}",
                               statusCode: 502);

    using var stream = await res.Content.ReadAsStreamAsync(ct);
    var dto = await JsonSerializer.DeserializeAsync<ProductoDto>(stream, cancellationToken: ct);
    if (dto is null)
        return Results.Problem(title: "BadGateway", detail: "Respuesta inválida de Productos API", statusCode: 502);

    return Results.Ok(dto.ToVm());
})
.WithOpenApi()
.WithTags("BFF");


static HttpRequestMessage BuildReq(HttpMethod method, string url, HttpRequest httpCtxReq, HttpContent? content = null)
{
    var req = new HttpRequestMessage(method, url);
    if (httpCtxReq.Headers.TryGetValue("Authorization", out var auth))
        req.Headers.TryAddWithoutValidation("Authorization", (string)auth!);

    if (content is not null) req.Content = content;
    return req;
}



app.UseSwagger();
app.UseSwaggerUI();

app.Run();
