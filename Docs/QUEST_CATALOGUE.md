# Quest catalogue

<!-- GENERATED from Assets/Chicago/Resources/Data/quests.txt. Do not edit: change the data, and the Editor writes this again (Docs/QUESTS.md). -->

**Generated from the quest data; edits here are lost.** 8 quests in 4 storylines, as the game plays them. For Chris and Atlas to read for the story's sake. **It gives everything away.**
How to change a quest: [QUESTS.md](QUESTS.md).

Validator: **no errors**, 0 warnings.

## The whole of it

Arrows into a quest are **alternatives**: any one of them is enough, unless they meet in an "all of". Dotted: a decision opens a way inside a later quest. Crossed: a decision shuts one, on purpose. Box: story or side quest; hexagon: a chance that goes by; rounded: a job that comes again.

```mermaid
flowchart LR
  subgraph mercer_arc["The Mercer Family"]
    mercer_watch["The Good Watch"]
    mercer_ham["Mr. Rourke's Ham"]
  end
  subgraph people_arc["A Man of the People"]
    people_coal{{"Coal for Canal Street"}}
    people_voice["Somebody to Say It"]
  end
  subgraph leech_arc["Corruption Leech"]
    leech_tickets["Tickets to a Ball"]
    leech_book["What the Book Is Worth"]
  end
  subgraph squeeze_arc["Political Squeeze"]
    squeeze_bills(["Paper the Ward"])
    squeeze_vise["The Alderman's Thumb"]
  end
  mercer_watch -->|"any ending"| mercer_ham
  people_coal -->|"settled"| mercer_ham
  mercer_watch -.->|"returned opens table"| mercer_ham
  people_coal -->|"settled"| people_voice
  mercer_ham -->|"kitchen"| people_voice
  cpeople_voice1>"liking for him above 2"] --> people_voice
  leech_tickets -->|"any ending"| leech_book
  leech_tickets -.->|"book / bought opens a talk"| leech_book
  leech_book -->|"any ending"| squeeze_vise
  people_voice -->|"any ending"| squeeze_vise
  squeeze_bills -->|"more than 1 time"| squeeze_vise
  people_voice -.->|"spoke opens crowd"| squeeze_vise
  mercer_watch --x|"shamed / kept shuts table"| mercer_ham
  mercer_ham --x|"returned / kitchen shuts rourke"| squeeze_vise
  people_voice --x|"printed / traded / lapsed shuts crowd"| squeeze_vise
  leech_book --x|"law shuts traded"| squeeze_vise
```

| Quest | Storyline | Kind | From | Begins when | Outcomes |
|---|---|---|---|---|---|
| [The Good Watch](#mercer_watch) | The Mercer Family | story | Margaret Mercer | from the start | `returned`, `shamed` (failed), `kept` (failed) |
| [Mr. Rourke's Ham](#mercer_ham) | The Mercer Family | story | Margaret Mercer | "The Good Watch" ended, any way **or** "Coal for Canal Street" settled | `returned`, `excused`, `table`, `kitchen` |
| [Coal for Canal Street](#people_coal) | A Man of the People | chance, gone after 5 nights | Sister Benedicta | from the start | `delivered`, `hauled`, `sold` (failed), `missed` |
| [Somebody to Say It](#people_voice) | A Man of the People | story | A man with number 88 | "Coal for Canal Street" settled **or** "Mr. Rourke's Ham" ended as `kitchen` **or** liking for him above 2 | `spoke`, `printed`, `traded`, `lapsed` (failed) |
| [Tickets to a Ball](#leech_tickets) | Corruption Leech | side | Mr. Novak | from the start | `book`, `bought` (failed) |
| [What the Book Is Worth](#leech_book) | Corruption Leech | side | Mr. Novak | "Tickets to a Ball" ended, any way | `law`, `shop`, `leash` |
| [Paper the Ward](#squeeze_bills) | Political Squeeze | paid job, again after 2 nights | June Halloway | from the start | `league`, `ward`, `pulped` (failed), `lapsed` (failed) |
| [The Alderman's Thumb](#squeeze_vise) | Political Squeeze | story | Ald. Quilty | "What the Book Is Worth" ended, any way **or** "Somebody to Say It" ended, any way **or** "Paper the Ward" done more than 1 time | `bent`, `traded`, `printed`, `crowd`, `rourke`, `shut` (failed) |

## What is shut on purpose

Decisions that make something else impossible. The validator fails if one is missing here or no longer true.

| Decision | Shuts | Why |
|---|---|---|
| "The Good Watch" `shamed` | "Mr. Rourke's Ham" `table` | She'd go to Rourke's table for the sake of the watch, and only for that. |
| "The Good Watch" `kept` | "Mr. Rourke's Ham" `table` | She'd go to Rourke's table for the sake of the watch, and only for that. |
| "Mr. Rourke's Ham" `returned` | "The Alderman's Thumb" `rourke` | Rourke makes no telephone calls for a man whose mother won't sit down with him. |
| "Mr. Rourke's Ham" `kitchen` | "The Alderman's Thumb" `rourke` | He read about his ham in the newspaper. He makes no telephone calls for you. |
| "Somebody to Say It" `printed` | "The Alderman's Thumb" `crowd` | Nobody comes out into the street for a newspaper. The hall has never heard him speak. |
| "Somebody to Say It" `traded` | "The Alderman's Thumb" `crowd` | He settled it in a back room, and the hall knows which one. |
| "Somebody to Say It" `lapsed` | "The Alderman's Thumb" `crowd` | He was asked to say something, and he didn't. |
| "What the Book Is Worth" `law` | "The Alderman's Thumb" `traded` | The book is evidence now. It can't be shown to an alderman across a desk. |

## The Mercer Family

*Main storyline.* What Danny owes at home, and who else has noticed that he has one.

```mermaid
flowchart LR
  subgraph mercer_arc["The Mercer Family"]
    mercer_watch["The Good Watch"]
    mercer_ham["Mr. Rourke's Ham"]
  end
  subgraph people_arc["A Man of the People"]
    people_coal{{"Coal for Canal Street"}}
  end
  mercer_watch -->|"any ending"| mercer_ham
  people_coal -->|"settled"| mercer_ham
  mercer_watch -.->|"returned opens table"| mercer_ham
  mercer_watch --x|"shamed / kept shuts table"| mercer_ham
```

<a id="mercer_watch"></a>
### The Good Watch

`mercer_watch` · story · from Margaret Mercer

> Your father's watch is gone from your mother's sideboard. She pawned it with Abe Feld, for somebody she won't name.

- **Begins when:** from the start
- **Known reward:** The watch, and whatever your mother thinks of you
- **Note:** Says nothing about the father but that he is dead and had a watch.
- **Note:** Abe Feld's price depends on who Danny has become by then: respect or liking above 2 brings it down.

```mermaid
flowchart LR
  begin((Margaret Mercer))
  s_feld["Redeem your father's watch at A. Feld, Loans, by the..."]
  s_who["There was a receipt folded in the case. Ask Sister... (optional)"]
  s_home["Take it up with your mother"]
  e_returned(["returned"])
  e_shamed[/"shamed (failed)"/]
  e_kept[/"kept (failed)"/]
  begin --> s_feld
  s_feld --> s_who
  s_feld --> s_home
  s_feld -->|"Margaret Mercer"| e_returned
  s_feld -->|"Margaret Mercer"| e_shamed
  s_feld -->|"Margaret Mercer"| e_kept
```

| Step | Where | With | Comes open | Done |
|---|---|---|---|---|
| Redeem your father's watch at A. Feld, Loans, by the Canal Market. | A. Feld, Loans | Abe Feld | at once | Abe Feld: "Here's fourteen ($14)." [$14 on him]; Abe Feld: "It was my father's. What did you give her for it?" [respect above 2 and $9 on him **or** liking for him above 2 and $9 on him]; Abe Feld: "You're going to hand it to me, Mr. Feld." |
| There was a receipt folded in the case. Ask Sister Benedicta about it. *(optional)* | The Canal Street Kitchen | Sister Benedicta | "Redeem your father's watch at A. Feld, Loans, by the..." done | Sister Benedicta: "Did my mother bring you nine dollars, Sister?" |
| Take it up with your mother. | Mrs. Mercer's flat | Margaret Mercer | "Redeem your father's watch at A. Feld, Loans, by the..." done | with the outcome |

**Outcomes**

- **`returned`**: The watch is back on the sideboard. It's right twice a day, which is more than she says for most people.
  - How: Margaret Mercer: "(Put the watch on the sideboard.)" [flag `feld_leaned` not set]; Margaret Mercer: "You pawned Pa's watch for the Kitchen's coal." ["There was a receipt folded in the case. Ask Sister..." done and flag `feld_leaned` not set]
  - Leaves behind: Margaret Mercer remembers a favour (brought back the watch); liking +0.3
  - Later: changes what can be done in "Mr. Rourke's Ham"
  - Later: Margaret Mercer speaks of it
- **`shamed`** (failed): She wouldn't have it, not got like that. It's in your pocket, and it's very loud.
  - How: Margaret Mercer: "(Put the watch on the sideboard.)" [flag `feld_leaned` set]
  - Leaves behind: Margaret Mercer holds it against him (leaned on Abe Feld); liking -0.4; sets the flag `pa_watch`
  - Shuts "Mr. Rourke's Ham" `table`: She'd go to Rourke's table for the sake of the watch, and only for that.
- **`kept`** (failed): She thinks it was sold. It's in your pocket.
  - How: Margaret Mercer: "It was sold, Ma. I was too late."
  - Leaves behind: sets the flag `pa_watch`
  - Later: Margaret Mercer speaks of it
  - Shuts "Mr. Rourke's Ham" `table`: She'd go to Rourke's table for the sake of the watch, and only for that.

**Whatever the outcome**

- a way into "Mr. Rourke's Ham"

<a id="mercer_ham"></a>
### Mr. Rourke's Ham

`mercer_ham` · story · from Margaret Mercer · the last of its storyline so far

> Every Christmas Rourke sends your mother a ham. This year there's a card with it: he wants her at his table in the Copper Owl, on the Saturday, in front of everybody.

- **Begins when:** "The Good Watch" ended, any way **or** "Coal for Canal Street" settled
- **Known reward:** None. It's a ham.
- **Note:** The first time Danny's two houses want him on the same evening. No answer turns him against Rourke; two of them cost Rourke's good will.

```mermaid
flowchart LR
  begin((Margaret Mercer))
  s_answer["Take the ham and the card back to Rourke at the Copper Owl"]
  s_soup["Or find it another home. The Canal Street Kitchen could... (optional)"]
  e_returned(["returned"])
  e_excused(["excused"])
  e_table(["table"])
  e_kitchen(["kitchen"])
  begin --> s_answer
  begin --> s_soup
  begin -->|"Rourke"| e_returned
  begin -->|"Rourke"| e_excused
  begin -->|"Rourke"| e_table
  begin -->|"Sister Benedicta"| e_kitchen
```

| Step | Where | With | Comes open | Done |
|---|---|---|---|---|
| Take the ham and the card back to Rourke at the Copper Owl. | The Copper Owl | Rourke | at once | with the outcome |
| Or find it another home. The Canal Street Kitchen could make a ham go a long way. *(optional)* | The Canal Street Kitchen | Sister Benedicta | at once | with the outcome |

**Outcomes**

- **`returned`**: You told Rourke no, on her behalf, to his face. The ham went home with one of the band.
  - How: Rourke: "Nothing. She won't sit at your table."
  - Leaves behind: Rourke's trust -8; sets the flag `rourke_slighted`; Margaret Mercer remembers a favour (took back the ham); respect +0.4
  - Later: Margaret Mercer speaks of it
  - Shuts "The Alderman's Thumb" `rourke`: Rourke makes no telephone calls for a man whose mother won't sit down with him.
- **`excused`**: She was poorly, you said. Rourke sent flowers, and she had to stay in for a week to have been ill.
  - How: Rourke: "She's poorly. She was sorry about Saturday."
  - Leaves behind: he lied to Rourke; Margaret Mercer holds it against him (was made out to be ill)
  - Later: Margaret Mercer speaks of it
- **`table`**: She sat at Rourke's table for one hour with her coat on. Everybody saw it.
  - How: Rourke: "She'll come. I'll bring her myself." ["The Good Watch" ended as `returned`]
  - Leaves behind: Rourke's trust +8; weight in the city +1; Margaret Mercer holds it against him (sat at Rourke's table)
  - Later: Margaret Mercer speaks of it
- **`kitchen`**: Eleven hundred bowls had a ham in them somewhere.
  - How: Sister Benedicta: "It's Mr. Rourke's. It's yours now."
  - Leaves behind: Rourke's trust -3; sets the flag `rourke_slighted`; liking +0.6; Sister Benedicta remembers a favour; Margaret Mercer remembers a favour (gave away the ham); the paper has it: *HAM IN SOUP; NONE ASK WHOSE*
  - Later: a way into "Somebody to Say It"
  - Shuts "The Alderman's Thumb" `rourke`: He read about his ham in the newspaper. He makes no telephone calls for you.

**Whatever the outcome**

- Margaret Mercer speaks of it
- Abe Feld speaks of it

## A Man of the People

*Main storyline.* Canal Street has started to ask for him by name. It isn't always for the reason he's used to.

```mermaid
flowchart LR
  subgraph mercer_arc["The Mercer Family"]
    mercer_ham["Mr. Rourke's Ham"]
  end
  subgraph people_arc["A Man of the People"]
    people_coal{{"Coal for Canal Street"}}
    people_voice["Somebody to Say It"]
  end
  people_coal -->|"settled"| people_voice
  mercer_ham -->|"kitchen"| people_voice
  cpeople_voice1>"liking for him above 2"] --> people_voice
```

<a id="people_coal"></a>
### Coal for Canal Street

`people_coal` · chance, gone after 5 nights · from Sister Benedicta

> Two tons of coal have been given to the Canal Street Kitchen, and they're sitting in Mrs. Marquis's yard. Somebody is stopping the trucks.

- **Begins when:** from the start
- **Known reward:** Soup
- **Goes by:** 5 nights after it first could be had. The coal went to somebody with a permit. The Kitchen's cold till noon. Leaves behind: sets the flag `kitchen_cold`; the paper has it: *KITCHEN ON CANAL STREET SHUTS MORNINGS*; liking -0.2. (only if he had been asked)
- **Note:** The first sight of the man in "Tickets to a Ball": two dollars a ton, for a permit there is no such thing as.
- **Note:** Selling or missing it doesn't shut the storyline: liking above 2, or the ham, leads to the next part as well.

```mermaid
flowchart LR
  begin((Sister Benedicta))
  s_yard["See Hattie Marquis about the coal, at Marquis Oil & Fuel..."]
  s_load["Bring a car, any car, to the door of Marquis Oil & Fuel,..."]
  s_haul["Or have Mick Tobin haul it (optional)"]
  s_drive["Drive the coal to the door of the Canal Street Kitchen"]
  e_delivered(["delivered"])
  e_hauled(["hauled"])
  e_sold[/"sold (failed)"/]
  begin --> s_yard
  s_yard --> s_load
  s_yard --> s_haul
  s_load --> s_drive
  s_yard -->|"Mick Tobin"| e_hauled
  s_load -->|"Augustus Harmon"| e_sold
  s_drive --> e_delivered
```

| Step | Where | With | Comes open | Done |
|---|---|---|---|---|
| See Hattie Marquis about the coal, at Marquis Oil & Fuel in the Yards. | Marquis Oil & Fuel | Hattie Marquis | at once | Hattie Marquis: "I've come for the Kitchen's coal." |
| Bring a car, any car, to the door of Marquis Oil & Fuel, and sit in it while the sacks go in. | Marquis Oil & Fuel |  | "See Hattie Marquis about the coal, at Marquis Oil & Fuel..." done | by itself: before the door of Marquis Oil & Fuel and in a car |
| Or have Mick Tobin haul it. *(optional)* | Tobin Haulage | Mick Tobin | "See Hattie Marquis about the coal, at Marquis Oil & Fuel..." done and not yet "Bring a car, any car, to the door of Marquis Oil & Fuel,..." done | with the outcome |
| Drive the coal to the door of the Canal Street Kitchen. | The Canal Street Kitchen |  | "Bring a car, any car, to the door of Marquis Oil & Fuel,..." done | by itself: before the door of The Canal Street Kitchen and in a car |

**Outcomes**

- **`delivered`**: You drove it there yourself, and carried the last sack in on your own back. People saw.
  - How: by itself: "Drive the coal to the door of the Canal Street Kitchen" done
  - Leaves behind: Sister Benedicta remembers a favour (brought the coal); liking +0.8; respect +0.2; clears the flag `kitchen_cold`; the paper has it: *'DIMES' MERCER CARRIES COAL*
  - Later: Sister Benedicta speaks of it
- **`hauled`**: Tobin's truck took it, and nobody asked it for a permit.
  - How: Mick Tobin: "Six dollars ($6)." [$6 on him]; Mick Tobin: "For nothing, Mick. For the bowls." [Mick Tobin likes him]
  - Leaves behind: Sister Benedicta remembers a favour (sent the coal); Mick Tobin remembers a favour; liking +0.4; clears the flag `kitchen_cold`
- **`sold`** (failed): Harmon's furnace had it. Fourteen dollars.
  - How: Augustus Harmon: "Fourteen."
  - Leaves behind: he gets $14; Sister Benedicta holds it against him (sold the Kitchen's coal); Margaret Mercer holds it against him; liking -1; sets the flag `kitchen_cold`; the paper has it: *KITCHEN ON CANAL STREET SHUTS MORNINGS*
  - Later: Hattie Marquis speaks of it

**Whatever the outcome**

- a way into "Mr. Rourke's Ham" (if settled)
- a way into "Somebody to Say It" (if settled)
- A man in the line speaks of it (if settled)

<a id="people_voice"></a>
### Somebody to Say It

`people_voice` · story · from A man with number 88 · the last of its storyline so far

> The Relief Station calls numbers, and it skips. The man with number 88 has written down which.

- **Begins when:** "Coal for Canal Street" settled **or** "Mr. Rourke's Ham" ended as `kitchen` **or** liking for him above 2
- **Known reward:** Nothing he can pay
- **Once taken on:** ends by itself as `lapsed` after 6 nights

```mermaid
flowchart LR
  begin((A man with number 88))
  s_list["Find out from Percy Applegate, at the Relief Station, why..."]
  s_voice["Decide who hears of it. Rose Kowalczyk has a hall full of..."]
  s_press["Ida Bergstrom at the Clarion prints lists (optional)"]
  s_trade["The green pencil is Alderman Doran's. His precinct... (optional)"]
  e_spoke(["spoke"])
  e_printed(["printed"])
  e_traded(["traded"])
  e_lapsed[/"lapsed (failed)"/]
  begin --> s_list
  s_list --> s_voice
  s_list --> s_press
  s_list --> s_trade
  s_list -->|"Rose Kowalczyk"| e_spoke
  s_list -->|"Ida Bergstrom"| e_printed
  s_list -->|"The precinct captain"| e_traded
  begin -.->|"after 6 nights"| e_lapsed
```

| Step | Where | With | Comes open | Done |
|---|---|---|---|---|
| Find out from Percy Applegate, at the Relief Station, why the numbers skip. | Municipal Relief Station | Percy Applegate | at once | Percy Applegate: "You've a wife, Percy. So have they."; Percy Applegate: "Look out of the window for a minute ($5)." [$5 on him]; Percy Applegate: "Lift your elbow." [fear of him above 2] |
| Decide who hears of it. Rose Kowalczyk has a hall full of people who'd listen. | Magyar Workers' Hall | Rose Kowalczyk | "Find out from Percy Applegate, at the Relief Station, why..." done | with the outcome |
| Ida Bergstrom at the Clarion prints lists. *(optional)* | The Halloran Clarion | Ida Bergstrom | "Find out from Percy Applegate, at the Relief Station, why..." done | with the outcome |
| The green pencil is Alderman Doran's. His precinct captain might rather settle it quietly. *(optional)* | Ald. Doran's Ward Office | The precinct captain | "Find out from Percy Applegate, at the Relief Station, why..." done | with the outcome |

**Outcomes**

- **`spoke`**: You got up on a chair in the Workers' Hall and read out forty-one names. They walked over to the station together.
  - How: Rose Kowalczyk: "(Get up on the chair.)"
  - Leaves behind: liking +1.2; respect +0.4; Rose Kowalczyk remembers a favour (stood on the chair); The precinct captain holds it against him (read out the list); Rourke's trust -3; sets the flag `relief_open`; the paper has it: *CROWD WALKS TO RELIEF STATION; FORTY-ONE SERVED*
  - Later: changes what can be done in "The Alderman's Thumb"
  - Later: A man with number 88 speaks of it
  - Later: Percy Applegate speaks of it
  - Later: The precinct captain speaks of it
  - Later: The precinct captain speaks of it
- **`printed`**: The Clarion printed the list, with the ticks on. It worked, for whoever reads the Clarion.
  - How: Ida Bergstrom: "Print it."
  - Leaves behind: liking +0.5; Ida Bergstrom remembers a favour; Percy Applegate holds it against him (got him into the paper); The precinct captain holds it against him; sets the flag `relief_open`; the paper has it: *ALDERMAN'S PENCIL IN RELIEF LIST*
  - Shuts "The Alderman's Thumb" `crowd`: Nobody comes out into the street for a newspaper. The hall has never heard him speak.
- **`traded`**: Ten families got their ticks. Number 88 was one. Thirty-one didn't.
  - How: The precinct captain: "Ten, then."
  - Leaves behind: weight in the city +1; The precinct captain remembers business done; liking -0.3; sets the flag `doran_favour`
  - Later: A man with number 88 speaks of it
  - Shuts "The Alderman's Thumb" `crowd`: He settled it in a back room, and the hall knows which one.
- **`lapsed`** (failed): They changed the pencil. It's blue now, and nobody can prove a thing.
  - How: after 6 nights
  - Leaves behind: liking -0.3; A man with number 88 holds it against him
  - Shuts "The Alderman's Thumb" `crowd`: He was asked to say something, and he didn't.

**Whatever the outcome**

- a way into "The Alderman's Thumb"
- Sister Benedicta speaks of it
- A man in the line speaks of it

## Corruption Leech

*Side storyline.* Somebody small is living off everybody smaller.

```mermaid
flowchart LR
  subgraph leech_arc["Corruption Leech"]
    leech_tickets["Tickets to a Ball"]
    leech_book["What the Book Is Worth"]
  end
  leech_tickets -->|"any ending"| leech_book
  leech_tickets -.->|"book / bought opens a talk"| leech_book
```

<a id="leech_tickets"></a>
### Tickets to a Ball

`leech_tickets` · side · from Mr. Novak

> Mr. Novak has bought nine tickets to a Policemen's Benevolent Ball. Two dollars every month. Nobody has ever been to it.

- **Begins when:** from the start
- **Known reward:** Mr. Novak would take it kindly
- **Note:** The precinct captain sits in Alderman Doran's office; the police precinct has nothing to do with it. Hollis says so.

```mermaid
flowchart LR
  begin((Mr Novak))
  s_ball["Ask at the Seventh Precinct when the ball is. Officer..."]
  s_others["See whether anybody else has been buying. Tobias Weil... (optional)"]
  s_drawer["Find the ticket book. A precinct captain keeps such..."]
  s_buy["Or ask Roz Tierney, who sells true things for money (optional)"]
  e_book(["book"])
  e_bought[/"bought (failed)"/]
  begin --> s_ball
  begin --> s_others
  s_ball --> s_drawer
  s_ball --> s_buy
  s_ball -->|"The alderman's desk"| e_book
  s_ball -->|"Roz Tierney"| e_book
  s_ball -->|"The precinct captain"| e_bought
```

| Step | Where | With | Comes open | Done |
|---|---|---|---|---|
| Ask at the Seventh Precinct when the ball is. Officer Hollis answers questions, after six. | Seventh Precinct House | Officer Hollis | at once | Officer Hollis: "When's the Benevolent Ball?" |
| See whether anybody else has been buying. Tobias Weil never went to a dance in his life. *(optional)* | T. Weil, Tailor | Tobias Weil | at once | Tobias Weil: "Do you dance, Mr. Weil?" |
| Find the ticket book. A precinct captain keeps such things locked up, in his alderman's desk. | Ald. Doran's Ward Office | The alderman's desk | "Ask at the Seventh Precinct when the ball is. Officer..." done | with the outcome |
| Or ask Roz Tierney, who sells true things for money. *(optional)* | R. Tierney, Confidential Inquiries | Roz Tierney | "Ask at the Seventh Precinct when the ball is. Officer..." done | with the outcome |

**Outcomes**

- **`book`**: You've got the stub book: forty shops, two dollars a month, four years.
  - How: The alderman's desk: "(Put your knife in it.)"; The alderman's desk: "(Weil said it falls open. Lift the front, and press.)" ["See whether anybody else has been buying. Tobias Weil..." done]; Roz Tierney: "Ten dollars ($10)." [$10 on him]
  - Leaves behind: Mr. Novak remembers a favour (found the ball); liking +0.2; sets the flag `leech_book`
  - Later: changes what can be done in "What the Book Is Worth"
- **`bought`** (failed): He gave you twenty-five dollars, and Mr. Novak bought another ticket.
  - How: The precinct captain: "(Take it.)"
  - Leaves behind: he gets $25; Mr. Novak holds it against him (sold him out); liking -0.4; weight in the city +0.5
  - Later: changes what can be done in "What the Book Is Worth"

**Whatever the outcome**

- a way into "What the Book Is Worth"

<a id="leech_book"></a>
### What the Book Is Worth

`leech_book` · side · from Mr. Novak · the last of its storyline so far

> Forty shops have paid for a ball that never was. The book that says so is worth something, to whoever ends up holding it.

- **Begins when:** "Tickets to a Ball" ended, any way
- **Known reward:** That depends who you give it to

```mermaid
flowchart LR
  begin((Mr Novak))
  s_book["Get hold of the stub book, out of the alderman's desk"]
  s_use["Take it to Sergeant Riley at the Seventh Precinct, who..."]
  s_face["Or show it to the man himself (optional)"]
  e_law(["law"])
  e_shop(["shop"])
  e_leash(["leash"])
  begin --> s_book
  s_book --> s_use
  s_book --> s_face
  s_book -->|"Sgt. Riley"| e_law
  s_book -->|"The precinct captain"| e_shop
  s_book -->|"The precinct captain"| e_leash
```

| Step | Where | With | Comes open | Done |
|---|---|---|---|---|
| Get hold of the stub book, out of the alderman's desk. | Ald. Doran's Ward Office | The alderman's desk | at once | by itself: flag `leech_book` set |
| Take it to Sergeant Riley at the Seventh Precinct, who has been waiting for one of these. | Seventh Precinct House | Sgt. Riley | "Get hold of the stub book, out of the alderman's desk" done | with the outcome |
| Or show it to the man himself. *(optional)* | Ald. Doran's Ward Office | The precinct captain | "Get hold of the stub book, out of the alderman's desk" done | with the outcome |

**Outcomes**

- **`law`**: Riley has the book. The captain's out on bail, and the shops have their Fridays back.
  - How: Sgt. Riley: "Take it."
  - Leaves behind: clears the flag `leech_book`; sets the flag `leech_out`; Sgt. Riley remembers a favour; Mr. Novak remembers a favour; liking +0.8; Rourke's trust -3; police heat -1; the paper has it: *'POLICEMEN'S BALL' NEVER HELD; CAPTAIN HELD INSTEAD*
  - Later: The precinct captain speaks of it
  - Later: Mr. Novak speaks of it
  - Later: The precinct captain speaks of it
  - Shuts "The Alderman's Thumb" `traded`: The book is evidence now. It can't be shown to an alderman across a desk.
- **`shop`**: Every shop got its money back, in envelopes, by Saturday. You still have the book.
  - How: The precinct captain: "Every shop gets its money back. By Saturday."
  - Leaves behind: The precinct captain is afraid of him; The precinct captain holds it against him; Mr. Novak remembers a favour (got him his money back); Tobias Weil remembers a favour; liking +0.9; respect +0.5; the paper has it: *SHOPS FIND THEIR MONEY IN ENVELOPES*
  - Later: Mr. Novak speaks of it
  - Later: The precinct captain speaks of it
- **`leash`**: The ball goes on. Three dollars a night of it is yours.
  - How: The precinct captain: "Three dollars a night. You bring it to me."
  - Leaves behind: The precinct captain is afraid of him; Mr. Novak holds it against him; liking -0.6; weight in the city +1.5
  - Later: Mr. Novak speaks of it
  - Later: every night: he gets $3

**Whatever the outcome**

- a way into "The Alderman's Thumb"

## Political Squeeze

*Main storyline.* The ward has two hands, and each of them wants something out of his pocket.

```mermaid
flowchart LR
  subgraph people_arc["A Man of the People"]
    people_voice["Somebody to Say It"]
  end
  subgraph leech_arc["Corruption Leech"]
    leech_book["What the Book Is Worth"]
  end
  subgraph squeeze_arc["Political Squeeze"]
    squeeze_bills(["Paper the Ward"])
    squeeze_vise["The Alderman's Thumb"]
  end
  leech_book -->|"any ending"| squeeze_vise
  people_voice -->|"any ending"| squeeze_vise
  squeeze_bills -->|"more than 1 time"| squeeze_vise
  people_voice -.->|"spoke opens crowd"| squeeze_vise
  people_voice --x|"printed / traded / lapsed shuts crowd"| squeeze_vise
  leech_book --x|"law shuts traded"| squeeze_vise
```

<a id="squeeze_bills"></a>
### Paper the Ward

`squeeze_bills` · paid job, again after 2 nights · from June Halloway

> Two hundred handbills, and three doors to leave them at: Novak's, the Workers' Hall and Mrs. Dunphy's.

- **Begins when:** from the start
- **Known reward:** $4 from June Halloway, or $5 from Alderman Quilty
- **Once taken on:** ends by itself as `lapsed` after 3 nights
- **Note:** Whoever hands Danny the bills pays for them. Quilty also buys June's, by weight.
- **Note:** Doing it twice is a way into "The Alderman's Thumb" for a Danny who has kept out of everything else.

```mermaid
flowchart LR
  begin((June Halloway))
  s_grocery["Leave handbills at Novak's Grocery"]
  s_hall["Leave handbills at the Magyar Workers' Hall"]
  s_board["Leave handbills in Mrs. Dunphy's front hall"]
  s_june["They're all up. June Halloway owes you $4"]
  s_quilty["They're all up. Alderman Quilty owes you $5"]
  e_league(["league"])
  e_ward(["ward"])
  e_pulped[/"pulped (failed)"/]
  e_lapsed[/"lapsed (failed)"/]
  begin --> s_grocery
  begin --> s_hall
  begin --> s_board
  s_grocery --> s_june
  s_hall --> s_june
  s_board --> s_june
  s_grocery --> s_quilty
  s_hall --> s_quilty
  s_board --> s_quilty
  s_board -->|"June Halloway"| e_league
  s_board -->|"Ald. Quilty"| e_ward
  begin -->|"Ald. Quilty"| e_pulped
  begin -.->|"after 3 nights"| e_lapsed
```

| Step | Where | With | Comes open | Done |
|---|---|---|---|---|
| Leave handbills at Novak's Grocery. | Novak's Grocery |  | at once | by itself: in Novak's Grocery |
| Leave handbills at the Magyar Workers' Hall. | Magyar Workers' Hall |  | at once | by itself: in Magyar Workers' Hall |
| Leave handbills in Mrs. Dunphy's front hall. | Mrs. Dunphy's Boarding House |  | at once | by itself: in Mrs. Dunphy's Boarding House |
| They're all up. June Halloway owes you $4. | Citizens' League for Clean Government | June Halloway | "Leave handbills at Novak's Grocery" done and "Leave handbills at the Magyar Workers' Hall" done and "Leave handbills in Mrs. Dunphy's front hall" done and flag `bills_quilty` not set | with the outcome |
| They're all up. Alderman Quilty owes you $5. | Ald. Quilty's Ward Office | Ald. Quilty | "Leave handbills at Novak's Grocery" done and "Leave handbills at the Magyar Workers' Hall" done and "Leave handbills in Mrs. Dunphy's front hall" done and flag `bills_quilty` set | with the outcome |

**Outcomes**

- **`league`**: The League's bills are up, and June paid you out of her lunch.
  - How: June Halloway: "They're up. All three."
  - Leaves behind: he gets $4; liking +0.1; June Halloway remembers business done; clears the flag `bills_quilty`
- **`ward`**: VOTE EARLY, say three more walls.
  - How: Ald. Quilty: "They're up, Alderman."
  - Leaves behind: he gets $5; weight in the city +0.5; Ald. Quilty remembers business done; clears the flag `bills_quilty`
- **`pulped`** (failed): Two hundred of June's handbills are keeping Quilty's stove in.
  - How: Ald. Quilty: "Six dollars." [flag `bills_quilty` not set]
  - Leaves behind: he gets $6; June Halloway holds it against him; Ald. Quilty remembers business done; liking -0.2; clears the flag `bills_quilty`
- **`lapsed`** (failed): They got wet. You found them in your coat on the third day.
  - How: after 3 nights
  - Leaves behind: clears the flag `bills_quilty`

**Whatever the outcome**

- a way into "The Alderman's Thumb"

<a id="squeeze_vise"></a>
### The Alderman's Thumb

`squeeze_vise` · story · from Ald. Quilty · the last of its storyline so far

> Quilty wants your name at the top of a list, and two hundred more under it. If he doesn't get them, the Canal Street Kitchen will turn out to be unsafe.

- **Begins when:** "What the Book Is Worth" ended, any way **or** "Somebody to Say It" ended, any way **or** "Paper the Ward" done more than 1 time
- **Known reward:** The Kitchen
- **Once taken on:** ends by itself as `shut` after 5 nights
- **Note:** Every road through the other three storylines gives Danny something to answer with. Signing, or the records at City Hall and the Clarion, are there for a Danny who has none of it.

```mermaid
flowchart LR
  begin((Ald Quilty))
  s_answer["Answer Alderman Quilty, within five nights"]
  s_lot["Somebody had the Kitchen's lot out of the records at City... (optional)"]
  s_print["Ida Bergstrom would like to know who bought the Kitchen's... (optional)"]
  s_stubs["You still have the captain's stub book. Quilty would give... (optional)"]
  s_crowd["Rose Kowalczyk has a hall full of people who have heard... (optional)"]
  s_word["Rourke could settle it with one telephone call. You'd owe... (optional)"]
  e_bent(["bent"])
  e_traded(["traded"])
  e_printed(["printed"])
  e_crowd(["crowd"])
  e_rourke(["rourke"])
  e_shut[/"shut (failed)"/]
  begin --> s_answer
  begin --> s_lot
  s_lot --> s_print
  begin --> s_stubs
  begin --> s_crowd
  begin --> s_word
  begin -->|"Ald. Quilty"| e_bent
  begin -->|"Ald. Quilty"| e_traded
  s_lot -->|"Ida Bergstrom"| e_printed
  begin -->|"Rose Kowalczyk"| e_crowd
  begin -->|"Rourke"| e_rourke
  begin -.->|"after 5 nights"| e_shut
```

| Step | Where | With | Comes open | Done |
|---|---|---|---|---|
| Answer Alderman Quilty, within five nights. | Ald. Quilty's Ward Office | Ald. Quilty | at once | with the outcome |
| Somebody had the Kitchen's lot out of the records at City Hall lately. Look it up. *(optional)* | City Hall | The records | at once | The records: "(Look up the Kitchen's lot.)" |
| Ida Bergstrom would like to know who bought the Kitchen's lot. *(optional)* | The Halloran Clarion | Ida Bergstrom | "Somebody had the Kitchen's lot out of the records at City..." done | with the outcome |
| You still have the captain's stub book. Quilty would give a good deal to see Doran embarrassed. *(optional)* | Ald. Quilty's Ward Office | Ald. Quilty | flag `leech_book` set | with the outcome |
| Rose Kowalczyk has a hall full of people who have heard you speak. *(optional)* | Magyar Workers' Hall | Rose Kowalczyk | "Somebody to Say It" ended as `spoke` | with the outcome |
| Rourke could settle it with one telephone call. You'd owe him for it. *(optional)* | The Copper Owl | Rourke | Rourke's trust above 64 and flag `rourke_slighted` not set | with the outcome |

**Outcomes**

- **`bent`**: You signed. The Kitchen's as safe as houses, and Quilty has your name in his drawer.
  - How: Ald. Quilty: "(Sign it.)"
  - Leaves behind: sets the flag `quilty_man`; weight in the city +2; Rourke's trust +2; liking -0.6; Ald. Quilty remembers business done
  - Later: Ald. Quilty speaks of it
- **`traded`**: Quilty has Doran's captain by the collar, and he's forgotten all about the Kitchen.
  - How: Ald. Quilty: "I've brought you something better. (Show him the stub book.)" [flag `leech_book` set]
  - Leaves behind: clears the flag `leech_book`; Ald. Quilty remembers business done; The precinct captain holds it against him; weight in the city +1; respect +0.5
- **`printed`**: ALDERMAN SELLS KITCHEN'S LOT TO SELF. He's sold it back since, for a dollar.
  - How: Ida Bergstrom: "1931. Page two hundred and eight."
  - Leaves behind: Ida Bergstrom remembers a favour; Sister Benedicta remembers a favour; Ald. Quilty holds it against him (got him into the paper); liking +0.8; the paper has it: *ALDERMAN SELLS KITCHEN'S LOT TO SELF*
  - Later: Ald. Quilty speaks of it
- **`crowd`**: Four hundred people stood in front of Quilty's office with bowls. Nobody shouted. He came out in the end and asked what soup it was.
  - How: Rose Kowalczyk: "Tell them to bring a bowl." ["Somebody to Say It" ended as `spoke`]
  - Leaves behind: Rose Kowalczyk remembers a favour; Sister Benedicta remembers a favour; Ald. Quilty holds it against him (brought the street to his door); liking +1.5; respect +0.8; the paper has it: *FOUR HUNDRED WITH BOWLS AT ALDERMAN'S DOOR*
  - Later: Ald. Quilty speaks of it
- **`rourke`**: Rourke rang him up. It took one minute, and most of that was the operator.
  - How: Rourke: "I'll remember." [Rourke's trust above 64 and flag `rourke_slighted` not set]
  - Leaves behind: Rourke's trust -6; weight in the city +0.5; Sister Benedicta remembers a favour; Ald. Quilty holds it against him; sets the flag `rourke_owed`
- **`shut`** (failed): There's a notice on the Kitchen's door, and a chain through the handles till noon.
  - How: after 5 nights
  - Leaves behind: sets the flag `kitchen_cold`; Sister Benedicta holds it against him; Margaret Mercer holds it against him; liking -1; the paper has it: *KITCHEN CHAINED BY ORDER; FLOOR SAID UNSOUND*
  - Later: Margaret Mercer speaks of it

**Whatever the outcome**

- Sister Benedicta speaks of it (if settled)

## What the city remembers

Flags the quests set or ask after. They stay in the save.

| Flag | Set by | Cleared by | Asked after by |
|---|---|---|---|
| `bills_quilty` | "Paper the Ward" | "Paper the Ward", "Paper the Ward" `lapsed`, "Paper the Ward" `league`, "Paper the Ward" `pulped`, "Paper the Ward" `ward` | "Paper the Ward" |
| `doran_favour` | "Somebody to Say It" `traded` |  |  |
| `feld_leaned` | "The Good Watch" |  | "The Good Watch", Abe Feld's greeting |
| `kitchen_cold` | "Coal for Canal Street" `missed`, "Coal for Canal Street" `sold`, "The Alderman's Thumb" `shut`, a story of U011, by night | "Coal for Canal Street" `delivered`, "Coal for Canal Street" `hauled`, Sister Benedicta (U011) | A man in the line's greeting, Margaret Mercer (U011), Sister Benedicta (U011), Sister Benedicta's greeting |
| `leech_book` | "Tickets to a Ball" `book`, "What the Book Is Worth" | "The Alderman's Thumb" `traded`, "What the Book Is Worth" `law` | "The Alderman's Thumb", "What the Book Is Worth", every night |
| `leech_out` | "What the Book Is Worth" `law` |  |  |
| `pa_watch` | "The Good Watch" `kept`, "The Good Watch" `shamed` |  |  |
| `quilty_man` | "The Alderman's Thumb" `bent` |  |  |
| `relief_open` | "Somebody to Say It" `printed`, "Somebody to Say It" `spoke` |  |  |
| `rourke_owed` | "The Alderman's Thumb" `rourke` |  |  |
| `rourke_slighted` | "Mr. Rourke's Ham" `kitchen`, "Mr. Rourke's Ham" `returned` |  | "The Alderman's Thumb" |
| `strand_out` | a story of U011, by night |  | "Paper the Ward" |

