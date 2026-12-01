# XAML Behaviors

One shared C# source tree, `src\BehaviorsSDKManaged\Microsoft.Xaml.Interactivity.Shared`, is compiled by three projects that all emit `Microsoft.Xaml.Interactivity.dll`:

- `Microsoft.Xaml.Interactivity`: legacy (non-SDK) `uap10.0` csproj. Ships in `Microsoft.Xaml.Behaviors.Uwp.Managed` under `lib\uap10.0`, next to `Microsoft.Xaml.Interactivity.DesignTools` (net48, VS designer metadata) under `lib\uap10.0\Design`.
- `Microsoft.Xaml.Interactivity.Uwp`: SDK-style, modern .NET with `UseUwp`. Also ships in `Microsoft.Xaml.Behaviors.Uwp.Managed`.
- `Microsoft.Xaml.Interactivity.WinUI`: SDK-style, Windows App SDK. Ships as `Microsoft.Xaml.Behaviors.WinUI.Managed`.

## Shared source

- Files are listed by hand in `Microsoft.Xaml.Interactivity.Shared.projitems`. A file that is not listed is silently compiled by no project.
- Public types stay in namespace `Microsoft.Xaml.Interactivity` whatever their folder (`Core`, `Media`), because XAML and designer metadata resolve those names. Don't introduce folder-based namespaces.
- `Microsoft.Xaml.Interactivity.DesignTools` registers public types and properties by string name (`MetadataTableProvider*.cs`). Adding, renaming or removing public members still compiles but leaves designer metadata out of date, so update it too.
- Branch with `WinUI` (Windows App SDK vs UWP namespaces), `NET8_0_OR_GREATER` (modern projects vs legacy) and `MODERN_WINDOWS_UWP` (Uwp project only). All three projects define `WINDOWS_UWP` and `NETFX_CORE`, so never use those to tell UWP from WinUI.
- The legacy target compiles against the old UWP API surface. Newer BCL APIs (`ArgumentNullException.ThrowIfNull`) and C# features that need runtime types (`init`, `required`) break only that build, which `dotnet build` never compiles.
- The modern projects are `IsAotCompatible` and compile warning-free. Don't silence new trim/AOT diagnostics (`NoWarn`, `SuppressMessage`). Follow the existing guarded annotations (`DataBindingHelper`), and mark a type `[RequiresUnreferencedCode]` only when it really is trim-unsafe. Those attributes live under `#if NET8_0_OR_GREATER` because the legacy target lacks them.
- `CsWinRTAotWarningLevel` is 3, so casts to projected WinRT runtime classes (`as FrameworkElement`) raise CsWinRT1034. Add `[DynamicWindowsRuntimeCast(typeof(T))]` (namespace `WinRT`, once per cast type) on the containing method or accessor, and guard both the attribute and `using WinRT;` with `#if NET8_0_OR_GREATER`. `dotnet format analyzers --diagnostics CsWinRT1034` applies the fix, but its output is unguarded.
- Strings: edit only `Microsoft.Xaml.Interactivity\Resources\en-us\Strings.resw`. The other locale `.resw` files and `MultilingualResources\*.xlf` belong to the Multilingual App Toolkit flow, don't hand-edit them. All three runtime csprojs list `.resw` files explicitly (`PRIResource`), and the legacy one also lists `.xlf` files (`XliffResource`), so a new locale needs entries there.

## Building

- `dotnet build` works only for the Uwp and WinUI csprojs (on the `.sln` it fails on the legacy projects). Run it from `src\BehaviorsSDKManaged`, for example `dotnet build Microsoft.Xaml.Interactivity.WinUI\Microsoft.Xaml.Interactivity.WinUI.csproj -c Release`. `dotnet` looks for `global.json` from the current directory only, so running from the repo root silently uses a different SDK. Don't move `global.json`.
- The solution needs Visual Studio MSBuild with the UWP tools, which is not on PATH. From a normal shell: `$msbuild = & "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe" -latest -products * -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\MSBuild.exe' | Select-Object -First 1`, then `& $msbuild -restore src\BehaviorsSDKManaged\BehaviorsSDKManaged.sln /p:Configuration=Release`. This is the only build that compiles all three variants, so shared code changes are verified only once it passes.
- In deep checkouts (agent worktrees) the solution build can fail with path-too-long errors (`out\` plus package paths). Build from a copy at a short path (for example `C:\xb`) that includes your current edits. Don't shorten `OutputPath`/`IntermediateOutputPath` or rename folders to fit.
- Expected in a Release solution build: the Multilingual App Toolkit warning on the legacy project (toolkit not installed) and the `APPX4001`/`ILTransform` (.NET Native) warnings on `ManagedUnitTests`. The shipped projects' C# compilation is warning-free.
- Don't add a root `nuget.config`: `azure-pipelines\nuget.config` points at an internal feed and is kept out of the root on purpose so external clones restore normally. To use another feed locally, pass an untracked file with `/p:RestoreConfigFile=<absolute path>` and never commit feed changes.
- CI builds `ManagedUnitTests` (UWP MSTest app, legacy project only) but runs no tests. The sample (`samples\CS\XAMLBehaviorsSample.sln`) references the legacy project and is not in `BehaviorsSDKManaged.sln`, it is built by a separate CI job, so build it too when public API changes.

## Packaging, versions, signing

- Output paths include `$(SolutionName)`, which is only set when building the `.sln`. The nuspecs in `scripts\` hardcode that layout (`out\BehaviorsSDKManaged\...`, `out\uwp\BehaviorsSDKManaged\...`, `out\WinUI\BehaviorsSDKManaged\...`, all `AnyCPU\Release`). A project-only build writes to `out\Uwp\bin\...` or `out\WinUI\bin\...`, which pack ignores.
- So `/t:pack` on the Uwp or WinUI csproj (as CI does) packs whatever the last Release solution build left in `out\`, not what the pack step compiled. Rebuild the solution first or you ship stale binaries. If pack can't find files, build the solution. Don't repoint nuspec paths, `OutputPath` or `SolutionName`.
- `<NuspecFile>` replaces automatic nuspec generation, so any TFM, package or framework reference change in the Uwp or WinUI csproj must be mirrored by hand in `scripts\*.nuspec`. A stale nuspec still builds and packs.
- A release bumps `PackageVersion` in `src\BehaviorsSDKManaged\Version\NuGetPackageVersion.props` (also the modern assembly versions) and `AssemblyFileVersion`/`AssemblyInformationalVersion` in `Version\Version.cs` (legacy project and DesignTools). Leave `AssemblyVersion` in `Version.cs` at 3.0.0.0 as 3.0.1 and 3.0.2 did, unless asked.
- Shipped assemblies are unsigned locally on purpose. Only `SignType=real` (official pipeline) enables delay signing with `key\FinalPublicKey.snk`, which MicroBuild completes. Don't enable `SignAssembly` for them or touch `key\` (`ManagedUnitTests` signs with its own key for `InternalsVisibleTo`).
- `azure-pipelines\build.yml` is the official signed release. `.github\workflows\managed-build.yml` builds, packs and builds the sample. Its actions are pinned to full commit SHAs with a version comment (Dependabot updates them), keep that format.

## Version pins (don't "tidy")

- Keep the `.0` revision in Windows target frameworks. `.1` makes the SDK reference the CsWinRT 3.0 preview (`Microsoft.Windows.SDK.NET.Ref.CsWinRT3.Xaml`, NETSDK1229), which conflicts with the pinned `Microsoft.Windows.CsWinRT` 2.3.1 and `WindowsSdkPackageVersion`.
- WinUI targets platform 17763 on purpose (lowered in #234) while Uwp targets a newer SDK. Don't align them.
- Don't bump the .NET TFM, `WindowsSdkPackageVersion`, CsWinRT or the Windows App SDK to get past an unrelated error.
- Keep `WebView2EnableCsWinRTProjectionExcludeCoreRef` and `WebView2LoaderPreference` in the WinUI csproj. WebView2 still flows in through `Microsoft.WindowsAppSDK.WinUI`, and they were added to fix the packed `.pri` (`b99a769`). Removing them builds cleanly, so a regression would not show up in the build.
