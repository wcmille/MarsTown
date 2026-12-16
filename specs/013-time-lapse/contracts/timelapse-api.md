# Contract: time-lapse library and panel

## Library (`MarsTown.TimeLapse`)

```csharp
Timeline Timeline.Load(ISnapshotSource source);

var session = new TimeLapseSession(timeline);
TimeLapseView session.Open();
TimeLapseView session.Play();
TimeLapseView session.Pause();
TimeLapseView session.StepBack();
TimeLapseView session.StepForward();
TimeLapseView session.JumpTo(int sol);
TimeLapseView session.SetSpeed(int speedIndex);
TimeLapseView session.Tick(TimeSpan elapsed);
TimeLapseView session.Exit();

GateResult TimeLapseGate.Check(TimeLapseSession? session, string actionName);
string TimeLapseNarration.Line(TimeLapseView view);
```

Every call returns the new view. No call throws for a normal user case (step past an end, jump to no sol, bad snapshot); those leave the state unchanged or show an unavailable entry. Names are indicative; the tests fix them.

## Gate message

`The time-lapse is read-only. Return to the present to do <action>.` The same text for every action. No event is written.

## Ticker lines

See research R6.

## Panel (game window, feature 4's project)

Controls: play or pause, step back, step forward, jump to sol (a number entry), speed, return to the present. The sol number is always shown. Each control has a text label (not color alone). The final look follows the approved mockup and the style guide.

## Scene input

The panel gives the scene renderer `view.Entry.Colony` for an available sol and an `UnavailableSolScene(sol, reason)` otherwise, and shows the empty and one-sol notes as text.
