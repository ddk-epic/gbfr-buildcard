# Runtime

How the mod's parts pass events to each other and which thread runs them.

## Source layout

| Folder | Holds |
|---|---|
| `Core/` | `Mod`, the features, the game and render threads, `SwapChainHooks` and `Dispatch`. |
| `Interop/Native/` | The exe's sections, RTTI vtables and game containers (`PeImage`, `Vtables`, `GameMemory`). |
| `Interop/Game/` | `GameApi` and UI objects and components as structs (`UiHandles`). |
| `Interop/D3D11/` | COM calls by vtable index and the backbuffer read (`Com`, `BackbufferReadback`). |
| `Game/` | Services on the game's UI: `UiTree`, `TextService`, `ControllerLifetimes`, `MenuState`, `Input`, `CharaStatusHooks`. |
| `Sources/` | What the card reads from the game: `CharaSnapshot`, `RemoteChara`, `TraitTables`, `MasteryReader`, `OverMasteryParams`, `TextTable`. |
| `Model/` | `BuildCard`, `BuildCardAssembler`, `BuildCardJson`, `CardSession`. |
| `Card/` | `CardView`, its sections in `Card/Sections/`, `StatusBackground`, `WeaponArt`. |
| `Export/` | `ExportController`, `CardCapture`, `UiFrameCapture`, `UiRedraw`, `SaveCardFooter`; `StatusGuide` and `NoticeTiming` in `Overlays/`, `Png`, `Jpeg` and `Resample` in `Encoders/`, `CardFile`, `SteamScreenshots` and `Notice` in `Outputs/`. |
| `Generated/` | `CardLayout.g.cs` ([prefab build](assets/build.md)). |

## Features

`GameApi` holds every game function and vtable the mod uses as a named `Capability`: the signatures' scans are added
when the mod loads and found when the loader runs them, and the vtables and virtual functions are found at once. Each
part of the mod that calls or hooks game code is an `IFeature` that lists the capabilities it requires and the ones it
uses when found. `Features` starts once, at the first of: `GameApi.ScansFound`, raised when every signature is found,
`OnModLoaderInitialized`, and the mod's load when every signature is found by then. It starts each feature in order
whose required capabilities were all found and whose dependencies, features added before it, all started. A feature
left out does nothing; the others still start.

| Feature | Requires | Depends on |
|---|---|---|
| `ControllerLifetimes` | Nothing; `Controller destructor` when found |  |
| `UiTree` | `SetObjectActive` |  |
| `TextTable` | `TextComponentSetText`, `TextLookup`; `SetOverMasteryLine` when found, for the loaded language |  |
| `TextService` | `TextComponentSetText`, `Text vtable`; the wrapping functions when found |  |
| `TraitTables` | `SetSkillBoardDescription` |  |
| `MasteryReader` | `MasteryPercent`, `SetMasteryPercents` |  |
| `OverMasteryParams` | `SetOverMasteryLine` |  |
| `MenuState` | `StartFlow`, `EndFlow`, `FindView`, `OpenView`, `CloseView` |  |
| `RemoteChara` | `WeaponUpgradeStatus` when found |  |
| `CharaStatusHooks` | `FillCharacterStatus` |  |
| `WeaponArt` | `EnableSkinView function 9`, `LoadWeaponParty function 4`, `LoadWeaponParty function 5` | `CharaStatusHooks` |
| `OverMasterySection` | `SetOverMasteryLine`, `LimitBonusInfo vtable` |  |
| `SummonsSection` | `SetSummonInfo`, `SummonInfo vtable` |  |
| `StatusBackground` | `ControllerStatusBg vtable`, `ControllerStatusBg function 8`, `Controller destructor` | `ControllerLifetimes` |
| `Input` | `UpdateShortcutInput`, `StatusL3Action` |  |
| `SaveCardFooter` | `SetCharacterDetailsFooter` |  |
| `StatusGuide` | `ControllerStatusGuide function 21`, `Controller destructor` | `ControllerLifetimes` |
| `Notice` | `PushInfo` |  |
| `NoticeTiming` | Nothing; each controller's `ShowInfo` (function 35) when found and `Controller destructor` is hooked | `ControllerLifetimes` |
| `CardView` | Nothing | `UiTree` |
| `SwapChainHooks` | `SwapChainImpl function 0` |  |
| `ExportController` | Nothing | `Input`, `MenuState`, `SwapChainHooks` |

| Log line | Logged |
|---|---|
| `<signature> not found` | When the scan manager does not find a signature of `Signatures/gbfr.qol.buildcard_er.ini`. |
| `<feature> disabled: <capabilities> not found` | At start, for each feature left out for its capabilities. |
| `<feature> disabled: <features> not started` | At start, for each feature left out for its dependencies. |
| `<feature> failed to start: <exception>` | At start, when a feature throws while starting. |
| `<feature> started without <capabilities>` | At start, for each started feature with capabilities it uses when found that were not found. |

## Events

`Dispatch.Raise` raises every event of the mod's parts: it calls the handlers one by one, and a handler that throws is
logged and skipped while the others still run. An event raised from a hooked game function returns to the game either
way.

| Event | Raised by | Thread |
|---|---|---|
| `Filling` | `CharaStatusHooks`, before the game fills the card's `CharaInfo` | game |
| `CharacterShown` | `CharaStatusHooks`, after the game fills the card's `CharaInfo` | game |
| `Filled` | `CharaStatusHooks`, after `CharacterShown`, also when the fill throws | game |
| `Shown` | `CardSession`, after it assembles the card | game |
| `Changed` | `MenuState`, after the menu's state changes | game |
| `Destroyed` | `ControllerLifetimes`, before `Controller`'s destructor runs for a controller | game |
| `ShortcutUpdated` | `Input`, at each `UpdateShortcutInput` | game |
| `Tick` | `GameThread`, once per presented frame; `ExportController` handles it once started | game |
| `Presenting` | `SwapChainHooks` and then `RenderThread`, before each present | render |
| `Saved` | `CardFile`, after the file is written | worker |

| Log line | Logged |
|---|---|
| `<event> handler <class>.<method> failed: <exception>` | When a handler throws. |

## Game thread

`GameThread` runs work on the game thread. `UpdateShortcutInput` runs once per shortcut each frame
([export](export.md#input)); `GameThread.Pump`, called at each `ShortcutUpdated`, ticks at the first call after each
present that `RenderThread` raises, and at every call while nothing was presented yet. A tick runs the actions
posted with `GameThread.Post` from any thread, in order, then raises `Tick`. Ticks come only while some shortcut
updates.

## Render thread

`RenderThread` runs work on the render thread. At each `SwapChainHooks.Presenting` it runs the actions posted with
`RenderThread.Post` from any thread, in order, then raises its own `Presenting`. While `SwapChainHooks` has not started,
`RenderThread.Post` drops the action. `GameThread` counts the presents and
`UiFrameCapture` captures at them ([export](export.md#frame-timing)).

## Card model

`BuildCard` is the card's content: the character key, the weapon, skin and effect off flag, the Master Traits
board, the mastery percentages, the Over Mastery lines with their shown values, the summons, the character's name and the language of its texts. `CardSession` holds the
card last shown as `Current`. `BuildCardJson` serializes it with source-generated metadata, as the export's file holds
it ([export](export.md#output)). `BuildCardAssembler` builds it from the
character's build, its master trait cells, its mastery percentages, a text lookup and a `limit_bonus_param` lookup, and uses no UI objects. It takes
the board's shape from `CardLayout.MasterTraits`: `StyleCount` styles, `Slots` slots per rank on the normal board
and `CaptainSlots` on the captain's, as `master_traits.py` builds them. It holds the budgets of 10, 10, 10 and 20
points per rank.

`tests/gbfr.qol.buildcard.Tests` tests `BuildCardAssembler`, the prefab hash, the card's JSON, the PNG's text
chunk, the JPEG's segments, `CardCapture` (the press, dropped presses, the timeout, the frame, the save's callback and the card's rect) and `RemoteChara` (the origin test, the weapon patch and its restore, the upgrade status
mapping and the summon rule on faked memory) with xunit:

```
dotnet test tests/gbfr.qol.buildcard.Tests
```

## Card view

`CardView` writes a shown card to `status01`. At the first fill of a `status01` instance it walks the tree once and
finds its objects by Id; when their hash differs from `CardLayout.Status01.PrefabHash` it writes nothing to that
instance ([prefab build](assets/build.md#build)). It keeps the objects until `ControllerLifetimes` raises `Destroyed` for the
instance's `ControllerStatus`; without `Controller`'s destructor hooked it walks the tree at every fill. For each card it runs
every section's two phases.

1. Write: each section writes its objects from the card.
2. Layout: each section wraps and joins the texts the game's fill and the Write phase set.

| Section | Write | Layout |
|---|---|---|
| `GearSection` | The weapon heading ([weapon](sections/weapon.md#implementation)). | The skill names and sigil trait names ([skills](sections/skills.md), [sigils](sections/sigils.md)). |
| `MasterTraitsSection` | The Master Traits board ([master traits](sections/master-traits.md#implementation)). | |
| `MasteriesSection` | The masteries texts ([masteries](sections/masteries.md#implementation)). | |
| `OverMasterySection` | The Over Mastery rows ([Over Mastery](sections/over-mastery.md#implementation)). | Each row's value after its name. |
| `SummonsSection` | The summon cells ([summons](sections/summons.md#implementation)). | |
