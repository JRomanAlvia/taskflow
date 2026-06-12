var builder = WebApplication.CreateBuilder(args);

var app = builder.Build();

app.MapGet("/", () => Results.Ok(new { service = "TaskFlow API" }));

app.Run();

// Exposes the implicit Program class to WebApplicationFactory in TaskFlow.Web.Tests.
public partial class Program { }
