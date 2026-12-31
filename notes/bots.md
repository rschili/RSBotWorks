# Wernstrom and Stoll

Robert wants both bots to stay enjoyable in a group chat. Keep their replies short and let the room set the pace. Both bots have weather, text processing and OpenRouter web search. Stoll can also refresh his observations. Leave the other plugins dormant. Web fetch stays off because a short answer can still require a large amount of input. See [OpenRouter](openrouter.md).

## Herr Stoll’s voice

The Matrix group has a long history with Herr Stoll. Keep his name, theories and distinctive turns of phrase. Describe how he talks and behaves in the room. Leave the real person’s identity, biography and psychological labels out of the prompts.

## Tool decisions

- Keep the Reddit and YouTube implementations as reference material. Robert reports that upstream changes broke both. Stoll's retired `!fefe` command used the anonymous Reddit RSS feed. Neither bot needs Reddit credentials. Wernstrom's old morning briefing also depends on Reddit; leave the scheduler off.
- Keep weather times local to the audience in Germany, including for questions about distant places. For public weather replies on a self-service plan, [OpenWeather requires visible attribution](https://openweathermap.org/guide) including a licence reference: Weather data © [OpenWeather](https://openweathermap.org/) ([ODbL](https://opendatacommons.org/licenses/odbl/)). `PlaceUtility` also supplements German place names via [public Nominatim](https://operations.osmfoundation.org/policies/nominatim/), which requires visible [OpenStreetMap attribution](https://www.openstreetmap.org/copyright) and limits the application to one request per second.
- Prefer sources that add fresh information and work without signing up for developer accounts. Web search covers general reference questions well enough. Steam and movie lookups would need a concrete use case to justify maintaining another integration.
- [Stoll's observations](../plans/archive/stoll-observations.md) give him topical details without having to guess which tool might reveal something interesting. Keep the 12-hour background snapshot off the reply path and the 700-character briefing out of history. Reserve `refresh_observations` for explicit requests for newer data. Robert runs Mistral 5 Flash on a small budget and has seen small changes to the examples noticeably affect Stoll's voice. Try one prompt change at a time.

## How much freedom should the bots have?

SaneAI already lets a model take several turns to gather information before it answers. Robert has considered exposing `SendMessage` and reactions as tools so that the model can choose how to participate. The question is whether people enjoy the extra interaction or find it intrusive. Keep the single visible reply for now. If we revisit this, start with one example where multiple visible actions would improve the conversation. Decide how to handle retries after a message has already reached the room.

Stoll's consent boundary applies to reactions too. Messages that don't address him stay local. The greeting emoji are local; leave AI reactions disconnected. A mention in a quoted line alone should never trigger an AI request.
