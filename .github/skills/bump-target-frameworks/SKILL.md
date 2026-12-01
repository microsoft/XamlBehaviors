---
name: bump-target-frameworks
description: Use when changing the .NET SDK, the .NET target framework (for example net10.0 to net11.0), the Windows SDK platform version, CsWinRT, or the Windows App SDK version in XamlBehaviors. These values are duplicated across csproj, nuspec, global.json, CI and .vsconfig, and a missed copy still builds and packs.
---

# Bumping .NET, Windows SDK, CsWinRT or Windows App SDK

A successful build does not validate the hand-written nuspecs: a stale one still packs, into the wrong `lib\` folder or with the wrong dependency. Touch every item for the kind of bump you are doing. Paths are repo-relative.

## .NET SDK
- `src\BehaviorsSDKManaged\global.json` `sdk.version`.
- On a major version change, also `dotnet-version` (and step names) in both jobs of `.github\workflows\managed-build.yml` and `UseDotNet` `version` (and `displayName`) in `azure-pipelines\build.yml`. Both pipelines build through Visual Studio MSBuild, so also check the runner image (`runs-on` / `pool`) and NuGet version (`setup-nuget` / `NuGetToolInstaller`) support the new SDK (the .NET 10 bump had to change them).

## .NET target framework (`netX.0-windows...`)
- `TargetFramework` in the Uwp and WinUI csprojs.
- Both nuspecs in `scripts\`: `lib\netX...` `target=` folders, `<dependencies>` group names and (Uwp) the `<frameworkReferences>` group name. Don't find-and-replace blindly: the Uwp nuspec writes the group names without the trailing `.0` (`net10.0-windows10.0.26100`) and the `lib\` folders with it.
- The .NET SDK items above if the current SDK cannot build the new TFM.
- Leave the `NET8_0_OR_GREATER` guards alone. They mean "modern", not ".NET 8".

## Windows SDK platform version (Uwp variant)
- Uwp csproj: `TargetFramework` uses `10.0.<build>.0` (keep `.0`). `WindowsSdkPackageVersion` is `10.0.<build>.<revision>` and the revision (not `.0`) must be a published `Microsoft.Windows.SDK.NET.Ref` version.
- `TargetPlatformVersion` in `src\BehaviorsSDKManaged\Microsoft.Xaml.Interactivity\Microsoft.Xaml.Interactivity.csproj`, `src\BehaviorsSDKManaged\ManagedUnitTests\ManagedUnitTests.csproj` and `samples\CS\XAMLBehaviorsSample\XAMLBehaviorsSample.csproj`.
- Uwp nuspec `lib` folders and group names.
- `.vsconfig`: the `Microsoft.VisualStudio.Component.Windows11SDK.<build>` component.
- Don't change `TargetPlatformMinVersion` or the WinUI project's 17763 platform unless asked. Those are compatibility floors for consumers.

## CsWinRT
- `Microsoft.Windows.CsWinRT` is referenced in both the Uwp and WinUI csprojs.
- Moving to CsWinRT 3 (`.1` TFMs) is a migration, not part of a version bump.

## Windows App SDK
- `Microsoft.WindowsAppSDK.WinUI` in the WinUI csproj and the `<dependency>` in `scripts\Microsoft.Xaml.Behaviors.WinUI.Managed.nuspec` are two copies of one value.

## Verify
1. Release build of `BehaviorsSDKManaged.sln`, then `/t:pack` on both csprojs, as described in `.github\copilot-instructions.md`. Also build `samples\CS\XAMLBehaviorsSample.sln` if the sample csproj changed.
2. Open each `.nupkg` in `out\NuGetPackages\` (they are zips) and check the `lib\` folder names, dependency groups and framework references. NuGet drops the trailing `.0` in group names inside the packed nuspec, that is normal.
3. The Uwp and WinUI projects should still build with 0 warnings.
