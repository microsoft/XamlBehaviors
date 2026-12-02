# XAML Behaviors

One shared C# source tree, `src\BehaviorsSDKManaged\Microsoft.Xaml.Interactivity.Shared`, is compiled by three projects that all emit `Microsoft.Xaml.Interactivity.dll`:

- `Microsoft.Xaml.Interactivity`: legacy (non-SDK) `uap10.0` csproj. Ships in `Microsoft.Xaml.Behaviors.Uwp.Managed` under `lib\uap10.0`, next to `Microsoft.Xaml.Interactivity.DesignTools` (net48, VS designer metadata) under `lib\uap10.0\Design`.
- `Microsoft.Xaml.Interactivity.Uwp`: SDK-style, modern .NET with `UseUwp`. Multi-targets CsWinRT 2.x and 3.0 (see the matrix). Also ships in `Microsoft.Xaml.Behaviors.Uwp.Managed`.
- `Microsoft.Xaml.Interactivity.WinUI`: SDK-style, Windows App SDK. Ships as `Microsoft.Xaml.Behaviors.WinUI.Managed`. CsWinRT 2.x only for now.

## CsWinRT variants

CsWinRT 2.x and 3.0 projections are binary incompatible, so every modern project builds one assembly per supported variant and one package carries all of them. The revision of the Windows version in the TFM selects the variant (`.0` is CsWinRT 2.x, `.1` is CsWinRT 3.0), and NuGet picks the nearest `lib\<tfm>` asset per consumer. Everything else that depends on the variant (CsWinRT and Windows SDK package versions) lives in `src\BehaviorsSDKManaged\CsWinRT.props`, which the SDK-style csprojs import right after their TFMs. `UseCsWinRT3` is true in the `.1` inner build.

| Project | CsWinRT | TFM | Build output | Asset in the package |
|---|---|---|---|---|
| `Microsoft.Xaml.Interactivity` (legacy) | built-in WinRT | `uap10.0` | `out\BehaviorsSDKManaged\bin\AnyCPU\Release` | `Uwp.Managed` `lib\uap10.0` |
| `Microsoft.Xaml.Interactivity.Uwp` | 2.3.1, SDK `.87` | `net10.0-windows10.0.26100.0` | `Microsoft.Xaml.Interactivity.Uwp\bin\Release\<tfm>` | `Uwp.Managed` `lib\net10.0-windows10.0.26100.0` |
| `Microsoft.Xaml.Interactivity.Uwp` | 3.0 preview, SDK `.88-preview` | `net10.0-windows10.0.26100.1` | `Microsoft.Xaml.Interactivity.Uwp\bin\Release\<tfm>` | `Uwp.Managed` `lib\net10.0-windows10.0.26100.1` |
| `Microsoft.Xaml.Interactivity.WinUI` | 2.3.1, SDK `.87` | `net10.0-windows10.0.17763.0` | `Microsoft.Xaml.Interactivity.WinUI\bin\Release\<tfm>` | `WinUI.Managed` `lib\net10.0-windows10.0.17763.0` |
| `Microsoft.Xaml.Interactivity.WinUI` | 3.0 (not supported yet) | `net10.0-windows10.0.17763.1` | `Microsoft.Xaml.Interactivity.WinUI\bin\Release\<tfm>` | `WinUI.Managed` `lib\net10.0-windows10.0.17763.1` |

Adding the WinUI CsWinRT 3.0 row is the same recipe the Uwp project follows:

- csproj: replace `<TargetFramework>` with `<TargetFrameworks>` listing both TFMs (leaving the singular property in place keeps the project single-target without any error), and give the Windows App SDK `PackageReference` a per-variant version (conditioned on `UseCsWinRT3`, it needs a build made for CsWinRT 3.0). `NETSDK1229` is already handled in `CsWinRT.props` through `MSBuildWarningsAsMessages`, not `NoWarn`, because the per-platform groups overwrite `NoWarn`. Don't set output paths, the SDK appends the TFM so each variant gets its own folder.
- nuspec: add the `lib\<tfm>.1` files (from `bin\Release\net10.0-windows10.0.17763.1`), a dependency group with the CsWinRT 3.0 compatible Windows App SDK version, and any framework reference groups.
- CI needs no change: the solution build compiles both variants and the existing `/t:pack /p:NoBuild=true` steps pack them.
- Before releasing, restore a throwaway consumer for each TFM against the produced `.nupkg` and check `project.assets.json` for the picked `lib` asset.

## Shared source

- Files are listed by hand in `Microsoft.Xaml.Interactivity.Shared.projitems`. A file that is not listed is silently compiled by no project.
- Public types stay in namespace `Microsoft.Xaml.Interactivity` whatever their folder (`Core`, `Media`), because XAML and designer metadata resolve those names. Don't introduce folder-based namespaces.
- `Microsoft.Xaml.Interactivity.DesignTools` registers public types and properties by string name (`MetadataTableProvider*.cs`). Adding, renaming or removing public members still compiles but leaves designer metadata out of date, so update it too.
- Branch with `WinUI` (Windows App SDK vs UWP namespaces), `NET8_0_OR_GREATER` (modern projects vs legacy) and `MODERN_WINDOWS_UWP` (Uwp project only). All three projects define `WINDOWS_UWP` and `NETFX_CORE`, so never use those to tell UWP from WinUI. The .NET SDK also defines `CSWINRT3_0` in the `.1` TFMs. No shared source needs it today, since the CsWinRT 3.0 projection is source compatible, so only add `#if CSWINRT3_0` for a real API difference (for example `TypedEventHandler`, `Span<T>` array parameters).
- The legacy target compiles against the old UWP API surface. Newer BCL APIs (`ArgumentNullException.ThrowIfNull`) and C# features that need runtime types (`init`, `required`) break only that build, which `dotnet build` never compiles.
- The modern projects are `IsAotCompatible` and compile warning-free. Don't silence new trim/AOT diagnostics (`NoWarn`, `SuppressMessage`). Follow the existing guarded annotations (`DataBindingHelper`), and mark a type `[RequiresUnreferencedCode]` only when it really is trim-unsafe. Those attributes live under `#if NET8_0_OR_GREATER` because the legacy target lacks them.
- `CsWinRTAotWarningLevel` is 3, so casts to projected WinRT runtime classes (`as FrameworkElement`) raise CsWinRT1034 in CsWinRT 2.x. Add `[DynamicWindowsRuntimeCast(typeof(T))]` (namespace `WinRT`, once per cast type) on the containing method or accessor, and guard both the attribute and `using WinRT;` with `#if NET8_0_OR_GREATER`. `dotnet format analyzers --diagnostics CsWinRT1034` applies the fix, but its output is unguarded. CsWinRT 3.0 removed the attribute and needs no annotation, so `CsWinRT.props` sets `CsWinRTGenerateVersion2PolyfillAttributes` there, which makes the CsWinRT package generate a no-op stand-in. Don't add your own.
- Strings: edit only `Microsoft.Xaml.Interactivity\Resources\en-us\Strings.resw`. The other locale `.resw` files and `MultilingualResources\*.xlf` belong to the Multilingual App Toolkit flow, don't hand-edit them. All three runtime csprojs list `.resw` files explicitly (`PRIResource`), and the legacy one also lists `.xlf` files (`XliffResource`), so a new locale needs entries there.

## Building

- `dotnet build` works only for the Uwp and WinUI csprojs (on the `.sln` it fails on the legacy projects). Run it from `src\BehaviorsSDKManaged`, for example `dotnet build Microsoft.Xaml.Interactivity.WinUI\Microsoft.Xaml.Interactivity.WinUI.csproj -c Release`. `dotnet` looks for `global.json` from the current directory only, so running from the repo root silently uses a different SDK. Don't move `global.json`. Multi-targeted projects build every variant, add `-f net10.0-windows10.0.26100.1` to build only one.
- The solution needs Visual Studio MSBuild with the UWP tools, which is not on PATH. From a normal shell: `$msbuild = & "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe" -latest -products * -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\MSBuild.exe' | Select-Object -First 1`, then `& $msbuild -restore src\BehaviorsSDKManaged\BehaviorsSDKManaged.sln /p:Configuration=Release`. This is the only build that compiles all three variants, so shared code changes are verified only once it passes.
- In deep checkouts (agent worktrees) the solution build can fail with path-too-long errors (`out\` plus package paths). Build from a copy at a short path (for example `C:\xb`) that includes your current edits. Don't shorten the legacy projects' `OutputPath`/`IntermediateOutputPath` or rename folders to fit.
- Expected in a Release solution build: the Multilingual App Toolkit warning on the legacy project (toolkit not installed) and the `APPX4001`/`ILTransform` (.NET Native) warnings on `ManagedUnitTests`. The shipped projects' C# compilation is warning-free.
- Don't add a root `nuget.config`: `azure-pipelines\nuget.config` points at an internal feed and is kept out of the root on purpose so external clones restore normally. To use another feed locally, pass an untracked file with `/p:RestoreConfigFile=<absolute path>` and never commit feed changes.
- CI builds `ManagedUnitTests` (UWP MSTest app, legacy project only) but runs no tests. The sample (`samples\CS\XAMLBehaviorsSample.sln`) references the legacy project and is not in `BehaviorsSDKManaged.sln`, it is built by a separate CI job, so build it too when public API changes.

## Packaging, versions, signing

- Output paths of the legacy and DesignTools projects include `$(SolutionName)`, which is only set when building the `.sln`, and the nuspecs hardcode that layout (`out\BehaviorsSDKManaged\bin\AnyCPU\Release\...`). The SDK-style Uwp and WinUI projects use the SDK default `bin\<Configuration>\<tfm>` under their project folder, which the nuspecs reference directly (for example `src\BehaviorsSDKManaged\Microsoft.Xaml.Interactivity.Uwp\bin\Release\net10.0-windows10.0.26100.1`). Don't add custom `OutputPath`, `IntermediateOutputPath` or `DocumentationFile` to them.
- `/t:pack` on the Uwp or WinUI csproj packs the existing build output. CI passes `/p:NoBuild=true` so the package holds exactly the binaries the solution build compiled and signed, so build the solution first (the legacy and DesignTools assets only come from it) and pass `/p:NoBuild=true` yourself too. Don't repoint nuspec paths or `SolutionName`.
- `<NuspecFile>` replaces automatic nuspec generation, so any TFM, package or framework reference change in the Uwp or WinUI csproj must be mirrored by hand in `scripts\*.nuspec`. A stale nuspec still builds and packs. The nuspec `lib\<tfm>`, dependency group and framework reference group TFMs must match the csproj ones. The CsWinRT 3.0 group references `Microsoft.Windows.SDK.NET.Ref.CsWinRT3.Xaml` where the 2.x one references `Microsoft.Windows.SDK.NET.Ref.Xaml`. After packing, open the `.nupkg` and check the `lib\` folders.
- A release bumps `PackageVersion` in `src\BehaviorsSDKManaged\Version\NuGetPackageVersion.props` (also the modern assembly versions) and `AssemblyFileVersion`/`AssemblyInformationalVersion` in `Version\Version.cs` (legacy project and DesignTools). Leave `AssemblyVersion` in `Version.cs` at 3.0.0.0 as 3.0.1 and 3.0.2 did, unless asked.
- Shipped assemblies are unsigned locally on purpose. Only `SignType=real` (official pipeline) enables delay signing with `key\FinalPublicKey.snk`, which MicroBuild completes. Don't enable `SignAssembly` for them or touch `key\` (`ManagedUnitTests` signs with its own key for `InternalsVisibleTo`).
- `azure-pipelines\build.yml` is the official signed release. `.github\workflows\managed-build.yml` builds, packs and builds the sample. Its actions are pinned to full commit SHAs with a version comment (Dependabot updates them), keep that format.

## Version pins (don't "tidy")

- Keep the pairing of Windows TFM revision, CsWinRT and Windows SDK package versions from `CsWinRT.props`: `.0` goes with `Microsoft.Windows.CsWinRT` 2.3.1 and `WindowsSdkPackageVersion` revision 87, `.1` goes with CsWinRT 3.0 (`3.0.0-preview.261104.1`) and revision `88-preview`. Mixing them breaks the build (NETSDK1229 is the SDK's CsWinRT 3.0 preview notice, kept out of the warnings on purpose for the `.1` variant only). Don't edit versions in the csprojs or nuspecs. The revision selects the variant, so never change it on an existing TFM. The `.1` asset binds to the preview `WinRT.Runtime` 3.0.0.0 and nothing in the build flags that in a stable `PackageVersion`, so decide on a prerelease version before releasing it.
- WinUI targets platform 17763 on purpose (lowered in #234) while Uwp targets a newer SDK. Don't align them.
- Don't bump the .NET TFM, `WindowsSdkPackageVersion`, CsWinRT or the Windows App SDK to get past an unrelated error.
- Keep `WebView2EnableCsWinRTProjectionExcludeCoreRef` and `WebView2LoaderPreference` in the WinUI csproj. WebView2 still flows in through `Microsoft.WindowsAppSDK.WinUI`, and they were added to fix the packed `.pri` (`b99a769`). Removing them builds cleanly, so a regression would not show up in the build.
