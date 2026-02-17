# Waste Pickup API Service (.NET 10 / C#)

Kleiner C#-API-Service, der den CitiesApps-Waste-Calendar abruft und pro Mülltyp den **nächsten Abholtermin** inklusive **Datum** und **Tage bis dahin** ausgibt.

## Voraussetzungen

- .NET SDK 10 (Preview oder neuer, da TargetFramework `net10.0`)

## Start

```bash
dotnet run
```

Server läuft standardmäßig auf `http://localhost:5000` (bzw. gemäß ASP.NET Core-Defaults).

## Endpoint

`GET /api/next-pickups`

Optionaler Query-Parameter:

- `area_id` (default: `67893162372283b3e434e39d`)

Beispiel:

```bash
curl "http://localhost:5000/api/next-pickups?area_id=67893162372283b3e434e39d"
```

Antwortformat:

```json
{
  "area_id": "67893162372283b3e434e39d",
  "generated_at": "2026-02-17T20:00:00.0000000Z",
  "pickup_count": 3,
  "pickups": [
    {
      "type": "Bio",
      "date": "2026-02-18",
      "daysUntil": 1
    }
  ]
}
```

## Upstream API

Der Service ruft folgende URL auf und setzt den notwendigen Header:

- URL: `https://api.v2.citiesapps.com/waste-management/areas/<area_id>/calendar`
- Header: `Requesting-App: website-builder`
