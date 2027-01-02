# iron-prow

> **safe-inference gateway** — every LLM call's first gate.  
> provider selection (frontier ∨ LAN GpuStack) · guardrail · resilience — delivered as a standard `Microsoft.Extensions.AI.IChatClient`.

두 갈래 필수: frontier/LAN 게이트웨이(A) **and** local-provider safety(B).  
범위는 *한 번의 안전한 호출*(provider 선택 · guardrail · resilience · length-bounding)까지다. 여러 호출을 엮는 에이전트 루프·세션·MCP·HITL 은 호스트의 몫이다.  
이미 자체 배선(provider·resilience·guardrail)을 가진 앱의 이관은 [`docs/ADOPTION.md`](./docs/ADOPTION.md) 참조.

## Packages

| Package | 역할 |
|---|---|
| `IronProw.Core` | 게이트웨이 계약, resilience, 선택 로직 — iyulab 구현 의존 0 |
| `IronProw.IronHive` | IronHive provider 어댑터 — OpenAI · Anthropic · GoogleAI (frontier) · GpuStack · OpenAI-Compatible/Ollama (LAN) |
| `IronProw.FluxGuard` | FluxGuard guardrail 어댑터 (`IGuard` 구현) |
| `IronProw.LMSupply` | 로컬 추론 안전 래퍼 (length-bounding + readiness gate) |
| `IronProw.TokenMeter` | 단계 요청(`tier:balanced`)을 후보마다 TokenMeter 모델 카탈로그로 풀어 주는 어댑터 |

```bash
dotnet add package IronProw.Core
dotnet add package IronProw.IronHive    # frontier provider adapters
dotnet add package IronProw.FluxGuard  # guardrail adapter
dotnet add package IronProw.LMSupply   # local-provider safety adapter
dotnet add package IronProw.TokenMeter # tier requests resolved per candidate
```

## Quick Start

### A. Cloud / LAN 게이트웨이

IronHive 기반 frontier provider + FluxGuard guardrail을 등록한다.  
DI 컨테이너가 표준 `IChatClient`를 resolve하며, 게이트웨이가 selection·retry·입출력 검사를 처리한다(스트리밍 출력 검사의 시점은 아래 «What the guard inspects» 참조).

```csharp
using IronProw.Core;
using IronProw.IronHive;
using IronProw.FluxGuard;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;

var services = new ServiceCollection();   // Generic Host 라면 builder.Services
services.AddIronProw()
        .AddIronHiveOpenAI(
            id: "openai",
            priority: 10,
            modelId: "gpt-4o",
            configure: cfg => cfg.ApiKey = Environment.GetEnvironmentVariable("OPENAI_API_KEY")!)
        .AddIronHiveAnthropic(
            id: "anthropic",
            priority: 5,
            modelId: "claude-opus-4-5",
            configure: cfg => cfg.ApiKey = Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY")!)
        .UseFluxGuard();  // Standard preset (L1 regex guards, offline)

// 표준 Microsoft.Extensions.AI.IChatClient 반환
await using var provider = services.BuildServiceProvider();
IChatClient chat = provider.GetRequiredService<IChatClient>();
try
{
    var response = await chat.GetResponseAsync("Hello");
    Console.WriteLine(response.Text);
}
catch (GuardException ex)   // 가드가 입력이나 출력을 막았다
{
    Console.WriteLine($"blocked: {ex.Reason}");
}
```

`IronProw.IronHive`는 다섯 가지 provider 어댑터와 BYO 프리셋 카탈로그(`ByoPresets`, 아래)를 제공한다:
- `AddIronHiveOpenAI` · `AddIronHiveAnthropic` · `AddIronHiveGoogleAI` — cloud (`ProviderKind.Cloud`)
- `AddIronHiveGpuStack` — LAN GpuStack (`ProviderKind.Lan`, key-optional). `cfg => cfg.BaseUrl = "http://gpustack.lan:8080"` 형태로 endpoint 지정.
- `AddIronHiveOpenAICompatible` — LAN generic OpenAI-호환(Ollama·LMStudio·vLLM·llama.cpp server, `ProviderKind.Lan`, key-optional). 표준 `/v1` API 표면을 노출하는 엔드포인트를 대상으로 하며 기본 endpoint는 Ollama의 `http://localhost:11434`. `cfg => cfg.BaseUrl = "http://localhost:1234"`(LMStudio)처럼 override.

```csharp
services.AddIronProw()
        .AddIronHiveOpenAICompatible(
            id: "ollama",
            priority: 20,               // LAN 우선 — frontier보다 높게 두면 로컬 먼저 시도
            modelId: "llama3.2",
            configure: cfg => cfg.BaseUrl = "http://localhost:11434");  // key 불필요
```

#### 사용자 지정(BYO) 엔드포인트 — `ByoPresets` (0.11.0+)

사용자가 설정 화면에서 엔드포인트를 고르는 앱은 프리셋 카탈로그 하나로 기본값·검증·등록·연결 확인을 끝낸다:

| 프리셋 id | 종류 | 기본 base URL | 키 |
|---|---|---|---|
| `openai` · `anthropic` · `gemini` | frontier | SDK 기본값(비워 두면 그대로) | 필수 |
| `grok` | frontier (OpenAI-호환) | `https://api.x.ai/v1` | 필수 |
| `ollama` · `gpustack` | LAN | `http://localhost:11434` · `http://localhost:8080` | 선택 |
| `custom` | LAN (OpenAI-호환) | 없음 — **필수** | 선택 |

```csharp
var userKey = Environment.GetEnvironmentVariable("XAI_API_KEY");
var gatewayHeaders = new Dictionary<string, string> { ["X-Gateway-Token"] = "…" };   // 없으면 생략
var endpoint = new ByoEndpoint("grok", BaseUrl: null, ApiKey: userKey,
    Headers: gatewayHeaders);                                          // 선택 — 게이트웨이 토큰 등, 프로브·채팅 둘 다에 실린다

string? why = ByoPresets.Validate(endpoint);                          // 접속 없이 입력 규칙만 — null 이면 사용 가능
ByoProbeResult probe = await ByoPresets.ProbeAsync(endpoint);         // 모델 목록 요청 1회 — 실제 인증
// probe.Ok / probe.ModelIds(서버 순서) / probe.ModelCount / probe.StatusCode(401 = 잘못된 키, 404 = 잘못된 경로) / probe.Error
// probe.Lists("grok-4") — 서버가 그 모델을 내놓는가(보내기 전 «이 모델은 제공되지 않음» 경고용)
ByoProbeResult chat = await ByoPresets.ProbeChatAsync(endpoint, "grok-4");  // 선택 — 그 모델에 채팅 1회(최대 출력 16 토큰) — 제품이 실제로 쓸 경로
// chat.Failure == ByoProbeFailure.ChatRefused — 모델 목록은 열리는데 채팅 경로가 거절한다(주소 접두 등); chat.Error 는 provider 의 문장

if (why is null && probe.Lists("grok-4"))
{
    services.AddIronProw().AddIronHiveByo(id: "user-endpoint", priority: 30, modelId: "grok-4", endpoint);
}
```

- `ByoPresets.All` 은 앱이 UI 기본값·검증을 채우는 정본이다(표시 이름·문구는 앱 몫). 모르는 프리셋 id 는 조용히 OpenAI-호환으로 보내지 않고 `Validate` 가 거부한다.
- `ProbeAsync` 는 각 provider 의 모델 파인더(`OpenAIModelFinder` · `AnthropicModelFinder` · `GoogleAIModelFinder`)로 한 번 인증 요청을 보낸다 — frontier 도 "무조건 연결됨" 이 아니다. **요청은 한 번**(SDK 재시도 끔 — 닿지 않는 호스트를 네 번 기다리지 않는다), 기본 제한시간 10초, 실패는 예외가 아니라 결과로 온다(취소만 예외). `Error` 는 원인을 말한다: provider 의 거부 메시지 · 연결 실패 · «No answer within N s.». 다만 그 문장은 OS·SDK 의 것이라 지역화되고 주소나 provider 상세를 담을 수 있다 — 앱이 자기 말로 안내하려면 **`Failure`**(`ByoProbeFailure`: `Unauthorized` · `HttpStatus` · `Timeout` · `Refused` · `HostNotFound` · `Unreachable` · `Transport` · `Invalid`)로 분류한다. 거부된 연결은 어느 wire 에서든 `Refused` 다.
- `ProbeAsync` 가 답하는 것은 «거기 무언가 있고 이 키를 받는가» 다. «이 모델로 채팅이 되는가» 는 `ProbeChatAsync(endpoint, modelId)` 가 답한다 — 모델 목록은 사용자가 친 주소에서 내놓지만 채팅은 다른 접두(`/openai/v1` 등) 아래에서만 받는 게이트웨이가 `ProbeAsync` 는 통과하고 여기서 `ChatRefused`(401·402·403·408·429 를 뺀 4xx) 로 걸린다. 생성 요청이라 선택이다(한 단어 프롬프트, 최대 출력 `ByoPresets.ChatProbeMaxOutputTokens` = 16 토큰, SDK 재시도 없음). 출력 16 토큰으로는 답하지 못하는 모델(생각부터 하는 추론 모델)은 provider 가 본문을 거절(400·422)하는데, 그 경우 한 번만 `ChatProbeRetryMaxOutputTokens` = 2048 토큰으로 다시 묻고 **재시도의 결과가 결과다** — 답하면 `Ok`(완료가 실제로 있었다는 뜻이고 provider 의 문장이 «받아들임» 을 정하지 않는다), 재시도도 거절되면 그 거절이 `ChatRefused` 로 보고된다. 라우트·모델 거절(404·405)은 재시도 없이 바로 보고한다. 첫 요청의 상한을 직접 고르려면 `ProbeChatAsync(endpoint, modelId, maxOutputTokens)`.
- `ApiKeyPlacement` 는 `ApiKey` 를 보낼 형태다 — 게이트웨이가 `Authorization: Bearer` 가 아닌 것을 요구하면 `CredentialPlacement.Authorization("Basic")`(키는 인코딩된 `user:password`) · `.Authorization(null)`(scheme 없는 토큰) · `.InHeader("api-key")`. null 이면 Bearer. OpenAI 와이어 프리셋(openai · grok · ollama · gpustack · custom)에 적용되고, 등록과 `ProbeAsync` 가 같은 형태로 보낸다. anthropic · gemini 는 벤더 헤더를 쓰므로 `Validate` 가 거부한다.
- `Headers` 는 provider 의 `Headers` 설정으로 간다 — 자격증명을 싣는 이름(OpenAI 계열 `Authorization`, Anthropic `x-api-key` 등)은 `Validate` 가 provider 규칙대로 거부한다(키는 `ApiKey` 로).

`UseFluxGuard()` (파라미터 없음) 는 Standard preset(L1 regex, offline)을 적용한다.  
`UseFluxGuard(configure: b => …)` 는 Standard preset 위에 FluxGuard 빌더 설정을 더한다(예: `b.WithBlockThreshold(0.8)`). 이미 만든 FluxGuard 인스턴스를 주입하려면 `UseFluxGuard(IFluxGuard)` 오버로드를 사용한다. 다른 가드는 `UseGuard(sp => myGuard)` 로 `IGuard` 를 직접 꽂는다.  
**fail mode · flagged**: 기본은 fail-closed — 불확실 verdict(`NeedsEscalation`, 읽지 못한 이미지)는 차단한다. 가용성을 우선하는 소비자는 `UseFluxGuard(failMode: FluxGuardFailMode.Open)`으로 opt-in. FluxGuard 가 «통과·보고» 로 정의한 `Flagged` 는 기본으로 **통과**하고 verdict 의 `Reason` 에 무엇이 걸렸는지 싣는다(전화번호·이메일·사업자번호 모양이 든 업무 문장이 막히지 않는다). 걸린 것을 막으려면 `UseFluxGuard(flaggedAction: FluxGuardFlaggedAction.Block)`. 정의된 Block은 어느 설정에서도 항상 차단. **입력 범위**: 기본은 system 메시지를 포함한 모든 요청 메시지를 검사한다 — 앱이 쓰지 않은 글(검색 결과·도구 출력)이 system 에 실리기도 하기 때문이다. system 프롬프트를 앱이 직접만 쓴다면 `UseFluxGuard(inputScope: FluxGuardInputScope.ExceptSystemMessages)` 로 system 역할을 검사에서 뺀다(스키마·코드표처럼 인코딩처럼 보이는 긴 지시가 막히는 것을 피한다). 이 설정에서는 system 에 외부 글을 넣지 않는다. **스트리밍 출력**: 기본은 조각을 받는 대로 전달하고 스트림이 끝나면 합친 출력을 검사한다 — 막힌 출력은 그 조각들이 전달된 뒤 `GuardException` 으로 알려진다. 막힌 글이 소비자에게 한 조각도 가지 않게 하려면 `Configure(o => o.GuardStreamingOutput = GuardedStreamingOutput.HoldUntilJudged)` — 출력 전체를 모아 검사한 뒤에만 내보내므로 첫 조각이 답이 끝난 뒤에 도착한다.
**이미지 입력**: 요청 메시지의 인라인 이미지(`DataContent`)도 가드에 넘어간다 — FluxGuard 에 등록한 `IInputPartTextExtractor`(OCR · 전사 전용 비전 호출)가 읽은 텍스트를 같은 입력 파이프라인으로 판정한다(`UseFluxGuard(configure: b => b.WithPartTextExtractor(extractor))`). 아무 추출기도 읽지 못한 이미지는 fail-closed 에서 차단, `FluxGuardFailMode.Open` 에서 통과. URI 로만 참조된 이미지(`UriContent`)는 가져오지 않는다.

### B. Local-provider safety (lm-supply / ONNX / DirectML)

로컬 추론을 iron-prow 안전 레이어로 감싼다. lm-supply 생성자(`IGeneratorModel`/`ITextGenerator`)를 **그대로** 넘기면 iron-prow가 LMSupply의 `generator.AsChatClient()`(`LMSupply.Generator.LocalChatClient`)로 `IChatClient`에 적응시킨다 — 소비자가 브리지를 직접 작성할 필요가 없다.

```csharp
using IronProw.Core;
using IronProw.LMSupply;
using IronProw.FluxGuard;
using LMSupply.Generator;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;

// generator: lm-supply 가 로드한 IGeneratorModel/ITextGenerator — 생명주기는 호출자 소유.
await using var generator = await LocalGenerator.LoadAsync("auto");

// probe: IReadinessProbe — 모델이 요청을 받을 수 있는지와 어떤 모델 id 가 있는지 보고한다.
//        LoadAsync 로 단일 모델을 직접 로드했다면 LazyReadinessProbe, GeneratorPool 을 쓰면 GeneratorPoolProbe.
var probe = new LazyReadinessProbe(() => true, [generator.GetModelInfo().ModelId]);

var services = new ServiceCollection();
services.AddIronProw()
        .AddLMSupplyLocal(
            id: "local-phi3",
            priority: 20,
            generator: generator,
            probe: probe,
            options: new LocalSafetyOptions { DefaultMaxOutputTokens = 1024 })
        .UseFluxGuard();

await using var provider = services.BuildServiceProvider();
IChatClient chat = provider.GetRequiredService<IChatClient>();
```

`AddLMSupplyLocal`이 제공하는 safety(호출마다 이 순서로 적용):
- **bridge** — LMSupply의 `AsChatClient()`가 생성자를 `IChatClient`로 적응(role 매핑, `MaxOutputTokens`→`MaxNewTokens`, sampler/tool 전파, streaming, reasoning). 이미 브리지된 `IChatClient`를 보유한 호출자(예: ironhive-host)는 `AddLMSupplyLocal(..., IChatClient rawClient, ...)` 오버로드를 쓸 수 있다.
- **readiness gate** — `IReadinessProbe.IsReadyAsync` 가 false 면 `InvalidOperationException`. 게이트웨이는 이것을 그 provider 의 실패로 보고 다음 provider 로 넘어간다.
- **model-ID preflight** — `ChatOptions.ModelId` 가 **지정된 호출만** `IReadinessProbe.GetAvailableModelIdsAsync` 에 그 id 가 있는지 검증한다(없으면 `InvalidOperationException`). ⚠ 게이트웨이는 같은 `ChatOptions` 를 모든 provider 에 넘기므로, frontier 모델 id 를 지정한 호출이 local provider 로 fallback 되면 preflight 에서 실패하고 그 provider 의 건강 기록에도 실패로 남는다 — 혼합 게이트웨이에서는 `ModelId` 를 비워 두고 provider 별 기본 모델을 쓴다.
- **length-bounding** — `LocalSafetyOptions.DefaultMaxOutputTokens` (미설정 호출에 자동 적용, 기본 512)
- **reasoning default** — `LocalSafetyOptions.DefaultReasoningEffort` (미설정 호출에 자동 적용, 기본 `ReasoningEffort.None`). thinking 기본-on 모델(Gemma 4·Qwen3)은 작은 예산을 reasoning 에 전부 써 **빈 답 + `FinishReason.Length`** 를 돌려줄 수 있다 — 안전 래퍼의 계약은 «예산은 답에 쓴다»라 기본은 off. 모델 기본을 유지하려면 `null`.
- **reasoning 운반** — 브리지가 표준 `ChatOptions.Reasoning` 을 lm-supply `ThinkingMode` 로 번역한다(`Effort.None`→Off, 그 외→On, null→모델 기본). 모델이 낸 reasoning 은 `TextReasoningContent` 로 응답에 실린다(`ReasoningOutput.None` 이면 버림) — 빈 답이 왜 비었는지 소비자가 볼 수 있다.
- **계측** — `ChatResponse.ModelId`·`Usage`(llama-server 의 prompt/completion 토큰; ONNX 는 null)·`GetService<ChatClientMetadata>()`(`ProviderName = "LMSupply"` — 경량 경로 `BuildLocalSafeClient` 가 돌려준 client 에서. 게이트웨이는 호출마다 provider 를 고르므로 provider 메타데이터를 내지 않는다(`null`); 어느 모델이 답했는지는 응답의 `ModelId` 로 본다).

#### 경량 경로 — 단일 local provider (게이트웨이 없이)

폴백 대상 2번째 provider가 없는 **local-first 단일 provider** 소비자에게는 게이트웨이의 registry·selection·resilience 레이어가 전부 inert하다. 이 경우 `BuildLocalSafeClient`가 브리지+안전wrap만 조립한 plain `IChatClient`를 등록 없이 반환한다:

```csharp
using IronProw.LMSupply;
using LMSupply.Generator;
using Microsoft.Extensions.AI;

await using var generator = await LocalGenerator.LoadAsync("auto");
var probe = new LazyReadinessProbe(() => true, [generator.GetModelInfo().ModelId]);

// 게이트웨이(AddIronProw/빌더/레지스트리) 없이 안전 래핑된 local client 직접 조립 — readiness·preflight·length-bound 만,
// 입출력 가드(FluxGuard)는 적용되지 않는다(가드가 필요하면 게이트웨이 경로를 쓴다).
IChatClient chat = LMSupplyExtensions.BuildLocalSafeClient(
    generator,                                                 // lm-supply ITextGenerator (호출자 소유)
    probe,                                                     // IReadinessProbe
    new LocalSafetyOptions { DefaultMaxOutputTokens = 1024 }); // 선택 (기본 512)
```

동일한 safety(readiness gate·preflight·length-bounding)를 받되 selection/fallback/resilience 오버헤드가 없다. 다중 provider·우선순위 선택·provider-level fallback이 필요해지면 `AddLMSupplyLocal`로 전환한다.

### 두 갈래 조합

두 갈래를 같은 DI 등록에서 조합할 수 있다. `priority`가 높은 provider가 먼저 선택되고, fallback 시 낮은 우선순위 provider로 강등된다.

```csharp
services.AddIronProw()
        .AddIronHiveOpenAI("openai", priority: 10, "gpt-4o",
            cfg => cfg.ApiKey = Environment.GetEnvironmentVariable("OPENAI_API_KEY")!)
        .AddLMSupplyLocal("local", priority: 20, generator, probe)
        .UseFluxGuard()
        .Configure(opt =>
        {
            opt.EnableFallback = true;                              // 기본값
            opt.Resilience.MaxRetries = 3;                         // 기본값: 2
            opt.Resilience.BaseDelay = TimeSpan.FromMilliseconds(300); // 기본값: 200ms
            opt.Resilience.FailureThreshold = 3;                   // 연속 실패 N회면 cooldown (기본값: 3, 0 = 끔)
            opt.Resilience.Cooldown = TimeSpan.FromSeconds(30);    // cooldown 동안 후순위 (기본값: 30s)
            opt.Resilience.MaxRetryAfter = TimeSpan.FromSeconds(10); // provider 의 Retry-After 를 기다리는 상한 (기본값: 10s)
            opt.OnTransition = t =>                                 // retry/fallback/exhausted 이벤트 (UI 칩 등)
                Console.WriteLine($"[{t.Kind}] {t.ProviderId} ({t.ProviderIndex + 1}/{t.TotalProviders})");
        });
```

**provider 건강 기억**(0.4.0+): 게이트웨이는 provider 별 연속 실패를 기억한다. `FailureThreshold` 회 연속으로 강등 대상 실패(retry 소진·fallback-eligible)가 나면 그 provider 는 `Cooldown` 동안 **후순위**로 밀린다 — 제외가 아니라 후순위라 건강한 provider 가 하나도 없으면 여전히 시도되고, 한 번 성공하면 기록이 지워진다. 그 전엔 죽은 LAN provider 가 **매 호출**에 retry 예산(기본 2회 + backoff)을 물린 뒤에야 다음 provider 로 넘어갔다. 밀린 provider 는 `OnTransition` 에 `ProwTransitionKind.Skipped` 로 보고된다. `EnableFallback = false` 면 건강 기억도 라우팅에 쓰지 않는다(그 설정의 뜻이 «절대 provider 를 바꾸지 않는다»라서). 연결 거부·이름 해석 실패(`HttpRequestError.ConnectionError`/`NameResolutionError`)는 retry 가 아니라 즉시 fallback 으로 분류된다 — 엔드포인트가 바쁜 게 아니라 없는 것이라서.

**HTTP 상태별 분류**(0.5.0+): HTTP 실패는 예외 타입이 아니라 **상태 코드**로 분류된다 — OpenAI SDK 의 `ClientResultException`, `HttpRequestException.StatusCode`, ironhive 의 `RateLimitException`(`AddIronHive*` 가 등록하는 `IronHiveHttpFailureReader`) 모두 같은 규칙이다.

| 상태 | 분류 |
|---|---|
| 408 · 500 · 502 · 504 | 같은 provider 에서 retry |
| 520 · 522 · 524 | 같은 provider 에서 retry — provider 앞단 CDN(Cloudflare)의 게이트웨이 타임아웃(origin 응답 없음·연결 시간 초과·응답 시간 초과). 521 · 523(origin 다운·도달 불가) · 525 · 526(TLS)은 아래 «그 밖» |
| 429 · 503 | provider 가 retry 힌트(`Retry-After` / `retry-after-ms`)를 보냈으면 그만큼 기다려 retry(`MaxRetryAfter` 초과면 retry 없이 다음 provider), 없으면 즉시 다음 provider |
| 그 밖(400 · 401 · 403 · 404 · 409 …) | 다음 provider (한 provider 의 거절은 다른 provider 도 거절한다는 증거가 아니다) |
| 5xx 인데 본문이 chat template 렌더 오류(llama.cpp·GPUStack 의 `While executing … at line N`, vLLM 의 `TemplateError`, `raise_exception`, `roles must alternate`, Ollama 의 `template: …: executing`, «apply/render chat template» 실패) | retry 없이 다음 provider — 같은 요청은 같은 provider 에서 매번 같은 거절을 받는다. 전환 이벤트의 `Reason` 이 `ProwFailureReason.RequestNotRenderable` |

retry 를 다 쓴 실패도 다음 provider 로 넘어간다. 상태에 도메인 의미를 주는 provider(예: 다운로드 승인 전까지 409 를 내는 로컬 provider)는 소비자가 `IErrorClassifier` 를 데코레이트해 그 코드만 다르게 분류한다. 다른 예외 타입이 HTTP 실패를 나르면 `IHttpFailureReader` 를 `TryAddEnumerable` 로 등록한다.

```csharp
using IronProw.Core;
using Microsoft.Extensions.DependencyInjection;

// AddIronProw() 뒤에 등록하면 기본 분류기를 대신한다 — 409 만 다르게, 나머지는 기본 규칙에 맡긴다.
services.AddSingleton<IErrorClassifier>(sp =>
    new DownloadPendingClassifier(new DefaultErrorClassifier(sp.GetServices<IHttpFailureReader>())));

sealed class DownloadPendingClassifier(IErrorClassifier inner) : IErrorClassifier
{
    public ErrorClassification Classify(Exception exception)
        => exception is HttpRequestException { StatusCode: System.Net.HttpStatusCode.Conflict }
            ? ErrorClassification.FallbackEligible
            : inner.Classify(exception);
}
```

### Provider 선택 — `ProviderKind` 와 `IProviderSelector`

기본 선택기(`DefaultProviderSelector`)는 **`priority` 만** 본다 — 높은 순서로 시도한다. 각 등록의 `ProviderKind`(`Cloud`·`Lan`·`Local`, 어댑터가 채운다)는 기본 선택기가 읽지 않는 **메타데이터**이고, 요청에 따라 순서를 바꾸고 싶은 소비자가 자기 `IProviderSelector` 에서 쓴다. `AddIronProw()` 뒤에 등록하면 기본 선택기를 대신한다. 선택기가 돌려준 순서에 건강 기억(cooldown 중인 provider 를 뒤로)이 적용된다.

```csharp
using IronProw.Core;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;

services.AddSingleton<IProviderSelector, ShortRequestsStayLocal>();

// 짧은 요청은 로컬 먼저, 나머지는 priority 순서.
sealed class ShortRequestsStayLocal : IProviderSelector
{
    public IReadOnlyList<ProviderRegistration> Order(ChatSelectionContext context)
    {
        var chars = context.Messages.Sum(m => m.Text.Length);
        return chars < 2_000
            ? [.. context.Candidates.OrderByDescending(c => c.Kind == ProviderKind.Local)]   // 안정 정렬 — 같은 Kind 안에선 priority 순서 유지
            : context.Candidates;
    }
}
```

`OnTransition`(선택)은 각 게이트웨이 전환(retry / fallback / exhausted / skipped)마다 호출되는 best-effort 콜백이다. 소비자가 어느 provider로 강등됐는지 UI에 표시(예: resilience 칩)할 수 있다. 콜백이 던지는 예외는 삼켜지며 추론을 절대 깨지 않는다. 미설정 시 동작은 기존과 동일(무보고). 전환의 `ModelId` 는 그 provider 에 보낸 모델 이름(null = 그 provider 의 기본 모델), `Reason` 은 게이트웨이가 읽어 낸 거절 이유(`ProwFailureReason`)다. 끝내 답한 모델은 응답의 `ChatResponse.ModelId` 에 있다.

**fallback 과 모델 이름**: 요청의 `ChatOptions.ModelId` 는 그 요청이 향한 provider(선택기 순서의 첫 후보)의 모델 이름이다. 다른 후보로 fallback 할 때 게이트웨이는 그 이름을 빼고 보낸다 — 다른 provider 는 그 이름을 모르거나(«unknown model») 거절해(«model has no price») fallback 이 성공할 수 없기 때문이다. 그 후보의 클라이언트가 자기 기본 모델로 답한다. 후보가 같은 이름을 서빙하면 `.ServeModels("<provider id>", "…")`(어느 어댑터가 등록한 후보든 — `AddIronHive*` · `AddLMSupplyLocal` 포함; 테넌트 resolver 는 `ProviderRegistration { ServedModels = … }`)로 알리면 이름을 유지한다. 여러 모델을 서빙하는 서버를 이름으로 고르는 경우에는 반드시 알린다 — 알리지 않으면 그 서버로의 fallback 은 그 서버의 기본 모델이 답한다. 모든 후보에 이름을 그대로 보내려면 `opt.FallbackKeepsModelId = true`.

**스트리밍 동등성**: retry·fallback은 `GetResponseAsync`와 `GetStreamingResponseAsync` 양쪽에 동일하게 적용된다. 스트리밍의 복원력 창은 **"첫 `ChatResponseUpdate`가 yield되기 전"** 이다 — 첫 청크 이전에 발생한 실패(예: OpenAI 호환 호출이 첫 `MoveNextAsync`에서 던지는 connection-refused / 404 / model-not-found)는 same-provider retry(Retryable) 또는 next-provider fallback(FallbackEligible)으로 처리된다. 첫 청크가 emit된 뒤의 실패는 provider를 바꾸면 이중 emit이 되므로 그대로 전파된다.

### 단계로 요청하기 — `tier:balanced`

모델 이름은 공급자의 것이라, fallback 하면 게이트웨이가 그 이름을 빼고 보내고 다음 후보의 기본 모델이 답한다(위 «fallback 과 모델 이름»). 응용이 원한 것이 «중간 크기 모델» 이었다면 그 의도가 fallback 에서 사라진다. 모델 대신 **단계**를 요청하면 게이트웨이가 후보마다 그 후보의 모델로 풀어서 보낸다:

```csharp
using IronProw.Core;
using IronProw.IronHive;
using IronProw.TokenMeter;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using TokenMeter;

var services = new ServiceCollection();
services.AddIronProw()
        .AddIronHiveAnthropic(
            id: "anthropic",
            priority: 10,
            modelId: "claude-sonnet-5-5",
            configure: cfg => cfg.ApiKey = Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY")!)
        .AddIronHiveOpenAI(
            id: "openai",
            priority: 5,
            modelId: "gpt-6.1-terra",
            configure: cfg => cfg.ApiKey = Environment.GetEnvironmentVariable("OPENAI_API_KEY")!)
        .AddTokenMeterAliases(o => o.Fallback = TierFallback.None);   // 기본: 단계가 비는 후보는 건너뛴다

await using var provider = services.BuildServiceProvider();
IChatClient chat = provider.GetRequiredService<IChatClient>();

// Anthropic 이 죽어 OpenAI 로 fallback 해도, OpenAI 의 balanced 모델이 답한다
var response = await chat.GetResponseAsync("Hello", new ChatOptions { ModelId = ModelAliases.Tier("balanced") });
```

- 요청의 `ChatOptions.ModelId` 를 `tier:<이름>` 으로 쓰면(`ModelAliases.Tier("balanced")`) 등록된 `IModelAliasResolver` 가 후보마다 보낼 모델을 정한다. `AddTokenMeterAliases()` 는 TokenMeter 카탈로그로 푼다: 단계는 `entry < basic < balanced < advanced < frontier` 이고 **한 공급자 안의 서열**이다(공급자 사이의 동등을 뜻하지 않는다). 계열 이름(`tier:sonnet`)도 받는다.
- 후보가 어느 카탈로그의 모델인지는 `ProviderRegistration.Catalog` 가 말한다. `AddIronHiveOpenAI` · `AddIronHiveAnthropic` · `AddIronHiveGoogleAI` 와 BYO 프리셋(`ByoPreset.Catalog`)이 채우고, LAN · 로컬 후보는 없다 — 그런 후보는 다른 해석기가 답하지 않으면 단계 요청에서 건너뛴다(`ProwTransitionKind.Skipped`, `ProwFailureReason.AliasNotServed`; 호출은 하지 않는다).
- 공급자에 그 단계의 계열이 없으면 이웃 단계로 대신하지 않고 그 후보를 건너뛴다. `TokenMeterAliasOptions.Fallback`(`Lower` / `Higher`)이 가까운 단계를 쓰게 한다. 어느 후보도 풀지 못하면 호출 전에 `InvalidOperationException`.
- `TokenMeterAliasOptions.AvailableModels` 로 후보 계정이 실제 서빙하는 id 목록(예: BYO 프로브가 나열한 것)을 주면 그 안에서 최신을 고른다.
- 보낸 구체 모델은 `ProwTransition.ModelId`, 답한 모델은 `ChatResponse.ModelId` 에 있다.
- 로컬 후보는 `AddLMSupplyAliases()`(`IronProw.LMSupply`)가 푼다: `AddLMSupplyLocal` 로 등록한 후보가 **이미 올려 둔** 모델이 LMSupply 카탈로그에서 그 단계일 때만 답하고, 요청 때문에 모델을 새로 올리지 않는다. 다른 단계의 모델을 올려 둔 후보와 카탈로그에 단계가 없는 모델은 건너뛴다. `LMSupplyAliasOptions.Fallback`(`Lower` / `Higher`)이 가까운 단계를 쓰게 한다. 두 해석기는 함께 등록할 수 있다.
- 해석기가 하나도 등록되지 않으면 `tier:…` 는 평범한 모델 이름이다. LAN 서버처럼 카탈로그가 없는 후보는 `IModelAliasResolver` 를 직접 구현해(운영자가 단계를 서빙 모델 이름에 매긴 표) 등록한다.

### 멀티테넌트 — per-tenant provider resolution

기본 `AddProvider`/`AddLMSupplyLocal` 경로는 **provider 집합이 프로세스 수명 동안 고정**인 소비자(데스크탑 에이전트, 단일 유저)를 위한 것이다. 워크스페이스마다 provider 집합·config·secret이 다른 **멀티테넌트 서버 소비자**는 `AddTenantResolver`로 per-tenant 게이트웨이를 런타임에 build한다.

```csharp
using IronProw.Core;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;

// startup — 단일 테넌트 AddProvider 경로와 병존(무회귀). 게이트웨이당 한 번만 호출한다(두 번째는 InvalidOperationException).
services.AddIronProw()
        .UseFluxGuard()
        .AddTenantResolver((sp, tenant) =>                           // 신규 표면
            sp.GetRequiredService<ProviderService>()                // consumer 구현
              .ResolveRegistrations(tenant));                       // per-workspace 집합 → ProviderRegistration[]

// per-request (요청 스코프에서 resolve)
IChatClient client = scopedSp.GetRequiredService<IIronProwFactory>().ForTenant(workspaceId);
await client.GetResponseAsync(messages, options, ct);                // guarded: select/retry/fallback/guard

// consumer 구현 — 워크스페이스의 provider 집합(요청 미들웨어가 미리 복호화해 둔 secret 을 sync 로 읽는다)
sealed class ProviderService
{
    public IReadOnlyList<ProviderRegistration> ResolveRegistrations(string workspaceId) => [];
}
```

- `ForTenant(tenant)`은 해당 테넌트의 provider 집합으로 `SelectingChatClient`를 재조립한다 — selector/guard/classifier/options는 공유(재사용), **registry만 per-tenant**. tenant 키는 iron-prow에 opaque(resolver가 해석).
- `IIronProwFactory`는 **scoped**로 등록되므로 **요청 스코프에서 resolve**해야 resolver·provider factory가 요청 범위 서비스(예: 복호화된 워크스페이스 secret)를 본다.
- **async는 상류에서**: resolver와 `ProviderRegistration.ClientFactory`는 모두 sync다. 워크스페이스 secret의 async DB 로드·복호화는 consumer의 요청 미들웨어에서 수행해 scoped 서비스에 stash하고, resolver는 그것을 sync로 읽는다. (요청당 async 로드가 필수라면 향후 `ForTenantAsync` 오버로드가 순수 additive로 추가될 수 있다.)
- 반환된 client는 매 요청 build다. **ironhive provider 의 등록은 `IronHiveRegistrations` 팩토리로 만든다**(`OpenAI` · `Anthropic` · `GoogleAI` · `GpuStack` · `OpenAICompatible`, BYO 프리셋은 `ByoPresets.Registration(id, priority, modelId, endpoint)`) — `AddIronHive*` 확장이 시작 시 더하는 것과 같은 `ProviderRegistration`(같은 id · kind · catalog · 클라이언트)이다. 등록은 첫 사용 때 provider 클라이언트(와 그 `HttpClient`)를 한 번 만들어 쥐므로, resolver 가 요청마다 새 등록을 돌려주면 요청마다 연결을 새로 연다 — 같은 키가 이어지는 동안 **같은 등록을 보관**해 돌려주고 키가 바뀔 때 새로 만든다. 실패 판정 리더는 `AddIronHiveFailureReader()` 로 한 번 등록한다(`AddIronHive*` 확장은 스스로 한다).
  ```csharp
  using IronProw.IronHive;

  // 워크스페이스의 키가 바뀔 때까지 같은 등록을 보관한다
  var registrations = new System.Collections.Concurrent.ConcurrentDictionary<string, IReadOnlyList<ProviderRegistration>>();
  services.AddIronProw().AddIronHiveFailureReader()
          .AddTenantResolver((sp, tenant) => registrations.GetOrAdd(tenant, t =>
              [IronHiveRegistrations.Anthropic("claude", 10, "claude-sonnet-5-5", c => c.ApiKey = "key-of-" + t)]));
  // BYO 엔드포인트: ByoPresets.Registration("user-endpoint", 30, "grok-4", endpoint)
  ```
- 단일 테넌트 경로(`AddProvider`/`AddLMSupplyLocal`, singleton `IChatClient`)는 완전 무변경으로 병존한다.

### 반복 퇴화 정지 (0.6.0+, opt-in)

작은 로컬 모델은 같은 단어·구절을 토큰 상한까지 반복하는 퇴화에 빠지곤 한다("concisely concisely concisely …"). `WithDegenerationStop()`은 어떤 `IChatClient`든(게이트웨이 포함) 감싸서, 출력 끝에서 같은 단위(600자까지, 글자 포함)가 4회 이상 잇달아 나오고 그 반복이 모두 합쳐 200자 이상이면 생성을 멈춘다. 그래서 짧은 단어는 여러 번, 긴 문장은 네 번이면 멈추고, 같은 칸이 몇 번 이어지는 표(`| X | X | X | X |`)는 끊지 않는다. 같은 글자 칸이 200자 넘게 이어지는 아주 넓은 표는 끊길 수 있다. Markdown 구조와 구두점 연속(`----`, `| --- |`, `====`, `....`)은 반복으로 보지 않는다. 판정은 좋은 답을 끊지 않는 쪽으로 치우쳐 있다.

```csharp
using IronProw.Core;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;

IChatClient chat = sp.GetRequiredService<IChatClient>().WithDegenerationStop(o => o.MinRepeats = 4);

// ChatClientBuilder 파이프라인에서는(ChatClientBuilder 는 Microsoft.Extensions.AI 패키지에 있다 — IronProw.Core 는 .Abstractions 만 참조):
IChatClient piped = new ChatClientBuilder(inner)
    .Use(c => new DegenerationStopChatClient(c, new DegenerationOptions { MinRepeats = 4 }))
    .Build();
```

`DegenerationOptions` — `MinRepeatedLength`(반복된 글의 최소 전체 길이, 기본 200자) · `MinRepeats`(최소 연속 반복 횟수, 기본 4) · `MaxPeriod`(반복 단위 최대 길이, 기본 600자) · `Window`(검사할 출력 끝 길이, 기본 2,400자 — `MaxPeriod × MinRepeats` 이상이어야 긴 단위까지 본다). 빨리 멈추는 것이 표보다 중요하면 `MinRepeatedLength` 를 줄인다.

멈춤은 조용한 끝이 아니라 **신호**다. 스트리밍의 마지막 업데이트와 비스트리밍 응답의 `FinishReason`이 `DegenerationStopChatClient.FinishReason`("degeneration")이 되고, 반복된 단위는 `AdditionalProperties[DegenerationStopChatClient.RepeatedUnitKey]`에 실린다. 이미 내보낸 텍스트는 그대로 두고, 안쪽 스트림을 버려 생성을 취소한다. 비스트리밍 호출도 안쪽 스트림으로 받아 조기에 멈춘다. 판정만 필요하면 `DegenerationDetector.FindRepeatingUnit(text)`를 쓴다.

예방 쪽은 로컬 경로(`IronProw.LMSupply`)의 샘플러다. `ChatOptions.FrequencyPenalty`/`PresencePenalty`가 전달되고, lm-supply 고유의 `repetition_penalty`(기본 1.1)는 `ChatOptions.AdditionalProperties["repetition_penalty"]`로 준다.

### 응답 캐시 (정확 일치)

반복되는 같은 요청의 추론 비용을 줄이려면 별도 기능 없이 Microsoft.Extensions.AI 의 `DistributedCachingChatClient` 를 게이트웨이 **바깥**에 둔다. 요청(메시지·옵션)이 같으면 제공자를 부르지 않고 캐시된 응답을 돌려주며, 스트리밍 호출은 스트림으로 재생된다. 바깥에 두므로 캐시에 들어가는 응답은 출력 가드를 이미 통과한 것이다(차단된 요청은 예외라 캐시되지 않는다).

```csharp
IChatClient gateway = sp.GetRequiredService<IChatClient>();   // AddIronProw(...).UseFluxGuard() 가 만든 클라이언트
IChatClient cached = new ChatClientBuilder(gateway)
    .UseDistributedCache(distributedCache, c => c.CacheKeyAdditionalValues = [tenantId])   // 테넌트마다 다른 키 공간
    .Build();
```

- **테넌트 경계**: 캐시 키는 요청 내용으로만 만들어지므로, 여러 테넌트·사용자가 한 캐시를 쓰면 `CacheKeyAdditionalValues` 에 그 식별자를 넣는다 — 넣지 않으면 같은 질문의 답이 테넌트 사이에 공유된다.
- 보존 기간·저장소는 `IDistributedCache` 구현(메모리, Redis 등)이 정한다. 캐시에는 프롬프트와 응답 원문이 저장된다는 점을 운영 정책에 반영한다.
- 의미 유사도 캐시(임베딩 거리로 «비슷한» 요청에 답하기)는 제공하지 않는다 — 다른 질문에 같은 답을 돌려줄 위험을 소비자가 판단해야 하는 기능이라 게이트웨이 기본 단계로 두지 않았다.

## Crash-fallback 제한

`LocalSafetyChatClient`(갈래 B)는 `IReadinessProbe`로 로컬 추론 불가를 감지하고, 게이트웨이 `SelectingChatClient`의 provider-level fallback으로 승격한다. **이것은 게이트웨이 수준 fallback(M2-4 범위)이다.**

진짜 하드웨어 수준 fallback(예: ONNX GenAI DirectML → CPU)은 upstream lm-supply의 책임이다.  
lm-supply 0.35.x 기준, ONNX GenAI 생성 경로는 DirectML → CPU 폴백이 없다(임베딩 경로·llama-server 경로는 보유). iron-prow는 이 gap을 *감싸지 않는다* — upstream이 수정되면 iron-prow 변경 없이 이득이 흡수된다.

## 두 갈래 필수 설계

iron-prow는 두 시나리오를 독립적이면서도 조합 가능하게 커버한다:

| 갈래 | 진입점 | 책임 |
|---|---|---|
| **A. Cloud / LAN** | `AddIronHiveOpenAI` · `AddIronHiveAnthropic` · `AddIronHiveGoogleAI` · `AddIronHiveGpuStack` · `AddIronHiveOpenAICompatible` | provider 레지스트리, 우선순위 선택, retry, provider-level fallback, 전환 이벤트(`OnTransition`) |
| **B. local-provider safety** | `AddLMSupplyLocal` | model-ID preflight, readiness gate, length-bounding, crash→fallback |

두 갈래는 따로 쓸 수도, 한 게이트웨이 안에서 조합할 수도 있다.  
`UseFluxGuard()`는 두 갈래 공통 — 관문에서 일괄 적용된다.

> ⚠️ The guard is opt-in. `AddIronProw()` installs a default `NullGuard` that allows all traffic. A gateway without `UseFluxGuard()` (or a custom `UseGuard(...)`) performs NO input/output guardrail checks. Always register a guard in production.

**What the guard inspects, and when.** A blocked input or output throws `GuardException` (`Reason` says why).
- `GetResponseAsync` — the input before the call, the response after it; a blocked response is never returned.
- `GetStreamingResponseAsync` — the input before the call, the aggregated output when the stream ends. Chunks arrive as they are generated, so a blocked output ends the stream with `GuardException` *after* its chunks were yielded: a streaming consumer discards or retracts what it showed when the exception arrives. (0.9.0+; before, streamed output was never inspected.)
- A consumer that stops reading early — `WithDegenerationStop()` around the gateway, which also serves `GetResponseAsync` through the stream — still gets the output inspected, on disposal. (0.9.0+; before, `WithDegenerationStop()` around the gateway turned the output guard off for every call.)

## See also

- [`docs/ADOPTION.md`](./docs/ADOPTION.md) — 자체 배선(provider·resilience·guardrail)을 가진 앱의 이관 가이드

## License

MIT
