# Changelog

All notable changes to this project are documented in this file. Versions follow
[Semantic Versioning](https://semver.org/); while the major version is 0, a minor release may contain
breaking changes, and each one is marked **Breaking** with a migration note.

## [Unreleased]

### Changed
- **Breaking: `WithDegenerationStop()` no longer cuts a table whose cells repeat, and stops a loop of whole sentences.** The copies of a repeated unit must now have 200 characters together (`DegenerationOptions.MinRepeatedLength`, new), so `| X | X | X | X |` is left alone, and a unit may be 600 characters long (`MaxPeriod`, was 60; `Window` 2400, was 240). A loop on one word is stopped after about 200 characters instead of at the fourth word. Migration: to stop as early as before, set `MinRepeatedLength = 0`, `MaxPeriod = 60` and `Window = 240`.

### Dependencies
- Re-pinned sibling package(s) `LMSupply.Generator` 0.146.0 -> 0.147.0.
- Re-pinned `System.ClientModel` 1.17.0 -> 1.18.0.
- Re-pinned sibling package(s) `LMSupply.Generator` 0.147.0 -> 0.148.0.
- Re-pinned sibling package(s) `FluxGuard` 0.33.0 -> 0.34.0.
- Re-pinned sibling package(s) `LMSupply.Generator` 0.148.0 -> 0.149.0.

## [0.26.0] - 2026-12-29

### Added
- **A local model answers a tier request: `AddLMSupplyAliases()`** (`IronProw.LMSupply`). `ChatOptions.ModelId = "tier:balanced"` was resolved for cloud
  candidates only, so a fallback onto a local model was passed over. A candidate of `AddLMSupplyLocal` now answers the rung its loaded model holds in the
  LMSupply catalog; no model is loaded for a request. Off until you call it. `LMSupplyAliasOptions.Fallback` accepts the nearest lower or higher rung.

### Dependencies
- Re-pinned sibling package(s) `LMSupply.Generator` 0.145.0 -> 0.146.0.
- Re-pinned sibling package(s) `FluxGuard` 0.32.0 -> 0.33.0, `TokenMeter` 0.23.0 -> 0.24.0.

## [0.25.11] - 2026-12-27

### Fixed
- **`IronProw.IronHive` can be used with IronHive 0.90.0**, which sends no credential for an Anthropic or Gemini config without a key, and reports a refusal and a tool call cut at the output limit.

### Dependencies
- Re-pinned sibling package(s) `IronHive.Extensions.AI` 0.89.1 -> 0.90.0, `IronHive.Providers.Anthropic` 0.89.1 -> 0.90.0, `IronHive.Providers.GoogleAI` 0.89.1 -> 0.90.0, `IronHive.Providers.OpenAI` 0.89.1 -> 0.90.0, `IronHive.Providers.OpenAI.Compatible` 0.89.1 -> 0.90.0, `TokenMeter` 0.22.0 -> 0.23.0. No source changes.

## [0.25.10] - 2026-12-25

### Dependencies
- Re-pinned sibling package(s) `IronHive.Extensions.AI` 0.89.0 -> 0.89.1, `IronHive.Providers.Anthropic` 0.89.0 -> 0.89.1, `IronHive.Providers.GoogleAI` 0.89.0 -> 0.89.1, `IronHive.Providers.OpenAI` 0.89.0 -> 0.89.1, `IronHive.Providers.OpenAI.Compatible` 0.89.0 -> 0.89.1, `TokenMeter` 0.21.0 -> 0.22.0. No source changes.

## [0.25.9] - 2026-12-24

### Dependencies
- Re-pinned sibling package(s) `IronHive.Extensions.AI` 0.88.0 -> 0.89.0, `IronHive.Providers.Anthropic` 0.88.0 -> 0.89.0, `IronHive.Providers.GoogleAI` 0.88.0 -> 0.89.0, `IronHive.Providers.OpenAI` 0.88.0 -> 0.89.0, `IronHive.Providers.OpenAI.Compatible` 0.88.0 -> 0.89.0. No source changes.

## [0.25.8] - 2026-12-24

### Dependencies
- Re-pinned sibling package(s) `IronHive.Extensions.AI` 0.87.0 -> 0.88.0, `IronHive.Providers.Anthropic` 0.87.0 -> 0.88.0, `IronHive.Providers.GoogleAI` 0.87.0 -> 0.88.0, `IronHive.Providers.OpenAI` 0.87.0 -> 0.88.0, `IronHive.Providers.OpenAI.Compatible` 0.87.0 -> 0.88.0. No source changes.

## [0.25.7] - 2026-12-23

### Fixed
- **`IronProw.IronHive` can be used with IronHive 0.87.0**, which fixes tool loops on Claude Sonnet 5.6, Opus 5.6 and Fable 5.2 that ended with a 400.

### Dependencies
- Re-pinned sibling package(s) `TokenMeter` 0.20.0 -> 0.21.0.
- Re-pinned sibling package(s) `IronHive.Extensions.AI` 0.86.1 -> 0.87.0, `IronHive.Providers.Anthropic` 0.86.1 -> 0.87.0, `IronHive.Providers.GoogleAI` 0.86.1 -> 0.87.0, `IronHive.Providers.OpenAI` 0.86.1 -> 0.87.0, `IronHive.Providers.OpenAI.Compatible` 0.86.1 -> 0.87.0.

## [0.25.6] - 2026-12-22

### Dependencies
- Re-pinned sibling package(s) `IronHive.Extensions.AI` 0.86.0 -> 0.86.1, `IronHive.Providers.Anthropic` 0.86.0 -> 0.86.1, `IronHive.Providers.GoogleAI` 0.86.0 -> 0.86.1, `IronHive.Providers.OpenAI` 0.86.0 -> 0.86.1, `IronHive.Providers.OpenAI.Compatible` 0.86.0 -> 0.86.1. No source changes.

## [0.25.5] - 2026-12-19

### Dependencies
- Re-pinned sibling package(s) `LMSupply.Generator` 0.144.0 -> 0.145.0. No source changes.

## [0.25.4] - 2026-12-18

### Dependencies
- Re-pinned sibling package(s) `FluxGuard` 0.31.0 -> 0.32.0. No source changes. Through `IronProw.FluxGuard` the guard no
  longer blocks structured data under a key that ends in a password label (`"CHECK_PASS":{...}`, `"pass":142`); see the
  FluxGuard 0.32.0 notes.

## [0.25.3] - 2026-12-18

### Dependencies
- Re-pinned sibling package(s) `IronHive.Extensions.AI` 0.85.0 -> 0.86.0, `IronHive.Providers.Anthropic` 0.85.0 -> 0.86.0, `IronHive.Providers.GoogleAI` 0.85.0 -> 0.86.0, `IronHive.Providers.OpenAI` 0.85.0 -> 0.86.0, `IronHive.Providers.OpenAI.Compatible` 0.85.0 -> 0.86.0. No source changes.

## [0.25.2] - 2026-12-18

### Dependencies
- Re-pinned sibling package(s) `FluxGuard` 0.30.0 -> 0.31.0, `TokenMeter` 0.19.0 -> 0.20.0. No source changes.

## [0.25.1] - 2026-12-15

### Fixed
- **`IronProw.IronHive` restores next to a newer IronHive family again.** 0.25.0 depended on the IronHive providers 0.83.0, which require `IronHive.Abstractions` exactly 0.83.0, so a host that also took `IronHive.Agent` 0.93 or later (Abstractions 0.84.1 / 0.85.0) failed restore with NU1608. This release depends on IronHive 0.85.0. The IronHive providers now leave out a sampling parameter, reasoning effort or response format the model refuses with a 400 and report it as a warning, instead of failing the call (IronHive 0.84.0 / 0.85.0) - such a call is now an answer, not a failure the gateway falls back from.

### Dependencies
- Re-pinned third-party packages: `Microsoft.Extensions.AI.Abstractions` 11.0.0 -> 11.1.0, `Microsoft.Extensions.DependencyInjection.Abstractions` 11.0.0 -> 11.0.1, `Microsoft.Extensions.Logging.Abstractions` 11.0.0 -> 11.0.1, `Microsoft.Extensions.Options` 11.0.0 -> 11.0.1.
- Re-pinned sibling package(s) `IronHive.Extensions.AI` 0.83.0 -> 0.85.0, `IronHive.Providers.Anthropic` 0.83.0 -> 0.85.0, `IronHive.Providers.GoogleAI` 0.83.0 -> 0.85.0, `IronHive.Providers.OpenAI` 0.83.0 -> 0.85.0, `IronHive.Providers.OpenAI.Compatible` 0.83.0 -> 0.85.0.
- Re-pinned sibling package(s) `FluxGuard` 0.29.0 -> 0.30.0, `TokenMeter` 0.18.0 -> 0.19.0.

## [0.25.0] - 2026-12-07

### Added
- **A provider key decided after start can be registered through a tenant resolver: `IronHiveRegistrations.OpenAI` / `Anthropic` / `GoogleAI` / `GpuStack` / `OpenAICompatible` and `ByoPresets.Registration(...)` build the `ProviderRegistration` the matching `AddIronHive*` / `AddIronHiveByo` extension adds.** The extensions now delegate to these factories, so both paths open the same client: same id, kind, catalog, one client built on first use and reused for every attempt. A resolver keeps the registration for as long as the key stays the same - a fresh registration per request opens a fresh connection per request. `AddIronHiveFailureReader()` registers the failure reader alone (the `AddIronHive*` extensions still add it themselves).
- **Request a tier instead of a model: `ChatOptions.ModelId = "tier:balanced"`.** The gateway asks the registered `IModelAliasResolver`s (new contract in `IronProw.Core`, string-based, no catalog dependency) for the model each candidate serves, per candidate, so a fallback onto another vendor answers with that vendor's model of the same tier instead of its default model. A candidate no resolver has a model for is passed over without a call (`ProwTransitionKind.Skipped`, new `ProwFailureReason.AliasNotServed`); when none is left the request throws `InvalidOperationException` before any call. With no resolver registered, `tier:...` stays an ordinary model name. `ProwTransition.ModelId` reports the concrete model each candidate was sent. Helpers: `ModelAliases.Tier(rung)` / `ModelAliases.TryParseTier`.
- **New package `IronProw.TokenMeter`**: `AddTokenMeterAliases(...)` resolves tiers from the TokenMeter model catalog (`entry < basic < balanced < advanced < frontier`, the provider's latest generally available model of the rung, or a line name such as `sonnet`). `TokenMeterAliasOptions.Fallback` (`Lower` / `Higher`) accepts the nearest rung when a vendor has none (default: pass the candidate over), `IncludePreview`, and `AvailableModels` (the ids an account serves - the answer is the latest among them).
- **`ProviderRegistration.Catalog`** (and an optional `catalog` argument of `AddProvider`, `ByoPreset.Catalog`): the name a candidate's models are catalogued under. `AddIronHiveOpenAI` / `AddIronHiveAnthropic` / `AddIronHiveGoogleAI` set `OpenAI` / `Anthropic` / `Google`; the Grok preset sets `xAI`; LAN and local candidates have none.

### Changed
- **Breaking by observation (with FluxGuard 0.29.0): `IronProw.FluxGuard` blocks fewer inputs.** The homoglyph check no longer counts punctuation such as the middle dot, and counts Cyrillic or Greek letters only inside words that also hold a Latin letter, so ordinary Korean, Russian and Greek text passes - including instructions written in Russian or Greek, for which the local layer has no patterns.
- With IronHive 0.83.0, a rotated `ApiKeyResolver` answer goes out on the connection already open; the OpenAI-compatible chat client is no longer rebuilt for it.
- **Breaking: `ProviderKind.Frontier` is renamed `ProviderKind.Cloud`.** The locus enum named where a provider runs, and `frontier` is now also the top rung of a tier. Migration: replace `ProviderKind.Frontier` with `ProviderKind.Cloud`; a custom `IProviderSelector` that switches on the kind changes the same way. Behaviour is unchanged.

### Dependencies
- New pin `TokenMeter` 0.18.0 for `IronProw.TokenMeter` (the release that adds capability tiers).
- Re-pinned sibling package(s) `IronHive.Extensions.AI` 0.81.0 -> 0.82.0, `IronHive.Providers.Anthropic` 0.81.0 -> 0.82.0, `IronHive.Providers.GoogleAI` 0.81.0 -> 0.82.0, `IronHive.Providers.OpenAI` 0.81.0 -> 0.82.0, `IronHive.Providers.OpenAI.Compatible` 0.81.0 -> 0.82.0.
- Re-pinned sibling package(s) `FluxGuard` 0.28.0 -> 0.29.0, `IronHive.Extensions.AI` 0.82.0 -> 0.83.0, `IronHive.Providers.Anthropic` 0.82.0 -> 0.83.0, `IronHive.Providers.GoogleAI` 0.82.0 -> 0.83.0, `IronHive.Providers.OpenAI` 0.82.0 -> 0.83.0, `IronHive.Providers.OpenAI.Compatible` 0.82.0 -> 0.83.0.

## [0.24.0] - 2026-12-02

### Fixed
- **Breaking by observation: a provider added with `AddIronHiveOpenAI` / `AddIronHiveAnthropic` / `AddIronHiveGoogleAI` / `AddIronHiveGpuStack` / `AddIronHiveOpenAICompatible` builds its client once and keeps its connection between calls.** The gateway asks a registration's factory for a client on every attempt and never disposes it, so each call built a new generator with its own `HttpClient` and opened a new connection - on a server behind a tunnel, a new TLS handshake for every model call. The registration now builds the client on its first attempt and reuses it (a failed build is not kept). **Migration**: the `configure` callback now runs once, not per call - a value read inside it (an API key fetched from a store, say) is read once. Set `ApiKeyResolver` for a key that changes; it is read on every request, and `BaseUrlResolver` on the OpenAI-compatible and GPUStack registrations is re-read per request as well.

### Dependencies
- **Breaking: the `Microsoft.Extensions.*` 11 line.** Re-pinned `Microsoft.Extensions.AI.Abstractions` 10.11.0 -> 11.0.0, `Microsoft.Extensions.DependencyInjection.Abstractions` 10.0.14 -> 11.0.0, `Microsoft.Extensions.Logging.Abstractions` 10.0.14 -> 11.0.0, `Microsoft.Extensions.Options` 10.0.14 -> 11.0.0. The packages keep their `net10.0` target; on a .NET 10 runtime an app now loads the 11.0 builds of `System.Text.Json`, `System.Diagnostics.DiagnosticSource` and the other packages these depend on, app-local over the runtime's own. Migration: a consumer that pins any of these at 10.x directly gets NU1605 on restore - move those pins to 11.0.0 in the same change.
- Re-pinned sibling package(s) `FluxGuard` 0.27.0 -> 0.28.0, `IronHive.Extensions.AI` 0.80.0 -> 0.81.0, `IronHive.Providers.Anthropic` 0.80.0 -> 0.81.0, `IronHive.Providers.GoogleAI` 0.80.0 -> 0.81.0, `IronHive.Providers.OpenAI` 0.80.0 -> 0.81.0, `IronHive.Providers.OpenAI.Compatible` 0.80.0 -> 0.81.0, `LMSupply.Generator` 0.143.0 -> 0.144.0.

## [0.23.0] - 2026-11-30

### Added
- **`FluxGuardInputScope` — which request messages `UseFluxGuard` judges as the input.** `FluxGuardInputScope.ExceptSystemMessages` leaves messages with the system role (their text and their attached data) out of the input judgement; the default `AllMessages` is unchanged. Use it when the system prompt is written by the application alone: a long prompt that holds a schema, a code table or examples can look like an encoded payload to the input rules and block every request. Nothing judges what is placed in a system message when this is chosen, so text that arrives from outside (retrieved documents, tool output) must not go there. `UseFluxGuard(inputScope: ...)` and the `FluxGuardGuard` constructor take it.
- **`GuardedStreamingOutput.HoldUntilJudged` — judge a streamed output before the consumer sees any of it.** By default a stream is delivered while it arrives and the aggregated output is judged when it ends, so a blocked output raises `GuardException` after its chunks were delivered (stated in the `GuardedChatClient` summary; unchanged). With `Configure(o => o.GuardStreamingOutput = GuardedStreamingOutput.HoldUntilJudged)` (or `new GuardedChatClient(inner, guard, GuardedStreamingOutput.HoldUntilJudged)`) the gateway collects the whole output, judges it, and yields the chunks only if it is allowed: a blocked output reaches the consumer in no chunk. The price is that the first chunk arrives when the provider has finished, so a UI that shows text as it is produced waits for the whole answer. Input judgement is unchanged (before the call, in both modes).

## [0.22.0] - 2026-11-29

### Added
- **`FluxGuardFlaggedAction` — what a FluxGuard `Flagged` result does.** `UseFluxGuard(flaggedAction: ...)` and the `FluxGuardGuard` constructor take `Allow` (default) or `Block`.

### Changed
- **Breaking by observation: a FluxGuard `Flagged` result passes by default instead of blocking.** FluxGuard defines `Flagged` as «attention needed but passed», but the adapter resolved it with the fail-closed mode, so with default settings `UseFluxGuard()` blocked any message, and any reply, that carried a phone-number, e-mail or business-registration-number shape (`GuardException`, «Minor PII detected»). Now `FluxGuardFailMode` governs only `NeedsEscalation` and input parts no extractor could read (`Closed` still blocks them), a `Flagged` verdict is allowed with the first triggered guard's details as its `Reason`, and a definite block still always blocks. **Migration**: to keep blocking flagged results, pass `flaggedAction: FluxGuardFlaggedAction.Block`. `FluxGuardFailMode.Open` no longer decides `Flagged`; combined with `Block` the explicit choice wins.

## [0.21.1] - 2026-11-26

### Dependencies
- Re-pinned sibling package(s) `IronHive.Extensions.AI` 0.79.0 -> 0.80.0, `IronHive.Providers.Anthropic` 0.79.0 -> 0.80.0, `IronHive.Providers.GoogleAI` 0.79.0 -> 0.80.0, `IronHive.Providers.OpenAI` 0.79.0 -> 0.80.0, `IronHive.Providers.OpenAI.Compatible` 0.79.0 -> 0.80.0. No source changes.

## [0.21.0] - 2026-11-23

### Added
- **`IronProwBuilder.ServeModels(providerId, ...)` and `ProviderRegistration.ServedModels`** declare the model names a candidate serves besides its default (for a candidate any adapter registered), and **`ProwTransition.ModelId` / `ProwTransition.Reason`** say which model name each provider was sent and why it refused when the gateway can tell (`ProwFailureReason.RequestNotRenderable`).

### Changed
- **Breaking by observation: a fallback candidate is sent the request without the first candidate's `ChatOptions.ModelId`.** The request's model name belongs to the candidate it was meant for (the first in the selector's order); another provider refuses it («unknown model», «model has no price»), so the fallback could not succeed. The candidate's client now uses its own default model unless the candidate lists the name in `ServedModels`. **Migration**: to send every candidate the name as before, set `IronProwOptions.FallbackKeepsModelId = true`; a candidate that serves the same name declares it with `.ServeModels("<id>", "<name>")` — a multi-model server reached by name must, or a fallback onto it is answered by its default model.
- **Breaking by observation: a 5xx whose text is a chat-template render error is not retried on the same provider.** Self-hosted servers (llama.cpp, GPUStack, vLLM, Ollama) answer a request their model's template cannot render with 500 and the template engine's message; `DefaultErrorClassifier` read that as transient and spent the retry budget on a refusal that repeats every time. It is now `FallbackEligible` (the next provider is tried at once) and the transition carries `Reason = RequestNotRenderable`. A plain 500 is still retried.

### Dependencies
- Re-pinned sibling package(s) `LMSupply.Generator` 0.141.0 -> 0.142.0.
- Re-pinned sibling package(s) `LMSupply.Generator` 0.142.0 -> 0.143.0.
- Re-pinned sibling package(s) `IronHive.Extensions.AI` 0.76.0 -> 0.77.0, `IronHive.Providers.Anthropic` 0.76.0 -> 0.77.0, `IronHive.Providers.GoogleAI` 0.76.0 -> 0.77.0, `IronHive.Providers.OpenAI` 0.76.0 -> 0.77.0, `IronHive.Providers.OpenAI.Compatible` 0.76.0 -> 0.77.0.
- Re-pinned sibling package(s) `IronHive.Extensions.AI` 0.77.0 -> 0.78.0, `IronHive.Providers.Anthropic` 0.77.0 -> 0.78.0, `IronHive.Providers.GoogleAI` 0.77.0 -> 0.78.0, `IronHive.Providers.OpenAI` 0.77.0 -> 0.78.0, `IronHive.Providers.OpenAI.Compatible` 0.77.0 -> 0.78.0.
- Re-pinned sibling package(s) `IronHive.Extensions.AI` 0.78.0 -> 0.79.0, `IronHive.Providers.Anthropic` 0.78.0 -> 0.79.0, `IronHive.Providers.GoogleAI` 0.78.0 -> 0.79.0, `IronHive.Providers.OpenAI` 0.78.0 -> 0.79.0, `IronHive.Providers.OpenAI.Compatible` 0.78.0 -> 0.79.0.

## [0.20.0] - 2026-11-12

### Fixed
- **`ProbeChatAsync` no longer reports a model that needs room to think as `ChatRefused`.** The probe asked for 16 output tokens and read every client error as «chat refused», so a reasoning model whose provider rejects a small output cap looked unreachable although a real chat works. A refusal of the body (HTTP 400 or 422) is now asked once more under `ByoPresets.ChatProbeRetryMaxOutputTokens` (2048) tokens and the retry's outcome is the result: `Ok` means a completion really happened, and a model that is refused under both caps is still `ChatRefused`. A route or model refusal (404, 405) is reported at once, as before, in one request.

### Added
- **`ProbeChatAsync(endpoint, modelId, maxOutputTokens, ...)` lets the caller choose the first cap.** For a model known to need more room, so the first request is the only one; the retry is skipped when the first cap is already `ChatProbeRetryMaxOutputTokens` or more.

### Dependencies
- Re-pinned sibling package(s) `IronHive.Extensions.AI` 0.75.0 -> 0.76.0, `IronHive.Providers.Anthropic` 0.75.0 -> 0.76.0, `IronHive.Providers.GoogleAI` 0.75.0 -> 0.76.0, `IronHive.Providers.OpenAI` 0.75.0 -> 0.76.0, `IronHive.Providers.OpenAI.Compatible` 0.75.0 -> 0.76.0.
- Re-pinned sibling package(s) `LMSupply.Generator` 0.139.0 -> 0.140.0.
- Re-pinned sibling package(s) `LMSupply.Generator` 0.140.0 -> 0.141.0.

## [0.19.0] - 2026-11-09

### Added
- **`ByoPresets.ProbeChatAsync(endpoint, modelId)` checks the route the product will really use.** `ProbeAsync` proves a key and a model list; a gateway that lists models at the address the user typed but takes chat only under another prefix (for example `/openai/v1`) passed it and then refused every chat. `ProbeChatAsync` sends one minimal completion on the named model (a one-word prompt, the answer capped at `ByoPresets.ChatProbeMaxOutputTokens` = 16 tokens, no SDK retries) through the same client `AddIronHiveByo` would register, and reports a refused chat as the new `ByoProbeFailure.ChatRefused` (HTTP 4xx other than 401, 402, 403, 408, 429), apart from `Unauthorized`, `HttpStatus`, `Timeout` and the transport kinds; `Error` is the provider's sentence, which can name the address to use. Opt-in: `ProbeAsync` is unchanged and still a catalog call.

### Fixed
- **A probe against an endpoint that answers 429 or 402 now reports the status.** The rate-limit and billing refusals reach the probe as ironhive's own exception types, which `StatusCode` did not read, so `StatusCode` was null and `Failure` was not `HttpStatus`; they now read as 429 and 402 (`HttpStatus`).

### Dependencies
- Re-pinned sibling package(s) `IronHive.Extensions.AI` 0.70.0 -> 0.71.0, `IronHive.Providers.Anthropic` 0.70.0 -> 0.71.0, `IronHive.Providers.GoogleAI` 0.70.0 -> 0.71.0, `IronHive.Providers.OpenAI` 0.70.0 -> 0.71.0, `IronHive.Providers.OpenAI.Compatible` 0.70.0 -> 0.71.0.
- Re-pinned sibling package(s) `LMSupply.Generator` 0.136.0 -> 0.137.0. LMSupply 0.137.0 changes the token estimate it falls back to when a local server reports no usage: Korean text now counts about 2.5x more tokens than before, English slightly fewer, digits more.
- Re-pinned third-party packages: 5 .NET servicing pins (Microsoft.Extensions) 10.0.13 -> 10.0.14 (the 10.0.14 security servicing release).
- Re-pinned sibling package(s) `IronHive.Extensions.AI` 0.71.0 -> 0.72.0, `IronHive.Providers.Anthropic` 0.71.0 -> 0.72.0, `IronHive.Providers.GoogleAI` 0.71.0 -> 0.72.0, `IronHive.Providers.OpenAI` 0.71.0 -> 0.72.0, `IronHive.Providers.OpenAI.Compatible` 0.71.0 -> 0.72.0.
- Re-pinned sibling package(s) `LMSupply.Generator` 0.137.0 -> 0.138.0.
- Re-pinned sibling package(s) `IronHive.Extensions.AI` 0.72.0 -> 0.73.0, `IronHive.Providers.Anthropic` 0.72.0 -> 0.73.0, `IronHive.Providers.GoogleAI` 0.72.0 -> 0.73.0, `IronHive.Providers.OpenAI` 0.72.0 -> 0.73.0, `IronHive.Providers.OpenAI.Compatible` 0.72.0 -> 0.73.0.
- Re-pinned sibling package(s) `LMSupply.Generator` 0.138.0 -> 0.139.0.
- Re-pinned sibling package(s) `FluxGuard` 0.26.0 -> 0.27.0, `IronHive.Extensions.AI` 0.73.0 -> 0.75.0, `IronHive.Providers.Anthropic` 0.73.0 -> 0.75.0, `IronHive.Providers.GoogleAI` 0.73.0 -> 0.75.0, `IronHive.Providers.OpenAI` 0.73.0 -> 0.75.0, `IronHive.Providers.OpenAI.Compatible` 0.73.0 -> 0.75.0.
- Re-pinned third-party packages: `System.ClientModel` 1.16.0 -> 1.17.0.

## [0.18.0] - 2026-10-24

### Changed
- **Breaking** — **the FluxGuard guard judges the images of a request, not only its text.** `FluxGuardGuard` (what
  `UseFluxGuard()` installs) passes the inline images of the request messages (`DataContent`) to FluxGuard as input parts,
  and FluxGuard reads each through the `IInputPartTextExtractor` registered on it — so an instruction written inside a
  screenshot is blocked like the same words typed. An image referenced by URI only (`UriContent`) is not fetched. An image
  no extractor reads is **blocked in the default fail-closed mode** (before, every image passed unchecked) and allowed with
  `FluxGuardFailMode.Open`. Migration: register an extractor on the guard
  (`UseFluxGuard(configure: b => b.WithPartTextExtractor(myExtractor))`), or opt into `FluxGuardFailMode.Open` to keep
  passing images you do not judge.

### Dependencies
- Re-pinned sibling package(s) `FluxGuard` 0.25.1 -> 0.26.0 (input parts).
- `System.ClientModel` 1.14.0 -> 1.16.0. Test tooling: xunit.v3 4.0.2, MTP HangDump 2.5.1.
- Re-pinned sibling package(s) `IronHive.Extensions.AI` 0.69.0 -> 0.70.0, `IronHive.Providers.Anthropic` 0.69.0 -> 0.70.0, `IronHive.Providers.GoogleAI` 0.69.0 -> 0.70.0, `IronHive.Providers.OpenAI` 0.69.0 -> 0.70.0, `IronHive.Providers.OpenAI.Compatible` 0.69.0 -> 0.70.0.

## [0.17.0] - 2026-10-23

### Changed
- **Breaking** — **the local path runs on LMSupply's own chat client** (`generator.AsChatClient()`, LMSupply.Generator 0.135.0+):
  `GeneratorChatClient` is removed. `AddLMSupplyLocal(ITextGenerator, …)` and `BuildLocalSafeClient` adapt the generator with it, under the
  same safety layer. Behaviour is the same (role and option mapping, tools, streaming, usage, reasoning), except an omitted non-text tool
  result is now described as «left out» rather than «omitted». Migration: `new GeneratorChatClient(generator)` → `generator.AsChatClient()`
  (`using LMSupply.Generator;`).
- **A gateway timeout from a CDN in front of the provider is retried on the same provider.** HTTP 520, 522 and 524 (Cloudflare:
  the origin answered nothing usable, could not be connected to in time, or did not answer in time) classify as `Retryable`, like
  502 and 504; before, they fell back to the next provider at once. 521/523 (origin down or unreachable) and 525/526 (TLS) still fall
  back. Agents that classify through `DefaultErrorClassifier` (IronHive.Agent's error recovery) retry these too.
- **Breaking** — **`AddIronHiveGpuStack` and the `gpustack` BYO preset call GPUStack's standard `/v1/`** (IronHive 0.68.0), not
  `/v1-openai/`. GPUStack answers both the same. Migration: a GPUStack 0.x server with nothing at `/v1/` is reached with
  `AddIronHiveGpuStack`'s `configure` setting `config.Path = "/v1-openai/"`.

### Dependencies
- `Microsoft.Extensions.AI` / `.Abstractions` 10.10.x -> 10.11.0 (the floor LMSupply.Generator 0.136.0 requires).
- Re-pinned sibling package(s) `LMSupply.Generator` 0.123.0 -> 0.124.0.
- Re-pinned sibling package(s) `LMSupply.Generator` 0.124.0 -> 0.125.0.
- Re-pinned sibling package(s) `LMSupply.Generator` 0.125.0 -> 0.126.0.
- Re-pinned sibling package(s) `IronHive.Extensions.AI` 0.66.1 -> 0.67.0, `IronHive.Providers.Anthropic` 0.66.1 -> 0.67.0, `IronHive.Providers.GoogleAI` 0.66.1 -> 0.67.0, `IronHive.Providers.OpenAI` 0.66.1 -> 0.67.0, `IronHive.Providers.OpenAI.Compatible` 0.66.1 -> 0.67.0, `LMSupply.Generator` 0.126.0 -> 0.127.0.
- Re-pinned sibling package(s) `LMSupply.Generator` 0.127.0 -> 0.128.0.
- .NET runtime packages 10.0.12 -> 10.0.13 (the 10.0 servicing band; `Microsoft.Extensions.*` and their siblings move together).
- Re-pinned sibling package(s) `FluxGuard` 0.24.0 -> 0.25.0.
- Re-pinned sibling package(s) `LMSupply.Generator` 0.128.0 -> 0.129.0.
- Re-pinned sibling package(s) `IronHive.Extensions.AI` 0.67.0 -> 0.68.0, `IronHive.Providers.Anthropic` 0.67.0 -> 0.68.0, `IronHive.Providers.GoogleAI` 0.67.0 -> 0.68.0, `IronHive.Providers.OpenAI` 0.67.0 -> 0.68.0, `IronHive.Providers.OpenAI.Compatible` 0.67.0 -> 0.68.0.
- Re-pinned sibling package(s) `LMSupply.Generator` 0.129.0 -> 0.131.0.
- Re-pinned sibling package(s) `FluxGuard` 0.25.0 -> 0.25.1, `LMSupply.Generator` 0.131.0 -> 0.132.0.
- Re-pinned sibling package(s) `LMSupply.Generator` 0.132.0 -> 0.133.0.
- Re-pinned sibling package(s) `LMSupply.Generator` 0.133.0 -> 0.134.0.
- Re-pinned sibling package(s) `LMSupply.Generator` 0.134.0 -> 0.136.0.
- Re-pinned sibling package(s) `IronHive.Extensions.AI` 0.68.0 -> 0.69.0, `IronHive.Providers.Anthropic` 0.68.0 -> 0.69.0, `IronHive.Providers.GoogleAI` 0.68.0 -> 0.69.0, `IronHive.Providers.OpenAI` 0.68.0 -> 0.69.0, `IronHive.Providers.OpenAI.Compatible` 0.68.0 -> 0.69.0.

## [0.16.2] - 2026-10-16

### Dependencies
- Re-pinned sibling package(s) `IronHive.Extensions.AI` 0.65.0 -> 0.65.1, `IronHive.Providers.Anthropic` 0.65.0 -> 0.65.1, `IronHive.Providers.GoogleAI` 0.65.0 -> 0.65.1, `IronHive.Providers.OpenAI` 0.65.0 -> 0.65.1, `IronHive.Providers.OpenAI.Compatible` 0.65.0 -> 0.65.1.
- Re-pinned sibling package(s) `LMSupply.Generator` 0.120.0 -> 0.121.0.
- Re-pinned sibling package(s) `LMSupply.Generator` 0.121.0 -> 0.122.0.
- Re-pinned sibling package(s) `FluxGuard` 0.21.0 -> 0.22.0.
- Re-pinned sibling package(s) `FluxGuard` 0.22.0 -> 0.22.1.
- Re-pinned sibling package(s) `IronHive.Extensions.AI` 0.65.1 -> 0.66.0, `IronHive.Providers.Anthropic` 0.65.1 -> 0.66.0, `IronHive.Providers.GoogleAI` 0.65.1 -> 0.66.0, `IronHive.Providers.OpenAI` 0.65.1 -> 0.66.0, `IronHive.Providers.OpenAI.Compatible` 0.65.1 -> 0.66.0.
- Re-pinned sibling package(s) `FluxGuard` 0.22.1 -> 0.23.0.
- Re-pinned sibling package(s) `FluxGuard` 0.23.0 -> 0.23.1.
- Re-pinned sibling package(s) `FluxGuard` 0.23.1 -> 0.24.0, `LMSupply.Generator` 0.122.0 -> 0.123.0.
- Re-pinned sibling package(s) `IronHive.Extensions.AI` 0.66.0 -> 0.66.1, `IronHive.Providers.Anthropic` 0.66.0 -> 0.66.1, `IronHive.Providers.GoogleAI` 0.66.0 -> 0.66.1, `IronHive.Providers.OpenAI` 0.66.0 -> 0.66.1, `IronHive.Providers.OpenAI.Compatible` 0.66.0 -> 0.66.1.

## [0.16.1] - 2026-10-13

### Documentation
- **`IronHiveHttpFailureReader` says which exceptions it reads**: since IronHive 0.64.0 every provider, not only the
  OpenAI-compatible one, raises `ProviderHttpException` for an HTTP error with no more specific type, so the reader now sees
  the status and retry hint of an Anthropic, OpenAI or Gemini refusal too. No code change.

### Changed
- **The packages from this repository depend on each other at exactly the same version** (`[x.y.z]`), not a floor.
  A consumer that moves one of them while a family member it depends on resolves at an older version now gets restore warning NU1608 naming
  the pair (an error where warnings are errors) — before, the mixed versions restored silently and could fail at run time.
  A member that reaches you only through another package's floor is not covered: pin every member you load and move them together.
- **The nuget.org «Release Notes» of every package link to the GitHub release of its version**, whose notes are this CHANGELOG's section for that version.
- **`ByoPresets.ProbeAsync` reports a refusal in the provider's words.** `ByoProbeResult.Error` is the provider's sentence
  (`Incorrect API key provided`), or the body when a proxy answers in plain text — not the SDK's «HTTP 401 (…)» headline in
  front of the raw body. With IronHive 0.65.0 every model finder raises the same `ProviderHttpException` for an HTTP
  refusal, so the probe reads the status and the sentence from that one type.

### Dependencies
- Re-pinned sibling package(s) `LMSupply.Generator` 0.115.1 -> 0.116.0.
- Re-pinned sibling package(s) `IronHive.Extensions.AI` 0.61.0 -> 0.62.0, `IronHive.Providers.Anthropic` 0.61.0 -> 0.62.0, `IronHive.Providers.GoogleAI` 0.61.0 -> 0.62.0, `IronHive.Providers.OpenAI` 0.61.0 -> 0.62.0, `IronHive.Providers.OpenAI.Compatible` 0.61.0 -> 0.62.0.
- Re-pinned sibling package(s) `LMSupply.Generator` 0.116.0 -> 0.117.0.
- Re-pinned sibling package(s) `LMSupply.Generator` 0.117.0 -> 0.117.1.
- Re-pinned sibling package(s) `LMSupply.Generator` 0.117.1 -> 0.118.0.
- Re-pinned sibling package(s) `IronHive.Extensions.AI` 0.62.0 -> 0.63.0, `IronHive.Providers.Anthropic` 0.62.0 -> 0.63.0, `IronHive.Providers.GoogleAI` 0.62.0 -> 0.63.0, `IronHive.Providers.OpenAI` 0.62.0 -> 0.63.0, `IronHive.Providers.OpenAI.Compatible` 0.62.0 -> 0.63.0.
- Re-pinned sibling package(s) `IronHive.Extensions.AI` 0.63.0 -> 0.64.0, `IronHive.Providers.Anthropic` 0.63.0 -> 0.64.0, `IronHive.Providers.GoogleAI` 0.63.0 -> 0.64.0, `IronHive.Providers.OpenAI` 0.63.0 -> 0.64.0, `IronHive.Providers.OpenAI.Compatible` 0.63.0 -> 0.64.0.
- Re-pinned sibling package(s) `LMSupply.Generator` 0.118.0 -> 0.119.0.
- Re-pinned sibling package(s) `IronHive.Extensions.AI` 0.64.0 -> 0.65.0, `IronHive.Providers.Anthropic` 0.64.0 -> 0.65.0, `IronHive.Providers.GoogleAI` 0.64.0 -> 0.65.0, `IronHive.Providers.OpenAI` 0.64.0 -> 0.65.0, `IronHive.Providers.OpenAI.Compatible` 0.64.0 -> 0.65.0, `Iyu.Conventions.Testing` 0.9.0 -> 0.10.0, `Iyu.Conventions.Testing.Snippets` 0.9.0 -> 0.10.0, `LMSupply.Generator` 0.119.0 -> 0.120.0.

## [0.16.0] - 2026-10-10

### Changed
- **A failure the vendor sends inside a started stream is classified as the HTTP error it stands for.**
  `IronHiveHttpFailureReader` reads IronHive 0.61.0's `ProviderResponseException.EquivalentStatusCode` (the status the
  vendor documents for the same error outside a stream): OpenAI's mid-stream `server_error` (500) is now retried, Anthropic's
  `overloaded_error` (529) handled as capacity, an `invalid_request_error` (400) is still never retried. Before, every
  mid-stream failure fell back to the next provider. Without a documented status nothing changes.
- **HTTP 529 (Anthropic «overloaded») is a capacity signal like 429 and 503.** With a retry hint it is waited on the same
  provider; without one it falls back. Before, it was handled as «any other status».
- **Breaking** — **the caller's own cancellation stops a provider-selecting call before the error classifier sees it.**
  `SelectingChatClient` handed every failure to `IErrorClassifier`; the built-in `DefaultErrorClassifier` calls a
  cancellation terminal, but a custom classifier that called it fallback-eligible moved a cancelled call to the next
  provider. Old → new, with such a classifier, when the caller cancels: the next provider answered → the call throws
  `OperationCanceledException` and no other provider is tried. A cancellation the caller did not ask for (a timeout)
  is still classified. Migration: none with the built-in classifier.
- **A refusal the account cannot pay reads as HTTP 402.** `IronHiveHttpFailureReader` maps IronHive 0.59.0's
  `BillingException` (402, or OpenAI `insufficient_quota` sent as 429) to status 402 with no retry hint, so the gateway
  and IronHive.Agent see the status. It is never retried; like a credential refusal it stays eligible for fallback to
  another provider (`DefaultErrorClassifier` remarks say how to make it terminal).

### Dependencies
- Re-pinned sibling package(s) `IronHive.*` 0.58.0 -> 0.59.0.
- Re-pinned sibling package(s) `LMSupply.Generator` 0.111.0 -> 0.113.0.
- Re-pinned sibling package(s) `LMSupply.Generator` 0.113.0 -> 0.115.1.
- Re-pinned sibling package(s) `IronHive.Extensions.AI` 0.59.0 -> 0.59.1, `IronHive.Providers.Anthropic` 0.59.0 -> 0.59.1, `IronHive.Providers.GoogleAI` 0.59.0 -> 0.59.1, `IronHive.Providers.OpenAI` 0.59.0 -> 0.59.1, `IronHive.Providers.OpenAI.Compatible` 0.59.0 -> 0.59.1.
- Re-pinned sibling package(s) `IronHive.Extensions.AI` 0.59.1 -> 0.60.0, `IronHive.Providers.Anthropic` 0.59.1 -> 0.60.0, `IronHive.Providers.GoogleAI` 0.59.1 -> 0.60.0, `IronHive.Providers.OpenAI` 0.59.1 -> 0.60.0, `IronHive.Providers.OpenAI.Compatible` 0.59.1 -> 0.60.0.
- Re-pinned sibling package(s) `IronHive.Extensions.AI` 0.60.0 -> 0.61.0, `IronHive.Providers.Anthropic` 0.60.0 -> 0.61.0, `IronHive.Providers.GoogleAI` 0.60.0 -> 0.61.0, `IronHive.Providers.OpenAI` 0.60.0 -> 0.61.0, `IronHive.Providers.OpenAI.Compatible` 0.60.0 -> 0.61.0.

## [0.15.12] - 2026-10-07

### Changed
- Re-pinned sibling package(s) `Iyu.Conventions.Testing` 0.4.0 -> 0.5.0, `LMSupply.Generator` 0.110.0 -> 0.111.0. No source changes.
- Re-pinned sibling package(s) `IronHive.Extensions.AI` 0.57.0 -> 0.58.0, `IronHive.Providers.Anthropic` 0.57.0 -> 0.58.0, `IronHive.Providers.GoogleAI` 0.57.0 -> 0.58.0, `IronHive.Providers.OpenAI` 0.57.0 -> 0.58.0, `IronHive.Providers.OpenAI.Compatible` 0.57.0 -> 0.58.0.

## [0.15.11] - 2026-10-07

### Changed
- Re-pinned sibling package(s) `LMSupply.Generator` 0.109.0 -> 0.110.0. No source changes.

## [0.15.10] - 2026-10-07

### Changed
- Re-pinned sibling package(s) `IronHive.Extensions.AI` 0.56.0 -> 0.57.0, `IronHive.Providers.Anthropic` 0.56.0 -> 0.57.0, `IronHive.Providers.GoogleAI` 0.56.0 -> 0.57.0, `IronHive.Providers.OpenAI` 0.56.0 -> 0.57.0, `IronHive.Providers.OpenAI.Compatible` 0.56.0 -> 0.57.0. No source changes.

## [0.15.9] - 2026-10-07

### Changed
- Re-pinned sibling package(s) `LMSupply.Generator` 0.108.0 -> 0.109.0. No source changes.

## [0.15.8] - 2026-10-07

### Changed
- Re-pinned sibling package(s) `IronHive.Extensions.AI` 0.55.1 -> 0.56.0, `IronHive.Providers.Anthropic` 0.55.1 -> 0.56.0, `IronHive.Providers.GoogleAI` 0.55.1 -> 0.56.0, `IronHive.Providers.OpenAI` 0.55.1 -> 0.56.0, `IronHive.Providers.OpenAI.Compatible` 0.55.1 -> 0.56.0. No source changes.

## [0.15.7] - 2026-10-06

### Changed
- Re-pinned sibling package(s) `IronHive.Extensions.AI` 0.55.0 -> 0.55.1, `IronHive.Providers.Anthropic` 0.55.0 -> 0.55.1, `IronHive.Providers.GoogleAI` 0.55.0 -> 0.55.1, `IronHive.Providers.OpenAI` 0.55.0 -> 0.55.1, `IronHive.Providers.OpenAI.Compatible` 0.55.0 -> 0.55.1. No source changes.

## [0.15.6] - 2026-10-06

### Changed
- Re-pinned sibling package(s) `IronHive.Extensions.AI` 0.54.0 -> 0.55.0, `IronHive.Providers.Anthropic` 0.54.0 -> 0.55.0, `IronHive.Providers.GoogleAI` 0.54.0 -> 0.55.0, `IronHive.Providers.OpenAI` 0.54.0 -> 0.55.0, `IronHive.Providers.OpenAI.Compatible` 0.54.0 -> 0.55.0. No source changes.

## [0.15.5] - 2026-10-06

### Changed
- Re-pinned sibling package(s) `LMSupply.Generator` 0.107.0 -> 0.108.0. No source changes.

## [0.15.4] - 2026-10-06

### Changed
- Re-pinned sibling package(s) `FluxGuard` 0.20.0 -> 0.21.0, `IronHive.Extensions.AI` 0.53.1 -> 0.54.0, `IronHive.Providers.Anthropic` 0.53.1 -> 0.54.0, `IronHive.Providers.GoogleAI` 0.53.1 -> 0.54.0, `IronHive.Providers.OpenAI` 0.53.1 -> 0.54.0, `IronHive.Providers.OpenAI.Compatible` 0.53.1 -> 0.54.0, `LMSupply.Generator` 0.106.1 -> 0.107.0. No source changes.

## [0.15.3] - 2026-10-06

### Changed
- Re-pinned sibling package(s) `IronHive.Extensions.AI` 0.53.0 -> 0.53.1, `IronHive.Providers.Anthropic` 0.53.0 -> 0.53.1, `IronHive.Providers.GoogleAI` 0.53.0 -> 0.53.1, `IronHive.Providers.OpenAI` 0.53.0 -> 0.53.1, `IronHive.Providers.OpenAI.Compatible` 0.53.0 -> 0.53.1, `LMSupply.Generator` 0.106.0 -> 0.106.1.

### Fixed
- **Breaking** (released as a patch) — **cancelling a call now cancels it.** 2 method(s) that take a `CancellationToken` caught every exception to
  return a fallback (`null`, an empty result, a failure value) or to log and continue, and treated the caller's own
  cancellation the same way. They now let the caller's `OperationCanceledException` through; other failures behave
  as before. The resilience client no longer retries the caller's own cancellation even when a replaced error classifier calls it retryable.
  Migration: code that relied on a cancelled call returning `null`, an empty result or a failure value now
  receives `OperationCanceledException` — catch it where a cancellation is expected.

## [0.15.2] - 2026-10-05

### Changed
- Re-pinned sibling package(s) `IronHive.Extensions.AI` 0.52.0 -> 0.53.0, `IronHive.Providers.Anthropic` 0.52.0 -> 0.53.0, `IronHive.Providers.GoogleAI` 0.52.0 -> 0.53.0, `IronHive.Providers.OpenAI` 0.52.0 -> 0.53.0, `IronHive.Providers.OpenAI.Compatible` 0.52.0 -> 0.53.0. No source changes.

## [0.15.1] - 2026-10-05

### Changed
- Re-pinned sibling package(s) `FluxGuard` 0.19.1 -> 0.20.0, `LMSupply.Generator` 0.105.2 -> 0.106.0. No source changes.

## [0.15.0] - 2026-10-05

### Fixed
- **A 503 with `Retry-After` from an IronHive OpenAI-compatible provider is retried after the hint, like the OpenAI
  SDK client's.** IronHive 0.52.0 throws `ProviderHttpException` (status + retry hint) for HTTP errors other than 429;
  `IronHiveHttpFailureReader` reads it, so `DefaultErrorClassifier` treats a 503/429 with a hint as retryable and
  `ResilienceChatClient` waits it, instead of falling back to the next provider.
- **Registered `IHttpFailureReader`s are asked before the built-in `HttpStatusFailureReader`.** The built-in reader
  reads any `HttpRequestException`'s status but never a retry hint, and `AddIronProw` registers it first, so it
  answered before a provider library's own reader could.

### Dependencies
- IronHive 0.52.0.

## [0.14.3] - 2026-10-05

### Changed
- Re-pinned sibling package(s) `IronHive.Extensions.AI` 0.51.0 -> 0.51.1, `IronHive.Providers.Anthropic` 0.51.0 -> 0.51.1, `IronHive.Providers.GoogleAI` 0.51.0 -> 0.51.1, `IronHive.Providers.OpenAI` 0.51.0 -> 0.51.1, `IronHive.Providers.OpenAI.Compatible` 0.51.0 -> 0.51.1, `LMSupply.Generator` 0.105.1 -> 0.105.2. No source changes.

## [0.14.2] - 2026-10-05

### Changed
- Re-pinned sibling package(s) `FluxGuard` 0.19.0 -> 0.19.1, `IronHive.Extensions.AI` 0.50.0 -> 0.51.0, `IronHive.Providers.Anthropic` 0.50.0 -> 0.51.0, `IronHive.Providers.GoogleAI` 0.50.0 -> 0.51.0, `IronHive.Providers.OpenAI` 0.50.0 -> 0.51.0, `IronHive.Providers.OpenAI.Compatible` 0.50.0 -> 0.51.0, `LMSupply.Generator` 0.105.0 -> 0.105.1.

### Dependencies
- Microsoft.Extensions.AI 10.10.0, Microsoft.Extensions.AI.Abstractions 10.10.1.

## [0.14.1] - 2026-10-04

### Changed
- Re-pinned sibling package(s) `LMSupply.Generator` 0.104.0 -> 0.105.0. No source changes.

## [0.14.0] - 2026-10-04

### Changed
- Re-pinned sibling package(s) `LMSupply.Generator` 0.103.0 -> 0.104.0.

### Added
- **`ByoEndpoint.ApiKeyPlacement`: a bring-your-own endpoint behind a gateway that wants `Authorization: Basic <key>`, a
  bare `Authorization: <key>`, or the key in its own header (`api-key`) is registered and probed with that form.**
  Registration (`AddIronHiveByo`) and `ProbeAsync` send the same form; a key placed in another header is not also sent
  as a bearer. Applies to the OpenAI-wire presets; `Validate` refuses a placement on the Anthropic and Gemini presets, and
  a `Headers` entry named like the placement's header.

### Dependencies
- IronHive 0.49.0 -> 0.50.0 (`CredentialPlacement`).

## [0.13.8] - 2026-10-04

### Changed
- Re-pinned sibling package(s) `IronHive.Extensions.AI` 0.48.0 -> 0.49.0, `IronHive.Providers.Anthropic` 0.48.0 -> 0.49.0, `IronHive.Providers.GoogleAI` 0.48.0 -> 0.49.0, `IronHive.Providers.OpenAI` 0.48.0 -> 0.49.0, `IronHive.Providers.OpenAI.Compatible` 0.48.0 -> 0.49.0, `LMSupply.Generator` 0.102.0 -> 0.103.0. No source changes.

## [0.13.7] - 2026-10-04

### Changed
- Re-pinned sibling package(s) `LMSupply.Generator` 0.101.0 -> 0.102.0. No source changes.

## [0.13.6] - 2026-10-03

### Changed
- Re-pinned sibling package(s) `LMSupply.Generator` 0.100.0 -> 0.101.0. No source changes.

## [0.13.5] - 2026-10-03

### Changed
- Re-pinned sibling package(s) `LMSupply.Generator` 0.99.0 -> 0.100.0. No source changes.

## [0.13.4] - 2026-10-03

### Changed
- Re-pinned sibling package(s) `LMSupply.Generator` 0.98.2 -> 0.99.0. No source changes.

## [0.13.3] - 2026-10-03

### Changed
- Re-pinned sibling package(s) `FluxGuard` 0.18.2 -> 0.19.0. No source changes.

## [0.13.2] - 2026-10-03

### Changed
- Re-pinned sibling package(s) `IronHive.Extensions.AI` 0.47.0 -> 0.48.0, `IronHive.Providers.Anthropic` 0.47.0 -> 0.48.0, `IronHive.Providers.GoogleAI` 0.47.0 -> 0.48.0, `IronHive.Providers.OpenAI` 0.47.0 -> 0.48.0, `IronHive.Providers.OpenAI.Compatible` 0.47.0 -> 0.48.0. No source changes.

## [0.13.1] - 2026-10-02

### Changed
- Re-pinned sibling package(s) `IronHive.Extensions.AI` 0.46.1 -> 0.47.0, `IronHive.Providers.Anthropic` 0.46.1 -> 0.47.0, `IronHive.Providers.GoogleAI` 0.46.1 -> 0.47.0, `IronHive.Providers.OpenAI` 0.46.1 -> 0.47.0, `IronHive.Providers.OpenAI.Compatible` 0.46.1 -> 0.47.0. No source changes.

## [0.13.0] - 2026-10-02

### Added
- **`ByoProbeResult.Failure` — why a probe failed, as a kind an application can word itself.** `ByoProbeFailure`:
  `Unauthorized` (401/403) · `HttpStatus` · `Timeout` · `Refused` · `HostNotFound` · `Unreachable` · `Transport` ·
  `Invalid` (the entry failed `Validate`). It is read from the exception chain, so it does not depend on the operating
  system's language. `Error` stays the human text — it may be localized and may repeat the address.

### Fixed
- **A refused connection is `Refused` on every wire.** On Windows a closed local port on the OpenAI-compatible and
  GPUStack wires read as a connect timeout, because their connect timeout (2 s) equalled the time Windows takes to report
  the refusal. IronHive 0.46.1 raises it to 3 s.

### Changed
- Re-pinned `IronHive.*` 0.46.0 -> 0.46.1.

## [0.12.2] - 2026-10-02

### Changed
- Re-pinned sibling package(s) `LMSupply.Generator` 0.98.1 -> 0.98.2. No source changes.

## [0.12.1] - 2026-10-02

### Changed
- Re-pinned sibling package(s) `FluxGuard` 0.18.1 -> 0.18.2, `LMSupply.Generator` 0.98.0 -> 0.98.1. No source changes.

## [0.12.0] - 2026-10-02

### Added
- **`ByoPresets.ProbeAsync` returns the ids the endpoint lists.** `ByoProbeResult.ModelIds` (server order) and
  `ByoProbeResult.Lists(modelId)` — an app can warn "the server is up but does not serve this model" before a request
  fails. `ModelCount` remains (now `ModelIds.Count`).
- **`ByoEndpoint.Headers`: extra request headers** (a gateway's own token, a routing header), sent by both
  `AddIronHiveByo` and `ProbeAsync` through the provider's `Headers` setting. A header the provider reserves for the
  credential (`Authorization`; for Anthropic also `x-api-key`) is refused by `Validate`, without contacting anything.

### Changed
- **`ProbeAsync` sends one request.** The SDK's retries are off for the check (`MaxRetries = 0`, Google
  `Attempts = 1`), so an unreachable host answers after one attempt instead of four with backoff (about 8.6 s with a
  2 s connect timeout), and `Error` names the cause (the refusal with its message, the connection failure, or
  "No answer within N s.") instead of "Retry failed after 4 tries". Requires IronHive 0.46.0.
- **Breaking**: `ByoProbeResult`'s second positional parameter is `IReadOnlyList<string> ModelIds` instead of
  `int ModelCount`. Code that reads `ModelCount` is unaffected; code that constructs or deconstructs the record changes.

### Fixed
- **Packages now carry the license text.** Each `.nupkg` includes `LICENSE` next to the `MIT` expression,
  so an application that ships third-party notices can copy the copyright line from the package.

## [0.11.0] - 2026-10-01

### Added
- **`ByoPresets`: a catalogue of bring-your-own endpoint presets** (`openai`, `anthropic`, `gemini`, `grok`, `ollama`,
  `gpustack`, `custom`) with each one's kind, default base URL and key requirement — so an app's settings screen, its
  validation and its gateway registration read one source.
- **`ByoPresets.Validate(endpoint)`** states why an entered endpoint cannot be used (unknown preset, missing or non-http(s)
  base URL, missing key) without contacting anything.
- **`AddIronHiveByo(id, priority, modelId, endpoint)`** registers an endpoint through the provider its preset names.
- **`ByoPresets.ProbeAsync(endpoint)` checks the connection for real**: one authenticated model-list request through
  the provider's own model finder, frontier providers included — a wrong key comes back as a failure with its HTTP
  status (401/400) and the provider's message, not as "connected".

## [0.10.8] - 2026-10-01

### Changed
- Re-pinned sibling package(s) `LMSupply.Generator` 0.97.0 -> 0.98.0. No source changes.

## [0.10.7] - 2026-10-01

### Changed
- Re-pinned sibling package(s) `IronHive.Extensions.AI` 0.45.3 -> 0.45.4, `IronHive.Providers.Anthropic` 0.45.3 -> 0.45.4, `IronHive.Providers.GoogleAI` 0.45.3 -> 0.45.4, `IronHive.Providers.OpenAI` 0.45.3 -> 0.45.4, `IronHive.Providers.OpenAI.Compatible` 0.45.3 -> 0.45.4. No source changes.

## [0.10.6] - 2026-10-01

### Changed
- Re-pinned sibling package(s) `LMSupply.Generator` 0.96.0 -> 0.97.0. No source changes.

## [0.10.5] - 2026-09-30

### Changed
- Re-pinned sibling package(s) `LMSupply.Generator` 0.95.0 -> 0.96.0. No source changes.

## [0.10.4] - 2026-09-30

### Changed
- **Documentation comments describe behaviour only.** Comments no longer refer to internal tracking or planning records.
- **The repository no longer carries a `CHARTER.md` planning document.** The README states the scope instead: one safe call (provider selection, guardrail, resilience, length-bounding); agent loops, sessions, MCP and human-in-the-loop belong to the host.
- Re-pinned sibling package(s) `FluxGuard` 0.18.0 -> 0.18.1, `IronHive.Extensions.AI` 0.45.2 -> 0.45.3, `IronHive.Providers.Anthropic` 0.45.2 -> 0.45.3, `IronHive.Providers.GoogleAI` 0.45.2 -> 0.45.3, `IronHive.Providers.OpenAI` 0.45.2 -> 0.45.3, `IronHive.Providers.OpenAI.Compatible` 0.45.2 -> 0.45.3, `LMSupply.Generator` 0.94.0 -> 0.95.0.

## [0.10.3] - 2026-09-30

### Changed
- `UseFluxGuard` builds its guard through `FluxGuardBuilder` rather than FluxGuard's static factory, which FluxGuard
  0.18.0 removes. Behaviour is unchanged: the standard preset, then your `configure` action.
- Re-pinned sibling package(s) `FluxGuard` 0.17.1 -> 0.18.0, `IronHive.Extensions.AI` 0.45.1 -> 0.45.2, `IronHive.Providers.Anthropic` 0.45.1 -> 0.45.2, `IronHive.Providers.GoogleAI` 0.45.1 -> 0.45.2, `IronHive.Providers.OpenAI` 0.45.1 -> 0.45.2, `IronHive.Providers.OpenAI.Compatible` 0.45.1 -> 0.45.2, `LMSupply.Generator` 0.93.1 -> 0.94.0.

## [0.10.2] - 2026-09-30

### Changed
- Re-pinned sibling package(s) `FluxGuard` 0.17.0 -> 0.17.1 — re-consumption of already-consumed iyulab packages. No source changes.

## [0.10.1] - 2026-09-30

### Changed
- Re-pinned sibling package(s) `LMSupply.Generator` 0.93.0 -> 0.93.1 — re-consumption of already-consumed iyulab packages. No source changes.

## [0.10.0] - 2026-09-29

### Removed
- **Breaking**: `EnvNormalizer`. Nothing in the gateway or its adapters called it, and no environment variable was ever
  read through it; keys reach a provider through the adapter's `configure`. Read your variables where you register.
- **Breaking**: `ProviderRegistrationMarker` is internal. It was DI plumbing for `AddProvider`; register providers
  through `AddProvider` or an adapter.

### Changed
- **Breaking**: a second `AddTenantResolver` call throws `InvalidOperationException`. It was silently ignored, so every
  tenant went through the first resolver.
- Re-pinned sibling package(s) `LMSupply.Generator` 0.92.1 -> 0.93.0 — re-consumption of already-consumed iyulab packages.

### Documentation
- The README's C# blocks are complete programs and are compiled against the current API by a test.
- New: what `GuardException` carries, `UseFluxGuard(configure:)` and `UseGuard`, decorating `IErrorClassifier`,
  `ProviderKind` as metadata for a custom `IProviderSelector` (the default selector orders by priority only),
  `DegenerationOptions`, and that `ChatClientBuilder` needs the `Microsoft.Extensions.AI` package.
- The local safety steps are listed in the order they run (readiness, then model-ID preflight), and preflight is
  documented as running only when `ChatOptions.ModelId` is set.

## [0.9.0] - 2026-09-29

### Fixed
- **Streamed output goes through the output guard.** `GetStreamingResponseAsync` inspected only the input; the output of a
  stream was never inspected. The aggregated output is now inspected when the stream ends, and a blocked output ends the
  stream with `GuardException`. **Breaking** (behavior): chunks are yielded as they are generated, so a streaming consumer
  may receive text before the exception — discard or retract it when the exception arrives.
- **`WithDegenerationStop()` around the gateway no longer turns the output guard off.** It serves `GetResponseAsync`
  through the inner stream and abandons that stream when it stops a repetition, so no call wrapped by it — streaming or
  not — was output-guarded. The output is now inspected when the stream ends or when its consumer stops reading early.

### Changed
- README: the "lightweight path" (`BuildLocalSafeClient`) is described as what it is — readiness, preflight and length
  bounds, no input/output guard.
- README: `GetService<ChatClientMetadata>()` returns the LMSupply metadata on the `BuildLocalSafeClient` client only; the
  gateway selects a provider per call and returns `null` (read `ChatResponse.ModelId`).
- Re-pinned sibling package(s) `LMSupply.Generator` 0.92.0 -> 0.92.1 — re-consumption of already-consumed iyulab packages.

## [0.8.14] - 2026-09-29

### Changed
- Re-pinned sibling package(s) `IronHive.Extensions.AI` 0.45.0 -> 0.45.1, `IronHive.Providers.Anthropic` 0.45.0 -> 0.45.1, `IronHive.Providers.GoogleAI` 0.45.0 -> 0.45.1, `IronHive.Providers.OpenAI` 0.45.0 -> 0.45.1, `IronHive.Providers.OpenAI.Compatible` 0.45.0 -> 0.45.1, `LMSupply.Generator` 0.91.0 -> 0.92.0 — re-consumption of already-consumed iyulab packages. No source changes.

## [0.8.13] - 2026-09-29

### Changed
- Re-pinned sibling package(s) `LMSupply.Generator` 0.90.0 -> 0.91.0 — re-consumption of already-consumed iyulab packages. No source changes.

## [0.8.12] - 2026-09-29

### Changed
- Re-pinned sibling package(s) `LMSupply.Generator` 0.89.0 -> 0.90.0 — re-consumption of already-consumed iyulab packages. No source changes.

## [0.8.11] - 2026-09-28

### Changed
- Re-pinned sibling package(s) `IronHive.Extensions.AI` 0.44.0 -> 0.45.0, `IronHive.Providers.Anthropic` 0.44.0 -> 0.45.0, `IronHive.Providers.GoogleAI` 0.44.0 -> 0.45.0, `IronHive.Providers.OpenAI` 0.44.0 -> 0.45.0, `IronHive.Providers.OpenAI.Compatible` 0.44.0 -> 0.45.0 — re-consumption of already-consumed iyulab packages. No source changes.

## [0.8.10] - 2026-09-28

### Changed
- Re-pinned sibling package(s) `LMSupply.Generator` 0.88.0 -> 0.89.0 — re-consumption of already-consumed iyulab packages. No source changes.

## [0.8.9] - 2026-09-28

### Changed
- Re-pinned sibling package(s) `IronHive.Extensions.AI` 0.43.1 -> 0.44.0, `IronHive.Providers.Anthropic` 0.43.1 -> 0.44.0, `IronHive.Providers.GoogleAI` 0.43.1 -> 0.44.0, `IronHive.Providers.OpenAI` 0.43.1 -> 0.44.0, `IronHive.Providers.OpenAI.Compatible` 0.43.1 -> 0.44.0 — re-consumption of already-consumed iyulab packages. No source changes.

## [0.8.8] - 2026-09-28

### Changed
- Re-pinned sibling package(s) `IronHive.Extensions.AI` 0.43.0 -> 0.43.1, `IronHive.Providers.Anthropic` 0.43.0 -> 0.43.1, `IronHive.Providers.GoogleAI` 0.43.0 -> 0.43.1, `IronHive.Providers.OpenAI` 0.43.0 -> 0.43.1, `IronHive.Providers.OpenAI.Compatible` 0.43.0 -> 0.43.1 — re-consumption of already-consumed iyulab packages. No source changes.

## [0.8.7] - 2026-09-28

### Changed
- Re-pinned sibling package(s) `IronHive.Extensions.AI` 0.42.0 -> 0.43.0, `IronHive.Providers.Anthropic` 0.42.0 -> 0.43.0, `IronHive.Providers.GoogleAI` 0.42.0 -> 0.43.0, `IronHive.Providers.OpenAI` 0.42.0 -> 0.43.0, `IronHive.Providers.OpenAI.Compatible` 0.42.0 -> 0.43.0 — re-consumption of already-consumed iyulab packages.

### Fixed

- **`GeneratorChatClient` offers declaration-only tools to the model.** A tool in `ChatOptions.Tools` created with
  `AIFunctionFactory.CreateDeclaration` (the caller runs it, the model may call it) was dropped from the tool list sent to
  the local model, which then answered as if no tool existed. Every `AIFunctionDeclaration` is now sent with its name,
  description and parameter schema; invoking tools stays the caller's job.

## [0.8.6] - 2026-09-28

### Changed
- Re-pinned sibling package(s) `LMSupply.Generator` 0.87.0 -> 0.88.0 — re-consumption of already-consumed iyulab packages. No source changes.

## [0.8.5] - 2026-09-28

### Changed
- Re-pinned sibling package(s) `LMSupply.Generator` 0.86.0 -> 0.87.0 — re-consumption of already-consumed iyulab packages. No source changes.

## [0.8.4] - 2026-09-27

### Changed
- Re-pinned sibling package(s) `LMSupply.Generator` 0.85.0 -> 0.86.0 — re-consumption of already-consumed iyulab packages. No source changes.

## [0.8.3] - 2026-09-27

### Changed
- Re-pinned sibling package(s) `LMSupply.Generator` 0.84.0 -> 0.85.0 — re-consumption of already-consumed iyulab packages. No source changes.

## [0.8.2] - 2026-09-27

### Changed
- Re-pinned sibling package(s) `LMSupply.Generator` 0.83.0 -> 0.84.0 — re-consumption of already-consumed iyulab packages. No source changes.

## [0.8.1] - 2026-09-27

### Changed
- Re-pinned sibling package(s) `LMSupply.Generator` 0.81.1 -> 0.83.0 — re-consumption of already-consumed iyulab packages. No source changes.

## [0.8.0] - 2026-09-27

### Changed
- **`IronProw.IronHive` no longer depends on `IronHive.Core`.** Its provider adapters get `ChatClientAdapter` from the new
  `IronHive.Extensions.AI` 0.42.0, which depends only on `IronHive.Abstractions`. A host that uses IronProw's IronHive
  providers no longer ships Core's document, SQLite (native), MessagePack and template stack. **Breaking** only for a host
  that used `IronHive.Core` types without referencing that package itself: add the reference.

### Dependencies
- IronHive providers 0.41.0 -> 0.42.0.

## [0.7.3] - 2026-09-27

### Changed
- Re-pinned sibling package(s) `LMSupply.Generator` 0.80.0 -> 0.81.1 — re-consumption of already-consumed iyulab packages. No source changes.

## [0.7.2] - 2026-09-26

### Added
- **Usage from the local model reports prompt tokens served from the server's cache.** `GeneratorChatClient` sets `UsageDetails.CachedInputTokenCount`, on both the response and the streamed final update. The value comes from llama-server's timings, which LMSupply 0.80.0 exposes. Those tokens are still counted in `InputTokenCount`; they were not evaluated. The value is null when the backend reports no timings (the ONNX path).

### Changed
- Re-pinned sibling package(s) `LMSupply.Generator` 0.79.1 -> 0.80.0.

## [0.7.1] - 2026-09-26

### Changed
- Re-pinned sibling package(s) `IronHive.Core` 0.40.0 -> 0.41.0, `IronHive.Providers.Anthropic` 0.40.0 -> 0.41.0, `IronHive.Providers.GoogleAI` 0.40.0 -> 0.41.0, `IronHive.Providers.OpenAI` 0.40.0 -> 0.41.0, `IronHive.Providers.OpenAI.Compatible` 0.40.0 -> 0.41.0, `LMSupply.Generator` 0.79.0 -> 0.79.1 — re-consumption of already-consumed iyulab packages. No source changes.

## [0.7.0] - 2026-09-26

### Added
- **A streamed response from the local model now reports token usage.** `GeneratorChatClient.GetStreamingResponseAsync` carries the backend's count (LMSupply 0.79.0 puts it on the final stream chunk, reasoning included) as a `UsageContent` on the finishing update, so `ToChatResponse()` yields the same `Usage` the non-streaming path gives. Backends that report none (the ONNX path) still report none.

### Changed
- Re-pinned sibling package(s) `LMSupply.Generator` 0.78.0 -> 0.79.0 (streamed usage on the final chunk).

## [0.6.3] - 2026-09-26

### Changed
- Re-pinned sibling package(s) `IronHive.Core` 0.39.0 -> 0.40.0, `IronHive.Providers.Anthropic` 0.39.0 -> 0.40.0, `IronHive.Providers.GoogleAI` 0.39.0 -> 0.40.0, `IronHive.Providers.OpenAI` 0.39.0 -> 0.40.0, `IronHive.Providers.OpenAI.Compatible` 0.39.0 -> 0.40.0, `LMSupply.Generator` 0.77.0 -> 0.78.0 — re-consumption of already-consumed iyulab packages. No source changes.

## [0.6.2] - 2026-09-26

### Changed
- Re-pinned sibling package(s) `IronHive.Core` 0.38.0 -> 0.39.0, `IronHive.Providers.Anthropic` 0.38.0 -> 0.39.0, `IronHive.Providers.GoogleAI` 0.38.0 -> 0.39.0, `IronHive.Providers.OpenAI` 0.38.0 -> 0.39.0, `IronHive.Providers.OpenAI.Compatible` 0.38.0 -> 0.39.0, `LMSupply.Generator` 0.76.0 -> 0.77.0 — re-consumption of already-consumed iyulab packages. No source changes.

## [0.6.1] - 2026-09-25

### Changed
- Re-pinned sibling package(s) `IronHive.Core` 0.37.0 -> 0.38.0, `IronHive.Providers.Anthropic` 0.37.0 -> 0.38.0, `IronHive.Providers.GoogleAI` 0.37.0 -> 0.38.0, `IronHive.Providers.OpenAI` 0.37.0 -> 0.38.0, `IronHive.Providers.OpenAI.Compatible` 0.37.0 -> 0.38.0, `LMSupply.Generator` 0.75.0 -> 0.76.0 — re-consumption of already-consumed iyulab packages. No source changes.

## [0.6.0] - 2026-09-24

### Changed
- Re-pinned sibling package(s) `IronHive.Core` 0.36.0 -> 0.37.0, `IronHive.Providers.Anthropic` 0.36.0 -> 0.37.0, `IronHive.Providers.GoogleAI` 0.36.0 -> 0.37.0, `IronHive.Providers.OpenAI` 0.36.0 -> 0.37.0, `IronHive.Providers.OpenAI.Compatible` 0.36.0 -> 0.37.0 — re-consumption of already-consumed iyulab packages. No source changes.

### Added
- **`WithDegenerationStop()` / `DegenerationStopChatClient` stops a generation stuck repeating itself** (opt-in, on any
  `IChatClient` including the gateway). When the output ends in four or more back-to-back copies of a short unit
  (≤ 60 characters, containing a letter, within the last 240 characters), the inner stream is abandoned and the
  stop is reported: `FinishReason` is `DegenerationStopChatClient.FinishReason` ("degeneration") and the unit is under
  `AdditionalProperties[RepeatedUnitKey]`. Markdown structure and punctuation runs are not repetition.
  Non-streaming calls are served through the stream so they stop early too. `DegenerationOptions` sets the window,
  unit length and repeat count; `DegenerationDetector.FindRepeatingUnit` is the rule on its own.

## [0.5.0] - 2026-09-24

### Changed
- **HTTP failures are classified by status code, whatever exception carries it.** The OpenAI SDK's
  `ClientResultException` used to be fallback-eligible for every status (a 500 was never retried on the same
  provider), and every `HttpRequestException` was retryable (a 401 was retried). Now, for
  `ClientResultException`, `HttpRequestException.StatusCode` and ironhive's `RateLimitException`:
  408/500/502/504 retry on the same provider; 429/503 retry only when the provider sent a retry hint, otherwise the
  gateway moves to the next provider at once; any other status (400, 401, 403, 404, 409, …) moves to the next
  provider. A consumer that gives a status a domain meaning decorates `IErrorClassifier` for those codes.
- **A retry waits the provider's `Retry-After` / `retry-after-ms`** when it is longer than the backoff, up to the new
  `ResilienceOptions.MaxRetryAfter` (default 10 s); a longer hint is not waited — the gateway moves to the next
  provider.
- Re-pinned sibling package(s) `IronHive.Core` 0.35.0 -> 0.36.0, `IronHive.Providers.Anthropic` 0.35.0 -> 0.36.0, `IronHive.Providers.GoogleAI` 0.35.0 -> 0.36.0, `IronHive.Providers.OpenAI` 0.35.0 -> 0.36.0, `IronHive.Providers.OpenAI.Compatible` 0.35.0 -> 0.36.0, `LMSupply.Generator` 0.74.0 -> 0.75.0 — re-consumption of already-consumed iyulab packages. No source changes.

### Added
- **`IHttpFailureReader` / `HttpFailure`** — how the gateway learns the status and retry hint an exception describes.
  `AddIronProw()` registers `HttpStatusFailureReader` (`ClientResultException`, `HttpRequestException`); every
  `AddIronHive*` method registers `IronHiveHttpFailureReader` (`RateLimitException`). Register your own with
  `TryAddEnumerable`. `DefaultErrorClassifier` takes the readers (`new DefaultErrorClassifier(readers)`);
  `ResilienceChatClient` takes them as an optional last argument.
- **`IronProwBuilder.Services`** — the service collection, for adapters that contribute gateway services.

### Dependencies
- `IronProw.Core` references `System.ClientModel` 1.14.0 (the floor the OpenAI SDK 2.12/2.13 already carries).

## [0.4.22] - 2026-09-24

### Changed
- Re-pinned sibling package(s) `IronHive.Core` 0.34.0 -> 0.35.0, `IronHive.Providers.Anthropic` 0.34.0 -> 0.35.0, `IronHive.Providers.GoogleAI` 0.34.0 -> 0.35.0, `IronHive.Providers.OpenAI` 0.34.0 -> 0.35.0, `IronHive.Providers.OpenAI.Compatible` 0.34.0 -> 0.35.0, `LMSupply.Generator` 0.73.0 -> 0.74.0 — re-consumption of already-consumed iyulab packages. No source changes.

## [0.4.21] - 2026-09-24

### Changed
- Re-pinned sibling package(s) `IronHive.Core` 0.33.1 -> 0.34.0, `IronHive.Providers.Anthropic` 0.33.1 -> 0.34.0, `IronHive.Providers.GoogleAI` 0.33.1 -> 0.34.0, `IronHive.Providers.OpenAI` 0.33.1 -> 0.34.0, `IronHive.Providers.OpenAI.Compatible` 0.33.1 -> 0.34.0, `LMSupply.Generator` 0.72.1 -> 0.73.0 — re-consumption of already-consumed iyulab packages. No source changes.

## [0.4.20] - 2026-09-23

### Changed
- Re-pinned sibling package(s) `LMSupply.Generator` 0.72.0 -> 0.72.1 — re-consumption of already-consumed iyulab packages. No source changes.

## [0.4.19] - 2026-09-23

### Changed
- Re-pinned sibling package(s) `IronHive.Core` 0.33.0 -> 0.33.1, `IronHive.Providers.Anthropic` 0.33.0 -> 0.33.1, `IronHive.Providers.GoogleAI` 0.33.0 -> 0.33.1, `IronHive.Providers.OpenAI` 0.33.0 -> 0.33.1, `IronHive.Providers.OpenAI.Compatible` 0.33.0 -> 0.33.1 — re-consumption of already-consumed iyulab packages. No source changes.

## [0.4.18] - 2026-09-23

### Changed
- Re-pinned sibling package(s) `LMSupply.Generator` 0.71.0 -> 0.72.0 — re-consumption of already-consumed iyulab packages. No source changes.

## [0.4.17] - 2026-09-22

### Changed
- Re-pinned sibling package(s) `LMSupply.Generator` 0.70.0 -> 0.71.0 — re-consumption of already-consumed iyulab packages. No source changes.

## [0.4.16] - 2026-09-21

### Changed
- Re-pinned sibling package(s) `LMSupply.Generator` 0.69.0 -> 0.70.0 — re-consumption of already-consumed iyulab packages. No source changes.

## [0.4.15] - 2026-09-21

### Changed
- Re-pinned sibling package(s) `LMSupply.Generator` 0.68.3 -> 0.69.0 — re-consumption of already-consumed iyulab packages. No source changes.

## [0.4.14] - 2026-09-21

### Changed
- Re-pinned sibling package(s) `FluxGuard` 0.16.0 -> 0.17.0 — re-consumption of already-consumed iyulab packages. No source changes.

## [0.4.13] - 2026-09-20

### Changed
- Re-pinned sibling package(s) `FluxGuard` 0.15.1 -> 0.16.0 — re-consumption of already-consumed iyulab packages. No source changes.

## [0.4.12] - 2026-09-20

### Changed
- Re-pinned sibling package(s) `IronHive.Core` 0.32.0 -> 0.33.0, `IronHive.Providers.Anthropic` 0.32.0 -> 0.33.0, `IronHive.Providers.GoogleAI` 0.32.0 -> 0.33.0, `IronHive.Providers.OpenAI` 0.32.0 -> 0.33.0, `IronHive.Providers.OpenAI.Compatible` 0.32.0 -> 0.33.0 — re-consumption of already-consumed iyulab packages. No source changes.

## [0.4.11] - 2026-09-19

### Changed
- Re-pinned sibling package(s) `IronHive.Core` 0.31.0 -> 0.32.0, `IronHive.Providers.Anthropic` 0.31.0 -> 0.32.0, `IronHive.Providers.GoogleAI` 0.31.0 -> 0.32.0, `IronHive.Providers.OpenAI` 0.31.0 -> 0.32.0, `IronHive.Providers.OpenAI.Compatible` 0.31.0 -> 0.32.0 — re-consumption of already-consumed iyulab packages. No source changes.

## [0.4.10] - 2026-09-19

### Changed
- Re-pinned sibling package(s) `IronHive.Core` 0.30.0 -> 0.31.0, `IronHive.Providers.Anthropic` 0.30.0 -> 0.31.0, `IronHive.Providers.GoogleAI` 0.30.0 -> 0.31.0, `IronHive.Providers.OpenAI` 0.30.0 -> 0.31.0, `IronHive.Providers.OpenAI.Compatible` 0.30.0 -> 0.31.0 — re-consumption of already-consumed iyulab packages. No source changes.

## [0.4.9] - 2026-09-19

### Changed
- Re-pinned sibling package(s) `IronHive.Core` 0.29.1 -> 0.29.2, `IronHive.Providers.Anthropic` 0.29.1 -> 0.29.2, `IronHive.Providers.GoogleAI` 0.29.1 -> 0.29.2, `IronHive.Providers.OpenAI` 0.29.1 -> 0.29.2, `IronHive.Providers.OpenAI.Compatible` 0.29.1 -> 0.29.2 — re-consumption of already-consumed iyulab packages. No source changes.
- Re-pinned sibling package(s) `IronHive.Core` 0.29.2 -> 0.30.0, `IronHive.Providers.Anthropic` 0.29.2 -> 0.30.0, `IronHive.Providers.GoogleAI` 0.29.2 -> 0.30.0, `IronHive.Providers.OpenAI` 0.29.2 -> 0.30.0, `IronHive.Providers.OpenAI.Compatible` 0.29.2 -> 0.30.0 — re-consumption of already-consumed iyulab packages. No source changes.

## [0.4.8] - 2026-09-19

This file starts at 0.4.8. Changes in earlier releases were not recorded here; the commit history is
the record for them.
