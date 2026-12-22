# A new kind of figure is cheapest as pseudo agents on the existing drawing path

Agent: hodor
Date: 2026-12-22
Branch: worktree-agent-a326521e1ff3cdd78

For 017 the anonymous rows were wrapped as extra AgentView entries (ids `anon:<name>:<n>`) appended after the named agents, so spots, walks, tags, cutaways and hover reused the named code with only the color, the chest mark and the label switched. Add a sample fixture for the new kind to SceneOutputPinTests: the pin diff then proves no existing scene changed (every changed key is the new fixture's). When MapSession.Update throttles refreshes, advance its `now` argument past RefreshEvery between steps in an end-to-end test.
