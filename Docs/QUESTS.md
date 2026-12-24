# Quests: how they work and how to write them (U013)

`Assets/Chicago/Resources/Data/quests.txt` is the authority. The game, the validator and the documents all read that one file.
**[QUEST_CATALOGUE.md](QUEST_CATALOGUE.md)** is written from it: every quest, prerequisite, outcome and consequence in words and
diagrams. That is the page for Chris and Atlas to review. Never edit it by hand.

The eight quests in the file are **provisional pilots**. Chris and Atlas decide what becomes canon.

## Changing a quest

1. Edit `quests.txt`. No C# is needed.
2. Go back to the Unity Editor. It imports the file, runs the validator (faults appear in the Console with their line) and writes
   `Docs/QUEST_CATALOGUE.md` again. By hand: **Chicago > Quests > Check the quests** and **Write the catalogue**.
   Without the Editor window: `-executeMethod Chicago.EditorTools.QuestTools.Write`.
3. Commit `quests.txt` and `QUEST_CATALOGUE.md` **together**.

A Windows build does steps 2 and 3's writing by itself, and is refused if the validator finds an error.

**Ids are for ever.** Saves keep quests, steps and outcomes by id. Change titles and words freely; never rename or reuse an id.

## The file

One thing a line, `|` between the parts, `#` for a comment. `?` starts a condition.

```
arc mercer | The Mercer Family | main | One line about it.     a storyline: main or side

quest mercer_watch | The Good Watch
arc mercer 1            storyline, and place in it
kind story              story | side | job (needs again) | chance (needs window)
giver margaret
about ...               what the journal says it is about
reward ...              what he has been told he will get (leave out if nothing was said)
needs <condition>       a way in. Several lines are alternatives; within one line everything has to be so
when <condition>        has to be so as well, whichever way he came
window 5 | words | effects     the offer goes by after 5 nights. Words and effects only if he had been asked
late 6 lapsed           taken on and not finished in 6 nights, it ends as "lapsed"
again 2                 can be had again 2 nights after it ended
final                   the last of its storyline so far
note ...                for the catalogue only

step feld | What to do. | place | person       an objective. "step who ~ | ..." is optional
step home ?o.feld | ...                        comes open when the condition is so
done in.grocery                                (under a step) done by itself when this is so
then <effects>                                 (under a step) when it is done

end returned won | How it came out.            an outcome: won or lost. "end x won ?o.drive | ..." comes by itself
does <effects>
closes mercer_ham:table | why                  shut on purpose (a quest, or quest:outcome)
stands | why                                   the storyline is meant to stop here

ask margaret ?!new | What Danny says. -> gone  before he has taken it on
at feld ?!o.feld | What Danny says. -> ticket  while it is in hand
* gone ?condition | What they say.             a page (may be there twice with different conditions; the first that holds is shown)
! offer                                        what the page does
+ get ?$14 | An answer.                        leads to a page; "+ bye | ..." ends the talk

hail novak ?q.leech_book:leash | ...           what somebody says first, once a night, now that this is so
night ?condition | effects                     every night while it is so
^ key | weight | HEADLINE | body | what people say     a story for the paper (used by "news key")
```

**Conditions** join with `&`, `!` turns one round, ` or ` separates whole alternatives.

| | |
|---|---|
| `o.step` | this quest's step is done |
| `q.id` `q.id:won` `q.id:lost` `q.id:missed` `q.id:active` `q.id:<outcome>` | another quest ended, ended so, or is in hand |
| `q.id/step` `q.id+3` `q.id>1` | its step is done; 3 nights since; ended more than once |
| `f.flag` `had.x` | a flag; something had tonight |
| `in.place` `at.place` `been.place` `car` | in the room; before its door (a car has to have stopped); ever been there; sitting in a car |
| `$14` `respect>2` `fear` `liking` `heat` `trust` `weight` `n` `hour` | what he has, what he is, when it is |
| `likes.who` `fears.who` `met.who` `new` `day` `eve` `late` | people, and the time of day |

**Effects** join with `;`. For the quest itself: `offer`, `take`, `did step`, `end outcome`. For the world, the same as in
`affairs.txt`: `pay 14`, `get 5`, `f.flag`, `-f.flag`, `like who why`, `cross who why`, `deal who`, `fears who`, `lied who`,
`broke who`, `respect .2`, `feared`, `liking`, `heat`, `trust`, `weight`, `described`, `news key`, `know place`, `pass 60` (minutes), `rye`.

Give outcomes their consequences with `does` and money with `does get`, not on a page: an outcome happens once, a page can be opened twice.
A page holds at most 460 letters and four answers.

## What the validator looks for

| Kind | |
|---|---|
| reference | a quest, step, outcome, place, person, page, flag or newspaper story that isn't there |
| circular | quests that wait for each other |
| unreachable | a quest, step, outcome or page nobody can come to |
| incompatible | prerequisites that can each be so, but never together |
| dead end | a state inside a quest he can't get out of; an ending after which the storyline can't be finished, unless `stands` says so; a story quest that goes by |
| exclusion | a decision that shuts a quest or outcome for good without a `closes` line, or a `closes` line that isn't true |
| text | a line that can't be read; a page that is too long, or that moves money and not the quest |

It works out how the other quests must have ended for each quest and outcome to be possible, so it follows chains and flags, not only direct links.
It does **not** know the clock, whom Danny happens to have met, or whether he can earn a price or a reputation: those it takes to be possible in time.

## In the game

- **Journal** (J): Active, Completed, Failed, by storyline. Left/Right changes the view, F tracks, the map key shows it on the atlas.
  It shows only quests he has been told of and steps that are open. `...` after the last chapter means there may be more.
- **Cards** at the top of the screen say when a quest is new, moves on or ends. They wait until nobody is talking.
- **Developer tools** (F10, or Options, **Quests**): open the way, offer, start, do any step, choose any outcome, let a chance go by, go to
  the next place, reset; each quest shows its prerequisites and which of them are met. **Check it** runs the validator.
- **Saves** keep every quest by id: stage, steps, outcome, all earlier outcomes. Saves from before U013 load with none begun.

## The code

| | |
|---|---|
| `Simulation/Quests.cs` | the state in the save, the rules, the reader of the file, the talks |
| `Simulation/Affairs.cs` | conditions and effects, shared with U011's stories |
| `Simulation/QuestCheck.cs` | the validator |
| `Simulation/QuestBook.cs` | the catalogue and its diagrams |
| `Game/Core/Game.Quests.cs` | where Danny is, cards, sheets, marks, developer actions |
| `Game/UI/Journal.cs` | the journal |
| `Editor/QuestTools.cs` | the menu, writing on import, the check before a build |
| `Game/Testing/QuestRoads.cs`, `SmokeU013.cs` | every quest to every outcome; `-smoke <folder> u013` |

U011's eight stories, Rourke's and Dutch's jobs and the harbor's work stay as they were and stand in the same journal.
