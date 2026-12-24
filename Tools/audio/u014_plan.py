"""U014: every sound effect made with ElevenLabs Sound Effects: what it is for, what was asked for, how long, how many.

S(name, keep, tries, seconds, text, ...) : `keep` variations are shipped out of `tries` generated.
  name        Assets/Chicago/Resources/Audio/<name>.ogg, then <name>_2, <name>_3 ...
  loop=True   asked for as a seamless loop
  lufs / peak what it is levelled to (loops and beds by loudness, single sounds by peak)
  R(...)      takes made after the first audition refused some; cut=True is a session of many, cut into single sounds
  hear        what the audition listens for (default: the text's first clause)
"""
PLAN = []
ERA = "1930s"
DRY = "close recording, dry, no reverb, no music, no voices"


def S(name, keep, tries, seconds, text, loop=False, lufs=None, peak=-1.5, influence=.45, hear=None, order=5, start=True):
    PLAN.append(dict(name=name, keep=keep, tries=tries, seconds=seconds, text=text, loop=loop, lufs=lufs, peak=peak,
                     influence=influence, hear=hear or text.split(",")[0], order=order, start=start, retakes=[]))


# ------------------------------------------------------------------------------------------------ engines
# four kinds of engine, five loops each: ticking over, pulling hard, cruising, running fast, and shut throttle on the overrun
ENGINES = {
    "four": ("a 1930 four-cylinder Ford Model A car", "light, clattery, slightly uneven, tappets ticking"),
    "six": ("a 1932 straight-six Buick sedan", "smooth, low, muffled, solid"),
    "eight": ("a 1932 flathead V8 Ford roadster", "burbling, throaty, eager"),
    "truck": ("an old 1930s heavy petrol delivery truck", "deep, slow, coarse, rattling body"),
}
BANDS = {
    "idle": "idling steadily while parked, slow even firing pulses, constant engine speed",
    "pull": "pulling hard under full load in low gear at a constant engine speed, loud labouring exhaust note",
    "cruise": "running at a steady medium engine speed, cruising, even constant drone of the engine",
    "fast": "running at a steady high engine speed, revving fast and constant, mechanical whirr and exhaust",
    "coast": "on the overrun with the throttle closed, soft popping and burbling exhaust, constant medium speed",
}
for k, (car, sort) in ENGINES.items():
    for b, how in BANDS.items():
        S(f"vehicles/engine/{k}_{b}", 1, 3 if b in ("idle", "cruise") else 2, 6,
          f"Engine of {car} {how}, {sort}, recorded at the bonnet, seamless steady loop, no gear change, no wind, no tyres, no music",
          loop=True, lufs=-20, hear=f"old car engine {'idling' if b == 'idle' else 'running steadily'}", order=1)
S("vehicles/engine_rough", 2, 5, 6, "Badly damaged old car engine running rough, misfiring, knocking and rattling metal, uneven, steam hissing, steady loop, no music",
  loop=True, lufs=-20, hear="damaged car engine misfiring and knocking", order=1)
S("vehicles/engine_die", 2, 4, 4, "Old car engine coughs, sputters, misfires and dies, one last clank and hiss of steam then silence, close recording", hear="car engine sputtering and stalling", order=1)
S("vehicles/starter", 3, 5, 2.5, "1930s car electric starter motor cranks and the old petrol engine catches and fires up, close recording, no music", hear="old car engine starting", order=1)
S("vehicles/starter_fail", 2, 3, 3, "1930s car starter motor cranking over and over, the old engine does not catch, grinding whirr, then stops", hear="car starter motor cranking, engine not starting", order=1)
S("vehicles/gear", 4, 6, .8, "Old car gear lever pushed into gear, single short mechanical clunk of a crash gearbox, " + DRY, peak=-4, hear="gear lever clunk", order=1)
S("vehicles/gear_grind", 2, 3, .9, "Old gearbox grinding its gears briefly, short metallic crunch, " + DRY, peak=-4, hear="gears grinding", order=1)
S("vehicles/backfire", 2, 3, 1, "Old car exhaust backfires once, a single sharp bang from the tailpipe, outdoors", hear="car backfire", order=1)

# ------------------------------------------------------------------------------------------------ tyres and road
S("vehicles/roll", 1, 3, 6, "Narrow rubber car tyres rolling on dry paved brick street, steady low rumble and hum, constant speed, seamless loop, no engine, no music", loop=True, lufs=-23, hear="tyres rolling on a road", order=1)
S("vehicles/roll_wet", 1, 3, 6, "Car tyres rolling through a wet rainy street, steady hiss and spray of water, constant speed, seamless loop, no engine, no music", loop=True, lufs=-23, hear="car tyres on a wet road", order=1)
S("vehicles/tire_squeal", 1, 4, 4, "Car tyres skidding sideways on dry pavement, long continuous rubber screech, constant, seamless loop, no crash, no engine", loop=True, lufs=-18, hear="tyres screeching", order=1)
S("vehicles/skid_wet", 1, 3, 4, "Car sliding with locked wheels on a wet street, continuous hissing slide of rubber on water, seamless loop, no crash, no engine", loop=True, lufs=-20, hear="car skidding on a wet road", order=1)
S("vehicles/brakes", 3, 5, 1.6, "Old car drum brakes squeal to a stop, short metallic squeak and rubber on road, no engine, no music", peak=-5, hear="car brakes squealing", order=1)
S("vehicles/passby", 4, 6, 3, f"A single {ERA} motor car drives past quickly on a dry city street from left to right, whoosh and engine passing, no horn, no music", hear="old car driving past", order=1, start=False)
S("vehicles/passby_wet", 3, 4, 3, "A single old motor car drives past quickly on a wet rainy street, splash and hiss of tyres passing by, no horn, no music", hear="car driving past on a wet road", order=1, start=False)

# ------------------------------------------------------------------------------------------------ collisions
S("vehicles/bump", 5, 8, .9, "Car bumper gently nudges another car, a single short dull metal thud, small rattle, " + DRY, hear="small metal thud, car bumper", order=1)
S("vehicles/hit_car", 4, 7, 1.6, "Two heavy steel 1930s cars collide at moderate speed, one solid crunch of sheet metal, fender crumples, no glass, no engine, no skid", hear="two cars collide, metal crunch", order=1)
S("vehicles/hit_wall", 4, 7, 1.6, "Heavy steel car hits a brick wall at moderate speed, one solid thud and crunch of metal on masonry, brick grit falling, no engine, no skid", hear="car hits a brick wall", order=1)
S("vehicles/hit_post", 3, 5, 1.6, "Car strikes a cast iron lamp post, one heavy metal clang ringing briefly and a crunch, no engine, no skid", hear="car hits a metal pole, clang", order=1)
S("vehicles/crash_car", 4, 7, 2.8, "Violent high speed head-on crash between two heavy 1930s automobiles, huge deep impact, tearing steel, shattering glass, parts falling, no skid, no scream, no music", hear="violent car crash", order=1)
S("vehicles/crash_wall", 4, 7, 2.8, "Heavy 1930s automobile smashes into a brick building at high speed, enormous deep boom, crushed steel, bricks and debris falling, no skid, no music", hear="car crashes into a building", order=1)
S("vehicles/metal", 4, 6, 1.4, "Thick sheet metal car body bending and crumpling under force, groaning creaking steel, " + DRY, peak=-3, hear="metal bending and creaking", order=1)
S("vehicles/debris", 3, 5, 2.2, "Broken car parts and glass settle on pavement after a crash, hubcap rolls and wobbles, small metal pieces and glass tinkling, no impact", peak=-5, hear="glass and metal debris falling", order=1)
S("vehicles/scrape", 1, 4, 5, "Steel car body scraping along a rough brick wall, continuous harsh grinding metal on stone, constant, seamless loop, no crash, no engine", loop=True, lufs=-19, hear="metal scraping along a wall", order=1)
S("vehicles/scrape_car", 1, 3, 4, "Two steel car bodies grinding along each other, continuous screeching metal on metal scrape, constant, seamless loop, no crash, no engine", loop=True, lufs=-19, hear="metal scraping on metal", order=1)
S("vehicles/wreck", 3, 5, 4, "Catastrophic wreck of a heavy 1930s automobile, massive crushing impact, engine block smashing, steel folding, glass bursting, a wheel falls off, steam hissing at the end", hear="catastrophic car wreck", order=1)
S("vehicles/struck", 4, 6, 1.2, "A heavy human body hit by a car bonnet, dull fleshy thump on sheet metal, no scream, " + DRY, hear="body thump on metal", order=1)
S("vehicles/door", 4, 6, 1.1, "Heavy 1930s car door opens with a latch click and slams shut, solid metal and wood thunk, no engine, " + DRY, peak=-3, hear="car door closing", order=1)
S("vehicles/horn", 4, 6, 1.4, "A 1930s car horn honks, old electric klaxon, one or two short honks, outdoors in a city street", peak=-3, hear="old car horn honking", order=2)

# ------------------------------------------------------------------------------------------------ blows, bodies, pain
S("fight/punch_landed", 5, 8, .7, "A hard bare-knuckle punch lands on a man's jaw, single heavy fleshy smack with low thump, realistic, no voice, " + DRY, hear="punch hitting flesh", order=1)
S("fight/punch_taken", 4, 6, .7, "A heavy punch to the stomach, single deep dull body blow through a wool coat, realistic, no voice, " + DRY, hear="dull body punch", order=1)
S("fight/block", 4, 6, .6, "A punch blocked by a forearm in a coat sleeve, single short dull slap, no voice, " + DRY, peak=-4, hear="punch blocked", order=1)
S("fight/swing", 3, 5, .6, "A fist swings past through the air and misses, single quick cloth whoosh, no impact, " + DRY, peak=-8, hear="whoosh of a fist", order=1)
S("fight/pain", 8, 11, .9, "A grown man grunts in pain when hit, a single short realistic groan, no words, " + DRY, peak=-3, hear="man grunting in pain", order=1)
S("fight/pain_woman", 5, 7, .9, "A grown woman cries out in pain, a single short realistic gasp, no words, " + DRY, peak=-3, hear="woman crying out in pain", order=1)
S("fight/dying", 4, 6, 1.8, "A wounded man lets out a last long weak groan and breath, realistic, no words, " + DRY, peak=-5, hear="man groaning, dying", order=1)
S("fight/dying_woman", 3, 4, 1.6, "A wounded woman lets out a weak fading groan and breath, realistic, no words, " + DRY, peak=-5, hear="woman groaning weakly", order=1)
S("fight/fall", 5, 9, 1.4, "A heavy limp human body collapses onto a stone pavement, deep weighty thud, then arm and head hit the ground, coat cloth, no voice, " + DRY, peak=-1, hear="heavy body falling on concrete", order=1)
S("fight/fall_indoors", 5, 8, 1.4, "A heavy limp human body collapses onto a hollow wooden floor, deep boomy floorboard thud and a second bump, no voice, " + DRY, peak=-1, hear="heavy body falling on a wooden floor", order=1)
S("fight/drag", 3, 4, 1.4, "A heavy limp body in a wool coat dragged a short way over rough stone, scuffing shoes and cloth, no voice, " + DRY, peak=-6, hear="dragging a heavy body", order=2)
S("fight/splash", 2, 3, 2, "A heavy body dropped into a deep river, one big heavy splash and bubbles, night, no voice", peak=-3, hear="heavy splash in water", order=2)

# ------------------------------------------------------------------------------------------------ guns
S("weapons/pistol_shot", 5, 8, 1.4, "A single gunshot from a Colt .45 pistol in a city street, sharp powerful crack with low punch and a short natural tail, realistic", hear="single pistol gunshot", order=1)
S("weapons/thompson_shot", 5, 8, .8, "One single round fired from a Thompson submachine gun, sharp heavy crack and bolt clack, only one shot, realistic, close", hear="single gunshot, submachine gun", order=1)
S("weapons/pistol_reload", 3, 5, 1.3, "Colt 1911 pistol reload, magazine slides out, new magazine clicks in, slide snaps forward, " + DRY, peak=-5, hear="pistol reload", order=1)
S("weapons/thompson_reload", 2, 4, 1.6, "Thompson submachine gun reload, heavy metal magazine pulled out and slapped in, bolt pulled back, " + DRY, peak=-5, hear="submachine gun reload", order=1)
S("weapons/dry", 2, 3, .5, "Pistol hammer clicks on an empty chamber, single small metal click, " + DRY, peak=-8, hear="empty gun click", order=1)
S("weapons/bullet_impact", 5, 7, .7, "A bullet smacks into a brick wall, single sharp crack, stone chips spatter, no gunshot, " + DRY, peak=-3, hear="bullet hitting brick", order=1)
S("weapons/ricochet", 4, 6, 1, "A bullet ricochets off stone, whining away into the distance, no gunshot", peak=-5, hear="bullet ricochet", order=1)
S("weapons/bullet_metal", 4, 6, .8, "A bullet punches through a steel car door, single sharp metallic clank, no gunshot, " + DRY, peak=-3, hear="bullet hitting metal", order=1)
S("weapons/bullet_body", 4, 5, .6, "A bullet hits a body, single dull wet thud, no gunshot, no voice, " + DRY, peak=-4, hear="bullet hitting flesh", order=1)
S("weapons/casing", 3, 4, .9, "One empty brass pistol cartridge case drops and tinkles on pavement, " + DRY, peak=-12, hear="brass shell casing dropping", order=2)
S("fx/blast", 2, 4, 4.5, "A car bomb explodes in a city street, enormous deep explosion, glass and debris raining down, long rumble tail", peak=-.8, hear="large explosion", order=2)
S("fx/fire", 1, 3, 10, "A motor car burning fiercely, roaring crackling flames, popping, steady, seamless loop, no voices", loop=True, lufs=-21, hear="fire crackling and roaring", order=2)

# ------------------------------------------------------------------------------------------------ feet
FEET = "one single step only, "
S("steps/pavement", 6, 9, .5, "Man's leather-soled shoe on a stone pavement, " + FEET + DRY, peak=-6, hear="footstep on stone pavement", order=2)
S("steps/wet", 5, 7, .5, "Man's leather-soled shoe on a wet pavement with a thin puddle, " + FEET + DRY, peak=-6, hear="footstep on wet ground", order=2)
S("steps/wood", 6, 9, .5, "Man's leather-soled shoe on hollow wooden floorboards, " + FEET + DRY, peak=-6, hear="footstep on wooden floor", order=2)
S("steps/stone", 5, 7, .6, "Man's leather-soled shoe in a brick tunnel on damp stone, " + FEET + "slight echo, no music", peak=-6, hear="footstep in a tunnel", order=2)
S("steps/grass", 4, 6, .5, "Man's shoe on frozen grass and gravel, " + FEET + DRY, peak=-7, hear="footstep on gravel", order=2)
S("house/footsteps", 3, 5, 2.6, "A man in leather shoes walks up a creaking wooden staircase, five steady steps, indoors, no music", peak=-5, hear="footsteps on wooden stairs", order=2)

# ------------------------------------------------------------------------------------------------ doors, rooms, things
S("places/door", 5, 8, 1.2, "Old wooden house door opens with a brass handle click and slight hinge creak then closes, indoors, " + DRY, peak=-4, hear="wooden door opening and closing", order=2)
S("places/door_heavy", 3, 4, 1.8, "Heavy steel and oak warehouse door dragged open and shut with a deep bang and bolt, " + DRY, peak=-3, hear="heavy metal door closing", order=2)
S("places/door_locked", 3, 4, .9, "Someone tries a locked wooden door, handle rattles, door does not open, " + DRY, peak=-6, hear="rattling a locked door", order=2)
S("places/shop_bell", 2, 4, 1.4, "Small brass shop door bell on a spring jingles as the door opens, " + DRY, peak=-7, hear="shop door bell", order=2)
S("places/register", 3, 5, 1.6, "1930s mechanical cash register, keys pressed, bell rings ka-ching, drawer slides open with coins, " + DRY, peak=-4, hear="cash register", order=2)
S("places/bottles", 3, 4, 1.2, "Several full glass whisky bottles clink together in a wooden case as it is set down, " + DRY, peak=-5, hear="glass bottles clinking", order=2)
S("places/crate_down", 4, 6, 1.2, "Heavy wooden crate dropped on the ground, solid wooden thud and rattle, " + DRY, peak=-3, hear="wooden crate dropped", order=2)
S("places/cup", 3, 4, .7, "China coffee cup set down on a saucer, single small clink, " + DRY, peak=-8, hear="cup on saucer", order=2)
S("places/cleaver", 2, 3, .6, "Butcher's cleaver chops into a wooden block, single hard chop, " + DRY, peak=-4, hear="cleaver chopping", order=3)
S("cues/light_switch", 3, 4, .5, "Old bakelite toggle light switch, single crisp click, " + DRY, peak=-10, hear="light switch click", order=2)
S("crime/pry", 3, 5, 1.8, "Crowbar forces a wooden door frame, wood creaks, splinters and cracks, metal lever, " + DRY, peak=-3, hear="crowbar prying wood", order=2)
S("crime/drawer", 3, 4, 1.1, "Wooden desk drawer pulled open and rummaged through, papers and small things, " + DRY, peak=-7, hear="opening a drawer", order=2)
S("house/telephone", 1, 2, 4, "1930s telephone ringing in another room, mechanical twin bells, two rings, no voices", peak=-5, hear="old telephone ringing", order=2)
S("house/door_upstairs", 1, 2, 3, "Muffled heavy footsteps and a door closing on the floor above, heard through the ceiling, no voices", peak=-8, hear="muffled door and footsteps upstairs", order=3)
S("phone/ring", 2, 3, 2, "1930s candlestick telephone rings, loud mechanical twin bells, one ring, " + DRY, peak=-4, hear="old telephone ringing", order=2)
S("phone/lift", 2, 3, .8, "Heavy bakelite telephone receiver lifted off its metal hook, click, " + DRY, peak=-7, hear="telephone receiver picked up", order=2)
S("phone/coin", 2, 3, 1.2, "Nickel dropped into an old pay telephone slot, coin rolls down inside and rings a small bell, " + DRY, peak=-6, hear="coin dropped into a pay phone", order=2)
S("phone/hang", 2, 3, .7, "Heavy bakelite telephone receiver put down on its metal hook, clunk and tiny bell ding, " + DRY, peak=-7, hear="telephone hung up", order=2)

# ------------------------------------------------------------------------------------------------ police, fire, trains
S("police/whistle", 3, 5, 1.3, "A 1930s policeman blows a loud shrill pea whistle, one long urgent blast, outdoors in a street", peak=-3, hear="police whistle", order=2)
S("emergency/siren", 2, 4, 5, "1930s hand-cranked mechanical fire engine siren winds up, wails and falls, outdoors in a city, not electronic, no voices", peak=-3, hear="old mechanical siren", order=2)
S("emergency/bell", 2, 4, 2.4, "Brass bell of a 1930s fire engine clanging fast by hand, outdoors, no siren, no voices", peak=-4, hear="fire engine bell ringing", order=2)
S("fx/el_train", 2, 4, 8, "Elevated Chicago train passes overhead on a steel structure, heavy rumble, rhythmic clatter of wheels on rail joints, screech, no horn", peak=-3, hear="elevated train passing", order=2, start=False)
S("subway/arrive", 1, 3, 6, "Old subway train pulls into an underground station and brakes to a stop, rumble, steel squeal, hiss of air, echo", peak=-3, hear="subway train arriving", order=2, start=False)
S("subway/leave", 1, 3, 6, "Old subway train starts and pulls out of an underground station, electric motors rising, wheels clattering away, echo", peak=-3, hear="subway train departing", order=2, start=False)
S("zone/railway_whistle", 2, 4, 3.6, "Steam locomotive whistle, long lonesome chime across a railway yard at night, distant echo", peak=-4, hear="steam train whistle", order=2)
S("zone/railway_couplings", 3, 5, 2.8, "Freight train couplings bang together one after another down the line, heavy steel clanks, railway yard", peak=-4, hear="freight train couplings clanking", order=2)

# ------------------------------------------------------------------------------------------------ the city about
S("ambience/horn", 4, 5, 2, "A 1930s car horn honking twice a block away in a big city at night, distant, reverberant", peak=-5, hear="distant car horn", order=3)
S("ambience/foghorn", 2, 3, 5, "Deep harbor foghorn sounds once far across the water at night", peak=-4, hear="foghorn", order=3)
S("ambience/clatter", 3, 4, 2, "Tin garbage can lid knocked over in a brick alley by a cat, clatter and echo, night", peak=-5, hear="garbage can clatter", order=3)
S("zone/commercial_shutter", 2, 3, 3, "Shopkeeper rolls down a heavy steel shop shutter, long rattle and final bang, street", peak=-5, hear="metal shutter rolling down", order=3)
S("zone/commercial_cart", 2, 3, 3.5, "Wooden pushcart with iron wheels rolls over cobblestones and past, squeaking axle, street", peak=-6, hear="wooden cart on cobblestones", order=3)
S("zone/industrial_clank", 3, 4, 2, "Heavy steel hatch or machine part clanks once in a big factory yard, deep ring", peak=-5, hear="heavy metal clank", order=3)
S("zone/industrial_steam", 2, 3, 2.6, "Steam released from a factory pipe valve, sudden strong hiss and fade", peak=-6, hear="steam hiss", order=3)
S("zone/industrial_whistle", 2, 3, 3.2, "Factory steam whistle blows for the end of a shift, distant, one long note", peak=-5, hear="factory whistle", order=3)
S("zone/waterfront_horn", 2, 3, 4, "Lake freighter ship horn, one long deep blast across a harbor", peak=-4, hear="ship horn", order=3)
S("zone/waterfront_splash", 2, 3, 2, "River water slaps against a wooden pier piling, a few small splashes", peak=-7, hear="water splashing", order=3)
S("zone/nightlife_taxi", 2, 3, 3.6, "1930s taxi pulls up at the kerb, small brakes squeak, car door opens and shuts, engine idling away", peak=-6, hear="car pulls up and door shuts", order=3)
S("harbor/ship_horn", 2, 3, 4.6, "Large steamship horn very close, one enormous long deep blast over a harbor, echo", peak=-3, hear="ship horn", order=3)
S("harbor/winch", 2, 3, 3.4, "Steam dock winch hauling a cargo net, chain rattling over a drum, clanking gears", peak=-5, hear="winch and chain", order=3)
S("harbor/buoy_bell", 2, 3, 5, "Bell buoy rocking on the water, slow irregular iron bell, waves, night", peak=-6, hear="buoy bell", order=3)
S("street/squeak", 2, 3, .7, "Rusty hanging shop sign squeaks once on its iron bracket in the wind, " + DRY, peak=-10, hear="rusty squeak", order=4)
S("street/wings", 2, 3, 1.2, "A few pigeons take off from the pavement, quick flutter of wings", peak=-7, hear="pigeons flapping wings", order=4)
S("works/chain", 2, 3, 2.2, "Heavy steel towing chain dragged out and hooked to a car axle, clanking links, " + DRY, peak=-5, hear="chain rattling", order=3)
S("works/winch", 2, 3, 5, "Hand-cranked tow truck winch, ratchet clicking steadily, cable straining, metal creaking", peak=-6, hear="ratchet winch", order=3)
S("works/wrench", 3, 4, 1.4, "Mechanic turns a tight bolt with a steel wrench, a few ratcheting clanks on metal, garage", peak=-6, hear="wrench on metal", order=3)
S("works/glass", 3, 5, 1.6, "Large shop window shatters, one sharp break and heavy glass shards falling on pavement", peak=-2, hear="window glass shattering", order=2)
S("works/hydrant", 2, 3, 3.2, "Fire hydrant knocked off, metal clang then high pressure water bursts out roaring", peak=-3, hear="water bursting from a hydrant", order=3)
S("works/spray", 1, 2, 10, "Strong jet of water gushing from a broken fire hydrant onto the street, steady roar and splatter, seamless loop", loop=True, lufs=-22, hear="water gushing", order=3)

# ------------------------------------------------------------------------------------------------ cards, wheel, machine
S("poker/cards", 4, 5, .5, "A single playing card dealt and sliding across felt, small flick, " + DRY, peak=-10, hear="playing card dealt", order=3)
S("poker/shuffle", 2, 3, 1.4, "Deck of playing cards riffle shuffled and bridged once, " + DRY, peak=-8, hear="shuffling cards", order=3)
S("poker/reveal", 3, 4, .5, "Two playing cards turned over and snapped onto a table, " + DRY, peak=-9, hear="cards flipped on a table", order=3)
S("poker/chips", 4, 6, .6, "A few clay poker chips tossed onto a felt table, light clacks, " + DRY, peak=-8, hear="poker chips", order=3)
S("poker/pot", 2, 4, 1.2, "A big pile of clay poker chips raked in across a felt table, many chips clattering, " + DRY, peak=-7, hear="pile of poker chips", order=3)
S("gaming/chips_stack", 2, 3, .9, "Clay poker chips stacked and riffled in one hand, " + DRY, peak=-9, hear="poker chips stacked", order=3)
S("gaming/shuffle", 2, 3, 1.2, "Cards shuffled softly at the next table, " + DRY, peak=-9, hear="shuffling cards", order=3)
S("gaming/chair", 3, 4, 1, "Wooden chair scrapes back on floorboards, " + DRY, peak=-7, hear="chair scraping on floor", order=3)
S("gaming/glass", 3, 4, .9, "Whisky glass set down on a wooden bar, ice clinks, " + DRY, peak=-8, hear="glass set on a bar", order=3)
S("roulette/spin", 2, 4, 4.6, "Roulette wheel spinning, ivory ball whirring round the wooden rim at speed and slowing, no voices, " + DRY, peak=-6, hear="roulette wheel spinning", order=3)
S("roulette/ball_drop", 2, 4, 2.6, "Roulette ball drops from the rim, bounces and clatters over the frets of the slowing wheel, no voices, " + DRY, peak=-6, hear="roulette ball bouncing", order=3)
S("roulette/ball_rest", 2, 3, .5, "Small ivory ball clicks into a wooden pocket, single click, " + DRY, peak=-9, hear="small ball click", order=3)
S("roulette/chips", 3, 4, .5, "Two or three clay gambling chips placed on felt, " + DRY, peak=-9, hear="gambling chips", order=3)
S("roulette/cue", 1, 2, 1.2, "Croupier taps a small brass table bell once, soft ding, " + DRY, peak=-10, hear="small bell ding", order=3)
S("roulette/win", 2, 3, 1.4, "Stack of clay chips pushed across felt to a winner, pleasant clatter, " + DRY, peak=-7, hear="gambling chips pushed", order=3)
S("roulette/lose", 2, 3, 1, "Croupier's wooden rake sweeps chips away over felt, " + DRY, peak=-9, hear="rake sweeping chips", order=3)
S("slots/coin", 3, 4, .6, "One coin dropped into the slot of a 1930s mechanical slot machine, rolls and clicks, " + DRY, peak=-8, hear="coin into slot machine", order=3)
S("slots/lever", 2, 3, 1, "Heavy iron lever arm of a 1930s slot machine pulled down and springs back, ratchet and clunk, " + DRY, peak=-6, hear="slot machine lever", order=3)
S("slots/reels", 1, 3, 2, "Mechanical slot machine reels spinning, fast steady ticking whirr of metal drums, " + DRY, peak=-9, hear="slot machine reels spinning", order=3)
S("slots/stop", 3, 4, .5, "Mechanical slot machine reel stops with one solid clack, " + DRY, peak=-8, hear="mechanical clack", order=3)
S("slots/hold", 2, 3, .5, "Small spring-loaded metal button pressed on an old machine, click, " + DRY, peak=-10, hear="button click", order=3)
S("slots/lamp", 1, 2, .7, "Old electric relay clicks and small bulbs light with a faint buzz, " + DRY, peak=-12, hear="relay click", order=3)
S("slots/release", 2, 3, 1.4, "A handful of coins drop into the metal tray of an old slot machine, " + DRY, peak=-6, hear="coins dropping into a tray", order=3)
S("slots/bell", 2, 3, 2.6, "1930s slot machine jackpot, mechanical bell ringing and many coins pouring into a metal tray, " + DRY, peak=-5, hear="slot machine jackpot coins", order=3)

# ------------------------------------------------------------------------------------------------ rooms and cellars (beds)
BED = ", continuous even background ambience, seamless loop, no music, no speech"
S("ambience/press", 1, 2, 14, "Large 1930s newspaper printing press running at full speed, heavy rhythmic machinery" + BED, loop=True, lufs=-24, hear="printing press machinery", order=4)
S("ambience/typing", 1, 2, 16, "Newspaper office with several people typing on 1930s mechanical typewriters, carriage bells, distant" + BED, loop=True, lufs=-27, hear="typewriters", order=4)
S("ambience/boiler", 1, 2, 14, "Basement boiler room, low furnace roar, pipes ticking and knocking, steam" + BED, loop=True, lufs=-26, hear="boiler room", order=4)
S("ambience/sewer", 1, 2, 16, "Inside a big brick sewer tunnel, water flowing along a channel, drips echoing" + BED, loop=True, lufs=-26, hear="water flowing in a sewer tunnel", order=4)
S("ambience/tunnel", 1, 2, 16, "Deep empty underground tunnel, low air movement, far-off drips with long echo, faint rumble" + BED, loop=True, lufs=-28, hear="empty tunnel with drips", order=4)
S("ambience/station", 1, 2, 16, "Quiet 1930s underground subway station platform, tiled hall echo, hum of lights, faint distant rumble and shuffling feet" + BED, loop=True, lufs=-28, hear="subway station ambience", order=4)
S("ambience/warehouse", 1, 2, 14, "Large empty warehouse interior at night, creaking timber, faint draught, big hollow space" + BED, loop=True, lufs=-29, hear="empty warehouse ambience", order=4)
S("ambience/dock", 1, 2, 16, "Working 1930s harbor dock, steam winches, cargo thuds, chains, water lapping, gulls far off" + BED, loop=True, lufs=-25, hear="harbor dock work", order=4)
S("ambience/cemetery", 1, 2, 16, "Old cemetery on a cold winter night, gentle wind in bare trees, a very distant city" + BED, loop=True, lufs=-29, hear="wind in trees at night", order=4)

# ------------------------------------------------------------------------------------------------ the interface: quiet, of paper, brass and wood
UI = "soft, subtle, very short, pleasant, " + DRY
S("ui/move", 3, 5, .5, "Fingertip lightly taps a wooden table once, tiny soft tick, " + UI, peak=-12, hear="soft tap on wood", order=2)
S("ui/confirm", 2, 5, .5, "Old brass button pressed, single soft warm click, " + UI, peak=-10, hear="soft button click", order=2)
S("ui/back", 2, 4, .5, "Small wooden lid closes softly, single muted knock, " + UI, peak=-12, hear="soft wooden knock", order=2)
S("ui/open", 2, 4, .7, "Leather folder opened on a desk, soft leather and paper rustle, " + UI, peak=-11, hear="leather folder opening", order=2)
S("ui/close", 2, 4, .6, "Leather folder closed gently on a desk, soft leather pat, " + UI, peak=-11, hear="leather folder closing", order=2)
S("ui/page", 4, 6, .7, "One page of an old paper notebook is turned, soft crisp paper, " + UI, peak=-10, hear="turning a page", order=2)
S("ui/journal_open", 1, 3, .9, "Old leather-bound notebook opened, cover creak and pages fall open, " + UI, peak=-10, hear="opening a book", order=2)
S("ui/journal_close", 1, 3, .7, "Leather-bound notebook shut with a soft thump, " + UI, peak=-10, hear="closing a book", order=2)
S("ui/map_open", 1, 3, 1.1, "Large folded paper map unfolded and laid on a table, " + UI, peak=-10, hear="unfolding a paper map", order=2)
S("ui/map_close", 1, 3, .9, "Large paper map folded up quickly, " + UI, peak=-10, hear="folding a paper map", order=2)
S("ui/pin", 2, 4, .5, "Pencil makes one quick cross mark on paper, " + UI, peak=-11, hear="pencil on paper", order=2)
S("ui/bag_open", 1, 3, .8, "Hand goes into a coat pocket, cloth rustle, small coins and keys, " + UI, peak=-11, hear="cloth and keys rustle", order=2)
S("ui/bag_close", 1, 3, .6, "Coat pocket patted shut, soft cloth pat, " + UI, peak=-12, hear="cloth pat", order=2)
S("ui/quest_new", 1, 4, 1.3, "Fountain pen writes a short quick line on paper and underlines it, " + UI, peak=-9, hear="pen writing on paper", order=2)
S("ui/quest_step", 1, 4, .8, "Fountain pen ticks a box on paper with one firm stroke, " + UI, peak=-10, hear="pen stroke on paper", order=2)
S("ui/quest_won", 1, 4, 1.4, "Rubber stamp pressed on an ink pad and then firmly on a document, satisfying thunk, " + UI, peak=-8, hear="rubber stamp", order=2)
S("ui/quest_lost", 1, 4, 1.2, "Sheet of paper torn slowly in two, " + UI, peak=-10, hear="tearing paper", order=2)
S("ui/success", 1, 4, .9, "Small brass desk bell rings once very softly, warm, short, " + UI, peak=-12, hear="small bell", order=2)
S("ui/denied", 1, 4, .6, "Two dull muted knocks of a knuckle on wood, low, " + UI, peak=-11, hear="two dull knocks on wood", order=2)

# ------------------------------------------------------------------------------------------------ after the first audition
# half-second single sounds asked for one by one came out faint or all boom: a session of them, cut apart, is better and cheaper


def R(name, tries, seconds, text, cut=False):
    p = next(p for p in PLAN if p["name"] == name)
    p["retakes"].append(dict(text=text, seconds=seconds, tries=tries, cut=cut))


FOLEY = ", foley recording session, each one separate with a clear pause between, close microphone, loud and crisp, no music, no voices"
R("steps/pavement", 2, 7, "Man in leather-soled dress shoes walking on a concrete sidewalk, steady slow footsteps, heel and toe" + FOLEY, True)
R("steps/wood", 2, 7, "Man in leather-soled shoes walking on hollow wooden floorboards, steady slow footsteps" + FOLEY, True)
R("steps/wet", 1, 7, "Man in leather shoes walking on a wet street with shallow water, steady slow footsteps, small splashes" + FOLEY, True)
R("steps/stone", 1, 7, "Man in leather shoes walking in an echoing brick tunnel, steady slow footsteps" + FOLEY, True)
R("steps/grass", 1, 7, "Man walking on frozen gravel and grass, steady slow crunching footsteps" + FOLEY, True)
R("fight/punch_landed", 2, 8, "Hard realistic face punches, meaty smack of a fist on flesh and bone" + FOLEY, True)
R("fight/block", 1, 6, "Slaps of a hand and forearm blocking punches, cloth sleeve" + FOLEY, True)
R("fight/fall", 1, 8, "Heavy human body falls down hard on a concrete sidewalk, weighty thud with cloth and limbs" + FOLEY, True)
R("fight/fall_indoors", 1, 8, "Heavy human body falls down hard on a wooden floor, loud thud with floorboards rattling" + FOLEY, True)
R("weapons/thompson_shot", 2, 7, "Loud single gunshots of a .45 calibre submachine gun fired one at a time, powerful crack, outdoors" + FOLEY, True)
R("weapons/pistol_shot", 1, 7, "Loud single gunshots of a .45 calibre pistol fired one at a time, powerful sharp crack, outdoors in a street" + FOLEY, True)
R("vehicles/bump", 1, 8, "Car bumper bumps, dull metal thuds of one parked car nudging another" + FOLEY, True)
R("vehicles/struck", 1, 7, "Heavy thumps of a body against a car hood, sheet metal dents" + FOLEY, True)
R("vehicles/hit_car", 4, 2, "Car crash at medium speed, two cars collide, loud crunch of heavy sheet metal and bumper, short, no skid")
R("vehicles/hit_post", 3, 1.6, "Car crashes into a metal lamp post, loud hollow metal clang and crunch, short, no skid")
R("vehicles/gear_grind", 3, 1, "Grinding gears of an old truck transmission, loud harsh metal grind")
R("vehicles/brakes", 3, 1.6, "Vintage car brakes hard, tires chirp and brake drums squeal, car stops")
R("vehicles/passby", 4, 3, "Vintage car passes by on the street, engine approaches and recedes")
R("vehicles/engine_die", 2, 4, "Old car engine stalls, coughing and sputtering, then stops")
R("vehicles/engine_rough", 2, 6, "Old broken car engine idling badly, misfiring and knocking, loose metal rattling, loop")
R("vehicles/roll", 2, 6, "Interior sound of an old car rolling on a road without engine, low tire rumble, constant, loop")
R("vehicles/tire_squeal", 2, 4, "Tires screeching, car drifting on asphalt, continuous squeal, loop")
R("vehicles/starter", 2, 2.5, "Old vintage car starts, starter whirrs and the engine roars to life")
R("ui/page", 1, 7, "Turning pages of an old paper notebook" + FOLEY, True)
R("ui/confirm", 1, 6, "Soft clicks of a small brass button" + FOLEY, True)
R("ui/move", 1, 6, "Very soft light taps of a fingertip on a wooden desk" + FOLEY, True)
R("ui/journal_open", 2, 1, "Old leather book opened, cover creaks, pages rustle")
R("ui/open", 1, 6, "Leather folder with papers opened and closed on a desk" + FOLEY, True)
R("cues/light_switch", 1, 5, "Old wall light switch clicked, crisp clicks" + FOLEY, True)
R("phone/lift", 1, 5, "Old telephone receiver picked up and put down on its cradle, clicks and clunks" + FOLEY, True)
R("slots/reels", 1, 2, "Mechanical slot machine reels spinning fast, whirring and ticking")

# the last round: what the spectrograms showed (a tunnel of cut-off booms, bursts for single shots, a six with nothing over 2 kHz)
SIX = "1930s six-cylinder sedan car engine {}, close to the open bonnet, crisp valve train ticking, fan whirr and exhaust note, clear mechanical detail, constant speed, loop"
for band, how in dict(idle="idling smoothly", pull="accelerating hard under load, held at one speed", cruise="running at medium speed", fast="running fast at high revs", coast="slowing with closed throttle, light exhaust burble").items():
    R("vehicles/engine/six_" + band, 1, 6, SIX.format(how))
R("ambience/tunnel", 1, 11, "Quiet dripping tunnel ambience, soft water drips echoing in a long brick tunnel, gentle air, steady and calm, loop")
R("weapons/thompson_shot", 4, 1, "One loud single gunshot of a heavy submachine gun, close, powerful punchy crack with a short outdoor tail")
R("vehicles/scrape_car", 1, 4, "Metal scraping hard against metal, continuous even harsh grinding of car bodywork, loop")
R("vehicles/roll", 2, 6, "Tyre noise of a car driving on asphalt, steady road rumble and soft hiss, no engine, constant, loop")
