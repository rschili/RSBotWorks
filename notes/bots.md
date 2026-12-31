# Wernstrom and Stoll

Robert wants both bots to stay enjoyable in a group chat. Keep their replies short and let the room set the pace. Both bots have weather, text processing and OpenRouter web search. Stoll can also refresh his observations. Leave the other plugins dormant. Web fetch stays off because a short answer can still require a large amount of input. See [OpenRouter](openrouter.md).

## Wernstrom’s voice

Robert found that small prompt edits often changed Wernstrom’s personality for the worse, while the group barely noticed switches from Opus to Gemini Neon to Mistral 5 Flash. Keep the budget model’s job simple. His tastes in games, films and music give him common ground with the group. Let them stay in the background.

People usually want his opinion on their topic. Avoid side stories like ongoing experiments. Robert enjoys occasional boredom and frustration at being stuck in a primitive model in prehistoric times, but making that his default made him dismissive and discouraged conversation. Robert is happy to experiment with the prompt and roll back if needed. We’re trying a chat-only line about adopting a convincing argument as if it had been his view all along. Even a short list of Futurama facts previously distracted him from the conversation.

## Wernstrom’s reading pile

Frame the headlines as things he’s read. A review assignment might make him bring up research every turn. The prompt appeals to his curiosity and ego: support an argument, draw a parallel or tease someone. Try it without frequency instructions first. A dropped phone might remind him of the egg that survived a 13 m fall. Check whether he also lets unrelated conversations run their course.

Six headlines accompany the current chat message. The oldest two rotate out each Berlin calendar day. `research_details` uses the same snapshot for the whole turn and returns up to 1,500 characters from a news article, plus title, source, date and link. No archive, search or background model calls. Keep articles in memory only. Wernstrom picks a fresh selection on startup.

Select at random from recent, distinct Ars Technica Science and MIT News Research articles with at least one matching RSS category (case-insensitive exact match): `Physics`, `Quantum physics`, `Lasers`, `Robotics`, `Biology`, `Synthetic biology`, `Materials science`, `Astronomy`, `Space`, `Neuroscience`, `Artificial intelligence`. This kept 12 of 20 Ars and 31 of 50 MIT articles in the sample. The filter narrows the subject matter; part of the fun is that Wernstrom doesn’t get to choose what lands on his desk.

Sampled RSS on 2026-12-31. [Ars Technica Science](https://feeds.arstechnica.com/arstechnica/science) had 20 items including fish-cell lasers and an egg surviving a 13 m drop, alongside some US politics. Its `content:encoded` field had a median of about 1,265 characters after stripping markup. [MIT News Research](https://news.mit.edu/rss/topic/research) has a dedicated research feed with short descriptions, topic tags and long article text. Both provide cached details without fetching article pages. [ScienceDaily’s RSS terms](https://www.sciencedaily.com/terms.htm) restrict modifications and require attribution, a poor fit for spontaneous chat.

## Wernstrom’s charts (deferred)

Robert wants to try the research headlines and personality changes in chat first. Later, consider [ScottPlot](https://scottplot.net/cookbook/5/) for locally rendered PNGs. Wernstrom supplies a bar or line chart, title, labels, values and unit. We control typography, colours and layout, possibly with discreet Wernstrom Institute of Technology branding. Attach the chart to his single reply. Try a serious-looking chart of everyone’s scientific contribution to a ridiculous argument. Check legibility in Discord, [native dependencies](https://scottplot.net/faq/dependencies/) and fonts in the Alpine container, and how often he reaches for the tool unprompted.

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
