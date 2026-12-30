# Safety and control

MarketPulse AI is a research and content system. It is not a broker and not an autonomous publisher.

## Hard rules

- Agents cannot execute arbitrary shell commands, including commands proposed by an LLM.
- Agents cannot place trades or change brokerage positions.
- YouTube uploads require explicit user approval.
- Production model parameters cannot change without validation.
- Forecasts must include uncertainty, evidence, and limitations.
- Forecasts are never described as guaranteed.
- Commands and agent actions are written to the audit log.

## Enforcement in this foundation

- `SafetyPolicy` publishes the active policy to the API and dashboard.
- `AgentSafetyGuard` rejects shell and trading instructions.
- `YouTubePublishGuard` rejects any publish attempt that lacks approved state and an explicit user flag.
- `UnconfiguredMarketDataProvider` throws instead of returning invented quotes.
- The Python `/predict` endpoint returns HTTP 503 until authorized historical data and a validated model exist.

## Operator expectations

Review every generated script, title, thumbnail, and video before approval. Treat scenario output as research, not as an instruction to buy or sell.
