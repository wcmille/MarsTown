# Project menu

How the project menu looks: the button at the left end of the text log and the dialog it opens. Built by spec 016 slice 2 (tasks T027 to T030); the developer accepted the design with no mockup (spec 016, answer 6). The rendered images are candidates in `tests/MarsTown.Game.Tests/Golden/candidates/` (`menu-*`) until the developer approves each. All numbers are constants of `MenuLayout` in `src/MarsTown.Scene/Menu/`.

The button and the dialog are drawn only when the game asks for them (`SceneOptions.ProjectMenu`). The `--render` command and the approved images never show them.

## The button

- A square at the left end of the text log strip, flush with the window's left and bottom edges. Its side is the strip's height: 68 px.
- It is drawn by code: a dark box with a plain edge and three bars, 36 px long and 4 px thick, centered.
- The text log starts at the button's right edge, so the log is 68 px narrower than without the menu. The map above the strip does not move.
- Hover: the bars are 6 px thick and a second border is drawn 4 px inside the edge, so hover differs in weight, not only in color. The tooltip "Projects" shows above the button.
- It keeps its size and place at every window size and in full screen. F2 does what a click does.

## The dialog

- A box of 480 by 376 px in the middle of the window, over a backdrop that dims the whole window with 50% black. At the 640 by 480 minimum it still fits.
- Title bar, 40 px: "Projects" in large text, then the projects root in small text, then "n more above" at the right when the list is scrolled.
- The list: up to ten rows of 28 px, 16 px in from each side.
- Footer, 56 px: "n more below" and, when the open folder is not a row, "Current: <path>" at the left; OK and Cancel, 100 by 26 px, at the right.

## Rows

Each row is a box with a plain edge and the project's folder name. A linked worktree has "(worktree)" after its name. A long name is cut with "..." to fit the row.

| State | Mark | Word at the right |
|---|---|---|
| Ready | none | none |
| Needs setup | a setup icon (an octagon with a dot) left of the name | "needs setup" |
| No specs yet | the row edge is dashed and the text is gray; the row cannot be selected | "no specs yet" |
| Current project | a filled square | "current" |
| Selected | a chevron left of the name, a second border inside the edge and a lighter fill | none |

## Buttons

- OK and Cancel are boxes with centered words.
- A disabled OK (an empty list) has a dashed edge.

## Confirmation

When the chosen project needs setup, the same box shows "Setup needed for <name>", one line per item that will be added with its path, and, when the plan has the hook files, a line saying that they make the project's agents report to MarsTown automatically. It ends with "Nothing is committed. Cancel adds nothing." OK runs the setup and opens the project; Cancel goes back to the list.

## Not by color alone

Every state differs by a mark, a word, a dashed edge or a border weight: the current row, the selected row, a row that needs setup, a row with no specs, a disabled OK and the button's hover.
