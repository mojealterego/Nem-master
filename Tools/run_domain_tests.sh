#!/usr/bin/env sh
set -eu
python3 Tools/validate_domain_structure.py
dotnet run --configuration Release --project tests/NewMaster.Domain.Tests/NewMaster.Domain.Tests.csproj
