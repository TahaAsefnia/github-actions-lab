var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

// This is a Test project.
app.MapGet("/health", () => Results.Ok(new { status = "healthy" }));



















app.MapGet("/calculate", (int a, int b) => Results.Ok(new { result = a + b }));

app.Run();

public partial class Program { }
