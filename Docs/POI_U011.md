# U011: places of interest

Made by `Tools/city/inventory.py` from the game's own data (`Resources/Data/venues.txt`, `Resources/Data/affairs.txt`). Change those and run it again.

## The count

| | Before (U010.5) | New in U011 | Now |
| --- | ---: | ---: | ---: |
| Riverside Ward | 15 | 15 | 30 |
| Halloran Square | 9 | 12 | 21 |
| Riverfront Yards | 9 | 11 | 20 |
| Canal Market | 11 | 11 | 22 |
| Lincoln Terrace | 8 | 8 | 16 |
| Under the streets | 3 | 0 | 3 |
| **Together** | **55** | **57** | **112** (+103.6 %) |

**What counts:** a place Danny can go into or use, with a purpose of its own: a service, a person worth talking to, work, a story, information, or something to do.

**What does not:** more floors of one building, ordinary flats, stair halls and nameless shops with stock talk, scenery, street lamps, telephone booths, manholes, police posts, shut doors, and the same place twice. The subway's stations, the sewers' and the tunnel's shafts count once for each network.

**The count before** is generous on purpose: where it was arguable (a shop with little to it, a church that is only open), it was counted, because a higher starting number makes doubling harder. A strict count would be nearer 40. None of the 55 was taken away or counted again; the ordinary rooms that the new places replaced were never in it.

The smoke run (`-smoke <folder> u011`, `u011doors1` to `4`) goes into every new place by its street door, checks that everybody in it can be reached and answers, and goes out again.

### The 55 from before

- **Riverside Ward:** The Copper Owl, The Back Room (Augie's card room), The Gaming Room, Sal's barber shop, Novak's Grocery, Lindqvist Hardware, Marlowe Flats (Danny's home), Doc Pettibone's animal hospital, Local 9's hall, Ald. Quilty's ward office, Doyle's Garage, The Back Number (speakeasy), The Starch Room (speakeasy), The Top Cushion (speakeasy), Hotel Marlowe.
- **Halloran Square:** Ald. Doran's ward office, City Hall, The Regulars' Club, The Evening Ledger, St. Brendan's, Halloran Drugs, Kowalski Bakery, Rosie's Cafe, The Bijou (Mr. Feeney).
- **Riverfront Yards:** North Branch Freight, Dutch's Night Lunch, Polk's yard, Union Transit, Keeler Cold Storage, Solberg Storage, The customs shed, The Anchor, Brennan Coal & Ice.
- **Canal Market:** Canal Market Hall, The Golden Lantern, Feld's pawnshop, Hotel Bohemia, Sokol Hall, Canal Street Baths, Rubin's, Novotny's, Dvorak's Bakery, Market Street Garage, St. Casimir's.
- **Lincoln Terrace:** The Belvedere, Paradise Ballroom, The Hothouse (speakeasy), Greenlawn Cemetery, Chez Antoine, The Silver Slipper, The Lakeside florist, The motor livery.
- **Under the streets:** The subway, The sewers, The freight tunnel.

## The new places

### Riverside Ward

**The City Morgue** (`morgue`, civic)  
The county's cold room, open all night because its customers come at all hours. Ignatius Flood signs them in.

- For: Information on the dead; Corrigan's evenings; the certificates nobody should have believed.
- Open: always open
- People: Ignatius Flood, Sgt. Corrigan (9 pm to 11:30 pm)
- Connections: The undertaker, the backroom doctor, the precinct.
- Influence: City. Small money changes hands over what is written down.
- Map: on every map from the start

**Morrow & Daughter, Undertakers** (`funeral`, trade)  
An undertaker's front parlour, laid out like a drawing room in which everybody has stopped talking. The Morrows live upstairs and work down here till two.

- For: The man who reads death certificates for the handwriting. Where a killing goes to be made respectable.
- Open: 9 am to 2 am
- People: Ezra Morrow, Lenore Morrow
- Connections: The morgue, Dr. Fell, Greenlawn, every family in the ward sooner or later.
- Influence: Honest, to the point of danger.
- Map: on every map from the start

**Keogh's Gymnasium** (`gym`, sport)  
A warehouse with a ring in it. By day it smells of liniment and hope. Saturdays after ten there are two hundred men in here, and the ring has a light over it.

- For: Boxers, trainers, bets; the fifth round.
- Open: 10 am to 4 am
- People: Packy Keogh, Joey Maslanka (noon to 2 am), Stella Maslanka (10 pm to 1 am), Whisper (8 pm to 3 am)
- Connections: The bookmakers, Wrobel's money, the Maslanka family.
- Influence: Keogh pays nobody. It shows in the roof.
- Map: on every map from the start

**T. Weil, Tailor** (`tailor`, trade)  
Tobias Weil sews till ten because the light is paid for. A suit off his table makes a man look like somebody else, which some men need.

- For: A new suit: the police are looking for the old one.
- Open: 8 am to 10 pm
- People: Tobias Weil
- Connections: Krantz, who holds a paper with his name on it.
- Influence: Honest, and in debt.
- Map: on every map from the start

**Mrs. Mercer's flat** (`mother`, home)  
Two rooms and a range. Margaret Mercer has kept the same geranium alive since 1919, and the same opinion of her son's employer.

- For: Danny's mother, and what she makes of it all. (Open: the larger story is not told here.)
- Open: 8 am to midnight
- People: Margaret Mercer
- Connections: The boarding house, the kitchen on Canal Street, the parish.
- Influence: None, and she'd like to keep it so.
- Map: on every map from the start

**Mrs. Dunphy's Boarding House** (`boarding`, lodging)  
Eleven rooms, nine lodgers, one bath. Supper at six, and the truth at about half past.

- For: A bed for a dollar; the widow's note; whoever has nowhere else this week.
- Open: always open
- People: Nell Dunphy, The Colonel (6 pm to 1 am), Moose Dugan (7 pm to 10 pm)
- Connections: Krantz, Danny's mother, the Colonel from the Workingmen's Palace.
- Influence: Honest. Squeezed.
- Map: on every map from the start

**Dr. Fell, Upstairs Rear** (`fell`, crook)  
No plate on the door, and a light at the back. Linus Fell was struck off in 1927 and has not missed a night's work since.

- For: Wounds seen to with no questions, by a man who will also sign for them.
- Open: 6 pm to 6 am
- People: Dr. Fell
- Connections: Corrigan, the Morrows, anybody who ever needed a paper to say "heart".
- Influence: Corrigan's, body and soul.
- Map: on no map until somebody tells him of it or he goes in

**Kit's, Hairdressing** (`kits`, trade)  
Two chairs and a permanent-wave machine that is not paid for. Kathleen Dolan came back from Detroit in October with one trunk and no explanation.

- For: The woman Danny used to be going to marry. (Open: what happened in Detroit is not told here.)
- Open: 10 am to 11 pm
- People: Kit Dolan, Sgt. Corrigan (7 pm to 8 pm)
- Connections: Danny's mother, Sal, and somebody who sends money orders.
- Influence: Unclear. She'd say the same.
- Map: on every map from the start

**Seventh Precinct House** (`precinct`, law)  
Green lamps, brown linoleum, and a desk built so that everybody has to look up. Not every copper in here takes money. The ones who don't are tired.

- For: Fines, bail, gossip; the honest sergeant and the other one.
- Open: always open
- People: Sgt. Riley, Officer Hollis (6 pm to 4 am), Sgt. Corrigan (midnight to 4 am), A man in the cell (8 pm to 6 am)
- Connections: Corrigan, the night court, the alderman, the Ledger.
- Influence: Divided.
- Map: on every map from the start

**The Woodshed** (`woodshed`, music)  
A coal cellar with the coal taken out. The bands come here when the paying places shut, to play what they like instead of what they're paid for.

- For: Music for its own sake; who was seen where; what the horns heard.
- Open: 8 pm to 6 am
- People: Silas Greer, Baby Lou Teague, Eph, behind the plank, Sgt. Corrigan (midnight to 4 am)
- Connections: The speakeasies' bands, the Paradise, the radio station.
- Influence: Nobody's. The coppers come for the music.
- Map: put on the map when Danny comes past its sign, hears of it or goes in

**R. Tierney, Confidential Inquiries** (`tierney`, trade)  
A frosted door, a bottle in the file under B, and a woman who used to be a Pinkerton until she was asked to photograph a strike committee's wives.

- For: She finds things out, for money. Sometimes she finds out for nothing, and tells nobody.
- Open: noon to 3 am
- People: Roz Tierney
- Connections: Society husbands, the alderman, the Clarion's editor.
- Influence: Her own.
- Map: put on the map when Danny comes past its sign, hears of it or goes in

**A. Belka, Shoes Mended** (`belka`, trade)  
Anton Belka knows everybody by their heels. Who leans, who runs, who has started walking on the other side of the street.

- For: Shoes; a tongue that can be trusted; the key to a flat that is nobody's.
- Open: 7 am to 10 pm
- People: Anton Belka
- Connections: The safe flat, the boarding house, the strikers.
- Influence: Himself. He has been neutral since Galicia.
- Map: put on the map when Danny comes past its sign, hears of it or goes in

**Fitz's Penny Arcade** (`arcade`, leisure)  
Eleven machines, nine of them working. Fitz left an arm at Belleau Wood and his tent at Anacostia Flats, and gives a free go to anybody with a bonus certificate.

- For: A punching machine, a fortune card, a soldier's grudge.
- Open: noon to 2 am
- People: Fitz
- Connections: The men's hotel, the Bonus marchers, the relief station.
- Influence: Honest. He pays Rourke's man a dollar and calls it "reparations".
- Map: put on the map when Danny comes past its sign, hears of it or goes in

**Madame Zora** (`zora`, leisure)  
Beads, incense, a glass ball, and Bessie Klump of Peoria, who has never seen the future but is seldom wrong about the past.

- For: What people tell a fortune teller, for a dollar.
- Open: 3 pm to 3 am
- People: Madame Zora
- Connections: Half the wives in the ward, and one or two of the husbands.
- Influence: Everybody's secrets, hardly any of their money.
- Map: put on the map when Danny comes past its sign, hears of it or goes in

**The Empty Flat** (`safeflat`, crook)  
A bed, a chair, a can of coffee. No name on the bell. Somebody pays the rent in stamps, three months ahead.

- For: A bed where nobody looks. Word about a man gets colder while he lies here.
- Open: always open
- People: nobody; it is a place to use
- Connections: Belka, who keeps the key; whoever came before.
- Influence: Nobody's. That is the point of it.
- Map: on no map until somebody tells him of it or he goes in

### Halloran Square

**Citizens' League for Clean Government** (`league`, politics)  
Bunting, a mimeograph, and forty volunteers who have never won anything. Paul Strand means to take Doran's chair in the spring.

- For: The price of a ward.
- Open: 10 am to 1 am
- People: Paul Strand (10 am to midnight), June Halloway
- Connections: Doran, Quilty, the Clarion, Mrs. Van Doren, and a donor who wants no receipt.
- Influence: That is the question.
- Map: on every map from the start

**Otis Fane, Photographic Studio** (`fane`, trade)  
Babies on bearskins, aldermen on chairs. Behind the curtain there is a second set of files, and a better camera.

- For: Portraits; and negatives.
- Open: 11 am to 1 am
- People: Otis Fane (11 am to 1 am)
- Connections: Judge Penhallow, No. 8, the society page.
- Influence: He thinks he owns people. Somebody owns him.
- Map: on every map from the start

**Silas Crane, Attorney at Law** (`crane`, crook)  
Mahogany, calf bindings, and a waiting room where nobody looks at anybody. Silas Crane has never lost a case he was paid twice for.

- For: A retainer: the next arrest costs less.
- Open: 10 am to midnight
- People: Silas Crane
- Connections: Quilty, Krantz, the night court, both sides of most things.
- Influence: Whoever paid last.
- Map: on every map from the start

**The Night Court** (`nightcourt`, law)  
Every drunk, fighter and streetwalker in the district comes before Judge Penhallow between six and four. He gives each of them about ninety seconds, and goes home alone.

- For: Justice by the minute; a judge with something to hide.
- Open: 6 pm to 4 am
- People: Judge Penhallow (6 pm to 4 am), Wilma Stitt, The next case (8 pm to 2 am)
- Connections: Fane, Crane, the precinct, No. 8.
- Influence: Straight, until somebody finds the handle.
- Map: on every map from the start

**Merchants & Drovers Bank** (`bank`, trade)  
Marble that cost more than it should have. After June, when the lines went round the block, the bank began staying open late so that people could see it was open.

- For: Confidence; a run on it; queer tens across the counter.
- Open: 9 am to 9 pm
- People: Avery Pike, Cornelius Boyle (9 am to 7 pm), Mr. Harker (noon to 9 pm)
- Connections: Van Doren, the brokers, the man from the Treasury.
- Influence: Respectable, and frightened.
- Map: on every map from the start

**The Zugzwang** (`chess`, social)  
Twelve boards and a samovar. Professor Amsel taught philosophy in Vienna, and now teaches a bricklayer the Sicilian Defence.

- For: A dollar game; talk between people who would not otherwise sit down together.
- Open: 2 pm to 4 am
- People: Professor Amsel, Adele Winter (4 pm to 8 pm), Judge Penhallow (2 pm to 5 pm)
- Connections: Adele Winter, Judge Penhallow, the night school, the Clarion.
- Influence: Neutral ground, and proud of it.
- Map: on every map from the start

**L. Krantz, Collections** (`krantz`, crook)  
He buys what people owe for ten cents on the dollar, and collects the dollar. All of it legal. Dugan stands by the door in case the law needs explaining.

- For: Loans; the widow's note.
- Open: 9 am to 1 am
- People: Leopold Krantz, Moose Dugan (9 am to 6:30 pm)
- Connections: Weil, Mrs. Dunphy, Crane, half the Canal Market.
- Influence: Pays Wrobel for the right to lean on people in the Market.
- Map: put on the map when Danny comes past its sign, hears of it or goes in

**The Halloran Clarion** (`clarion`, politics)  
Eight pages, every Friday, twelve hundred copies. Ida Bergstrom writes it, sets it, prints it and is sued for it.

- For: The story nobody else will print.
- Open: 10 am to 4 am
- People: Ida Bergstrom, Tibor (2 pm to 2 am)
- Connections: The Ledger, Roz Tierney, Strand, Doran's lawyers.
- Influence: Her own, and it is nearly all gone.
- Map: on every map from the start

**Municipal Relief Station** (`relief`, civic)  
A number, a bench, a form. The city ran out of money in February and out of forms in March. Percy Applegate goes on stamping.

- For: Who is hungry, and who takes from it.
- Open: 8 am to midnight
- People: Percy Applegate, Bernice Cole (8 am to 6 pm), A man with number 88 (8 am to 10 pm)
- Connections: The Canal Street Kitchen, Alderman Doran's list, Mrs. Van Doren's Fund.
- Influence: Doran's people get stamped first.
- Map: on every map from the start

**The Orpheus** (`orpheus`, social)  
Six acts nightly, and a seventh if the dog is sober. Vaudeville has been dying on this stage since 1927, and has never once left early.

- For: The show, for a quarter; backstage, for those who are asked.
- Open: 6 pm to 3 am
- People: Dolly Fontaine, The Great Bellini, Pearl, in the box
- Connections: Feeney at the Bijou, the Woodshed, Krantz, who holds the curtain.
- Influence: Hock-deep.
- Map: put on the map when Danny comes past its sign, hears of it or goes in

**G. Moss, Second-hand Books** (`moss`, trade)  
Nine thousand books, and Gideon Moss has read the ones worth stealing. What the customs men burn comes in by the back and goes out in plain wrappers.

- For: A book; an old directory; what used to be at an address.
- Open: 10 am to midnight
- People: Gideon Moss
- Connections: Professor Amsel, Abel the clockmaker, the library's discards.
- Influence: Honest, by his own lights, which are not the Customs'.
- Map: put on the map when Danny comes past its sign, hears of it or goes in

**Halloran Square Merchants' Association** (`merchants`, politics)  
Thirty-one shopkeepers with one lawyer. Every month they vote on whether to go on paying, and every month Clement Goodwin counts the hands and goes on paying.

- For: Protection, from the side that pays for it.
- Open: 11 am to 11 pm
- People: Clement Goodwin
- Connections: Wrobel, the Regulars, the League's campaign.
- Influence: Paying. Wanting not to.
- Map: put on the map when Danny comes past its sign, hears of it or goes in

### Riverfront Yards

**Harmon Machine Works** (`harmon`, industry)  
Lathes, belts, and a whistle. Augustus Harmon cut the wage in March, in July and in October, and has promised himself he is sorry.

- For: The strike: what Harmon can afford, and who gets through his gate.
- Open: 7 am to 2 am
- People: Augustus Harmon (10 am to 1 am), Big Nels Thorson
- Connections: Local 9, Tobin's trucks, Van Doren's bank.
- Influence: Harmon's; and on some nights, whoever rents the men with pickaxe handles.
- Map: on every map from the start

**Lake States Produce Terminal** (`produce`, trade)  
Every cabbage in the city passes through here between two in the morning and four in the afternoon. So does anything the size of a cabbage.

- For: The price of food, and the cent on top of it.
- Open: 2 am to 4 pm
- People: Concetta Bruno, The tally man (2 am to noon)
- Connections: The Market Hall, Wrobel's toll, the kitchen on Canal Street.
- Influence: Mrs. Bruno weighs honestly. Wrobel takes a cent a crate.
- Map: on every map from the start

**The Little Darling Doll Company** (`dolls`, industry)  
Forty women painting eyes. Six hundred Little Darlings go out every day with rosebud mouths, and since the spring some of them have been heavier than others.

- For: Where Stella Maslanka works; what goes to Toronto inside a doll.
- Open: 7 am to 11 pm
- People: Hedwig Stroh, Stella Maslanka (7 am to 7 pm)
- Connections: Stella, the forwarder Pruss, a jeweller in Canada.
- Influence: Clean at the benches. Less so in Packing.
- Map: put on the map when Danny comes past its sign, hears of it or goes in

**The Workingmen's Palace** (`palace`, lodging)  
A cage with a cot in it, twenty-five cents; chicken wire over the top so that nobody can reach in. Two hundred and ten men, and one of them plays the mouth organ.

- For: The city's floor. Men with nothing left to lose, and good memories.
- Open: always open
- People: Elmer Quill, Whisper (7 am to 7 pm), The man with the broom (6 pm to 2 am)
- Connections: The relief station, Fitz, Mrs. Dunphy's, the strikebreakers' recruiter.
- Influence: Swept twice a day by a man who once owned a bank.
- Map: on every map from the start

**Marquis Oil & Fuel** (`marquis`, trade)  
Gasoline, kerosene, and a stove in the corner that everybody begs Hattie Marquis to move. Every truck on the river stops here, so she knows where the police are.

- For: Where the checkpoints are tonight.
- Open: 6 am to 3 am
- People: Hattie Marquis
- Connections: Every driver, Tobin, the beer trucks, the coppers who want free gasoline.
- Influence: Straight. Deaf when she is asked to be.
- Map: on every map from the start

**Acme Novelty Storage** (`acme`, crook)  
Papier-maché heads, a carnival's worth of dust, and behind them a hand press that prints Andrew Jackson's less careful brother.

- For: The press that prints the bad tens, if you can find the way in.
- Open: 7 pm to 5 am
- People: Rudy Stahl (7 pm to 5 am)
- Connections: Abel the clockmaker, the bank, the Treasury's man, Krantz.
- Influence: Nobody's that anybody can name. Rudy Stahl says Cicero. He says it quietly.
- Map: on no map until somebody tells him of it or he goes in

**Old Lakes Beverage Company** (`oldlakes`, industry)  
Near beer, one half of one per cent, by permission of the government. Otto Prantl has kept the real yeast alive for twelve years in a crock his wife thinks is soup.

- For: The last months of Prohibition, from inside the vat.
- Open: 8 am to 2 am
- People: Otto Prantl
- Connections: Every cellar in the city; Brennan's ice; a vote in Washington.
- Influence: The label is legal. Vat three is for friends.
- Map: put on the map when Danny comes past its sign, hears of it or goes in

**Tobin Haulage** (`tobin`, industry)  
Nine trucks, no union, and no questions about what is in the back. Mick Tobin will move anything, including, this winter, men.

- For: Who carries the strikebreakers.
- Open: 5 am to 1 am
- People: Mick Tobin, Mooney (5 am to 8 pm)
- Connections: Harmon, Local 9, Hegarty's docks.
- Influence: Whoever has work. He hates himself on Fridays.
- Map: put on the map when Danny comes past its sign, hears of it or goes in

**The Unclaimed Freight Rooms** (`unclaimed`, trade)  
What the railways lost and nobody came for, sold by the box and unseen. Barnaby Stokes has a gavel, a waistcoat and no idea what's in any of them.

- For: A box for two dollars. Sometimes it's a good box.
- Open: noon to 2 am
- People: Barnaby Stokes, A lady with a list (2 pm to 10 pm)
- Connections: The railway, Feld, people who have lost things they'd rather not describe.
- Influence: Straight, and cheerfully useless.
- Map: put on the map when Danny comes past its sign, hears of it or goes in

**Magyar Workers' Hall** (`magyar`, politics)  
A dance floor, a stage, and eleven portraits of Kossuth. Since the notice went up at Harmon's there's been soup on the stove, and a list by the door.

- For: The strike, from the other side.
- Open: 8 am to 3 am
- People: Rose Kowalczyk, Uncle Bela
- Connections: Harmon, Local 9, the kitchen, the Clarion.
- Influence: Nickels, in a cigar box, counted twice.
- Map: on every map from the start

**L. Pruss, Forwarding Agent** (`pruss`, crook)  
Customs papers in triplicate. Leonie Pruss can make a crate of anything into a crate of something else, with a stamp, while you wait.

- For: What is on the river, and what the papers say it is.
- Open: 9 am to 11 pm
- People: Leonie Pruss
- Connections: Inspector Beck, Keeler, the doll company, Ingrid Solberg.
- Influence: A fee for everybody. Nothing so vulgar as a bribe.
- Map: on every map from the start

### Canal Market

**The Canal Street Kitchen** (`kitchen`, civic)  
Eleven hundred bowls a day, and nobody is asked to pray for it. Somebody pays the coal bill every month in cash, in an envelope with no name.

- For: Soup; and who pays for it.
- Open: 7 am to 1 am
- People: Sister Benedicta, Margaret Mercer (11 am to 3 pm), A man in the line (7 am to 9 pm)
- Connections: Mrs. Bruno, the relief station, Danny's mother, an envelope.
- Influence: The envelope is the question.
- Map: on every map from the start

**Cantor's Canaries** (`birds`, trade)  
Two hundred canaries and one parrot who used to belong to a bookmaker. The miners buy them, and lately men in good overcoats with cellars of their own.

- For: A bird, for somebody. A parrot that knows the odds.
- Open: 8 am to 8 pm
- People: Jakub Cantor
- Connections: Bootleggers' cellars, old ladies, a bookmaker who'd like his parrot back.
- Influence: Honest. Feathered.
- Map: put on the map when Danny comes past its sign, hears of it or goes in

**Smiling Lou's** (`smiling`, crook)  
Dice, behind a shop front that has sold the same three umbrellas since 1928. Lou Santangelo smiles because of the scar.

- For: Dice for money; and what men say when they're losing it.
- Open: 8 pm to 6 am
- People: Smiling Lou Santangelo, A man who's nearly even
- Connections: Wrobel, who takes a fifth; Krantz, who waits outside.
- Influence: Wrobel's.
- Map: on no map until somebody tells him of it or he goes in

**The Old Clothes Exchange** (`exchange`, trade)  
Dead men's overcoats, brides' second thoughts. Bathsheba Roth can dress a man so that his own mother would pass him in the street.

- For: A different coat and hat, for a man who has been described.
- Open: 8 am to 10 pm
- People: Bathsheba Roth
- Connections: Weil, the Orpheus's wardrobe, anyone in a hurry to be somebody else.
- Influence: Honest, no questions, no receipts.
- Map: put on the map when Danny comes past its sign, hears of it or goes in

**Teatr Lalek** (`marionettes`, leisure)  
Marionettes, in Polish. The villain has Mr. Capone's hat, and the children have been told he is in Atlanta and can't see them laughing.

- For: Politics on strings.
- Open: 2 pm to midnight
- People: Old Kasimir
- Connections: The whole Market, which comes to see who is in it this week.
- Influence: None. He has been offered money to leave the alderman out.
- Map: put on the map when Danny comes past its sign, hears of it or goes in

**M. Abel, Clocks** (`abel`, trade)  
A shop one clock wide. Mendel Abel engraved banknotes for the Emperor of Austria-Hungary, and his hands have not forgotten.

- For: Clocks; and the finest engraver in Chicago, who wishes nobody knew it.
- Open: 10 am to 11 pm
- People: Mendel Abel (10 am to 11 pm)
- Connections: Stahl, Moss, the Treasury.
- Influence: Frightened.
- Map: put on the map when Danny comes past its sign, hears of it or goes in

**Mrs. Perl, Introductions** (`perl`, trade)  
Seventy-one marriages and one duel. Mrs. Perl has a photograph of every unmarried person between the canal and Halsted Street.

- For: Who wants whom. It's worth knowing.
- Open: noon to 10 pm
- People: Mrs. Perl
- Connections: Every family in the Market. Wrobel's mother.
- Influence: Percentages.
- Map: on every map from the start

**Pani Duda, Midwife** (`midwife`, trade)  
Halina Duda has delivered four thousand babies, a third of them to people who could not pay, and remembers the date of every one, and who the father said he was.

- For: Births, and the truth about them.
- Open: always open
- People: Halina Duda
- Connections: Danny's own mother, the doctor who shouldn't be, a cradle by the stove.
- Influence: Nobody's. Everyone is afraid of what she knows.
- Map: put on the map when Danny comes past its sign, hears of it or goes in

**Canal Settlement Night School** (`nightschool`, civic)  
Bricklayers, seamstresses and one alderman's bodyguard learning the past tense. Edith Hale has been paid in scrip since spring, and the grocer won't take it.

- For: The teachers nobody has paid; letters for people who can't write them.
- Open: 5 pm to 1 am
- People: Edith Hale, Adele Winter (8:30 pm to 11 pm)
- Connections: City Hall, Adele Winter, the Magyar hall.
- Influence: None. That's the trouble.
- Map: put on the map when Danny comes past its sign, hears of it or goes in

**The Blue Samovar** (`samovar`, social)  
Tea in glasses, served by a cavalry captain. Every third customer is a prince and every second one is a chauffeur, and they are the same men.

- For: Gossip with an accent: who drives whom, where, and when.
- Open: 1 pm to 4 am
- People: Princess Vera, Captain Dragunov
- Connections: The Terrace, whose cars these men drive.
- Influence: Exiled.
- Map: put on the map when Danny comes past its sign, hears of it or goes in

**Lipska's Apteka** (`lipski`, trade)  
Jars to the ceiling. On a doctor's slip and by leave of the United States, a pint of whiskey every ten days; Wanda Lipska has never seen so many sick men.

- For: Dressings; medicine by the pint; what poisoned three men.
- Open: 8 am to midnight
- People: Wanda Lipska
- Connections: Dr. Fell's handwriting, the morgue, the Treasury's man.
- Influence: Clean, and stubborn about it.
- Map: put on the map when Danny comes past its sign, hears of it or goes in

### Lincoln Terrace

**Station WLKC** (`radio`, leisure)  
Five hundred watts and a piano. Dex Halliday reads the news at nine in a dinner jacket, to people who can't see it.

- For: What the city hears; and what it is paid not to hear.
- Open: 3 pm to 4 am
- People: Dex Halliday, The engineer (3 pm to midnight)
- Connections: The Paradise, the Ledger, Prentiss, whose soap it advertises.
- Influence: Sponsored.
- Map: on every map from the start

**Prentiss & Lowe, Brokers** (`prentiss`, trade)  
In 1929 there were forty clerks in this room. Now there is Alden Prentiss, a ticker, and the smell of the forty.

- For: Money that isn't there; a bank that might not be.
- Open: 10 am to 11 pm
- People: Alden Prentiss
- Connections: The Merchants & Drovers, Van Doren, small people's savings.
- Influence: Ruined, politely.
- Map: put on the map when Danny comes past its sign, hears of it or goes in

**The Lakeshore Telephone Exchange** (`exchange9`, civic)  
Six positions, two thousand lines. The girls are forbidden to listen. They are also forbidden to chew gum.

- For: Who has been ringing whom.
- Open: always open
- People: Hazel, Mrs. Blythe (8 am to 8 pm)
- Connections: Everybody with a telephone.
- Influence: The Company's. Hazel's curiosity is her own.
- Map: put on the map when Danny comes past its sign, hears of it or goes in

**The Calumet Club** (`calumet`, politics)  
Leather, portraits, and a rule against discussing business that is the only thing anybody discusses. The whiskey was bought in 1919. It has been the same whiskey since.

- For: Where the money meets the votes.
- Open: 11 am to 4 am
- People: Fairfax, Winthrop Van Doren (5 pm to 2 am), Eileen Rourke (8 pm to 11:30 pm), Judge Penhallow (11 am to 1:30 pm)
- Connections: Van Doren, Judge Penhallow, Rourke, who is not allowed in, and Rourke's daughter, who is.
- Influence: All of it.
- Map: on every map from the start

**Terrace Public Library** (`library`, civic)  
Open late since October, because people with no heat at home have discovered literature. Cordelia Thwaite counts them in the reading room, and wakes none of them.

- For: Old newspapers: what really happened, and when.
- Open: 9 am to 1 am
- People: Cordelia Thwaite, Eileen Rourke (2 pm to 5 pm), A man reading (9 am to midnight)
- Connections: Everything that was ever printed about anybody.
- Influence: The trustees'. She keeps a list of what they ask her to remove.
- Map: on every map from the start

**The Lakeshore Relief Fund** (`vanfund`, politics)  
A charity with letterhead. Mrs. Van Doren raises eleven thousand dollars a season, and Eileen Rourke has started asking where it goes.

- For: Where charity money comes from, and where it doesn't go.
- Open: 11 am to 11 pm
- People: Cora Van Doren (11 am to 7 pm), Eileen Rourke (11 am to 7:30 pm)
- Connections: Van Doren, the relief station, the kitchen, Rourke's daughter.
- Influence: Respectable money, some of it from places that aren't.
- Map: put on the map when Danny comes past its sign, hears of it or goes in

**Number Eight** (`number8`, crook)  
A bell, a peephole, a sitting room with good lamps. Miss Delacroix sells conversation by the hour, and has never been heard to call it anything else.

- For: Adele Winter's work, and the life she has outside of it. (Open: what becomes of her and Danny is not told here.)
- Open: 7 pm to 5 am
- People: Miss Delacroix, Adele Winter (11 pm to 5 am)
- Connections: Judge Penhallow, Fane's camera, the Calumet after midnight.
- Influence: Pays the precinct captain, promptly.
- Map: on no map until somebody tells him of it or he goes in

**Ravenel Galleries** (`ravenel`, crook)  
Old masters, new frames. Hugo Ravenel has sold the same Corot four times, and each buyer has been happier than the last.

- For: What things are worth, and who says so.
- Open: noon to midnight
- People: Hugo Ravenel
- Connections: The Calumet's walls, Feld, the trunk from the freight rooms.
- Influence: Crooked, with exquisite manners.
- Map: put on the map when Danny comes past its sign, hears of it or goes in

## Stories that can be played now

Eight, each with a beginning, turns, more than one end, and an end of its own if Danny leaves it once it has begun. One he hasn't come into waits for him.

| Story | Begins with | Ways it can end |
| --- | --- | --- |
| Nobody's Handwriting | Ezra Morrow | Corrigan gives himself up; Sergeant Riley or Officer Hollis is told; the Clarion prints it; Danny takes Corrigan's fifty dollars; Morrow goes alone |
| The Price of a Ward | June Halloway | Strand is told and gives the money back; the Clarion prints it; it is sold to Alderman Quilty; the Clarion finds it alone |
| The Fifth Round | Packy Keogh | Joey fights; lies down; leaves town; nobody reaches him in time |
| Negatives | Adele Winter | The judge gets his plates; Silas Crane buys them; the judge resigns by himself. The plates are bought, taken or forced |
| Four Cuts | Rose Kowalczyk | Settled through Harmon, through Rose, or because no trucks came; broken at the gate, for a bribe, or because nobody stopped it |
| Queer Money | Avery Pike | The Treasury is told, with or without a word for the old man; his sister's papers are got back; Danny buys in; the Treasury finds it alone |
| Somebody Pays for the Coal | Sister Benedicta | The secret is kept, sold, or told to the one person who should know; it is never found out |
| The Widow's Note | Nell Dunphy | Krantz tears it up; Crane is squeezed or exposed; Danny pays; Danny is paid not to notice; she signs |

They touch each other: Krantz tears up the widow's note at once if Danny has kept his secret about the coal; a judge who got his plates back clears Danny's record; what Corrigan does decides whether he is ever met again; the strike's trucks can be stopped by Tobin, by money, by fear, or by Leon Sobczak's boxcar in the freight yard.

Smaller ones: the bonus marcher's men, Whisper's letter to Duluth, Baby Lou's chance on the radio, the gold brick, the unclaimed boxes and the picture in one of them, the dolls for Toronto, the ventriloquist's legs, the line at the bank, the shopkeepers' vote, the canary and whom it is given to.

## Openings for later stories (not canon)

No approved material of the separate Chicago 1932 narrative project could be found on this machine, in the repositories or in the linked documents when this was made. So these people have a place, a manner, some hours and a beginning, and **nothing about their past is settled**. The talk only hints that there is something to tell.

| For | Who and where, for now | Left open |
| --- | --- | --- |
| The weird mortician | Ezra Morrow and Lenore, Morrow & Daughter; the morgue, Greenlawn | What he knew of Danny's father |
| The escort who is in love with Danny | Adele Winter: the chess club, Miss Hale's night school, No. 8 | How far it goes, and what she does after the certificate |
| The drunk, corrupt policeman | Det. Sgt. Corrigan: the precinct, the morgue, Kit's, the Woodshed | What comes after the badge |
| Danny's former girlfriend | Kit Dolan's shop on Pruitt Street | Why she left, what happened in Detroit, what she told his mother |
| Danny's mother | Margaret Mercer, her flat and the Kitchen | What his father did, what she promised not to say, the picture missing from the wall |
| Rourke's grown daughter | Eileen Rourke: the Van Doren relief fund, the Calumet Club | Whether anything comes of it. It is optional: not walking with her costs nothing |

## Fact and fiction

**The calendar.** The game's first night is a Friday. U011 takes it for **Friday, December 2, 1932**. That is this milestone's decision, made so that the winter's news can fall on its days.

**True** (reported in the game as news, talk or old newspapers; none of these people is met):

- Al Capone left Chicago from Dearborn Station on May 3, 1932, and entered the Atlanta penitentiary the next day.
- The House voted 272 to 144 for repeal on December 5, 1932, six votes short of two-thirds.
- Hunger marchers, about 3,000, paraded in Washington on December 6.
- France did not pay its war debt on December 15; Britain did.
- Frank Nitti was shot on December 19, 1932, by detectives of Mayor Cermak's detail, Harry Lang and Harry Miller. He lived. What happened in the room was disputed, and the game's paper says only what the police said first.
- A Greek court refused to send back Samuel Insull on December 27, 1932.
- Anton Cermak beat William Hale Thompson in April 1931. Eliot Ness worked for the Prohibition Bureau in Chicago. Chicago's teachers were paid in scrip or not at all. There were runs on Chicago's banks in June 1932. Veterans were driven out of Washington in July 1932. A doctor could prescribe a pint of whiskey every ten days.

**From general knowledge, not checked against a source for this milestone:** Johnny Torrio living in New York, Bugs Moran's decline after 1929, the price of Dean O'Banion's coffin, the number of unemployed in Chicago, Barney Ross as a coming fighter, the court case over Joyce's "Ulysses", and Gus Winkler being looked for.

**Made up:** every place, every other person, every bank, newspaper, radio station and alderman in the game, and everything they do. The old city hall's "Mayor Dunleavy" is taken to be a former mayor whom people still call Mayor, since Cermak held the office in 1932.
