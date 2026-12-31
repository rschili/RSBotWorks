---
description: Give Stoll a few current observations to work into his theories when the conversation fits.
status: proposed
---

# Stoll's observations

Robert likes the idea of Stoll weaving real measurements into an occasional conspiracy. Keep the reading accurate and let Stoll invent the explanation. No new accounts, scheduled posts or changes to which messages he sees.

## Where to resume

No tool has been implemented or approved yet. Start the next session by deciding when Stoll should reach for a reading. Robert wants him to work a timely fact into an occasional offbeat explanation. Should he use it only for direct questions about the phenomenon, or also for a plausible opening like the compass example below? Try the same exchange both ways before adding more sources.

## First experiment

Someone asks: „Stoll, warum spinnt heute mein Kompass?“ Stoll can check Earth's magnetic field before answering. With a hypothetical Kp of 2, he might say: „Kp zwei, alles ruhig. Wenn dein Kompass trotzdem spinnt, würd ich mal nachsehen, was die unter deinem Keller gebaut haben.“

Try a single parameterless tool for Stoll. A proposed result: `NOAA · 14:00–17:00 Uhr Berlin · Kp 2 von 9 · ruhiges Erdmagnetfeld`. Give the model the time interval and source so it can distinguish a recent reading from a forecast. Keep raw feeds out of the prompt. Let the model skip the tool when it doesn't fit.

- [ ] Agree on one example conversation and whether to start with geomagnetic activity.
- [ ] Check [NOAA's Kp data](https://services.swpc.noaa.gov/products/noaa-planetary-k-index.json) against the [index description](https://www.swpc.noaa.gov/products/planetary-k-index). Kp measures geomagnetic disturbance over three hours. It doesn't measure solar flares directly.
- [ ] Return one recent observation with a short cache. Test fresh, stale, empty and unavailable data using fixed responses. On failure tell the model no current reading is available.
- [ ] Try a handful of relevant and unrelated questions. Check whether the tool adds variety without making every answer about magnetism.

## Implementation sketch if approved

- Add a small plugin in `src/RSBotWorks/Plugins` with one `[LocalFunction]` method returning `Task<string>`. Register it only in `src/Stoll/Program.cs` via `LocalFunction.FromObject`. The existing chat loop handles the result. Keep the greeting reactions local and the single visible response per turn.
- Fetch the public NOAA feed on demand through `IHttpClientFactory`. The sample reviewed returned objects with `time_tag`, `Kp`, `a_running` and `station_count`. `Kp` can be fractional and `time_tag` had no offset. Confirm its time zone and whether it marks the start or end of the interval before formatting Berlin time. Pick the newest valid measurement by timestamp, independent of feed order.
- Use the existing `TimedCache` for a short interval. Check the observation's age separately: a fresh download can contain old data. Agree on a freshness cutoff and keep failure replies short. Never send chat text to the data source.
- For a manual check, compare a direct question about geomagnetic activity, the compass prompt and an unrelated greeting. Watch `LocalToolCalls`, `WebSearchRequests` and latency in Seq. Check whether Stoll quotes the actual reading, admits when data is missing and leaves unrelated conversations alone.

## Other sources if the first one works

- [USGS GeoJSON feeds](https://earthquake.usgs.gov/earthquakes/feed/v1.0/geojson.php) give magnitude, place and time. Pick one event from a defined window. Avoid turning disasters into punchlines.
- [Where the ISS at?](https://wheretheiss.at/w/developer) documents public position queries without a key and a limit of roughly one request per second. Start with position only. Predicting a visible pass also needs an observer location and lighting conditions.

See [bot decisions](../notes/bots.md) for the interaction and privacy boundaries.
