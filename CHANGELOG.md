## [Unreleased]

### Changed

- Removed the unused `System.Memory` and `FSharp.Android.Resource` versions from the central package catalog.

### Fixed

- Fixed an `ArgumentOutOfRangeException` when a widget collection attribute was removed from an existing control between renders.
- Fix `View.map` on a `View.lazy'` widget throwing `Memo widget cannot have extra attributes`. With nested `View.lazy'` widgets (a lazy view returning another lazy widget), a `View.map` around them that would fail or silently lose another mapping now throws an error explaining that it is unsupported; `View.map` inside the innermost lazy view keeps working.
- Fixed `ViewRef` raising `Detached` when no control was attached, such as on a repeated `Unset`.
- Fixed thread-safety and lifecycle issues in components and the runner (#1481): `ComponentContext` is now synchronized; disposing during an `update` no longer starts subscriptions afterwards; messages dispatched before `Start` are processed after `init`; and an unhandled synchronous command failure is no longer passed to `ExceptionHandler` twice.
- Fixed a race where messages dispatched concurrently from several threads (for example by `Cmd.OfAsync` or timer subscriptions) could run `update` in parallel or be left unprocessed, including messages still queued after a handled exception in `update`.
- Fixed components using `Context.EnvironmentObject` staying subscribed to the previous object after it was replaced in the environment, so changes to the new object did not re-render them.
- Fixed package READMEs: corrected the `Fabulous.Aavalonia` typo in `open` snippets, pointed sample links at this repository instead of the retired one, completed the ColorPicker description, fixed the `colums` typo in the TreeDataGrid snippet, and removed a broken image from the MediaElement README.
 
### Changed
- Made attribute sorting stop early, so widgets whose attributes are already in order are sorted in linear rather than quadratic time.

## [10.0.7] - 2026-12-26
 
### Fixed
 
- Fixed GitHub Actions workflow permission declarations to address code scanning alerts (#1436, #1437).
- Added a temporary workaround for the .NET 10.0.16 iOS simulator code-signing issue that causes CI builds to fail (dotnet/runtime#139072, #1438, #1439).
- Removed the unneeded `Microsoft.Maui.Controls.Compatibility` package reference from the MAUI samples, tests, and blank template (#1441).
- Changed the MAUI workload from Tizen to Android in CI (#1442).
- Fixed the indentation of the MAUI workload installation step in the MAUI template verification workflow (#1443).
- Fixed release version validation rejecting 11.0.x versions, and added a CI check covering both release lines (#1447).
- Added missing test coverage for the `Cmd` combinators (#1448).
- Corrected the `DispatchThrottle` exception-handling documentation (#1449).
- Removed a duplicate changelog version validation step from the pull request workflow (#1451).
- Updated the release workflow to select the .NET SDK by release major version and reject versions that do not match their branch, added a dry-run option, and enabled CI and release triggers for the `net11` branch (#1452).
- Added UIKit scene lifecycle support (a `SceneDelegate` and `UIApplicationSceneManifest`) for iOS and Mac Catalyst to the MAUI blank template and HelloWorld sample, and updated the template's default `Microsoft.Maui.Controls` version to 10.0.110 (#1461).
- Avoided allocations on every message in subscription diffing when a program has no subscriptions (#1465).
- Fixed `EnvironmentContext.Set` logging the key as the format string, which garbled the debug message and threw `FormatException` for keys containing braces (#1469).
- Fixed component state holding `None` or `null` being treated as uninitialised, which reverted it to its default and could cause a stack overflow when re-rendering with a `None` or `null` default. Initialising `Context.State` also no longer triggers an extra render, and setting state on a disposed component is now ignored instead of throwing (#1468).
 
### Changed
- Revised the changelog with recent fixes and workarounds (#1440).
- Added the missing changelog entries for #1441 and #1442 (#1445).
- Added the missing changelog entries for #1447, #1448, #1449, #1451 and #1452 (#1454).
- Updated `Microsoft.NET.Test.Sdk` from 18.10.1 to 18.13.0, and `Microsoft.Extensions.Configuration`, `DependencyInjection`, `Logging` and `Logging.Abstractions` from 10.0.11 to 10.0.16 (#1456).
- Changed the `Cmd` tests to construct the disposable `ScheduledCallback` with `new` (#1459).
- Added the missing changelog entries for #1454, #1456, #1459 and #1461 (#1463).
- Removed duplicate entries from the `[Unreleased]` changelog section (#1464).
- Audited the last seven days of merged pull requests and added the missing changelog entries and PR references (#1467).

## [10.0.6] - 2026-12-06

### Fixed

- Fix `GroupedListView` crashing with an `InvalidCastException` on Android when MAUI's ListView adapter probes the group header template with a regular item (#1429, #1432)

## [10.0.5] - 2026-11-22

### Fixed

- Fix messages dispatched during runner start (init command, subscription start) staying queued until the next dispatch (#1422)
  
## [10.0.4] - 2026-10-12

### Added
- Add unit tests for `Reconciler.update`, covering that it forwards exactly one diff to `IViewNode.ApplyDiff`, correctly reports scalar-attribute added/unchanged/changed cases, and handles a missing previous widget and an attribute-less widget pair (Repo Assist, #1341).
- Add unit tests covering `WidgetDiff.ScalarChanges` diffing (Added/Removed/Updated cases, empty prev/next, and the `SkipRepeatingScalars` duplicate-key behavior) (Repo Assist, #1311).
- Add unit tests for `WidgetDiff.EnvironmentChanges`, covering empty prev/next, all-Added/all-Removed cases, `Updated` on differing values, no-op on identical values, disjoint key sets, and the `SkipRepeatingScalars` duplicate-key dedup behavior (Repo Assist, #1312).
- Add unit tests for `WidgetDiff.WidgetChanges`, covering Added/Removed/Updated/ReplacedBy cases, empty prev/next, no-op on identical widgets, `canReuseView` true/false branching, and disjoint attribute sets (Repo Assist, #1316).
- Add unit tests for `WidgetDiff.WidgetCollectionChanges` and `WidgetDiff.WidgetCollectionItemChanges` diffing, covering attribute-level added/removed/updated collection attributes and item-level insert/replace/update/remove behavior for collections of differing lengths (Repo Assist, #1332).

### Changed

- Simplify `Cmd.map`'s closure composition to avoid allocating an extra intermediate function per effect on every call (Repo Assist, #1357).
- Implement `CollectionBuilder.YieldFrom` using `MutStackArray1.addMut` directly (addressing a `TODO` left in the code), avoiding the intermediate `Seq.map`/`Seq.toArray` allocations previously used to compile a sequence of widgets (Repo Assist, #1357).
- Revise the Windows development instructions in the MAUI tutorial and get-started guide, the MAUI/Avalonia tutorials and get-started guides, and the migration guide, and update the website index page and header.
- Change the MAUI template (`Fabulous.MauiControls.Templates`) to generate an unpackaged Windows project by default: `NewApp.fsproj` now sets `WindowsPackageType=None` with the FS0226 workaround (`WindowsAppSdkUndockedRegFreeWinRTInitialize=false`), and `Properties/launchSettings.json` uses the `Project` command instead of `MsixPackage`. F5 debugging in Visual Studio and `dotnet run` now work on Windows without manual edits. This only affects projects created with this template version or later; projects generated earlier keep their current setup and can be converted by hand as described in the MAUI tutorial. To use MSIX packaging in a new project, set `WindowsPackageType=MSIX` and use `MsixPackage` in `launchSettings.json` (#1408, #1409).
- Update the MAUI tutorial for the unpackaged Windows default: keep the manual conversion steps for projects created before 10.0.4, fix the "Why not packaged (MSIX)?" anchor links, and document how to switch back to a packaged build (#1410).
- Update the `FSharp.Maui.WinUICompat` README to reflect that the Fabulous MAUI template now generates an unpackaged Windows project by default, while the stock MAUI template and earlier Fabulous templates still use `MsixPackage` (#1412).
- Change the MAUI samples to build as unpackaged Windows applications, matching the updated MAUI template: each sample's `.fsproj` now sets `WindowsPackageType=None` with the FS0226 workaround, and `Properties/launchSettings.json` uses the `Project` command instead of `MsixPackage` (Repo Assist, #1411, #1413).

### Fixed

- Correct the `Cmd` module migration section in `docs/guides/migration.md` (Repo Assist, #1391).

## [10.0.3] - 2026-09-30

### Fixed

- Fix the Avalonia templates and samples failing to build for Android: raise the Android `SupportedOSPlatformVersion` from 21 to 23.0 (required by `androidx.lifecycle.runtime`) and align the templates' Avalonia package versions to 12.1.2 (Repo Assist, #1363).

### Changed

- Remove the redundant `open Fabulous` self-import in `IViewNode.fs`, `WidgetDefinitions.fs`, `WidgetDiff.fs`, and `Reconciler.fs` (a no-op since each file is already declared in the `Fabulous` namespace) (Repo Assist).
- Revise the Visual Studio debugging instructions for Windows and the unpackaged app setup in the MAUI tutorial (#1359, #1361, #1362).

## [10.0.2] - 2026-09-27

### Added

- Add unit tests for `StackArray3`'s `add`, `get`, `find`, and `combine` operations, covering the `Few`/`Many` representation transitions and error paths that previously had no test coverage (Repo Assist, #1270).
- Document the historical `Cmd` module breaking changes between Fabulous 2.4.x and 10.0.1 (removed `Cmd.ofSub`/`Cmd.dispatch`, the `Cmd.OfAsync`/`Cmd.OfTask` relocations, and the two-continuation `either` signature) in `docs/guides/migration.md` (#1336, #1337, #1338, #1339).

### Changed

- Bump the `Microsoft.NET.Test.Sdk` version from `18.9.0` to `18.10.0` in `Directory.Packages.props` (Repo Assist).
- Bump `BenchmarkDotNet` from `0.14.0` to `0.15.8` and `Microsoft.NET.Test.Sdk` from `18.10.0` to `18.10.1` in `Directory.Packages.props` (Repo Assist).
- Revert the `FSharp.Core` package version floor bump from `10.1.401` back to `10.0.100` in `Directory.Packages.props`, after CI (#1351, #1354) confirmed it triggers a `NullReferenceException` in Apple's `ILStrip` post-processing tool when building the `net10.0-ios` sample target, keeping the `Microsoft.NET.Test.Sdk`/`BenchmarkDotNet` bumps intact (Repo Assist, #1355).
- Suppress the 60 `FS0044` deprecation warnings from MAUI's own `[Obsolete]` attributes on `SwitchCell`/`EntryCell`/`Page.IsBusy`/`SafeArea` by adding `#nowarn "44"` to `Views/Cells/_Cell.fs`, `EntryCell.fs`, `SwitchCell.fs`, `Views/Pages/_Page.fs`, `ContentPage.fs`, and `Views/Layouts/_Layout.fs`, ahead of the 10.0.2 release (Repo Assist, #1344).
- Update `.github/RELEASE_CHECKLIST.md`'s deprecation-warning triage section to record that the 60 `FS0044` warnings are now suppressed via `#nowarn "44"` (#1344), so the `Build and test` job no longer reports them (Repo Assist).
- Replace the immutable `Set`-based subscription-diffing in `Sub.Internal.diff`/`Sub.Internal.NewSubs.calculate` with a mutable `HashSet`, avoiding repeated O(log n) tree-node allocations on every `Program` update cycle (Repo Assist, #1202).
- Optimize `StackArray3.combine` to avoid an intermediate array allocation when merging a `Few`-cased value with a `Many`-cased array, writing directly into the final result array instead of allocating via `toArray`/`Array.append` (Repo Assist, #1234).
- Bump the `Avalonia` package version from `12.1.1` to `12.1.2` in `Directory.Build.props` (Repo Assist, #1317).
- Bump the `fabulous-avalonia` template's default `Avalonia`/`Avalonia.Desktop`/`Avalonia.Android`/`Avalonia.iOS`/`Avalonia.Themes.Fluent` package versions from `11.3.0` to `12.1.1` in `templates/avalonia/**/.template.config/template.json` (@kant2002, #1321).
- Document that the `fabulous-avalonia` single-project template's `net10.0-android`/`net10.0-ios` target frameworks require the `android`/`ios` .NET workloads, and document the previously-unlisted desktop-only `fabulous-avalonia-desktop` template as a workload-free alternative, in the Avalonia tutorial, get-started guide, and templates README (Repo Assist, #1319, #1326).
- Add Windows-from-Visual-Studio debugging guidance (Solution Platform selector, MSIX-packaged vs. unpackaged apps) to the MAUI tutorial and get-started guide (#1306, #1307, #1308, #1309, #1310, #1334, #1335).
- Fix formatting and clarify instructions in the Avalonia get-started guide and tutorial (#1329, #1330, #1331).
- Replace the dead Discord "Contact us" link with a mailto link in the website header (#1313).

### Fixed

- Route exceptions thrown by the leading-edge `emit` call in `DispatchThrottle.Dispatch` to `onError`, matching the error handling already used by the timer callback and `FlushAsync`, so a throwing dispatch handler no longer crashes the caller's dispatch thread (Repo Assist, #1303).

## [10.0.1] - 2026-09-07

### Added

- Document how to build, run, and debug the generated MAUI template's `net10.0-windows10.0.19041.0` target in the MAUI tutorial (#1171).

### Changed

- Fix the MAUI get-started documentation to reference `net10.0-android` / `net10.0-ios` instead of the retired `net7.0-android` / `net7.0-ios` TFMs (Repo Assist, #1174).
- Document the triage of the 60 `FS0044` deprecation warnings from the MAUI Release build in `.github/RELEASE_CHECKLIST.md`; none of the flagged `EntryCell`, `SwitchCell`, `Page.IsBusy`, or per-edge safe-area APIs have been removed from the supported MAUI 10 baseline (#1148).
- Mark the excluded, Xamarin-era legacy documentation trees under `docs/advanced`, `docs/basics`, and `docs/samples-and-tutorials` with an unmistakable legacy content notice (Repo Assist).
- Require an entry in `CHANGELOG.md` for every pull request, documented in `AGENTS.md` (Repo Assist).
- Replace retired docs.fabulous.dev links across `docs/` with the current documentation site at https://fabulous-dev.github.io/Fabulous/ (Repo Assist, #1207).
- Pin `actions/github-script` to a commit SHA (v9.0.0) in `pr-artifacts.yml` for supply-chain safety (#1301, #1300).

### Fixed

- Default the `fabulous-mauicontrols` template's Windows target to `RuntimeIdentifier=win-x64` / `Platform=x64` (when not already set by the caller) so `dotnet publish` for `net10.0-windows10.0.19041.0` no longer fails with `error: Packaged .NET applications with an app host exe cannot be ProcessorArchitecture neutral`, and document the workaround in the deployment guide (Repo Assist, #1286).
- Regenerate `docs/api/source-inventory.md` via `eng/monorepo/generate-api-reference.py` so the Build website CI check passes again (Repo Assist, #1283).
- Rename `website/themes/fabulous.dev-theme` to `website/themes/fabulous-theme` and update the SCSS `@import` paths in `website/assets/sass/root*.scss` accordingly, matching `theme = 'fabulous-theme'` already set in `website/config.toml` (Repo Assist, #1264).
- Fix `StackArray3.sortInPlace` using the wrong key (`v1` instead of `v2`) for the third element when sorting a 3-element `StackArray3`, which could produce an incorrectly ordered result (Repo Assist, #1170).
- Fix NU1605 package downgrade warnings when building a new project from the MAUI template by aligning the template's default `Microsoft.Maui.Controls`/`Microsoft.Maui.Controls.Compatibility` version with Fabulous.MauiControls's minimum required version (#1171).
- Bump the `fabulous-avalonia` template's default `FSharp.Core` package version from the stale 8.0.301 to 10.0.100, matching the `fabulous-mauicontrols` template (#1179).
- Update the website home page's "Choose your own adventure" section to link to the current MAUI and Avalonia get-started docs instead of the archived Fabulous.MauiControls, Fabulous.XamarinForms, and Fabulous.Avalonia repositories, and remove the outdated paid/commercial support section (Repo Assist, #1166).

## [10.0.0] - 2026-08-24

### Added
- Consolidate the Fabulous core, Avalonia, .NET MAUI, extensions, templates, tests, documentation, and engineering into one repository.
- Add thread-safe throttled dispatch APIs and the `onReceive` component modifier ([#1130](https://github.com/fabulous-dev/Fabulous/pull/1130)).
- Add route-based .NET MAUI navigation stacks ([#1123](https://github.com/fabulous-dev/Fabulous/pull/1123)).
- Add Fabulous 10 architecture, migration, deployment, licensing, glossary, tutorial, and generated API-reference documentation ([#1127](https://github.com/fabulous-dev/Fabulous/pull/1127), [#1135](https://github.com/fabulous-dev/Fabulous/pull/1135)).
- Add release-candidate validation for packages, symbols, SourceLink, public APIs, samples, templates, clean consumers, screenshots, and native application launch ([#1126](https://github.com/fabulous-dev/Fabulous/pull/1126), [#1129](https://github.com/fabulous-dev/Fabulous/pull/1129), [#1131](https://github.com/fabulous-dev/Fabulous/pull/1131)).
- Add repository automation for issue triage and maintenance assistance ([#1146](https://github.com/fabulous-dev/Fabulous/pull/1146)).

### Changed
- Rename the core project and assembly from `Fabulous` to `Fabulous.Core`. The NuGet package ID and F# namespaces remain `Fabulous`.
- Build and publish all Fabulous packages and templates from one solution and release workflow.
- Unify all Fabulous package versions on the `10.0.x` release line.
- Target .NET 10 across the core, Avalonia, MAUI, samples, templates, and CI ([#1128](https://github.com/fabulous-dev/Fabulous/pull/1128)).
- Upgrade the Avalonia backend to Avalonia 12 and the MAUI backend to MAUI 10 ([#1124](https://github.com/fabulous-dev/Fabulous/pull/1124), [#1132](https://github.com/fabulous-dev/Fabulous/pull/1132)).
- Expand CI to build all Avalonia desktop samples, exercise native MAUI targets, instantiate all Avalonia template variants, and capture Gallery screenshots.
- Publish the website, authored documentation, and generated API reference together on GitHub Pages.
- Improve CI concurrency, dependency caching, sharding, artifact discovery, runtime readiness checks, and pull-request execution time ([#1133](https://github.com/fabulous-dev/Fabulous/pull/1133), [#1134](https://github.com/fabulous-dev/Fabulous/pull/1134), [#1139](https://github.com/fabulous-dev/Fabulous/pull/1139)).
- Update the contribution guide for agent-assisted development, maintainer review, and repository validation ([#1153](https://github.com/fabulous-dev/Fabulous/pull/1153)).
- Update Windows compatibility and sample APIs for .NET 10 and current MAUI behavior.
- Remove the obsolete MAUI `MenuItem.accelerator` modifier; use `MenuFlyoutItem.keyboardAccelerators` instead.

### Fixed
- Release publishing now starts only for changelog changes, waits for the matching successful CI run, and no longer requests approval for ordinary builds.
- Make MAUI virtualized collection updates safe when templates and source collections change ([#1125](https://github.com/fabulous-dev/Fabulous/pull/1125)).
- Fix Android, Apple, and Windows package discovery, deployment, startup, and runtime smoke validation ([#1131](https://github.com/fabulous-dev/Fabulous/pull/1131), [#1134](https://github.com/fabulous-dev/Fabulous/pull/1134), [#1138](https://github.com/fabulous-dev/Fabulous/pull/1138)).
- Fix Avalonia screenshot readiness and Gallery overview capture ([#1140](https://github.com/fabulous-dev/Fabulous/pull/1140)).
- Fix .NET 10 sample and template restore, packaging, runtime identifiers, platform architecture, and generated resources.
- Fix MAUI deprecation warnings, WinUI sample executable discovery, and website community links ([#1136](https://github.com/fabulous-dev/Fabulous/pull/1136), [#1137](https://github.com/fabulous-dev/Fabulous/pull/1137), [#1138](https://github.com/fabulous-dev/Fabulous/pull/1138)).
- Correct the published MAUI and Avalonia deployment commands for .NET 10.

## [3.0.0-pre23] - 2025-06-05

### Changed
- Ensure old widgets are disposed when replaced by new ones by @TimLariviere in https://github.com/fabulous-dev/Fabulous/pull/1105

## [3.0.0-pre22] - 2025-05-18

### Changed
- Optimize `Array.fs` by @kerams in https://github.com/fabulous-dev/Fabulous/pull/1103
- Use `task` CE for task commands by @kerams in https://github.com/fabulous-dev/Fabulous/pull/1104

## [3.0.0-pre21] - 2025-04-07

### Added
- Add YieldFrom to CollectionBuilder by @kerams in https://github.com/fabulous-dev/Fabulous/pull/1098

## [3.0.0-pre20] - 2025-02-28

### Changed
- Optimize diffing by @kerams in https://github.com/fabulous-dev/Fabulous/pull/1097
- Target net8 to fix `AttributeTargets` incompatibilities. by @edgarfgp in https://github.com/fabulous-dev/Fabulous/pull/1101

## [3.0.0-pre19] - 2025-01-16

### Changed
- Avoid memory allocation while writing logs in EnvironmentContext by @TimLariviere

## [3.0.0-pre18] - 2025-01-16

### Changed
- Improve memory usage by @kerams (https://github.com/fabulous-dev/Fabulous/pull/1095)

## [3.0.0-pre17] - 2024-12-15

### Changed
- Remove `match struct` by @kerams
- Refactor `EnumerationMode` by @kerams

## [3.0.0-pre16] - 2024-11-22

### Changed
- Small optimization when building for AOT by @TimLariviere

### Removed
- Removed `SingleChildBuilder` due to its big impact on AOT compilation compared to the low benefits on development experience by @TimLariviere

## [3.0.0-pre15] - 2024-11-21

### Added
- Unwrap EnvironmentAttributeKey for logging by @TimLariviere

## [3.0.0-pre14] - 2024-11-21

### Added
- Unwrap EnvironmentAttributeKey for logging by @TimLariviere

## [3.0.0-pre13] - 2024-11-21

### Added
- Add IDisposable to EnvironmentObject by @TimLariviere

## [3.0.0-pre12] - 2024-11-20

### Added
- Add support for multiple environment modifiers on the same widget by @TimLariviere

## [3.0.0-pre11] - 2024-11-16

### Changed
- Replaced printfn statements with Logger.Log(Debug)

## [3.0.0-pre10] - 2024-11-14

### Changed
- Moved attribute definition functions specific to Mvu/Component into dedicated modules by @TimLariviere

## [3.0.0-pre9] - 2024-11-08

### Fixed
- Fixed an issue where using Cmd in init would not refresh the view by @TimLariviere

## [3.0.0-pre8] - 2024-11-07

### Changed
- Replaced custom MvuComponentBuilder with a Mvu binding by @TimLariviere

### Fixed
- Fixed an invalid cast exception when using a null or unit model with MVU in Component by @TimLariviere

## [3.0.0-pre7] - 2024-09-28

### Fixed
- Fixed an issue where a modifier applied on a Component itself would not be applied correctly

## [3.0.0-pre6] - 2024-09-24

### Changed
- Add equality constraint on 'msg to prevent confusion with new non-MVU modifiers by @TimLariviere https://github.com/fabulous-dev/Fabulous/pull/1084

## [3.0.0-pre5] - 2024-05-17

### Added
- Add new `CollectionBuilder` constructor using an `AttributesBundle` by @edgarfgp in https://github.com/fabulous-dev/Fabulous/pull/1081

## [3.0.0-pre4] - 2024-04-19

### Added
- Add `defineEventNoDispatch` by @edgarfgp in https://github.com/fabulous-dev/Fabulous/pull/1077

### Fixed
- Fix ScalarAttributes data key lookup by @edgarfgp in https://github.com/fabulous-dev/Fabulous/pull/1076
- Fix bindings + 1 to increment the key when using a Binding by @edgarfgp in https://github.com/fabulous-dev/Fabulous/pull/1078

## [3.0.0-pre3] - 2024-04-12

### Changed
- Find the component data key in the attribute keys (https://github.com/fabulous-dev/Fabulous/pull/1075)

## [3.0.0-pre2] - 2024-03-025

### Added
- Add support for Binding in Components (https://github.com/fabulous-dev/Fabulous/pull/1074)

## [3.0.0-pre1] - 2024-03-01

### Changed
- Bump version te 2.5.0-pre11 to 3.0.0-pre1

## [2.5.0-pre11] - 2024-02-19

### Fixed
- Recreate component on arg change by @TimLariviere (https://github.com/fabulous-dev/Fabulous/pull/1069)

## [2.5.0-pre10] - 2024-02-19

### Fixed
- Lock access to fn in Cmd.debounce to avoid null crash by @TimLariviere (https://github.com/fabulous-dev/Fabulous/pull/1068)

## [2.5.0-pre9] - 2024-02-12

### Fixed
- Improve handling of messages after Runner gets disposed

## [2.5.0-pre8] - 2024-01-30

### Changed
- Dispose properly ViewNode and Component when Widget is removed from tree by @TimLariviere (https://github.com/fabulous-dev/Fabulous/pull/1066)

## [2.5.0-pre7] - 2024-01-30

### Added
- Add SyncAction by @edgarfgp (https://github.com/fabulous-dev/Fabulous/pull/1064)

## [2.5.0-pre6] - 2024-01-29

### Added
- Add Cmd.debounce to issue a message if no other message has been issued within the specified timeout by @TimLariviere (https://github.com/fabulous-dev/Fabulous/pull/1062)

## [2.5.0-pre5] - 2024-01-20

### Added
- Add support for Component in frameworks requiring AttachView (like Fabulous.Avalonia) by @TimLariviere (https://github.com/fabulous-dev/Fabulous/pull/1059)

## [2.5.0-pre4] - 2024-01-18

### Changed
- Couple of changes and fixes to the new Component API by @TimLariviere (https://github.com/fabulous-dev/Fabulous/pull/1057)

## [2.5.0-pre3] - 2024-01-16

### Changed
- Consolidation of the new Component API and the existing ViewAdapter by @TimLariviere (https://github.com/fabulous-dev/Fabulous/pull/1056)

## [2.5.0-pre2] - 2023-11-22

### Changed
- Couple of changes to the new Component API

## [2.5.0-pre1] - 2023-11-22

### Added
- Add new Component API by @TimLariviere (https://github.com/fabulous-dev/Fabulous/pull/1051)

## [2.4.1] - 2024-01-29

### Added
- Add Cmd.debounce to issue a message if no other message has been issued within the specified timeout by @TimLariviere (https://github.com/fabulous-dev/Fabulous/pull/1062)

## [2.4.0] - 2023-08-07

### Changed
- Remove ambiguity when declaring event attributes by using MsgValue instead of obj by @TimLariviere (https://github.com/fabulous-dev/Fabulous/pull/1047)

## [2.3.2] - 2023-06-01

### Changed
- view function now runs only on the UI thread by @TimLariviere (https://github.com/fabulous-dev/Fabulous/pull/1043)

## [2.3.1] - 2023-05-22

### Fixed
- Fix an issue in `MutStackArray1.combineMut` that could result in a crash by @TimLariviere (https://github.com/fabulous-dev/Fabulous/pull/1042)

## [2.3.0] - 2023-03-17

### Added
- Add support for float32 properties by @kevkov (https://github.com/fabulous-dev/Fabulous/pull/1041)

## [2.2.1] - 2023-02-01

### Fixed
- Fix a NullReferenceException when applying `View.map` to a view using `Unit` Msg type by @TimLariviere (https://github.com/fabulous-dev/Fabulous/pull/1037)

## [2.2.0] - 2023-01-24

### Added
- Enable ViewAdapter to attach to an existing view (https://github.com/fabulous-dev/Fabulous/pull/1026)
- Support for adding modifiers before the body of a CollectionBuilder (https://github.com/fabulous-dev/Fabulous/pull/1035)

## [2.2.0-preview.1] - 2022-11-17

### Added
- Enable ViewAdapter to attach to an existing view (https://github.com/fabulous-dev/Fabulous/pull/1026)

## [2.1.1] - 2023-01-14

### Changed
- Fabulous.XamarinForms & Fabulous.MauiControls have been moved been out of the Fabulous repository. Find them in their own repositories: [https://github.com/fabulous-dev/Fabulous.XamarinForms](https://github.com/fabulous-dev/Fabulous.XamarinForms) / [https://github.com/fabulous-dev/Fabulous.MauiControls](https://github.com/fabulous-dev/Fabulous.MauiControls)

[10.0.3]: https://github.com/fabulous-dev/Fabulous/releases/tag/10.0.3
[10.0.2]: https://github.com/fabulous-dev/Fabulous/releases/tag/10.0.2
[10.0.1]: https://github.com/fabulous-dev/Fabulous/releases/tag/10.0.1
[10.0.0]: https://github.com/fabulous-dev/Fabulous/releases/tag/10.0.0
[unreleased]: https://github.com/fabulous-dev/Fabulous/compare/10.0.3...HEAD
[3.0.0-pre23]: https://github.com/fabulous-dev/Fabulous/releases/tag/3.0.0-pre23
[3.0.0-pre22]: https://github.com/fabulous-dev/Fabulous/releases/tag/3.0.0-pre22
[3.0.0-pre21]: https://github.com/fabulous-dev/Fabulous/releases/tag/3.0.0-pre21
[3.0.0-pre20]: https://github.com/fabulous-dev/Fabulous/releases/tag/3.0.0-pre20
[3.0.0-pre19]: https://github.com/fabulous-dev/Fabulous/releases/tag/3.0.0-pre19
[3.0.0-pre18]: https://github.com/fabulous-dev/Fabulous/releases/tag/3.0.0-pre18
[3.0.0-pre17]: https://github.com/fabulous-dev/Fabulous/releases/tag/3.0.0-pre17
[3.0.0-pre16]: https://github.com/fabulous-dev/Fabulous/releases/tag/3.0.0-pre16
[3.0.0-pre15]: https://github.com/fabulous-dev/Fabulous/releases/tag/3.0.0-pre15
[3.0.0-pre14]: https://github.com/fabulous-dev/Fabulous/releases/tag/3.0.0-pre14
[3.0.0-pre13]: https://github.com/fabulous-dev/Fabulous/releases/tag/3.0.0-pre13
[3.0.0-pre12]: https://github.com/fabulous-dev/Fabulous/releases/tag/3.0.0-pre12
[3.0.0-pre11]: https://github.com/fabulous-dev/Fabulous/releases/tag/3.0.0-pre11
[3.0.0-pre10]: https://github.com/fabulous-dev/Fabulous/releases/tag/3.0.0-pre10
[3.0.0-pre9]: https://github.com/fabulous-dev/Fabulous/releases/tag/3.0.0-pre9
[3.0.0-pre8]: https://github.com/fabulous-dev/Fabulous/releases/tag/3.0.0-pre8
[3.0.0-pre7]: https://github.com/fabulous-dev/Fabulous/releases/tag/3.0.0-pre7
[3.0.0-pre6]: https://github.com/fabulous-dev/Fabulous/releases/tag/3.0.0-pre6
[3.0.0-pre5]: https://github.com/fabulous-dev/Fabulous/releases/tag/3.0.0-pre5
[3.0.0-pre4]: https://github.com/fabulous-dev/Fabulous/releases/tag/3.0.0-pre4
[3.0.0-pre3]: https://github.com/fabulous-dev/Fabulous/releases/tag/3.0.0-pre3
[3.0.0-pre2]: https://github.com/fabulous-dev/Fabulous/releases/tag/3.0.0-pre2
[3.0.0-pre1]: https://github.com/fabulous-dev/Fabulous/releases/tag/3.0.0-pre1
[2.5.0-pre11]: https://github.com/fabulous-dev/Fabulous/releases/tag/2.5.0-pre11
[2.5.0-pre10]: https://github.com/fabulous-dev/Fabulous/releases/tag/2.5.0-pre10
[2.5.0-pre9]: https://github.com/fabulous-dev/Fabulous/releases/tag/2.5.0-pre9
[2.5.0-pre8]: https://github.com/fabulous-dev/Fabulous/releases/tag/2.5.0-pre8
[2.5.0-pre7]: https://github.com/fabulous-dev/Fabulous/releases/tag/2.5.0-pre7
[2.5.0-pre6]: https://github.com/fabulous-dev/Fabulous/releases/tag/2.5.0-pre6
[2.5.0-pre5]: https://github.com/fabulous-dev/Fabulous/releases/tag/2.5.0-pre5
[2.5.0-pre4]: https://github.com/fabulous-dev/Fabulous/releases/tag/2.5.0-pre4
[2.5.0-pre3]: https://github.com/fabulous-dev/Fabulous/releases/tag/2.5.0-pre3
[2.5.0-pre2]: https://github.com/fabulous-dev/Fabulous/releases/tag/2.5.0-pre2
[2.5.0-pre1]: https://github.com/fabulous-dev/Fabulous/releases/tag/2.5.0-pre1
[2.4.1]: https://github.com/fabulous-dev/Fabulous/releases/tag/2.4.1
[2.4.0]: https://github.com/fabulous-dev/Fabulous/releases/tag/2.4.0
[2.3.2]: https://github.com/fabulous-dev/Fabulous/releases/tag/2.3.2
[2.3.1]: https://github.com/fabulous-dev/Fabulous/releases/tag/2.3.1
[2.3.0]: https://github.com/fabulous-dev/Fabulous/releases/tag/2.3.0
[2.2.1]: https://github.com/fabulous-dev/Fabulous/releases/tag/2.2.1
[2.2.0]: https://github.com/fabulous-dev/Fabulous/releases/tag/2.2.0
[2.2.0-preview.1]: https://github.com/fabulous-dev/Fabulous/releases/tag/2.2.0-preview.1
[2.1.1]: https://github.com/fabulous-dev/Fabulous/releases/tag/2.1.1
