#!/usr/bin/env sh
set -eu
dotnet run --configuration Release --project tests/NewMaster.Domain.Tests/NewMaster.Domain.Tests.csproj
