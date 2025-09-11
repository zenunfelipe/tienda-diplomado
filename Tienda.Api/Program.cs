using Microsoft.AspNetCore.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.OpenApi.Models;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using System.Text.Json;
using StackExchange.Redis;
using System.Security.Claims;
using Tienda.Api.Auth;
using Tienda.Api.Errors;
using Tienda.Application.Contracts;
using Tienda.Api.Models;
using Tienda.Api.Validation;
using Tienda.Domain.Entities;
using Tienda.Infrastructure.Persistence;
using Tienda.Infrastructure.Repositories;


var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<JsonOptions>(opt =>
{
    opt.SerializerOptions.PropertyNamingPolicy = null; // respeta mayúsculas si quieres
});


// ---- Swagger + JWT support ----
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "Tienda API", Version = "v1" });
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        In = ParameterLocation.Header,
        Description = "JWT Authorization header using the Bearer scheme. Example: \"Authorization: Bearer {token}\"",
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT"
    });
    c.AddSecurityRequirement(new OpenApiSecurityRequirement{
        {
            new OpenApiSecurityScheme{ Reference = new OpenApiReference{ Type = ReferenceType.SecurityScheme, Id = "Bearer" } },
            Array.Empty<string>()
        }
    });
});

// ---- JWT config ----
builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection("Jwt"));

var jwt = builder.Configuration.GetSection("Jwt");
var keyBytes = Encoding.UTF8.GetBytes(jwt["Key"]!);

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o =>
    {
        o.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwt["Issuer"],
            ValidAudience = jwt["Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(keyBytes),
            ClockSkew = TimeSpan.FromSeconds(30)
        };

        // --- Formato ProblemDetails para 401/403 ---
        o.Events = new JwtBearerEvents
        {
            OnChallenge = ctx =>
            {
                // Evita la respuesta por defecto
                ctx.HandleResponse();
                if (ctx.Response.HasStarted) return Task.CompletedTask;

                ctx.Response.StatusCode = 401;
                ctx.Response.ContentType = "application/problem+json";
                var body = JsonSerializer.Serialize(new
                {
                    type = "urn:tienda:error:unauthorized",
                    title = "Unauthorized",
                    status = 401,
                    detail = "Se requiere autenticación Bearer."
                });
                return ctx.Response.WriteAsync(body);
            },
            OnForbidden = ctx =>
            {
                ctx.Response.StatusCode = 403;
                ctx.Response.ContentType = "application/problem+json";
                var body = JsonSerializer.Serialize(new
                {
                    type = "urn:tienda:error:forbidden",
                    title = "Forbidden",
                    status = 403,
                    detail = "No tiene permisos para esta operación."
                });
                return ctx.Response.WriteAsync(body);
            }
        };
    });

// --- AUTZ: define policy "productos:write"
builder.Services.AddAuthorization(opt =>
{
    opt.AddPolicy("productos:write", p =>
        p.RequireAssertion(ctx =>
            ctx.User.IsInRole("admin") ||
            ctx.User.HasClaim("scope", "productos.write")));
});


// Servicio emisor de tokens
builder.Services.AddSingleton<IJwtService, JwtService>();

// Configuración (usa appsettings.json del proyecto API)
var config = builder.Configuration;

// Selección de provider
var provider = config["Persistence:Provider"] ?? "postgres";

// Db/Repos y cache
if (provider.Equals("postgres", StringComparison.OrdinalIgnoreCase))
{
    var cs = config["Persistence:Postgres:ConnectionString"];
    builder.Services.AddDbContext<TiendaDbContext>(opts => opts.UseNpgsql(cs));
    builder.Services.AddScoped<PostgresProductoRepository>();
}
else if (provider.Equals("cosmos", StringComparison.OrdinalIgnoreCase))
{
    builder.Services.AddScoped<CosmosProductoRepository>();
}
else if (provider.Equals("mongo", StringComparison.OrdinalIgnoreCase))
{
    builder.Services.AddScoped<MongoProductoRepository>();
}
else
{
    throw new NotSupportedException($"Provider '{provider}' no soportado.");
}

var cacheEnabled = bool.TryParse(config["Cache:Enabled"], out var ce) && ce;
if (cacheEnabled)
{
    builder.Services.AddSingleton<IConnectionMultiplexer>(
        _ => ConnectionMultiplexer.Connect(config["Cache:Redis"] ?? "localhost:6379"));
}

builder.Services.AddScoped<IProductoRepository>(sp =>
{
    IProductoRepository inner = provider switch
    {
        "postgres"    => sp.GetRequiredService<PostgresProductoRepository>(),
        "cosmos"      => sp.GetRequiredService<CosmosProductoRepository>(),
        "mongo"       => sp.GetRequiredService<MongoProductoRepository>(),
        _ => throw new NotSupportedException()
    };
    if (cacheEnabled)
    {
        var mux = sp.GetRequiredService<IConnectionMultiplexer>();
        return new CachedProductoRepository(inner, mux);
    }
    return inner;
});

var app = builder.Build();


// ---- Middleware de errores global ----
app.UseMiddleware<ErrorHandlingMiddleware>();


app.UseSwagger();
app.UseSwaggerUI();

app.UseAuthentication();
app.UseAuthorization();

// ---------- Auth endpoint (DEMO) ----------
app.MapPost("/auth/token", (IJwtService jwtSvc, LoginDto dto) =>
{
    // DEMO: validación dummy. Cambia por tu UserService/Identity.
    if (dto.Username == "admin" && dto.Password == "P@ssw0rd")
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.Role, "admin"),
            new Claim("scope", "productos.write")
        };
        var token = jwtSvc.IssueToken("1", "admin", claims);
        return Results.Ok(new { access_token = token, token_type = "Bearer" });
    }
    if (dto.Username == "reader" && dto.Password == "P@ssw0rd")
    {
        var token = jwtSvc.IssueToken("2", "reader", new[] { new Claim("scope", "productos.read") });
        return Results.Ok(new { access_token = token, token_type = "Bearer" });
    }
    throw new AppException("Credenciales inválidas", 401, "invalid_credentials");
})
.Produces(StatusCodes.Status200OK)
.Produces(StatusCodes.Status401Unauthorized)
.WithName("Authentication")
.WithTags("Auth");


// Rutas

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));




app.MapGet("/productos", async (IProductoRepository repo, CancellationToken ct) =>
{
    var items = await repo.ListarAsync(ct);
    return Results.Ok(items.Select(x => x.ToDto()));
})
.RequireAuthorization()
.WithName("ListarProductos")
.Produces(StatusCodes.Status401Unauthorized)
.Produces<IEnumerable<ProductoResponseDto>>(StatusCodes.Status200OK);

app.MapGet("/productos/{id:guid}", async (Guid id, IProductoRepository repo, CancellationToken ct) =>
{
    var p = await repo.ObtenerPorIdAsync(id, ct);
    return p is null ? Results.NotFound() : Results.Ok(p.ToDto());
})
.RequireAuthorization()
.WithName("ObtenerProducto")
.Produces<ProductoResponseDto>(StatusCodes.Status200OK)
.Produces(StatusCodes.Status404NotFound);

app.MapPost("/productos", async (ProductoUpsertDto dto, IProductoRepository repo, CancellationToken ct) =>
{
    Producto entity;
    try { entity = dto.ToEntity(); }
    catch (Exception ex) { return Results.BadRequest(new { error = ex.Message }); }

    await repo.AgregarAsync(entity, ct);
    return Results.Created($"/productos/{entity.Id}", entity.ToDto());
})
.RequireAuthorization("productos:write")
.WithName("CrearProducto")
.Produces<ProductoResponseDto>(StatusCodes.Status201Created)
.Produces(StatusCodes.Status400BadRequest)
.Produces(StatusCodes.Status401Unauthorized);

app.MapPut("/productos/{id:guid}", async (Guid id, ProductoUpsertDto dto, IProductoRepository repo, CancellationToken ct) =>
{
    var existe = await repo.ObtenerPorIdAsync(id, ct);
    if (existe is null) return Results.NotFound();

    // Reemplazo total: creamos otra instancia del mismo tipo con los datos nuevos pero conservando Id
    try
    {
        var nuevo = dto.ToEntity();
        // ⚠ si tu entidad controla Id internamente, podrías necesitar un setter o un método “AsignarId”
        // Para demo, asumimos que EF reemplaza por tracking (en Postgres) o el repo hace upsert con ese Id
        await repo.EliminarAsync(id, ct);
        await repo.AgregarAsync(nuevo, ct);
        return Results.Ok(nuevo.ToDto());
    }
    catch (Exception ex) { return Results.BadRequest(new { error = ex.Message }); }
})
.WithName("ReemplazarProducto")
.Produces<ProductoResponseDto>(StatusCodes.Status200OK)
.Produces<ErrorHandlingMiddleware>(StatusCodes.Status404NotFound)
.Produces(StatusCodes.Status400BadRequest);

app.MapPatch("/productos/{id:guid}", async (Guid id, ProductoPatchDto patch, IProductoRepository repo, CancellationToken ct) =>
{
    var p = await repo.ObtenerPorIdAsync(id, ct);
    if (p is null) return Results.NotFound();

    try
    {
        p.ApplyPatch(patch);
        await repo.ActualizarAsync(p, ct);
        return Results.Ok(p.ToDto());
    }
    catch (Exception ex) { return Results.BadRequest(new { error = ex.Message }); }
})
.WithName("ActualizarParcialProducto")
.Produces<ProductoResponseDto>(StatusCodes.Status200OK)
.Produces(StatusCodes.Status404NotFound)
.Produces(StatusCodes.Status400BadRequest);

app.MapDelete("/productos/{id:guid}", async (Guid id, IProductoRepository repo, CancellationToken ct) =>
{
    await repo.EliminarAsync(id, ct);
    return Results.NoContent();
})
.WithName("EliminarProducto")
.Produces(StatusCodes.Status204NoContent);

app.Run();