# New Master — Unity-independent domain extraction

## Scope

This package is the first server-portable extraction of the existing Unity game rules. It deliberately has no Unity, MonoBehaviour, ScriptableObject, PlayerPrefs, UI, network or database dependency.

Project: `src/NewMaster.Domain/NewMaster.Domain.csproj` (.NET 8).

## Extracted rules

- Spin outcome classification for jackpot, coin pair, energy pair, hammer pair and no reward.
- Saturating coin and energy grants.
- Coin spending with insufficient-funds protection.
- Energy consumption.
- World definitions, validated catalog and reward multiplier with decimal precision and saturating overflow.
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

## Tests

Run locally with .NET 8:

```sh
sh Tools/run_domain_tests.sh
```

The test runner has no external NuGet dependencies and covers reward parity, malformed input, defensive copies and single-snapshot spin input handling, arithmetic overflow, economy bounds, energy consumption, world unlock, catalog integrity and constructor/configuration validation, exact large-integer reward scaling, midpoint-to-even rounding, extreme finite multiplier saturation and strict spin outcome payload invariants (65 test cases).

## Repository integrity follow-up

A repository-wide C# header check was added to `Tools/validate_domain_structure.py`. It detects a literal escaped newline between `using` or `namespace` directives. The check found and the repository was repaired for a malformed header in `Assets/Scripts/Village/VillageDefenseService.cs`; the change only restores the intended line break and does not change game behavior.

This source repair is not a substitute for a Unity Editor compile. Unity Editor compilation and Play Mode validation remain pending.

## Validation boundary

The execution environment used for this repository change did not have the .NET SDK installed. The domain suite is committed and wired into a .NET 8 GitHub Actions workflow, but the latest workflow attempts were terminated before job startup: GitHub reported runner_id=0 and returned no job steps/logs. This is an execution-infrastructure failure, not evidence that the C# tests passed or failed. The domain suite has **not** been executed here. Do not mark the runtime build or test suite as passed until a real .NET 8 run reports success. Unity Editor compilation and Play Mode validation are also still pending.
