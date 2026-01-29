using System.Globalization;
using WeatherVibeCoding.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorPages();
builder.Services.AddHttpClient();
builder.Services.AddSingleton<WeatherService>();

var app = builder.Build();

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

app.MapRazorPages();

app.MapGet("/api/weather", async (WeatherService weatherService, CancellationToken ct) =>
{
    var results = await weatherService.GetAggregatedWeatherAsync(ct);
    return Results.Ok(results);
});

app.Run();
