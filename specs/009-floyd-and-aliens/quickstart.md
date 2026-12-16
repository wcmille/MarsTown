# Quickstart: validating Floyd and Aliens

Prerequisites: Windows, .NET 10 SDK, git on the PATH, features 2 to 5 built. Commands run from the repository root.

1. Run the tests: `powershell -NoProfile -File tools/check.ps1 -Only MarsTown.Aliens.Tests`, then `-Only MarsTown.Store.Tests`. All pass (each was written first and seen to fail).
2. Report a hunt in a fixture or real repo: `marstown report --json "{\"template_version\":1,\"actor\":\"agent\",\"agent\":\"Floyd\",\"kind\":\"started\"}"`.
3. Report 2 bugs: send a template version 2 `bug_found` with `detail` of count 2 and two bugs ([contract](contracts/report-template-v2.md)). Expect `status: stored`; with count 2 and one bug entry, expect `status: rejected` naming `detail`.
4. Start the game on the repo: Floyd is at the alien attack site with 2 aliens and the label reads 2.
5. Send a `test_result` with one red entry for a bug's test: that alien is shown wounded. Send it green: dead. With none left, Floyd goes home.
6. After the commander presses Start new day (feature 8), an open alien with no test is shown closed.
7. The attack-site golden images in `tests/MarsTown.Aliens.Tests/Golden` match when rendered by feature 4's test command.

Contracts: [template v2](contracts/report-template-v2.md), [library](contracts/aliens-library.md). Entities: [data-model.md](data-model.md).
