using System.Text.Json;
using System.Text.Json.Serialization;
using Fairmark.Api.Authentication;
using Fairmark.Api.ErrorHandling;
using Fairmark.Api.Health;
using Fairmark.Application.Authentication;
using Fairmark.Application.Users;
using Fairmark.Infrastructure;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;

var builder = WebApplication.CreateBuilder(args);

// Enums in JSON are snake_case text, as in the database: "student", not 0.
var enumConverter = new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower);

builder.Services
    .AddControllers(options =>
        // Field errors use the JSON names: "firstName", not "FirstName".
        options.ModelMetadataDetailsProviders.Add(new SystemTextJsonValidationMetadataProvider()))
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(enumConverter));

// The OpenAPI document reads these JSON settings, not the ones of the controllers.
builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.Converters.Add(enumConverter));
builder.Services.AddOpenApi();

// Every error response is ProblemDetails (ADR-002, section 5).
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.AddHealthChecks();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<RegistrationService>();
builder.Services.AddScoped<LoginService>();
builder.Services.AddScoped<SessionService>();
builder.Services.AddScoped<UserService>();
builder.Services.AddInfrastructure();
builder.Services.AddJwtAuthentication();

var app = builder.Build();

app.UseExceptionHandler();  // exceptions -> GlobalExceptionHandler
app.UseStatusCodePages();   // empty error responses (for example, 404 for an unknown URL) -> ProblemDetails

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();       // /openapi/v1.json
}

app.UseHttpsRedirection();
app.UseAuthentication();    // who sent the request (JWT)
app.UseAuthorization();     // may they do this

app.MapControllers();
app.MapHealthChecks("/health", new HealthCheckOptions
{
    // JSON with the status of each check, e.g. {"status":"Healthy","checks":{"database":"Healthy"}}
    ResponseWriter = HealthCheckResponseWriter.WriteAsync,
});

// Migrations are not applied on startup (ADR-002, section 4).
app.Run();

// Lets the integration tests start the API with WebApplicationFactory<Program>.
public partial class Program { }
