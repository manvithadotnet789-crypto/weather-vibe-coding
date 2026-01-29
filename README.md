# WeatherVibeCoding (.NET + Razor Pages UI + Open-Meteo)

This repo satisfies the coding exercise requirements:

- Reads and parses `dates.txt` with multiple formats (invalid dates are handled gracefully)
- Fetches Dallas, TX historical weather from Open-Meteo `/v1/archive`
- Stores per-date JSON under `weather-data/`
- Avoids repeat API calls if a cached file exists
- Exposes `GET /api/weather`
- UI (Razor Pages) that:
  - Calls the backend endpoint
  - Shows loading and error states
  - Displays results in a table
  - Includes interactions: sorting, min-temp filter, and row click to show details

## Prerequisites

- .NET SDK 8 (or .NET 6/7 should also work with minor edits)

## Run

From the repo root:

```bash
dotnet restore
dotnet run
```

Then open:

- `https://localhost:5001` (or the URL printed in the console)

## Notes / Assumptions

- Units are the Open-Meteo defaults for the requested daily fields (temperatures in °C, precipitation in mm).
- Cached files are stored under `weather-data/YYYY-MM-DD.json`. If a cache file is corrupted, the app refetches and rewrites it.
- The API call uses `timezone=auto` as recommended in the prompt.

## Suggested commit plan (to meet "multiple small commits")

1. Initialize project structure and README
2. Date parsing + invalid date handling
3. Open-Meteo client + error handling
4. Cache read/write under `weather-data`
5. `/api/weather` endpoint aggregation
6. Razor Pages UI + loading/error states + interactions
7. Add AI_NOTES.md
