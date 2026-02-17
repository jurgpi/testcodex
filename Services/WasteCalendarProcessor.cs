using System.Globalization;
using System.Text.Json.Nodes;
using WastePickupApi.Models;

namespace WastePickupApi.Services;

public static class WasteCalendarProcessor
{
    public static IReadOnlyList<(string Type, DateOnly Date)> ExtractEvents(JsonNode? payload)
    {
        var events = new List<(string Type, DateOnly Date)>();
        Visit(payload, events);

        return events
            .Distinct()
            .ToList();
    }

    public static IReadOnlyList<PickupResult> NextPickupsByType(
        IEnumerable<(string Type, DateOnly Date)> events,
        DateOnly? today = null)
    {
        var current = today ?? DateOnly.FromDateTime(DateTime.UtcNow.Date);
        var nextByType = new Dictionary<string, DateOnly>(StringComparer.OrdinalIgnoreCase);

        foreach (var (type, date) in events)
        {
            if (date < current)
            {
                continue;
            }

            if (!nextByType.TryGetValue(type, out var knownDate) || date < knownDate)
            {
                nextByType[type] = date;
            }
        }

        return nextByType
            .OrderBy(x => x.Value)
            .Select(x => new PickupResult(
                x.Key,
                x.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                x.Value.DayNumber - current.DayNumber))
            .ToList();
    }

    private static void Visit(JsonNode? node, List<(string Type, DateOnly Date)> events)
    {
        if (node is null)
        {
            return;
        }

        if (node is JsonObject obj)
        {
            var type = FindType(obj);
            var date = FindDate(obj);
            if (type is not null && date is not null)
            {
                events.Add((type, date.Value));
            }

            foreach (var value in obj)
            {
                Visit(value.Value, events);
            }

            return;
        }

        if (node is JsonArray array)
        {
            foreach (var item in array)
            {
                Visit(item, events);
            }
        }
    }

    private static string? FindType(JsonObject obj)
    {
        var directKeys = new[] { "type", "name", "title", "wasteType", "fraction", "label" };

        foreach (var key in directKeys)
        {
            var value = obj[key];
            if (value is JsonValue scalar && scalar.TryGetValue<string>(out var stringValue) && !string.IsNullOrWhiteSpace(stringValue))
            {
                return stringValue.Trim();
            }
        }

        if (obj["wasteType"] is JsonObject nested)
        {
            foreach (var key in new[] { "name", "title", "label" })
            {
                var value = nested[key];
                if (value is JsonValue scalar && scalar.TryGetValue<string>(out var stringValue) && !string.IsNullOrWhiteSpace(stringValue))
                {
                    return stringValue.Trim();
                }
            }
        }

        return null;
    }

    private static DateOnly? FindDate(JsonObject obj)
    {
        foreach (var key in new[] { "date", "pickupDate", "collectionDate", "start", "from" })
        {
            var value = obj[key];
            if (value is JsonValue scalar && scalar.TryGetValue<string>(out var stringValue))
            {
                var parsed = ParseDate(stringValue);
                if (parsed is not null)
                {
                    return parsed;
                }
            }
        }

        return null;
    }

    private static DateOnly? ParseDate(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var trimmed = value.Trim();

        if (DateTimeOffset.TryParse(trimmed, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var dto))
        {
            return DateOnly.FromDateTime(dto.UtcDateTime.Date);
        }

        var formats = new[] { "yyyy-MM-dd", "dd.MM.yyyy", "dd-MM-yyyy" };
        foreach (var format in formats)
        {
            if (DateOnly.TryParseExact(trimmed, format, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
            {
                return parsed;
            }
        }

        return null;
    }
}
