---
description: Give Stoll recent observations to work into his theories when the conversation fits.
status: completed
---

# Stoll's observations

Stoll sees a compact snapshot alongside the current message. He can notice a deep earthquake without anyone mentioning earthquakes, or draw a connection between a quiet magnetic field and a malfunctioning compass. Keep the observations accurate and let him invent the explanation. The existing consent rules, local greeting reactions and one visible response per turn still apply.

## Delivered

- `src/Stoll/Observatory.cs` fetches six public feeds in parallel at startup and every 12 hours. No new keys, chat content or user locations go to these services. Each request has a five-second timeout and a 256 KiB response limit. Unavailable readings drop out independently. A snapshot expires after 12 hours plus the five-minute cooldown.
- `src/Stoll/StollService.cs` reads the snapshot without waiting or fetching. It appears once on the current turn, outside stored history. Include only whole lines within 700 characters, including the timestamp. This bounds input size without depending on a particular tokenizer.
- One parameterless `refresh_observations` tool is available for explicit requests for the latest readings. It shares the background refresh and cooldown across rooms. Its result replaces the earlier observations for the model and updates the shared snapshot for subsequent turns.
- `src/Stoll/Observations.cs` selects facts and adds comparisons. The shared weather plugin also includes sea-level pressure when available, since weather depends on a location. Stoll's prompt gained a short instruction and a few examples of how he argues. Keep an eye on repetition with the budget model in `@preset/stoll`.

## Sources

Checked without credentials on 2026-12-31. These are snapshots at the indicated time, not continuously monitored conditions.

- [USGS GeoJSON](https://earthquake.usgs.gov/earthquakes/feed/v1.0/geojson.php): count earthquakes of magnitude 4.5+ over 24 hours. Include the deepest and strongest, deduplicated. [Depth classes](https://www.usgs.gov/programs/earthquake-hazards/determining-depth-earthquake) give context. A [626 km deep earthquake near Fiji](https://earthquake.usgs.gov/earthquakes/eventpage/us7000u9hn) inspired the test fixture.
- [GFZ Helmholtz Centre for Geosciences](https://kp.gfz.de/en/about-kp), [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/): planetary Kp describes magnetic disturbances over three hours. [GFZ timestamps](https://kp.gfz.de/app/format/json.txt) explicitly mark interval starts in UTC. Allow preliminary readings, skip incomplete intervals, show an earlier stronger storm if present. [NOAA's storm scale](https://www.swpc.noaa.gov/noaa-scales-explanation) starts at 5.
- NOAA [solar wind speed](https://services.swpc.noaa.gov/products/summary/solar-wind-speed.json) and [latest flare](https://services.swpc.noaa.gov/json/goes/primary/xray-flares-latest.json). Use the flare peak with its own timestamp, since the event may have ended. [NOAA changed its solar wind data source in 2026](https://www.swpc.noaa.gov/news/solar-wind-data-and-display-changes); older plasma endpoints disappeared.
- [US Naval Observatory](https://aa.usno.navy.mil/data/api): lunar phase and illumination are calculated for noon UTC on the requested date.
- [NASA/JPL close approaches](https://ssd-api.jpl.nasa.gov/doc/cad.html): closest predicted near-Earth asteroid approach in the next seven days within 0.05 au, expressed in lunar distances. JPL uses TDB, so only give an approximate date. [Usage policy](https://ssd-api.jpl.nasa.gov/doc/) requires an identifying user agent, caching and one request at a time.
- [OpenWeather](https://openweathermap.org/current) already includes `main.pressure` in hPa at sea level. No additional request needed.

## Manual checks

`src/RSBotWorks.Tests/ObservatoryTests.cs` uses fixed responses. For a live comparison try „Stoll, warum spinnt heute mein Kompass?“, then „Stoll, hol mal die neuesten Messwerte.“ Check that only the latter triggers `refresh_observations`. Try unrelated banter with the same snapshot and check whether he repeats himself. Watch input tokens, `LocalToolCalls`, `ToolRounds`, `WebSearchRequests` and latency in Seq. Leave model calls to Robert.
