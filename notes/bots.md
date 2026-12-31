# Wernstrom and Stoll

Robert wants both bots to stay enjoyable in a group chat. Keep their replies short and let the room set the pace. The active tools are weather, text processing and OpenRouter web search. Leave the other plugins dormant. Web fetch stays off because a short answer can still require a large amount of input. See [OpenRouter](openrouter.md).

## Tool decisions

- Keep the Reddit and YouTube implementations as reference material. Robert reports that upstream changes broke both. Stoll's retired `!fefe` command used the anonymous Reddit RSS feed. Neither bot needs Reddit credentials. Wernstrom's old morning briefing also depends on Reddit; leave the scheduler off.
- Keep weather times local to the audience in Germany, including for questions about distant places.
- Prefer sources that add fresh information and work without signing up for developer accounts. Web search covers general reference questions well enough. Steam and movie lookups would need a concrete use case to justify maintaining another integration.
- [Stoll's observations](../plans/stoll-observations.md) could give his theories a topical detail. This is a proposal, not approval to enable new tools.

## How much freedom should the bots have?

SaneAI already lets a model take several turns to gather information before it answers. Robert has considered exposing `SendMessage` and reactions as tools so that the model can choose how to participate. The question is whether people enjoy the extra interaction or find it intrusive. Keep the single visible reply for now. If we revisit this, start with one example where multiple visible actions would improve the conversation. Decide how to handle retries after a message has already reached the room.

Stoll's consent boundary applies to reactions too. Messages that don't address him stay local. The greeting emoji are local; leave AI reactions disconnected. A mention in a quoted line alone should never trigger an AI request.
