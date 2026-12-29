# The city's own life (U015)

What goes on in Chicago whether Mercer takes part or not. None of it is a quest: no card, no sheet in the journal, no completion.
Everything below is saved in `Rackets` (`Lots`, `Debts`, `Living`, `Seen`); a save from before U015 gets it as of its own night.

## Work (`Simulation/Livelihood.cs`, `Simulation/LivingTalk.cs`, `Game/Core/Game.Living.cs`)

Asked for in ordinary talk: **"Any work going?"** Accepted work is one line on the screen and the way on the map, when no quest is followed.

| Work | From | What it is |
|---|---|---|
| Protection | Rourke, Kaz | two doors on a round; let somebody off, take half, or lean; hand it all over, or keep a third back and hope |
| Bootlegging | Prantl (Old Lakes), Sal | a case to a bar; a policeman who sees it for six seconds has it |
| Debts | Krantz, Aunt Vi, Toth, Scalise | see below |
| Stolen cars | Tobin (baker's van), Dragunov (yellow cab), Smiling Lou (coupe) | left outside their doors; dents cost |
| Guarding | Tobin, Goodwin, a building site's foreman | 80 minutes at a door; perhaps somebody comes |
| Letters | Pike, Ida Bergstrom, Crane | tonight, into the right hand; Tierney and Whisper pay to steam one open |
| Watching a door | Tierney, Whisper | 45 minutes from across the way; what was seen can be sold on |
| The hooks | Brody, Hegarty | three turns on the docks, 50 minutes each; honest |
| Smuggling | Moe | a parcel on the north docks, to a buyer; police and thieves |

**What there is and what it pays** follows the night, police heat, quarrels between gangs in that quarter, Danny's name, what the employer
thinks of him and how the earlier jobs went. **Against grinding:** one offer per employer a night, two jobs in hand, four done a night, and
every job tires its kind (pay × 1/(1 + .35 × wear); half a job's wear comes back each night). Money kept back is owed until it is given back.

## Debts (`Simulation/Debts.cs`)

| Lender | Where | Manner | Who calls |
|---|---|---|---|
| Leopold Krantz | Krantz, Collections, Halloran | buys other people's paper; polite | Moose Dugan |
| Violet "Aunt Vi" Amory | her front room, Pruitt Street, Riverside | tea, and a nephew | Ferdy |
| Gaspar Toth | Friendly Loans, Canal Market | shakes hands with both hands | Imre |
| Nick Scalise, "the Dentist" | Scalise Dental Supply, Front Street, the Yards | the last loan in the city | Ox Bielski |

Twelve customers owe when the story opens: six Danny can already know (Weil, Moss, Bellini, Belka, Novak, Mooney) and six behind ordinary
doors, who come out when he knocks once he has heard of them. Each night they pay, miss, plead, are visited, hurt, sold to Krantz, stop
answering, or leave town. Danny can ask, lean, give time, pay it for them, or have a disputed payment looked into. The street talks about it.

## Encounters (`Simulation/Encounters.cs`, `EncounterTalk.cs`, `Game/Core/Game.Encounters.cs`)

Eight: Scalise's back room, a footing on a building site, a shopkeeper paying, a man dragged in at a door, a car with its door open,
a policeman's envelope, furniture on the pavement, something heavy off the quay. Put up out of sight, at least two nights apart, not every
night, and the same one no sooner than 9 to 20 nights. They go on without him. Watched for a moment, the people notice. E steps in; walking
on is an answer too. What he saw can be sold to Tierney, Whisper, Ida Bergstrom or Riley, and whoever it was about remembers.

## Houses that change (`Simulation/Properties.cs`, `Game/World/LotView.cs`, `Game/Core/Game.Properties.cs`)

Standing, closed, rubble, building site, new house. Only while Danny is 1,800 map pixels away, in another building, or asleep, and never
where he has work or is looking at something.

| House | On a new game | Becomes |
|---|---|---|
| 3257 Pruitt St, Riverside | building site | The Pruitt Arms, flats |
| 1967 Pruitt St, Halloran | rubble | Halloran Billiards |
| 4487 Foundry St, the Yards | boarded up | Foundry Street Garage |
| 1381 Canal St, the Market | stands three nights more | Canal Cold Storage |
| 4222 Oak St, Terrace Park | stands five | The Oak Street Apartments |
| 4229 Pruitt St, Riverside | stands eight | Pruitt Street Motors |

`-smoke <folder> u015rules` proves that none of them holds a story's room, a debtor, a front, a home or a quest. The new houses can't be
entered yet. A site has a foreman and men by day, a brazier by night, work as a guard, and now and then something else.

## Tools

Developer Tools (Options or F10) > **City Life**: bring an encounter about, set or advance any house, take, finish or lose any job, rest the
wear, pass a night for the debts, and put any debt due, behind, disputed or paid.
