# How to use

How to run MarsTown and read the colony it shows. To be filled in by later features.

## Start MarsTown

Double-click `MarsTown.bat`. It builds MarsTown and opens the project MarsTown remembers. The first time, it opens the MarsTown folder itself. To open another folder once, pass it as the first argument: `MarsTown.bat C:\GitProjects\Other`. A folder given this way is not remembered.

## Choose a project

The square button with three bars at the bottom left, beside the text log, opens the project list (F2 does the same). It lists every git repository directly inside `C:\GitProjects`:

- a plain row is ready to open;
- a row with the setup icon and the words "needs setup" is opened after MarsTown adds its files to it;
- a gray row with "no specs yet" has no `specs` folder and cannot be chosen.

Pick a row with the mouse or the arrow keys and press OK (or Enter, or double-click the row). The map, the desk and the text log switch to that project at once, and MarsTown remembers it for the next start. Esc or Cancel closes the list and changes nothing.

When the project needs setup, MarsTown first shows what it will add, with its paths: the files of [Make a project ready](make-a-project-ready.md), including the hook script and the hook settings that make the project's agents report to MarsTown automatically. OK adds them and opens the project; Cancel adds nothing. MarsTown never changes a file the project already has, and never commits: the new files stay uncommitted until you decide.

The projects folder and the remembered project are kept in `%LOCALAPPDATA%\MarsTown\settings.json`.
