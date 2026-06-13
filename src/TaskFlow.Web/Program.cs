using System.Text.Json.Serialization;
using TaskFlow.Application;
using TaskFlow.Web;

const string FrontendCorsPolicy = "Frontend";

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApplicationExceptionHandler>();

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

app.Run();

// Exposes the implicit Program class to WebApplicationFactory in TaskFlow.Web.Tests.
public partial class Program { }
