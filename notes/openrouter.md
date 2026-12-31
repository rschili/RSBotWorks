# OpenRouter compatibility

Checked against the public documentation on 2026-12-31. The bots use Chat Completions. Their account-side presets are outside the repo and weren't inspected. Review `@preset/wernstrom`, `@preset/wernstrom-reaction` and `@preset/stoll` when switching models. [Preset tools merge with request tools](https://openrouter.ai/docs/guides/features/presets), so omitting web fetch in the composer alone doesn't guarantee it's absent in production.

## Reasoning and tool calls

- Use OpenRouter's `reasoning.effort` on Chat Completions. The composer already supports it. Let the preset select the effort unless a caller needs an override. Anthropic's native `thinking` configuration belongs to a different API. Check [provider guidance](https://openrouter.ai/docs/guides/best-practices/reasoning-tokens) for the selected model.
- [Claude Sonnet and Opus 5.5](https://openrouter.ai/docs/cookbook/evaluate-and-optimize/model-migrations/claude-5-5) require reasoning and reject forced tool calls. Avoid `DisableReasoning()` and forced tool choice on those models. A small completion budget can go entirely into reasoning. Check finish reason and reasoning tokens when debugging empty replies, particularly reactions.
- Preserve the full assistant message when continuing a tool call. `OpenRouterClient` already replays `reasoning_details` through the raw message. Rebuilding the message from only text and tool calls would lose provider-specific fields.
- `SetMaxTokens` writes `max_completion_tokens` for [OpenRouter Chat Completions](https://openrouter.ai/docs/api/api-reference/chat/create-a-chat-completion) and `max_tokens` for Anthropic's native API. The OpenRouter default is 4096. Check for legacy `max_tokens` overrides when reviewing presets.

## Web tool costs and counters

[Web fetch](https://openrouter.ai/docs/guides/features/server-tools/web-fetch) stays off. `max_uses` limits fetches per request. `max_content_tokens` truncates extracted content using approximate tokens and has no documented default cap. Our helper sets only `max_uses`. Even a small visible answer can involve several model calls with substantial input. Each local tool round starts another HTTP request with its own limits.

[Web search](https://openrouter.ai/docs/guides/features/server-tools/web-search) stays on. `max_results` limits results per query on supported engines. Native search ignores it. `max_uses`, `max_total_results` and `search_context_size` are possible follow-ups if usage is high. Check the engine first: only Anthropic honors `max_uses` among native search providers.

[Server tool usage](https://openrouter.ai/docs/guides/features/server-tools/overview) comes from `usage.server_tool_use_details`. In Seq, `WebSearchRequests` counts queries. `ServerToolCallsRequested` and `ServerToolCallsExecuted` cover OpenRouter-orchestrated calls across tools. Searches can overlap with these totals, and native searches can appear alone. Don't add these counters or infer a fetch count by subtraction. Missing counters mean no figure was reported. `LocalToolCalls` and `ToolRounds` count the work SaneAI handled locally.
