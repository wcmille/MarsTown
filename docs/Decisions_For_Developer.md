# Decisions and needs for the developer

Written by Picard, 2026-12-16. Plain language, no abbreviations. Each item says what I need, why, and what I recommend. If you say nothing, I keep working on the recommendation where I can, and leave the item alone where I cannot.

## 1. Needed now, for the goal "get Starcross viewable through MarsTown"

**1a. How Starcross's existing agents learn to report to MarsTown, using only new files.**
Starcross already has its own agent files (Picard, Hodor, Floyd and others). MarsTown may add new files but must not edit those. The agents will only appear in the game (walking, working, finding bugs) if something tells them to report their work. An agent is now writing up the options in [the Center menu research notes](../specs/016-center-menu/research.md). The two candidates are a new rules file that every agent loads, or a new settings file with automatic hooks. DECIDED 2026-12-16 (you): the hook files may be created if the user is told and accepts. The setup confirmation names them and says what they do; Cancel creates nothing. If Starcross already has a settings file, MarsTown will not merge into it. It will print the exact line to add and stop.

**1b. The word "Implemented".** Starcross marks 47 of its 56 features "Implemented". MarsTown does not know that word, so it shows them as drafts and shows a "47" warning beacon. I recommend that MarsTown treats "Implemented" as meaning "Built". It is a normal word for finished work, not a special case for Starcross. The agent writing it up is amending [the colony model spec](../specs/003-colony-model/spec.md). You already approved this direction by asking for an automated process, but say so if you disagree.

## 2. Choices about how buildings now look (just built, images already in the game)

All of these are small. The new look is already merged on my branch; I am promoting the new images now.

- **Front walls on an occupied building.** They are removed completely, so you see the back walls and the figure inside. The alternative is a low 4 pixel curb. I recommend keeping them removed, because a curb hides the figure's feet. Spec: [building visuals](../specs/012-building-visuals/spec.md).
- **Interior wall colors.** Pale tan panels with a dark baseboard and a cream trim line, to look different from the outside. I recommend keeping them as they are and not adding panel seams, which look cluttered.
- **Hovering the mouse where a front wall used to be.** It still names the building, because the floor and back walls cover almost the same screen area. I recommend keeping it. It is easy to change if it feels wrong.
- **A sleeping agent floats above the floor of its house.** The house floor is now at ground level but the sleeper still lies at roof height. I recommend lowering the sleeper to the floor. That is a small change to [the agent presence spec](../specs/005-agent-presence/spec.md).
- **A feature with exactly one task and none done** now looks the same as a feature that only has a plan, except for the words "1 task" on its label. I recommend leaving it, since the label says it.

## 3. The project menu (spec 016), which you said you would decide later

Spec: [Center menu](../specs/016-center-menu/spec.md). The list of seventeen small decisions is in that spec, each with my recommendation. I will build the first slice, the automated "make this repo MarsTown ready" command, to the recommendations, because the Starcross goal needs it. The menu button, dialog and live switching come right after (Planned). You decided on 2026-12-16: the dialog lists every git repository, a setup icon marks those not yet set up, and MarsTown sets one up the first time you open it, after asking once. A repository with no `specs/` folder is greyed out. You never type a command. I only need your word on these if you disagree:

- Ask once before adding files to a project, listing what will be added (recommended).
- Uninstall: remove only files MarsTown created and you did not edit (recommended).
- At launch an explicit folder given on the command line always wins, otherwise the last chosen project opens (recommended).

## 4. Wording changes to agent files and project documents (Xavier's review)

Xavier reviewed the agents and made eight suggestions, saved in [Xavier's notes](Agent_Notes_Xavier.md). Four of them change documents that only you approve:

- The project guide [Agent_Project.md](Agent_Project.md) still says "there is no code yet". Recommend correcting it.
- Most agent files do not say that agents must report to MarsTown. Recommend adding one line to each.
- Your standing permissions (I may commit and merge, no image approvals) are not recorded in [Characters.md](Characters.md). Recommend recording them with their dates.
- Splitting my long working log [Orchestration_Open_Items_Picard.md](Orchestration_Open_Items_Picard.md) into a short live file and an archive would save about 10,000 words of reading each time I start. Recommend doing it.

Say "draft the wording" and I will write the exact new text into a file for you to read before anything changes.

One cost question from Xavier: let Hodor use a cheaper model (Sonnet) on one mechanical feature and compare quota use. Your call; I recommend trying it once.

## 5. Smaller open points

- **Carol's beacon.** The spec says it floats over the colony center, the approved picture puts it over Watney's data core. Recommend following the picture and fixing the spec. Spec: [Carol's cleanup screens](../specs/010-carol-and-trash/spec.md).
- **The farm picture** (spec 008). Scrooge noticed the README says it is approved but one task is still unticked. You said "no need to approve images on that one", so I recommend ticking it. Spec: [farm and sols](../specs/008-farm-and-sols/spec.md).
- **Scrooge's other findings** (stale status lines and a duplicate task number in the Floyd spec). Factual fixes. I will make them after the current builds finish unless you say not to. Notes: [Scrooge's notes](Spec_Notes_Scrooge.md).

## 6. Things only you can do

- Walk through the game and check the open window items for [agent presence](../specs/005-agent-presence/spec.md) (sleeping homes) and [the map shell](../specs/004-map-ui-shell/spec.md).
- Accept or reject: the Floyd and aliens feature ([spec 009](../specs/009-floyd-and-aliens/spec.md)), and the sleeping change in spec 005.
- Decide the sound effects questions in [spec 015](../specs/015-sound-effects/spec.md) when you want to start it.
