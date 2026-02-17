using System.Text.Json.Nodes;
using WastePickupApi.Services;

const string defaultAreaId = "67893162372283b3e434e39d";
const string requestingApp = "website-builder";
const string apiUrlTemplate = "https://api.v2.citiesapps.com/waste-management/areas/{0}/calendar";

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddHttpClient("citiesapps", client =>
{
    client.DefaultRequestHeaders.TryAddWithoutValidation("Requesting-App", requestingApp);
    client.Timeout = TimeSpan.FromSeconds(20);
});

var app = builder.Build();

async Task<IResult> HandleNextPickups(string? area_id, IHttpClientFactory httpClientFactory)
{
    var areaId = string.IsNullOrWhiteSpace(area_id) ? defaultAreaId : area_id.Trim();
    var url = string.Format(apiUrlTemplate, areaId);

    try
    {
        var client = httpClientFactory.CreateClient("citiesapps");
        using var response = await client.GetAsync(url);

        if (!response.IsSuccessStatusCode)
        {
            return Results.Json(new { error = $"Upstream HTTP error: {(int)response.StatusCode}" }, statusCode: 502);
        }

        await using var stream = await response.Content.ReadAsStreamAsync();
        var payload = await JsonNode.ParseAsync(stream);

        var events = WasteCalendarProcessor.ExtractEvents(payload);
        var pickups = WasteCalendarProcessor.NextPickupsByType(events);

        return Results.Ok(new
        {
            area_id = areaId,
            generated_at = DateTime.UtcNow.ToString("O"),
            pickup_count = pickups.Count,
            pickups
        });
    }
    catch (HttpRequestException ex)
    {
        return Results.Json(new { error = $"Upstream connection error: {ex.Message}" }, statusCode: 502);
    }
    catch (TaskCanceledException ex)
    {
        return Results.Json(new { error = $"Upstream timeout error: {ex.Message}" }, statusCode: 502);
    }
    catch (Exception ex) when (ex is FormatException or InvalidOperationException)
    {
        return Results.Json(new { error = "Upstream response is not valid JSON" }, statusCode: 502);
    }
}

app.MapGet("/api/next-pickups", HandleNextPickups);
app.MapGet("/next-pickups", HandleNextPickups);

app.Run();
