# New Master — Unity-independent domain extraction

## Scope

This package is the first server-portable extraction of the existing Unity game rules. It deliberately has no Unity, MonoBehaviour, ScriptableObject, PlayerPrefs, UI, network or database dependency.

Project: `src/NewMaster.Domain/NewMaster.Domain.csproj` (.NET 8).

## Extracted rules

- Spin outcome classification for jackpot, coin pair, energy pair, hammer pair and no reward.
- Atomic in-memory spin execution: validate and resolve before mutation, consume one energy, then apply the resolved reward to coins, energy or village progression.
- Saturating coin and energy grants.
- Coin spending with insufficient-funds protection.
- Energy consumption.
- World definitions, validated catalog, raw reward scaling with decimal precision and saturating overflow, and an effective spin base reward that preserves Unity's 100-coin gameplay floor.
- Next-world unlock, exact cost deduction and village-level reset.

The original Unity implementation remains intact. This domain package is the intended server-side source of truth for the Telegram game API. Unity code is not yet wired to this package; that integration is intentionally deferred until an explicit compatibility adapter can be tested in the Unity Editor.

## Compatibility notes

The spin reward rules preserve the existing `Assets/Scripts/Core/SpinRules.cs` behavior for valid game inputs:
- Three identical symbols: jackpot, max(1,000, base reward × 5), saturating at Int64.MaxValue.
- First two symbols are Coin: max(250, base reward) coins.
- First two symbols are Energy: max(1, configured energy reward) energy.
- First two symbols are Hammer: one village level.
- Otherwise: no reward.

The extracted domain adds boundary validation for malformed slot arrays, empty symbols and negative energy reward configuration. Valid existing gameplay outcomes remain unchanged.

### Numerical compatibility boundary

- Unity's `WorldRuleService` clamps a runtime multiplier below `0.1`; the extracted `WorldDefinition` rejects a multiplier below `0.1`, as well as NaN and infinity. Unity's serialized asset field is annotated with `[Min(0.1f)]`, but server-side data import must still validate this invariant explicitly.
- Unity scales a `long` reward through `double`; the extracted domain uses `decimal` multiplication and midpoint-to-even rounding to preserve integer precision above `2^53`. This intentionally hardens extreme numeric inputs and is not claimed to be bit-for-bit equivalent for malformed configuration or extreme floating-point edge cases.
- `GetScaledSpinReward()` returns the raw scaled value. `GetEffectiveSpinReward()` applies the same minimum base reward of 100 coins that `GameEngine.SpinRoutine()` applies before calling `SpinRules.Resolve()`. Server spin orchestration must use the effective method for a resolved world, not the raw scaling method.
- Before replacing the Unity implementation in a live save migration, run balance/catalog parity checks against every shipped world asset and explicitly resolve any multiplier below the domain minimum.

### Scope boundary for this roadmap item

NM-TG-03 extracts the deterministic foundation required for core spins, economy, world reward scaling and world unlock. Village construction/defense, raids/counter-attacks and collections are tracked under NM-TG-08; guild/social and LiveOps rules are tracked under NM-TG-09. Those later modules are not claimed as extracted by this package.


## Tests

Run locally with .NET 8:

```sh
sh Tools/run_domain_tests.sh
```

The test runner has no external NuGet dependencies and covers reward parity, malformed input, defensive copies and single-snapshot spin input handling, arithmetic overflow, economy bounds, energy consumption, world unlock, catalog integrity and constructor/configuration validation, exact large-integer reward scaling, midpoint-to-even rounding, effective base-reward floor parity with the Unity game engine, extreme finite multiplier saturation and strict spin outcome payload invariants and atomic spin state transitions (80 test cases).

## Repository integrity follow-up

A repository-wide C# header check was added to `Tools/validate_domain_structure.py`. It detects a literal escaped newline between `using` or `namespace` directives. The check found and the repository was repaired for a malformed header in `Assets/Scripts/Village/VillageDefenseService.cs`; the change only restores the intended line break and does not change game behavior.

This source repair is not a substitute for a Unity Editor compile. Unity Editor compilation and Play Mode validation remain pending.

## Validation boundary

A minimal control workflow was added at `.github/workflows/runner-allocation-probe.yml`. It requests only `ubuntu-latest`, runs one `echo` command, performs no checkout and installs no tooling. Its first run on 2026-12-13:
- Run: `49057430479`
- Job: `150900817104`
- Result: failure after approximately two seconds, `runner_id=0`, empty runner name, zero steps and no job logs.

The probe was expanded to all three standard hosted operating systems. Run `49057741235` on 2026-12-13 produced:
- `ubuntu-latest`: job `150901811726`, runner_id `0`, zero steps.
- `windows-latest`: job `150901811594`, runner_id `0`, zero steps.
- `macos-latest`: job `150901811797`, runner_id `0`, zero steps.

This control reproduces the same pre-run failure without .NET, Unity, repository checkout or third-party actions. Together with failed `ubuntu-latest` jobs in Repository Validation and Android Build, it establishes that the current blocker is hosted-runner allocation or account/repository Actions policy, not the domain test command. The specific policy or infrastructure cause is not available in the exposed API response.
At the time of this check, GitHub Status reported Actions as operational and no incident for 2026-12-13. GitHub documents standard hosted runners as free and unlimited for public repositories. These observations make a public-repository minute quota or a declared platform incident unlikely explanations, but do not rule out an account/repository Actions policy restriction or an unreported provisioning fault.

Owner-side follow-up required to restore CI:
1. Open repository **Settings → Actions → General** and confirm hosted GitHub Actions are permitted for the repository.
2. Open each probe run's **Summary / Annotations** for the pre-job rejection message.
3. If policy settings are correct and no useful annotation is present, contact GitHub Support with the runner-probe run `49057741235` and jobs `150901811594`, `150901811726`, `150901811797`, plus domain run `49057621693` / job `150901431156`.

GitHub's current documentation adds one important account-level check: if the UI explicitly reports that Actions is disabled for this repository or user, changing the repository's action allow-list may not restore it; GitHub directs the owner to Support for review. The repository connector used for this work cannot inspect account/repository Actions settings or run annotations, so the exact policy remains unverified. See [GitHub Actions repository settings](https://docs.github.com/en/repositories/managing-your-repositorys-settings-and-features/enabling-features-for-your-repository/managing-github-actions-settings-for-a-repository).

At the latest check, GitHub Status showed Actions as operational and did not list an active Actions incident. This does not rule out an account- or repository-specific restriction.

References: https://www.githubstatus.com/ ; https://docs.github.com/en/actions/concepts/billing-and-usage


The repository is public. GitHub documents standard GitHub-hosted runner usage in public repositories as free; therefore private-repository included-minute exhaustion is not a sufficient explanation for these failures. The exact pre-run rejection reason remains unverified because the available GitHub API connection does not expose the job annotation payload.

Affected attempts observed on 2026-12-12:
- Domain Validation: `49029053582`, job `150808414620`, runner label `ubuntu-slim`.
- Repository Validation: `49029154033`, job `150808736970`, runner label `ubuntu-latest`.
- Android Build: `49029154077`, job `150808737284`, runner label `ubuntu-latest`.

All three failed with `runner_id=0`, empty runner name and zero steps. Do not infer a C# or workflow-step failure from these results. The latest repository metadata confirms the workflow remains `active`, repository visibility is `public`, and the connected owner has admin permission. This rules out a disabled workflow file and a missing repository admin permission, but it does not expose account-level hosted-runner policy or GitHub-controlled account restrictions. The repository owner must inspect **Settings → Actions → General** and run Summary/Annotations; GitHub's documentation says that an explicit account/repository disabled-state message requires contacting GitHub Support.

The execution environment used for this repository change did not have the .NET SDK installed. The domain suite is committed and wired into a .NET 8 GitHub Actions workflow, but the latest workflow attempts were terminated before job startup: GitHub reported runner_id=0 and returned no job steps/logs. This is an execution-infrastructure failure, not evidence that the C# tests passed or failed. The domain suite has **not** been executed here. Do not mark the runtime build or test suite as passed until a real .NET 8 run reports success. Unity Editor compilation and Play Mode validation are also still pending.

## Validation update — 2026-12-13

- Added `WorldDefinition.GetEffectiveSpinReward()` to preserve the minimum 100-coin base spin reward applied by `GameEngine.SpinRoutine()`. `GetScaledSpinReward()` remains available for the raw multiplier result.
- Added `SpinService.TryExecuteSpin()` as the deterministic in-memory domain transition: resolve and validate first, consume exactly one energy, then apply coin, energy or village-progress outcomes. Invalid input is rejected before mutation; insufficient energy returns `false` without changing the state.
- Added regression coverage for all spin outcomes, authoritative world coin/energy configuration, unavailable energy, invalid slot/config inputs, and coin/energy/village overflow boundaries. The dependency-free harness now contains **83 test cases**; the structural validator requires at least 83 and checks all critical spin-service test labels.
- Rechecked the .NET project files: both target .NET 8, both enable nullable analysis and treat warnings as errors, and the test console project references the domain library. The test script runs the structural validator before `dotnet run --configuration Release`.
- Confirmed repository metadata: repository is public, the active branch is `main`, the connected GitHub account has admin permission, and the Domain Validation workflow is `active`.
- Latest domain workflow after adding the catalog-driven overload and 83rd regression case: run `49097496425`, job `151027769749`, tied to validation commit `9e0ab26551d6c96e8b592fde381a633695fd0a63`. The full Actions jobs endpoint reports label `ubuntu-slim`, `runner_id=0`, empty `runner_name`, and `steps=[]`; the job lasted approximately three seconds. The logs endpoint returns an empty body. The API connection does not expose check-run annotations. A cross-platform runner probe previously failed before execution on `ubuntu-latest`, `windows-latest` and `macos-latest` as well.
- The current working environment has no .NET SDK, C# compiler, Mono, MSBuild or Unity Editor and has no mounted repository checkout. Therefore neither the validator script nor C# tests could be executed locally. No C# runtime test, Unity Editor compile or Play Mode run is claimed.

**NM-TG-03 remains implemented but not accepted as complete.** The remaining acceptance gates are an actual .NET 8 Release build with all 80 tests passing and Unity Editor compile/EditMode/PlayMode compatibility validation. Hosted-runner startup must first be restored, or a .NET 8 and Unity Editor environment must be made available.

## Spin execution boundary

`SpinService.TryExecuteSpin()` is the domain-level state transition for a single spin. The preferred overload accepts a server-loaded `WorldDefinition` and obtains its effective spin reward and energy configuration itself. The lower-level overload accepts explicit values for deterministic tests and internal use. The in-memory method is not a persistence transaction; the Telegram API layer must wrap the corresponding persistent command in a database transaction with idempotency and concurrency control during NM-TG-06/07. Slot values must come from a server-controlled RNG and reward parameters must come from the authoritative server world catalog; never accept either from an untrusted Mini App client.
