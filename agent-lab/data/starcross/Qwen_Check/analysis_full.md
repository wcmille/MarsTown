**What was compared.** Qwen's first pass (the hunt) produced the reports. Qwen's second pass (`qwen-check`) read each report again, with the code, and said REAL or NOT REAL. Floyd then checked the same reports, reproducing real ones with a failing test. Floyd's verdict is taken as right, as agreed. Qwen's second pass covered 80 of the 116 reports and was stopped there on purpose; this text describes those 80.

**The four cells** (reports both have checked; Q-187, a duplicate of Q-178, is left out):

| | Floyd: real | Floyd: not real |
|---|---|---|
| Qwen second pass: real | 38 | 14 |
| Qwen second pass: not real | 5 | 22 |

**Reading the cells.**
- The first pass alone: Floyd found 43 of these 79 reports real (54%), and 55 of all 115 distinct reports (48%). That is the hit rate if Floyd checks the list in any order.
- Qwen's second pass raises it. Among reports Qwen kept, 73% are real. Among reports Qwen dismissed, 19% are real. The second pass does carry information.
- It is not reliable enough to decide what is skipped. Used as a filter, it saves 34% of Floyd's checks (27 of 79) at the price of 12% of the real bugs (5 of 43). Those five were Q-98, Q-102, Q-137, Q-144 and Q-145: a command that saves a meaningless removal, an old option spelling that overrides the new one, a project that cannot be saved, a dark-pixel brightening error in the CPU reference, and a redaction gap. Each was a real fault a user could meet. No further miss turned up in the 25 reports added since the first count (55 reports).
- Where Qwen goes wrong when it keeps a report (14 cases: Q-100, Q-101, Q-104, Q-110, Q-117, Q-134, Q-138, Q-152, Q-155, Q-158, Q-185, Q-186, Q-190, Q-191): it trusts a .NET behavior that is not true on current .NET (for example `Path.GetFullPath` throwing on `|`, or a catch that already covers a derived exception), or it calls a deliberate design a bug. Six of the 14 are in Mosaic and Sharpen files, the two areas where the fewest reports turned out real (see the rates by area), so Qwen's keep carries less weight there. These false positives cost Floyd a check each but do no harm once Floyd has looked.

**Cost.** Qwen's second pass costs no Claude quota: it ran on the local GPU at about 1.8 minutes per report. Floyd's checks cost Claude quota, about 10,000 to 15,000 tokens a report, plus one full check per set. The weekly figure moved from 91% to 92% over all 116 Floyd checks, and the five-hour figure from 2% to 14%. So the question is whether 34% of that cost is worth 12% of the bugs. With the weekly quota near its limit that can be argued either way; with quota to spare it should not be.

**Recommendation.**
1. Run Qwen's second pass over every first-pass report, since it is free in quota and the GPU is otherwise idle.
2. Have Floyd check Qwen-confirmed reports first. They give about three real bugs for every four checks (73%). Within them, take files in the areas with the highest real rates first.
3. Have Floyd check the dismissed reports afterward, as quota allows. They give about one real bug for every five checks, which is still worth doing for faults of the kind listed above.
4. Do not use Qwen's NOT REAL as a reason to close a report without a Floyd check.

**Limits of the evidence.**
- 79 compared reports is a small sample. With 5 misses out of 43, the true miss rate could plausibly lie anywhere from about 5% to 24%.
- The sample is in priority order, so it leans toward command-line files (`Program.*.cs`), where Floyd's verdicts were quickest. Reports in other areas, such as screens, may behave differently.
- Floyd's verdict is assumed right, as agreed. Two Floyd sets did once give conflicting answers on one question (the order of `--denoise-color` and `--denoise-colour`), which I settled by hand, so Floyd is not infallible.
- Both passes use the same Qwen model, so its blind spots are shared. A second pass by a different model, or a repeat hunt with a different prompt, was not tried and these data say nothing about it.
