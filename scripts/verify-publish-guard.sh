#!/usr/bin/env bash
# Packs the library, references the package from a throwaway web app and checks that the publish
# guard does its job: a Release publish fails, a Debug publish and an opted-in Release publish pass.
set -euo pipefail

root="$(cd "$(dirname "$0")/.." && pwd)"
work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT

version="0.0.0-guard.$(date +%s)"
dotnet pack "$root/src/Jiper.AspNetCore.Authentication.Fake" -c Release -o "$work/feed" -p:Version="$version" --nologo -v quiet

mkdir -p "$work/app"
cat > "$work/app/GuardApp.csproj" <<XML
<Project Sdk="Microsoft.NET.Sdk.Web">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <RestorePackagesPath>$work/packages</RestorePackagesPath>
    <RestoreSources>$work/feed;https://api.nuget.org/v3/index.json</RestoreSources>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Jiper.AspNetCore.Authentication.Fake" Version="$version" />
  </ItemGroup>
</Project>
XML
echo 'var app = WebApplication.CreateBuilder(args).Build(); app.Run();' > "$work/app/Program.cs"
# keep the throwaway app clear of this repository's Directory.*.props and global.json
echo '<Project />' > "$work/Directory.Build.props"
echo '<Project><PropertyGroup><ManagePackageVersionsCentrally>false</ManagePackageVersionsCentrally></PropertyGroup></Project>' > "$work/Directory.Packages.props"

publish() { dotnet publish "$work/app" -o "$work/out" --nologo -v quiet "$@" > "$work/publish.log" 2>&1; }

if publish -c Release; then
  echo "FAIL: a Release publish went through"; exit 1
fi
grep -q JIPERFAKE001 "$work/publish.log" || { cat "$work/publish.log"; echo "FAIL: the Release publish failed for another reason"; exit 1; }
echo "ok: a Release publish is refused"

publish -c Debug || { cat "$work/publish.log"; echo "FAIL: a Debug publish was refused"; exit 1; }
echo "ok: a Debug publish goes through"

publish -c Release -p:AllowFakeAuthenticationInRelease=true || { cat "$work/publish.log"; echo "FAIL: an opted-in Release publish was refused"; exit 1; }
echo "ok: an opted-in Release publish goes through"
