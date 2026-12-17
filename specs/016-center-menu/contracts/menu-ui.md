# Contract: the menu button and the dialog (scene and game)

An in-process contract. The scene draws from a model; the controller in `MarsTown.Game` owns the model. Numbers are the constants of `MenuLayout` (research R9) and are changeable.

## Scene (MarsTown.Scene, pure)

```csharp
public sealed record MenuState(MenuMode Mode, IReadOnlyList<MenuRow> Rows, int Selected, int Scroll, string? Current, string Root, string? Message, IReadOnlyList<string> SetupItems, bool OkEnabled, bool ButtonHover);
public enum MenuMode { Closed, List, Confirm }

SceneBuilder.Build(view, ticker, farm, sprites, size, new SceneOptions { ProjectMenu = MenuState })   // off by default (FR-025, D12)
```

With no `ProjectMenu` option the scene is exactly today's. With it: the button, the log shifted by the button's width, and, unless `Mode` is `Closed`, the dim backdrop and the dialog.

| Part | Primitive | ObjectId |
|---|---|---|
| `menu_button` | square, 68 px at the default, at the strip's left end; three bars (`menu_bar`, 3 rects); hover state heavier bars and a border | `menu:button` |
| `menu_backdrop` | window-sized rect, 50% black | `menu:backdrop` |
| `menu_dialog` | 480 by 376 centered rect with a plain edge; title "Projects" and the root path in small text | `menu:dialog` |
| `menu_setup_icon` | the setup icon at the left of a row whose `Setup` is `NeedsSetup`, with the words "needs setup"; a `NoSpecs` row is grayed with "no specs yet" and has no selected state | `menu:row:<n>` |
| `menu_row` | 28 px rows, name clipped with an ellipsis; `menu_current` filled square marker and the word "current"; `menu_selected` chevron, heavier border and a fill | `menu:row:<n>` |
| `menu_more` | "n more above" and "n more below" | `menu:scroll-up`, `menu:scroll-down` |
| `menu_message` | the empty or error text, centered in the list area | none |
| `menu_ok`, `menu_cancel` | buttons at the footer right; a disabled OK has a dashed edge | `menu:ok`, `menu:cancel` |
| `menu_setup_list` | Confirm mode: "Setup needed for <name>" and one line per item with its target path | none |

Not by color alone (004 FR-016): every state differs in shape, border weight, a marker or a word. Text uses the scene's existing text primitive and font.

## Game (MarsTown.Game)

`ProjectMenuController` holds the `MenuState` and takes events (`Open`, `Key`, `MouseDown`, `MouseUp`, `Wheel`, `DoubleClick`, `Tick`) and returns `MenuAction` (`None`, `Close`, `Switch(path)`). `ProjectSwitcher` runs the switch order of [provisioning.md](provisioning.md) and returns a `SwitchResult` with the log line. `MapWindow` forwards input to the controller while `Mode != Closed` and swallows it (FR-004).

| Input | In List mode | In Confirm mode |
|---|---|---|
| click `menu:button`, F2 | opens (when Closed) | n/a |
| Up, Down, Home, End, PgUp, PgDn | move the selection, keep it in view | none |
| click a row | select | none |
| double-click a row | select and OK | none |
| Enter, click OK | OK when enabled | confirm and run |
| Esc | Close | Close |
| click Cancel | Close | back to List |
| click `menu:backdrop` or `menu:dialog` outside controls | nothing (D14) | nothing |
| wheel | scroll the list | none |

A row with `Setup` = `NoSpecs` cannot be selected (click, arrows and Enter skip it). OK on the current project: `Close`, log `already`. OK with a project whose `Setup` is `NeedsSetup` (D2 is decided: always ask once): switch to Confirm, then on OK run the switch.

## Hit testing

The controller maps pointer positions to the model's rectangles directly (they are plain data from `MenuLayout`); the map's hit test is not consulted while the dialog is open, and the button is tested before the map when Closed (research R3 open point).
