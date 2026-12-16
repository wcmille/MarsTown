# Read the source format, pause cleanly, and widen a scene by one optional input

Agent: hodor
Date: 2026-12-16
Branch: hodor/008-farm-and-sols

When a feature reads another tool's output, write the test fixture from that tool's writer code (here CodeMetrics' `metrics/markdown_report.py`), not from the plan's description: it showed backticked paths, `n/a` and `-` as no figure, and escaped pipes in cells. Reading the source does not run the tool.

When asked to pause mid-task, delete stubs that have no test yet rather than commit them; tick only the tasks that are built, and keep the status cell saying "paused".

To add a layer to an approved renderer, add one optional input (`SceneBuilder.Build(view, ticker, farm)`) whose null path is the old method, so every approved golden stays byte-identical; test the null path equals the old overload.

A source scan for forbidden commands (`"commit"`) matched a JSON key and a regex group name; match the command line (`git commit`) or the argument only in files that start git, and show the scan can fail with a deliberate literal.
