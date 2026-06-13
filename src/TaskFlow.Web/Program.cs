using System.Text.Json.Serialization;
using Scalar.AspNetCore;
using TaskFlow.Application;
using TaskFlow.Web;
using TaskFlow.Web.Configuration;

const string FrontendCorsPolicy = "Frontend";

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApplicationExceptionHandler>();

// OpenAPI document at /openapi/v1.json. The document transformer adds the JWT bearer scheme and a
// global requirement so protected endpoints render as secured and Scalar offers an Authorize input;
// the operation transformer then clears that requirement on anonymous endpoints (register/login) so
// the spec does not falsely claim they need a token.
builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer<JwtBearerSecuritySchemeTransformer>();
    options.AddOperationTransformer<AnonymousOperationSecurityTransformer>();
});

builder.Services.AddTaskFlowServices(builder.Configuration);
builder.Services.AddJwtAuthentication(builder.Configuration);

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options => options.AddPolicy(FrontendCorsPolicy, policy => policy
    .WithOrigins(allowedOrigins)
    .AllowAnyHeader()
    .AllowAnyMethod()));

var app = builder.Build();

// JwtTokenService validates its options in the constructor, so resolving it once here
// makes a missing or weak signing key abort startup instead of failing the first login.
_ = app.Services.GetRequiredService<ITokenService>();

// TLS is terminated upstream in the container/dev loop, which serve plain HTTP.
// Those environments opt out explicitly; everywhere else HTTPS is enforced by default,
// so a self-TLS production deploy (incl. Kestrel:Endpoints config) is never silently downgraded.
var tlsTerminatedUpstream = builder.Configuration.GetValue<bool>("TlsTerminatedUpstream");

if (!app.Environment.IsDevelopment() && !tlsTerminatedUpstream)
{
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseExceptionHandler();
app.UseCors(FrontendCorsPolicy);
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

// API explorer, deliberately enabled in every environment (incl. the Production container) so
// the API can be demonstrated standalone at /scalar without the Angular UI. A real production
// deployment would gate these behind an environment check or protect them with auth — for this
// assessment they are intentionally open for the live demo (documented in the README).
app.MapOpenApi();              // spec: /openapi/v1.json
app.MapScalarApiReference(options => options
    // Scalar 2.16.x self-hosts its JS bundle from embedded resources, so the UI shell loads
    // offline; disabling the default fonts also drops the web-font CDN, making /scalar fully
    // self-contained (no internet needed for the live demo).
    .DisableDefaultFonts());  // UI: /scalar

app.Run();

// Exposes the implicit Program class to WebApplicationFactory in TaskFlow.Web.Tests.
public partial class Program { }
