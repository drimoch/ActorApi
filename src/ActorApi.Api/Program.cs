using ActorApi.Api.Auth;
using ActorApi.Api.Models;
using ActorApi.Infrastructure;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// ── MVC ───────────────────────────────────────────────────────────────────────
// PropertyNamingPolicy = null keeps PascalCase to match the Swagger contract.
builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        // Return our ApiResponse envelope (not the default ProblemDetails) for validation failures.
        options.InvalidModelStateResponseFactory = context =>
        {
            var errors = context.ModelState
                .Where(e => e.Value?.Errors.Count > 0)
                .SelectMany(kvp => kvp.Value!.Errors.Select(e => new ApiError
                {
                    Code    = kvp.Key,
                    Message = e.ErrorMessage
                }))
                .ToList();

            return new BadRequestObjectResult(new ApiResponse
            {
                IsSuccess  = false,
                StatusCode = StatusCodes.Status400BadRequest,
                TraceId    = context.HttpContext.TraceIdentifier,
                Errors     = errors
            });
        };
    })
    .AddJsonOptions(o => o.JsonSerializerOptions.PropertyNamingPolicy = null);
builder.Services.AddEndpointsApiExplorer();

// ── Swagger with Bearer "Authorize" button ────────────────────────────────────
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "Actor API", Version = "v1" });

    var bearerScheme = new OpenApiSecurityScheme
    {
        Type         = SecuritySchemeType.Http,
        Scheme       = "bearer",
        BearerFormat = "JWT",
        In           = ParameterLocation.Header,
        Name         = "Authorization",
        Description  = "Paste your Bearer token (without the 'Bearer ' prefix)."
    };

    options.AddSecurityDefinition("Bearer", bearerScheme);

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id   = "Bearer"
                }
            },
            []
        }
    });
});

// ── Auth — accepts any non-empty Bearer token (assignment dummy auth) ─────────
// The Splitit sandbox issues opaque reference tokens, not JWTs, so standard
// JwtBearer validation is not applicable here.
builder.Services.AddAuthentication("Bearer")
    .AddScheme<AuthenticationSchemeOptions, AnyBearerAuthHandler>("Bearer", _ => { });

builder.Services.AddAuthorization();

// ── HTTP client for Splitit identity server + upload API ─────────────────────
builder.Services.AddHttpClient("Splitit");

// ── Infrastructure (repository, scraper, background seeder, actor service) ───
builder.Services.AddInfrastructure();

// ─────────────────────────────────────────────────────────────────────────────
var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();
