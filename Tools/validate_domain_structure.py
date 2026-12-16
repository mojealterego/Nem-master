#!/usr/bin/env python3
"""Dependency-free structural checks for the portable New Master domain package."""

from pathlib import Path
import re
import sys
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parents[1]
DOMAIN = ROOT / "src" / "NewMaster.Domain"
TESTS = ROOT / "tests" / "NewMaster.Domain.Tests"
ERRORS: list[str] = []


def require(condition: bool, message: str) -> None:
    if not condition:
        ERRORS.append(message)


def main() -> int:
    domain_project = DOMAIN / "NewMaster.Domain.csproj"
    test_project = TESTS / "NewMaster.Domain.Tests.csproj"
    test_program = TESTS / "Program.cs"

    for path in (domain_project, test_project, test_program):
        require(path.is_file(), f"Missing required file: {path.relative_to(ROOT)}")

    if domain_project.is_file():
        try:
            root = ET.parse(domain_project).getroot()
            require(root.attrib.get("Sdk") == "Microsoft.NET.Sdk", "Domain project must use Microsoft.NET.Sdk")
            target = root.find("./PropertyGroup/TargetFramework")
            require(target is not None and target.text == "net8.0", "Domain project must target net8.0")
        except ET.ParseError as exc:
            ERRORS.append(f"Invalid domain project XML: {exc}")

    if test_project.is_file():
        try:
            root = ET.parse(test_project).getroot()
            target = root.find("./PropertyGroup/TargetFramework")
            require(target is not None and target.text == "net8.0", "Domain test project must target net8.0")
            refs = root.findall("./ItemGroup/ProjectReference")
            require(any("../../src/NewMaster.Domain/NewMaster.Domain.csproj" == item.attrib.get("Include") for item in refs),
                    "Domain tests must reference the domain project")
        except ET.ParseError as exc:
            ERRORS.append(f"Invalid test project XML: {exc}")

    malformed_header_sample = "using System;\\nusing NewMaster.Core;"
    valid_header_sample = "using System;\nusing NewMaster.Core;"
    require(re.search(r";\\n(?:using|namespace)\b", malformed_header_sample) is not None,
            "C# header scanner must detect a literal backslash-n sequence")
    require(re.search(r";\\n(?:using|namespace)\b", valid_header_sample) is None,
            "C# header scanner must accept a real line break")

    # Catch literal escaped newlines that corrupt C# using/namespace headers.
    # This scans source roots, not generated build output.
    for source_root in (ROOT / "Assets", ROOT / "src", ROOT / "tests"):
        if not source_root.is_dir():
            continue
        for path in source_root.rglob("*.cs"):
            try:
                header = path.read_text(encoding="utf-8")[:512]
            except (OSError, UnicodeDecodeError) as exc:
                ERRORS.append(f"Unable to read C# source header {path.relative_to(ROOT)}: {exc}")
                continue
            if re.search(r";\\n(?:using|namespace)\b", header):
                ERRORS.append(f"Malformed escaped newline in C# header: {path.relative_to(ROOT)}")

    source_files = sorted(DOMAIN.glob("*.cs"))
    require(len(source_files) >= 8, "Expected at least eight extracted domain source files")
    source = "\n".join(path.read_text(encoding="utf-8") for path in source_files)
    require("using UnityEngine" not in source, "Domain layer must not depend on UnityEngine")
    require("var stableSlots = slots.ToArray();" in source,
            "Spin resolution must snapshot its input symbols before validation and classification")
    require("decimal.Round" in source and "OverflowException" in source,
            "World reward scaling must use decimal arithmetic with overflow saturation")
    require("MonoBehaviour" not in source and "ScriptableObject" not in source,
            "Domain layer must not contain Unity runtime types")

    for symbol in ("SpinRules", "SpinService", "EconomyService", "ProgressionService", "WorldCatalog", "PlayerGameState"):
        require(symbol in source, f"Missing extracted domain service/type: {symbol}")

    cases: list[str] = []
    if test_program.is_file():
        test_text = test_program.read_text(encoding="utf-8")
        cases = re.findall(r'^\s*\(".*?", \(\) =>', test_text, flags=re.MULTILINE)
        require(len(cases) >= 86, f"Expected at least 86 domain test cases, found {len(cases)}")
        source_invariants = (
            "MidpointRounding.ToEven",
            "rewardsAreConsistent",
            "MinimumCoinReward",
            "MinimumJackpotReward",
            "MinimumEffectiveSpinReward",
            "GetEffectiveSpinReward",
            "TryExecuteSpin",
            "catalog.Find(state.CurrentWorldId)",
        )
        for invariant in source_invariants:
            require(invariant in source, f"Missing critical domain source invariant: {invariant}")

        test_invariants = (
            "long.MaxValue",
            "int.MaxValue",
            "ArgumentException",
            "TryConsumeEnergy",
            "TryUnlockNextWorld",
            "outcome copies supplied slots",
            "9_007_199_254_740_993L",
            "double.MaxValue",
            "unknown spin outcome type",
            "coin outcome cannot mix reward channels",
            "jackpot outcome enforces minimum reward",
            "null outcome slots are rejected",
            "blank outcome symbol is rejected",
            "null world catalog source is rejected",
            "null world entry is rejected",
            "spin resolution snapshots source symbols once",
            "effective spin reward enforces gameplay floor for zero base reward",
            "effective spin reward enforces gameplay floor after multiplier scaling",
            "effective spin reward preserves scaled value above gameplay floor",
            "spin service consumes energy and grants coin reward",
            "spin service applies jackpot reward",
            "spin service applies energy reward after consuming spin energy",
            "spin service applies village progress",
            "spin service consumes energy when no reward is resolved",
            "spin service leaves state unchanged when energy is unavailable",
            "spin service validates symbols before consuming energy",
            "spin service validates energy reward before consuming energy",
            "spin service saturates coin grant without overflow",
            "spin service saturates village progress without overflow",
            "spin service selects the authoritative world for the player's current world",
            "spin service does not consume energy when the current world is missing",
            "spin service rejects null catalog before consuming energy",
            "spin service uses authoritative world energy reward configuration",
            "spin service resolves authoritative world reward configuration",
            "spin service rejects null world before consuming energy",
            "spin service saturates energy grant without overflow",
        )
        for invariant in test_invariants:
            require(invariant in test_text, f"Missing critical domain test invariant: {invariant}")

    gitignore = ROOT / ".gitignore"
    if gitignore.is_file():
        rules = gitignore.read_text(encoding="utf-8")
        require("!src/**/*.csproj" in rules and "!tests/**/*.csproj" in rules,
                "The portable .NET project files must be unignored")

    if ERRORS:
        print("DOMAIN STRUCTURE VALIDATION FAILED")
        for error in ERRORS:
            print(f"- {error}")
        return 1

    print(f"DOMAIN STRUCTURE VALIDATION PASSED ({len(source_files)} source files, {len(cases)} test cases)")
    print("Note: this is a structural check, not a C# compilation or runtime test.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
