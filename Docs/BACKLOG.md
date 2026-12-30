# Backlog - deferred, not approved

Findings recorded during approved work. An entry here is never permission to implement it.

| Date | Observation | Context |
| --- | --- | --- |
| 2026-12-16 | 0° overhead character bakes: the baker is the Godot project's own (`tools/character_baker`, procedural rigs, `--tilt=0`). Godot may not run on this machine and the cloud run was not started (auto mode stopped it for approval). | U002.5 item 12 |
| 2026-12-16 | Only the sedans show layered damage (the original's only layered car). Other cars keep one picture, darkened when wrecked or burnt out, with the same smoke, fire and loose parts. Layered art for the coupe, taxi, vans and trucks would finish it. | U002.5 car damage |
| 2026-12-16 | Crews have no names, faces or outfits of their own yet; the incident record is written but nothing reads it. Both are for the police and mission milestones. | U002.5 drive-bys |
| 2026-12-16 | Scenery outside the play area that stands on a street line (the far-east Riverside blocks, the railroad embankments, the Halloran edge west of -4900) is stretched along with the street. Nobody can reach it. | U002.5 wide streets |
| 2026-12-16 | ~~Lefty's speedster is not ported.~~ Done in U004. | U003 |
| 2026-12-16 | ~~Nobody passes a rumour on in talk yet.~~ Done in U004 (eleven people pass it on). | U003 |
| 2026-12-16 | Cars taken by carjacking can't carry Dutch's crate, and are gone at the next night or load. | U003 |
| 2026-12-16 | ~~Three beat-copper lines have no recording.~~ Recorded in U004. | U003 audio |
| 2026-12-16 | Lindqvist and Lefty use existing account voices, and "Bjarne" was made for another project, so the owner may want voices of their own. | U003 audio |
| 2026-12-16 | In the U003 smoke run a drive-by crew made a pass near Danny without firing in 150 s (the U002.5 crew check fires after about 75 s). The police check now forces the gunner's trigger. Worth a look at a normal frame rate. | U003 verification |
| 2026-12-16 | 0° bakes still not made: the baker needs Godot, which is cloud-only. A cloud session could bake them, along with real gesture frames (drink, cheer, slump, sit, a knockdown) to replace the overlay gestures U004 draws over the existing frames. | U004 character art |
| 2026-12-16 | The card table's late man (Moe or Frankie) takes a seat only when a player goes bust, as in the original's Poker Night. Until then four play, so a short session may never see the fifth temper. | U004 gambling |
| 2026-12-16 | The street scenes' quieter lines, the made-up city stories and the departing guests have no recordings. | U004 audio |
| 2026-12-16 | Performance with nightlife, scenes and the onlookers was not measured: the screen was locked during the session (LogonUI running), and a locked screen runs builds at about 3 FPS. | U004 verification |
| 2026-12-16 | Drive-by firing reliability, faces for the emergency vehicles' crews and the squad car's men, and traffic stops on Marlowe Avenue are still open from U003. | U004 (U003 backlog review) |
| 2026-12-16 | The rooms' radios read the paper's front page aloud as text only; telephones and the Owl's jukebox are not usable. | U004 interactions |
| 2026-12-16 | With the screen locked (about 3 FPS) the default smoke run fails the same timing checks on the U003 release (8) and on U004 (7): walk speed, the intro's skip, a push, a reload, the crash dent. Run them again unlocked. | U004 verification |
| 2026-12-17 | Iron railings hide Danny from the police as a wall does, because the fences have no kind in the collision data. | U005 police |
| 2026-12-17 | Legs and body facing different ways (walking one way, aiming another) need figures baked in two parts. | U005 orientation |
| 2026-12-17 | In one of eight default smoke runs "Resume" in the pause menu did not answer the test's click; seven repeats passed. Cause not found. | U005 verification |
| 2026-12-17 | Rebranding: `Simulation/CityIdentity.cs` holds the city's, the state's, the paper's and the game's name. Dialogue, recordings, the map's printed title, signs, the product name and the window title still say Chicago and need their own pass once a name is chosen. | U006 city identity |
| 2026-12-17 | The new residents and the newspaper's people have no recordings. | U006 audio |
| 2026-12-17 | The Belvedere has one floor and a lift that does not run. It could be the second hotel with floors. | U006 hotel |
| 2026-12-17 | Police do not follow Danny indoors (as before), so a house with floors is as safe as a shop. For U007's surveillance. | U006 police |
| 2026-12-18 | Every batch run of Unity 6000.7 rewrites three tracked files: `Assets/Settings/DefaultVolumeProfile.asset` (adds an ExposureVolume), `ProjectSettings/MultiplayerManager.asset` and `ProjectSettings/UnityConnectSettings.asset` (`m_Enabled: 1`). They were restored after each run and never committed; the U006 builds were made with them as Unity wrote them. Whether to commit them once, or to keep Unity Connect off, is the owner's call. | U006 build |
| 2026-12-18 | The smoke run's "somebody left behind" check could fail by chance: when all eight marked strollers had been sent in by the evening's thinning it followed citizen 0. U006 marks sixteen and says so; the thinning itself is unchanged since U002. | U006 checks |
| 2026-12-18 | The smoke run reports the player's working set as 0 MB (`Process.WorkingSet64` is not available in the player); the reserved figure is right. | U006 checks |
| 2026-12-18 | Under the street Danny's steps sound as they do anywhere; there are no footsteps on wet brick, in water or on the platforms' tiles. | U007 sound |
| 2026-12-18 | The people under the street (Old Ike, Mick Dunne, Stosh, the man in the grey coat, the ticket agents) have no recordings. | U007 audio |
| 2026-12-18 | The waiting passengers board a train and are gone; nobody is drawn inside the cars, and Danny rides alone. Coppers do not board trains. | U007 subway |
| 2026-12-18 | In the Marlowe Avenue and Market Street halls the stairs' top end lies near the south wall: the landing is walkable (the plan check gives 3 px to spare) but tight. A roomier hall, or the stairs turned to start at the turnstiles. | U007 stations |
| 2026-12-18 | Something 45 x 44 px stands in the alley east of the steam main's manhole; at over 44 px it hides Danny from the police as a wall does (as the railings do, 2026-12-17). | U007 police |
| 2026-12-18 | The police's book keeps places, vehicles and cases, not people: a wrong suspect stays a name in the case, nobody is picked up for it. Other gangs' runs are only suspicion at their places. | U007 police |
| 2026-12-18 | Only Riverside has sewers; the freight tunnel runs under Halloran and Market; Yards and the Terrace have nothing under them. | U007 scope |
| 2026-12-18 | The joyriders' cabriolet cannot be carjacked or stolen (it is not one of the street's traffic cars), and nobody gets out of it unless it crashes. | U008 joyriders |
| 2026-12-18 | The cars a tow truck takes to Doyle's stand only inside his garage; there is no pound or police garage to visit, and nobody collects a car. | U008 crews |
| 2026-12-18 | Kaz, Leon, Feld, Stosh, Lottie, Mae, Madame Lavigne, the sexton and the mourners have no new recordings for their U008 lines (text only, no paid voice credits used). | U008 audio |
| 2026-12-18 | Burgled residents report the break-in and describe Danny; nobody yet comes looking for their things at Feld's or Stosh's. | U008 burglary |
| 2026-12-18 | Funerals at Greenlawn come every third day, late morning to mid-afternoon; there is no hearse or procession on the streets. | U008 cemetery |
| 2026-12-19 | ~~In the map's index the line saying where Danny is going overlaps the last rows of the signs at 1600x900: two places more than it was made for.~~ Corrected in U010, seen at 1024x768 to 1920x1080. | U009 map |
| 2026-12-19 | ~~Rail freight leaves by the books only; no freight train is drawn. Freight trucks use the coal truck's body.~~ Done in U010. | U009 harbor |
| 2026-12-19 | The harbor's people and organizations have no recordings (text only, no paid voice credits used). | U009 audio |
| 2026-12-19 | ~~An associate rides in the car with Danny without being drawn in it.~~ Done in U010. | U009 people |
| 2026-12-19 | `build.ps1` removes builds past the newest five; pass `-Keep 0` to keep them all. | build |
| 2026-12-19 | A singer for the hidden speakeasies, and voices for their people, need paid generation and the owner's approval. | U010.5 audio |
| 2026-12-19 | The telephone's bell (`phone/ring`) is made but nobody rings Danny yet: calls to him would need a place he can be reached at. | U010.5 telephones |
| 2026-12-19 | Danny himself standing before a crew's truck can hold it up: it backs off and turns out round him when there is room, and waits when there is none. | U010.5 crews |
| 2026-12-19 | The people of the 57 new places have no recorded voices; that needs paid generation and the owner's approval. | U011 audio |
| 2026-12-19 | The larger stories of Danny's mother, his former girlfriend, Rourke's daughter, Adele Winter, Corrigan after the badge and the Morrows are openings only. They wait for the narrative project's approved material. | U011 narrative |
| 2026-12-19 | The printed map does not colour the houses of the new places red as it does the older ones: that is in the baked sheet (`Tools/map`). Their badges are there. | U011 map |
| 2026-12-20 | ~~The game's people could take their pixel sheets from modular figures~~ Done in U012 for the studio's citizens and named looks. (`PixelFigure.Bake`, about a quarter of a second for a main sheet) so that clothes bought or worn show in the city. Needs the owner's approval; `Person` would have to accept a sheet made at run time. | MC001 |
| 2026-12-20 | Arms are not kept outside coats and skirts as legs are kept inside; children are not carried over from the baker; hands have no fingers. | MC001 figures |
| 2026-12-20 | ~~Characters saved by the costume designer carry occupations, a spawn flag, a spawn weight and prices that nothing reads yet.~~ Roles, frequency and on/off are read since U012; prices still are not. The game using them needs the owner's approval. | MC001 designer |
| 2026-12-20 | ~~Opening the project with this Unity adds a WebGL block~~ Committed once in U012 (`7c203dd`). to the `.meta` files of 196 pictures (`Art/interiors`, `Art/cars`). Harmless; put back here. Whoever commits it once is rid of it. | MC001, Unity |
| 2026-12-22 | Only the studio's citizens and the named characters given a new look are drawn from modular figures; the rest of the crowd keeps its shipped sheets. Dressing the whole crowd from the wardrobe would need a figure per look and a few seconds of drawing at the first start. | U012 studio |
| 2026-12-22 | Named characters without a 3D figure of their own (everybody but Danny, Rourke and the Bird) begin in the studio from the plain man or woman, not from a figure that looks like their shipped sprite. | U012 studio |
| 2026-12-22 | A drawn citizen's sheets have no gesture frames (drink, cheer, slump): those are drawn over the frames as for everybody else. Pixel density and light follow `PixelFigure`, which is close to the shipped sheets but not baked by the Godot baker. | U012 sprites |
| 2026-12-22 | Bodies in a trunk travel with the car only while the car is one of the night's: a carjacked car that is gone at the next night puts its body back in the street, found. | U012 bodies |
| 2026-12-22 | The coroner's men walk in a straight line to the body and away; they do not use the crowd's paths. | U012 bodies |
| 2026-12-22 | Citizens are used wherever a figure is chosen only by its look: the crowd, the police, dock hands, the clubs' guests, the places' unnamed staff, drivers and crews. People with an id of their own (the regulars, the households) keep their shipped figures unless they are named characters given a look. | U012 citizens |
| 2026-12-23 | The eight pilot missions are provisional: names, facts and tone wait for Chris and Atlas. The catalogue of 85 missions was not found in any repository on this machine, so none of its texts were used. | U013 narrative |
| 2026-12-23 | The pilots' lines have no recordings (text only, no paid voice credits used). | U013 audio |
| 2026-12-23 | "Coal for Canal Street" remembers that the coal is loaded, not in which car: another car will also do at the Kitchen. | U013 quests |
| 2026-12-23 | U011's eight stories and the older jobs still run on their own rules. They could be moved into `quests.txt` one by one; that would need their saves carried over. | U013 quests |
| 2026-12-24 | Nobody has listened to the U014 effects. Weakest by measurement: `vehicles/scrape_car` (dips in its loop), `six_pull`, the pass-bys, `ui/journal_open`, `ui/page`, `ui/move`, `harbor/buoy_bell`, `harbor/winch`, `works/hydrant`; only one `vehicles/struck`. New takes need credits: 1,618 are left until about 2 January 2027. | U014 audio |
| 2026-12-24 | Made in U014 but not played anywhere yet: `street/squeak`, `street/wings`, `places/cleaver`, `gaming/chips_stack`, `house/telephone`, `phone/ring`. | U014 audio |
| 2026-12-24 | The smoke check "the coroner's men come for a body that was found" (`u012`) fails when run without a display, on the released U013 as well. Not looked into. | U012 bodies |
| 2026-12-30 | From 2 January 2027, with new credits: `python Tools/audio/u015_sounds.py` (about 600) and `python Tools/voices/u015_voices.py --credits 3000` (35 lines). Until then older sounds stand in and the new people are text only. Not before the owner says so. | U015 audio |
| 2026-12-30 | The finished houses can't be entered. | U015 houses |
| 2026-12-30 | The empty yards don't count as open ground (`CityView.IsOpenGround`), so nobody is ever sent into one: no prowler, no thief, no passer-by. | U015 houses |
| 2026-12-30 | The check of the coroner's men (2026-12-24, above) passed in both U015 runs. Why it failed before is not known; it may come and go. | U012 bodies |
