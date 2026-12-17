using System.Collections.Generic;
using System.Linq;

namespace Chicago.Simulation
{
    /// <summary>
    /// U006: the people of the buildings with floors: Danny's neighbours in the Marlowe Flats, the Evening Ledger from the
    /// press room to the editor, and who stays upstairs at the Bohemia. Each is a few lines and two or three questions, kept
    /// as data; the paper's people also know tonight's front page and what the city is saying. Text that brings quotation
    /// marks is told, with the speech in it; text without any is all speech.
    /// </summary>
    public partial class Conversations
    {
        class Neighbour
        {
            /// <summary>The first meeting, and every one after it.</summary>
            public string Hello, Again, Wary;
            public string[] Passing = { };
            public (string id, string ask, string answer)[] Asks = { };
        }

        static Conversations()
        {
            foreach (var (id, name) in new[]
                     {
                         ("hruska", "Frank Hruska"), ("kowalczyk", "Mrs. Kowalczyk"), ("lupo", "Vincent Lupo"), ("quinn", "Dolores Quinn"), ("finch", "Abel Finch"), ("daley", "Pat Daley"),
                         ("skip", "Skip"), ("wojcik", "Stan Wojcik"), ("ledger_stringer", "The stringer"), ("bridie", "Bridie Nolan"), ("riley", "Tom Riley"), ("bohemia_guest", "The guest"),
                         ("pell", "Agnes Pell"), ("brandt", "Otto Brandt"), ("hanley", "Bull Hanley"), ("ledger_stereo", "Joe Wozniak"), ("nora", "Nora Keane"), ("ledger_typist", "Ida Dunphy"),
                         ("pruett", "Hal Pruett"), ("marsh", "Sid Marsh"), ("mccrae", "Walter McCrae"), ("abernathy", "Ezra Abernathy"), ("vance", "Eleanor Vance"), ("thorne", "Augustus Thorne"),
                         ("webb", "Cornelius Webb"), ("whitcomb", "Royce Whitcomb"), ("lorne", "Ada Lorne"), ("tibbs", "Harold Tibbs"), ("irina", "Irina Volkova")
                     })
                Names[id] = name;
        }

        /// <summary>What lies about to be read or looked at. Not people, so not in the notebook.</summary>
        static readonly Dictionary<string, (string name, string text)> Things = new()
        {
            ["marlowe_mail"] = ("The mailboxes", "A row of brass doors, one with no name. Yours is 2A: a circular for a correspondence course in radio, and nothing you owe anybody. 1E still has letters in it, all from the same bank. Somebody has polished 2B."),
            ["marlowe_notice"] = ("The notices", "RENT DUE THE FIRST. NO EXCEPTIONS. F. HRUSKA, SUPT. Under it, in the same hand, smaller: see me if it's bad. COAL IS NOT TO BE TAKEN UP IN HATS. And a card with a treble clef on it: PIANO, ALL AGES, V. LUPO, 3A."),
            ["hruska_bench"] = ("The workbench", "Washers sorted into cigar tins, a tap in pieces on yesterday's Ledger, and a row of keys on nails with the flats' numbers burnt into little tags. The nail for 1E is empty. There's a doll with a new arm, drying."),
            ["lupo_photos"] = ("The photographs", "A dance band on a pier, nine young men in white jackets, and a circle round the one at the piano. The same band, seven. The same band, four, on a bandstand with a hole in the skirt. The last frame holds a union card."),
            ["marlowe_boiler"] = ("The boiler", "A big old coal-eater with a brass plate, patched in three places and proud of it. The needle's where it ought to be. Somebody has chalked the date of every repair on the wall behind, back to 1909."),
            ["bohemia_bottles"] = ("The racks", "French labels on the top rows, and dust on those. Lower down the labels are new, and the paste's still damp. A slate on a nail keeps score: what came in, what went up, and a double line drawn under March.")
        };

        static readonly Dictionary<string, Neighbour> Neighbours = new()
        {
            // ---------------------------------------------------------------- the Marlowe Flats
            ["hruska"] = new Neighbour
            {
                Hello = "Mercer. If it's the heat, I know. If it's the stairs, I know. If it's the rent, you're the one who should know.",
                Again = "Evening, Mercer. Wipe your feet, I did that hall an hour ago.",
                Wary = "Not in my hall. Mrs. Kowalczyk's just washed her curtains, I'm not having holes in them. Put it up.",
                Passing = new[] { "Evening, Mercer.", "Mind the step, it's wet.", "If you pass 3C, tell them to keep that piano down.", "Boiler's behaving. Don't say it loud." },
                Asks = new[]
                {
                    ("house", "How's the house?", "Full, bar 1E. Bank man put a seal on that door New Year's, and the family went to her sister's. Three floors, one boiler, one me. Some nights I think the boiler's ahead."),
                    ("cellar", "What's that iron door in the cellar?", "Steam main. The city runs pipes under half this ward, with tunnels a man can walk in. They had a fellow with a key once. He retired, and I don't believe they noticed."),
                    ("asked", "Anybody been asking for me?", "Man in a good hat, last week. I said Mercer pays his rent and I don't know what time he gets in. Both true. I like to keep it that way.")
                }
            },
            ["kowalczyk"] = new Neighbour
            {
                Hello = "Daniel. You're thin. Is nobody feeding you, at that club? There's soup on, it wants an hour.",
                Again = "You come in at five in the morning again. I don't say anything. I only hear the stairs.",
                Wary = "In the house, Daniel? With a gun? Your mother would take you by the ear. Put it away this minute.",
                Passing = new[] { "You're thin, Daniel.", "Wear a scarf.", "Your light was on all night.", "Such weather. My poor sheets." },
                Asks = new[]
                {
                    ("soup", "What kind of soup?", "The kind with what there is. Monday it's barley, Friday it's the same barley and we say a prayer over it. I'll leave a bowl by your door. Bring back the bowl this time."),
                    ("neighbours", "What do you hear through the walls?", "Everything! The girl in 2C cries on Sundays. Mr. Finch goes to the office every morning with his little case, and I think there is no office. You won't say I said it."),
                    ("mother", "You knew my mother, didn't you?", "We did wash together, in that cellar, Tuesdays. She sang. You had the croup. She'd be glad you've a warm room, and she'd ask you where the money comes from. So I ask.")
                }
            },
            ["lupo"] = new Neighbour
            {
                Hello = "Mercer, from downstairs. If it's the piano, I stop at midnight. If it's a lesson, it's fifty cents. If it's about money, I've gone out.",
                Again = "Come in, come in. Don't sit on that chair, it's holding the piano up.",
                Wary = "Easy! I'm a musician, I haven't got anything. Put it away, you'll frighten the piano.",
                Passing = new[] { "Da-dum, da-dum... evening.", "Is it nine? Tell me it isn't nine.", "Mercer! Listen out for me Saturday." },
                Asks = new[]
                {
                    ("play", "Where are you playing?", "A cellar over by the Canal Market, nights. Four men and a drummer who can't count past three. They pay in dollars and they pay late, but the piano's in tune."),
                    ("band", "That's you in the photographs?", "Nine of us, one summer. Then the talkies came, and the theatres put the orchestras out on the street the same week. Two thousand pianists in this city, Mercer, and every one of us can play something cheerful."),
                    ("lessons", "Who takes lessons off you?", "The boy across the way. Four bars, and he's had them since October. I'd stop, but his mother sends over a chicken.")
                }
            },
            ["quinn"] = new Neighbour
            {
                Hello = "Oh! Mr. Mercer. I'm late. I'm always late. Have you got the right time?",
                Again = "You're the one who gets in after me. I didn't think anybody got in after me.",
                Wary = "Please don't. I'll go back in, I never saw you. Please put it away.",
                Passing = new[] { "Can't stop, I'm on at ten!", "Is it raining out? It would be.", "Any mail for me? No. There never is." },
                Asks = new[]
                {
                    ("work", "Where do you work?", "Hat check, at a place with no sign. I get the dimes, the man with the concession gets the other ninety cents, and once a senator gave me his umbrella by mistake. It's a good umbrella."),
                    ("home", "You're not from here.", "Iowa. I write them I'm in an office. I put in things like 'filing'. If my mother ever comes up those stairs, Mr. Mercer, you and me have never seen each other at four in the morning."),
                    ("window", "What do you watch for, at that window?", "Nothing. The streetcar. ...There was a fellow who used to wait by the lamp. He's stopped. I can't make up my mind if that's better.")
                }
            },
            ["finch"] = new Neighbour
            {
                Hello = "Good evening, Mr. Mercer. Just back from the office. A heavy day. Very heavy.",
                Again = "Mr. Mercer. I was only taking the air. The corridor has quite good air.",
                Wary = "I have eleven dollars, and a watch that belonged to my father. Please take them, only don't - thank you. Thank you. If you'd put it away.",
                Passing = new[] { "Good evening. Busy, busy.", "A heavy day at the office.", "Good evening, Mr. Mercer." },
                Asks = new[]
                {
                    ("office", "What is it you do, Mr. Finch?", "Ledgers. Insurance. I was - I am assistant to the second cashier. Nineteen years. One wears a collar. One leaves at eight, with the case. It's a matter of... one leaves at eight."),
                    ("help", "I hear there's work going at the paper.", "He's quiet a moment, looking at his case. \"Is there? I should only be asking for a friend, of course.\" He takes out a very small notebook and writes it down carefully."),
                    ("street", "You're at that window a good deal.", "One sees the whole street from there. The same motor has gone by three nights running, slowly, with its lamps out. I kept the number. I don't know why. It's the habit of the thing.")
                }
            },
            ["daley"] = new Neighbour
            {
                Hello = "Danny! Danny Mercer! Me and you, we're the only two... hold the wall a minute, would you, it's going round.",
                Again = "Shh! She's asleep. Is she asleep? Is there a light under the door?",
                Wary = "Ah, go on, Danny. If herself doesn't kill me you've no chance. Put it away.",
                Passing = new[] { "Shhh! Shh. It's only me.", "Who put these stairs here?", "I'm grand. I'm grand." },
                Asks = new[]
                {
                    ("where", "Where've you been, Pat?", "Overtime! That's what you're to say, if you're asked. Overtime, down at the yards. They've cut us to three days, Danny, and there's a fella on Wharf Street does a needled beer for a dime."),
                    ("up", "It's two flights. You'll make it.", "Three B. Three, and B. I've done it on my hands and knees and I've done it singing. It's the fourth step that's loose. Mind the fourth step.")
                }
            },

            // ---------------------------------------------------------------- the Evening Ledger, ground floor and cellar
            ["pell"] = new Neighbour
            {
                Hello = "\"Evening Ledger, good evening - hold, please.\" She covers the mouthpiece. \"News is up one, editors up two, complaints Tuesday. Which are you?\"",
                Again = "\"Evening Ledger - hold.\" She looks at your hat, then at you. \"You again. The stairs are where you left them.\"",
                Wary = "She doesn't move, only lowers the receiver. \"I have the Central station on line two. Put that away and I'll tell them it was a wrong number.\"",
                Asks = new[]
                {
                    ("where", "Who's where?", "Press room's through that door, if you don't mind ink. Newsroom's up the stairs, and Mr. McCrae has the desk nights. Mr. Thorne's on three, past Miss Vance, and nobody's ever got past Miss Vance."),
                    ("calls", "Get many calls like that?", "Two hundred a night. A hundred want to know who won the fourth race, sixty want the editor fired, and there's one old gentleman who only wants to hear somebody say good evening. I always do."),
                    ("ad", "What does a notice cost?", "Thirty cents a line, deaths half price. You'd be surprised who asks to put theirs in early.")
                }
            },
            ["brandt"] = new Neighbour
            {
                Hello = "\"Speak UP!\" He points at his ear, then at the press, then at a yellow line on the floor. \"Behind that! She takes fingers!\"",
                Again = "\"YOU AGAIN! BEHIND THE LINE!\"",
                Wary = "\"WHAT'S THAT? A GUN? PUT IT AWAY! She jams if there's shooting!\"",
                Asks = new[]
                {
                    ("press", "How fast does she go?", "\"FORTY THOUSAND AN HOUR!\" He pats the frame like a horse's neck. \"Bought her second hand, in 'twenty-one! The fellows upstairs write it, and she's the one who says it!\""),
                    ("night", "When's the next edition?", "\"Final rolls at midnight! City at four! If nobody important dies in between!\""),
                    ("under", "What's under here?", "\"PAPER!\" He stamps on the boards. \"Forty tons! Came in by the freight tunnel, once, on little electric trains! Now it's trucks, and they're LATE!\"")
                }
            },
            ["hanley"] = new Neighbour
            {
                Hello = "You're in the way of a truck that isn't here yet. What d'you want?",
                Again = "Mercer, ain't it? Rourke's fella. No trouble on my dock.",
                Wary = "Friend, I've had bigger ones than that pointed at me over a bundle of funnies. Put it up.",
                Asks = new[]
                {
                    ("trucks", "Who gets the first bundles?", "The corners that sell. Halloran Square, the El steps, the hotels. A boy who's got a good corner keeps it with his fists. I had the one by the station nine years."),
                    ("wars", "I heard the papers used to fight over corners.", "Used to? Fellas got thrown in the river over a newsstand, with the bundles tied to 'em. Half the hard men in this town learned it driving for circulation. I got out with the one ear. Good ear, too."),
                    ("cards", "Get any time to yourself?", "Between the final and the city there's two hours and a pack of cards. Don't play with Wozniak. He counts in Polish.")
                }
            },
            ["ledger_stereo"] = new Neighbour
            {
                Hello = "Don't lean on that, it's six hundred degrees. Was. Might be yet.",
                Again = "Back again? You like the smell. It gets some people that way.",
                Wary = "There's a pot of hot lead by my elbow, pal. Let's neither of us do nothing sudden. Put it away.",
                Asks = new[]
                {
                    ("plates", "What's that you're doing?", "They set the page in type, I press it in wet paper, pour lead in the paper, and that's your plate. Backwards, upside down, and I can read it faster than you read the right way round."),
                    ("read", "So you read it all before anybody.", "Four minutes ahead of the whole city. Never did me any good. In 'twenty-nine I cast the page about the market being sound, then I went and bought some.")
                }
            },
            ["skip"] = new Neighbour
            {
                Hello = "Can't stop, mister! Copy's gotta go down! Okay. Half a minute.",
                Again = "Hiya, Mr. Mercer! Got a nickel? I'll tell you what's on page one.",
                Wary = "Gee! Is that a real one? ...You better put it away, Mr. McCrae hits the ceiling over peashooters.",
                Passing = new[] { "Coming through!", "Boy! I'm the boy!", "Copy down!", "Mind your back, mister!" },
                Asks = new[]
                {
                    ("run", "How many times a night d'you do those stairs?", "Hundred and ten. I counted, for a bet. Mr. Pruett lost a dollar and he still ain't paid. I'm gonna be a reporter. Miss Keane says first I gotta learn to eat sitting down."),
                    ("seen", "What've you seen tonight?", "The night man down on the trucks gave a fella a whole bundle for nothing, and the fella drove off with no lights. And there's a light in the paper cellar some nights, after the final. Behind the iron door. Nobody believes me.")
                }
            },
            ["wojcik"] = new Neighbour
            {
                Hello = "Watch yourself. Roll of that weighs fifteen hundred pounds and it don't care who you are.",
                Again = "You're standing where the next one goes.",
                Wary = "Mister, if I let go of this roll to put my hands up we're both going through the floor. Put it away.",
                Passing = new[] { "Heavy! Mind out.", "Watch your feet.", "Last one. There's always a last one." },
                Asks = new[]
                {
                    ("down", "What's it like down in that cellar?", "Cold. Dry, for the paper. Quiet, after up here. And there's that door. Some nights, you put your hand on it and it's humming, like a streetcar's going by. There's no streetcar."),
                    ("job", "Long in this job?", "Since my back was straight. Two men it took, till Christmas. Now it's one man and a truck with a bad wheel.")
                }
            },

            // ---------------------------------------------------------------- the newsroom
            ["nora"] = new Neighbour
            {
                Hello = "Keane, city side. You've a face I've seen behind somebody else's shoulder in a photograph. Sit down, what is it you don't want printed?",
                Again = "Mr. Mercer. Anything for me, or do I have to make it up?",
                Wary = "Her hands stop on the keys. \"That's a better lead than the one I had. Put it away, or I'll ask you how it's spelled.\"",
                Asks = new[]
                {
                    ("beat", "What do you cover?", "Fires, funerals and aldermen. It used to be hats. Then the man on police took the lake steamer with somebody's wife, and I could spell 'indictment'."),
                    ("rourke", "What do you know about Rourke?", "That he tips, that he goes to early Mass, and that nobody in the Riverside Ward has ever heard of him. Three hundred people, and I asked every one. That's a very popular man.")
                }
            },
            ["ledger_typist"] = new Neighbour
            {
                Hello = "One moment - period, paragraph. Yes? The complaints form's the pink one.",
                Again = "I'm on the shipping news. Don't say anything, I'll type it.",
                Wary = "Oh, my stars. Mr. McCrae! Mr. McCrae, there's a man with a - please put it away. Please.",
                Asks = new[]
                {
                    ("fast", "How fast is that?", "Ninety-two words. I did a hundred and four at the Business Show, and they gave me a lamp. Mr. Marsh talks at about a hundred and thirty, so something always goes overboard."),
                    ("hear", "You must hear everything.", "I hear it, I don't read it. It goes in at the ears and out at the fingers. Ask me what was on the front page yesterday and I couldn't tell you.")
                }
            },
            ["pruett"] = new Neighbour
            {
                Hello = "Pruett, the turf. You've the look of a man who had Lucky Dime in the third. My condolences.",
                Again = "Back for more? I only tip them, friend. I don't run beside them.",
                Wary = "If it's about the fifth race, I was misinformed! Put it away, son, I'll print a correction.",
                Asks = new[]
                {
                    ("tip", "What do you like tomorrow?", "I like a horse with a jockey who owes me money. Can't print that. What I'll print is 'Old Promise, if the track's dry', and it won't be."),
                    ("fix", "Are they straight, those races?", "As straight as the pipe under your sink. But it gets the water there. I knew a starter who bought a house on one Saturday. Nice house. He's in Cuba.")
                }
            },
            ["marsh"] = new Neighbour
            {
                Hello = "\"- 'flames licked', no, strike that, everybody's flames lick -\" He has a telephone held in his neck. \"What? I'm on rewrite. You can't be rewritten, go away.\"",
                Again = "\"Hold on, Eddie.\" He holds up one finger and types with the other nine.",
                Wary = "\"Eddie, I'll call you back. Man here with a gun. No - no, I'll take it down myself.\" He's typing. \"Put it away, I've got your hat.\"",
                Asks = new[]
                {
                    ("rewrite", "What's rewrite?", "\"Some kid stands in the rain in a drugstore and shouts facts at me. I put my feet up and write it like I was there. I've covered nine hundred murders, pal, and I've never left this chair.\""),
                    ("best", "What was the best of them?", "\"Bank president, locks himself in his own vault. 'Twenty-six. I gave it two columns and it was four lines by the final. You never get over it.\"")
                }
            },
            ["mccrae"] = new Neighbour
            {
                Hello = "McCrae, night city desk. You've got until that phone rings.",
                Again = "Make it short. I've a hole on page one the size of a ham.",
                Wary = "Every typewriter in the room stops. \"Son, there's people in here who'd kill for the exclusive. Put it away.\"",
                Asks = new[]
                {
                    ("run", "How do you pick what goes on top?", "I ask myself what the fellow across from me on the streetcar would read out loud to his wife. Then I put that on two, and whatever Mr. Thorne wants on one."),
                    ("work", "You hiring?", "Can you spell? Can you run? Can you be told you're a disgrace at four in the morning and come in the next day? I had six hundred letters last month. One of them was in verse.")
                }
            },
            ["abernathy"] = new Neighbour
            {
                Hello = "Keep your voice down, they're sleeping. Forty years of them. Whom did you want?",
                Again = "Ah. You'll wash your hands before you touch the M's, please.",
                Wary = "\"Not near the files,\" he says, quite sharply, and steps between you and the cabinets. \"Put that away.\"",
                Asks = new[]
                {
                    ("mercer", "Got anything under Mercer?", "He goes to a drawer without looking. \"Mercer, alderman. Mercer, drowned. Mercer, Daniel: one clipping, two lines, 'released for want of evidence'.\" He slides it shut. \"We call that a thin file. I'd keep it thin.\""),
                    ("bury", "What do you do with the things you can't print?", "They go in as well. I file them under what they're about, not what they say. Half this city's in here asleep, Mr. Mercer, and I'm the only one who knows where to tread."),
                    ("tunnels", "Is there a file on those freight tunnels?", "Miles of them, under every street downtown, dug at night so nobody should ask. Coal in, ashes out. The maps were borrowed in 'twenty-four by a gentleman from City Hall, and I'm still waiting.")
                }
            },
            ["ledger_stringer"] = new Neighbour
            {
                Hello = "Two bits a line if they use it, nothing if they don't. You see anything on your way over? Any smoke?",
                Again = "You're somebody. I can tell by how you don't say so. Got a quarter's worth for me?",
                Wary = "Hold it just like that! What's your name? ...All right, all right. No name. Put it away.",
                Passing = new[] { "Hot one! Outta the way!", "See any smoke out there?", "Is McCrae in a mood?" },
                Asks = new[]
                {
                    ("work", "How d'you get your stories?", "I stand near things. Fire houses, the Central station, the back door of the hospital. You stand near a thing long enough, and it happens."),
                    ("tonight", "Anything tonight?", "A gambling house lost a window, a cop lost his hat, and a lady lost her husband and wants him left there. Eleven lines. I can eat on eleven lines.")
                }
            },

            // ---------------------------------------------------------------- the paper's third floor
            ["vance"] = new Neighbour
            {
                Hello = "Have you an appointment? No. I'd have remembered. Mr. Thorne can give you two minutes, and he'll enjoy the second one less.",
                Again = "Mr. Mercer. I've put you down as 'a gentleman, regarding nothing'. Go in.",
                Wary = "\"You may leave that with me,\" says Miss Vance, and opens an empty drawer. \"Or you may put it away. You may not take it in.\"",
                Asks = new[]
                {
                    ("thorne", "What's he like?", "He's thrown one typewriter in eleven years, and he apologized to it. He reads every line of the paper before it goes down. If he takes his spectacles off, I should leave."),
                    ("owner", "And the owner?", "Mr. Ashcombe telegraphs. On Mondays it's the tone of the leading article, on Thursdays it's the crossword. We have the tone. We're looking into the crossword.")
                }
            },
            ["thorne"] = new Neighbour
            {
                Hello = "Thorne. I know who you are, Mr. Mercer, in the sense that I know what rain is. What does Mr. Rourke want?",
                Again = "Sit, if you must. That chair's had two mayors and a bishop in it, and none of them told me anything either.",
                Wary = "He looks at it as he would at a misplaced comma. \"The last man who did that is a paragraph on page six. Put it away and sit down.\"",
                Asks = new[]
                {
                    ("print", "What would it take to keep a name out?", "He takes his spectacles off. \"A man offered me two thousand dollars in that chair. I printed the two thousand dollars. Is there something you'd like to see in tomorrow's paper?\""),
                    ("ledger", "Why call it the Ledger?", "Because a city runs up accounts, Mr. Mercer, and somebody ought to be writing them down. It doesn't mean that anyone pays. But it's written down.")
                }
            },
            ["webb"] = new Neighbour
            {
                Hello = "Give me a word for 'disgraceful' I haven't used since Monday. ...No, I used that on the streetcars.",
                Again = "I'm being outraged, for seven hundred words. Come back when I'm being thoughtful.",
                Wary = "\"Oh, good, something to be against,\" says Webb. \"Put it away, there's a good fellow, I haven't the column inches.\"",
                Asks = new[]
                {
                    ("leader", "What is it tonight?", "The repeal question. I'm for it on Tuesdays and against it Fridays, and I'm sober for neither. The public likes a paper with two sides to it."),
                    ("believe", "Do you believe any of it?", "I believed all of it, in 1912. Now I believe in semicolons. But I'll tell you, once in a while one of them comes out of the machine and it's true, and I sit here looking at it.")
                }
            },
            ["whitcomb"] = new Neighbour
            {
                Hello = "If you're a creditor, it's the second Friday. If you're an advertiser, have a cigar.",
                Again = "Mind the papers, that pile's solvent and that pile isn't.",
                Wary = "The safe's open, there's forty-one dollars and a stamp album in it. I've often thought of it myself. Do put that away.",
                Asks = new[]
                {
                    ("money", "How's business?", "Circulation's up and nobody's buying an inch of space. The whole city wants to read about money, and nobody wants to sell them a hat. We let eleven go at Christmas. I signed each one."),
                    ("tunnel", "Trucks must cost you.", "A fortune. We'd a siding in the freight tunnel, forty feet down, paper to the door for a third of the price. Then the company had 'difficulties', there were some visitors on the line at night, and I was advised to lock it.")
                }
            },
            ["lorne"] = new Neighbour
            {
                Hello = "Society. No, don't tell me, you're nobody's nephew. I'd know the ears.",
                Again = "You again! Were you at the garden thing? Nobody was. That's what I'm writing.",
                Wary = "A gun, at this hour, with brown shoes. Put it away, darling.",
                Asks = new[]
                {
                    ("terrace", "What's the news from the Terrace?", "Two engagements, one breakage. Somebody's 'resting the cook', which is to say she's gone. Half those houses are lit in the front rooms and cold in the back. I describe the front rooms."),
                    ("bohemia", "Ever write about the Bohemia?", "Darling, I've a list of every husband who's been 'at the club' since New Year. I shall never print it. They're all so very nice to me at parties.")
                }
            },

            // ---------------------------------------------------------------- the Bohemia, above and below the parlour
            ["tibbs"] = new Neighbour
            {
                Hello = "Tibbs. Corsets and foundation garments. Eleven states. I only took the room for the one night, you understand. In February.",
                Again = "Come in, come in. Nobody knocks here except by accident.",
                Wary = "If my wife sent you, tell her it's the bronchitis! Oh. Oh, you're not - would you put that away?",
                Asks = new[]
                {
                    ("trade", "How's the corset trade?", "Dying, sir. They've stopped wearing them. I have a case of two dozen there, whalebone, and I can't sell one, and I can't send a wire to say so. So I have a cough. I've been having it since February."),
                    ("night", "Hear much from in here?", "Feet, mostly. Up the stairs and down the stairs. And below the stairs, Tuesdays, barrels. I used to count them to get to sleep. Nineteen, last time.")
                }
            },
            ["irina"] = new Neighbour
            {
                Hello = "You're not the tea. A pity. Sit, you may as well, I don't sleep, and one gets tired of one's own conversation.",
                Again = "The man from downstairs who walks upstairs. Well? Is it still raining on the republic?",
                Wary = "Ah, that. I was shown one every day for a year, by better-dressed men. Put it away.",
                Asks = new[]
                {
                    ("who", "How long have you lived here?", "Three years in this room, and before it Harbin, and before it Constantinople, and before it a house with a green roof. I read the cards for Madame's guests. It's honest work. They pay to be told they'll be forgiven."),
                    ("cards", "Go on, then. What do you see?", "She turns one over, looks, and puts it back in the pack. \"A journey, downward. Water. Somebody with a lamp.\" She shrugs. \"Or a very bad stomach. Two dollars, when you've lived through it.\"")
                }
            },
            ["bridie"] = new Neighbour
            {
                Hello = "I'm only the linen, sir. If you're after anything else it's Gus you want.",
                Again = "You'll excuse me, sir, I've seven beds yet, and nobody in this house sleeps at a decent hour.",
                Wary = "Holy Mother. I've a mother at home, sir, I've seen nothing, I'll go out backwards. Put it away, do.",
                Passing = new[] { "Mind the wet, sir.", "Evening, sir. I'm not here.", "Nineteen sheets. Nineteen!" },
                Asks = new[]
                {
                    ("work", "Do they treat you right here?", "Madame pays on the Friday, to the cent, and nobody lays a hand on me. I've been in respectable houses, sir, and I couldn't say that for one of them."),
                    ("cellar", "What's down in the cellar?", "The wash coppers and the wine, and they're welcome to each other. There's an arch that's been bricked up, and I hang the sheets in front of it. I don't like the way it sounds when you set a basket down.")
                }
            },
            ["riley"] = new Neighbour
            {
                Hello = "Carry something for you? No? Then I'll lean here, if it's all the same.",
                Again = "Evening. If you're looking for somebody, he checked out. They always have.",
                Wary = "There's a fella on the door gets paid for this. I get paid for bags. Put it away, will you?",
                Passing = new[] { "Evening.", "I didn't see a thing, sir.", "My feet. My poor feet." },
                Asks = new[]
                {
                    ("hotel", "What was this place, before?", "The Bohemia? A proper hotel. Commercial travelers, a palm court, tea at four. Madame got it off the bank for a song in 'twenty-nine and kept the palms."),
                    ("guests", "Who stays on the third?", "The Russian lady, and Madame herself. I carry the coal up and I don't look at the doors. That's the job, not looking at the doors.")
                }
            },
            ["bohemia_guest"] = new Neighbour
            {
                Hello = "Do I know you? No. And you don't know me. I'm here about some insurance.",
                Again = "Good evening. I'm - Smith. With an i.",
                Wary = "Did my wife - no. Take the watch. Take the ring! God, take the ring.",
                Passing = new[] { "Hm. Evening.", "Wrong floor. I think.", "I was never here." },
                Asks = new[] { ("who", "Smith, is it?", "There are four Smiths in the book tonight, I saw the page. We nod to each other.") }
            }
        };

        static Page Said(string who, string text, params Choice[] c) => text.IndexOf('"') >= 0 ? Tell(who, text, c) : P(who, text, c);

        static Page Look(string who, string name, string text)
        {
            var p = Tell(who, text, C("bye", "Leave it be."));
            p.Speaker = name;
            return p;
        }

        /// <summary>Somebody or something in the buildings with floors; null if it is neither.</summary>
        Page OnTheFloors(string who, string step, TalkContext x)
        {
            if (Things.TryGetValue(who, out var thing)) return Look(who, thing.name, thing.text);
            var paper = x.Paper;
            if (who == "ledger_front")
                return Look(who, "Tonight's Ledger", paper == null ? "Tonight's page one isn't up yet. Yesterday's has been there so long that the corners have gone yellow."
                    : $"Tonight's page one, pinned up with the ink still wet. {paper.Headline}. {string.Join(" ", paper.Stories.Take(2))}");
            if (who == "ledger_board")
                return Look(who, "The assignments", $"Chalk, half rubbed out. {(paper == null ? "PAGE ONE - ?" : $"PAGE ONE - {paper.Headline} - KEANE.")} FIRES - MARSH. TURF - PRUETT (SOBER). At the bottom: WHOEVER HAS THE GOOD SCISSORS, BRING THEM BACK. W. McC.");
            if (!Neighbours.TryGetValue(who, out var v)) return null;
            if (step == "hello" && x.GunOut)
            {
                var wary = Said(who, v.Wary, C("holster", "(Put it away.)"));
                wary.Choices.RemoveAll(c => c.Id == "bye");
                return wary;
            }
            var asks = v.Asks.Select(a => C(a.id, a.ask)).ToList();
            if (who is "nora" or "mccrae" or "thorne") asks.Insert(0, C("leading", who == "thorne" ? "What's the paper saying tonight?" : "What's leading tonight?"));
            if (who == "nora") asks.Insert(1, C("word", "What's the word you can't print?"));
            Page With(string text) => Said(who, text, But(asks, step));
            if (step == "leading") return With(paper == null ? "Nothing's in. Ask me in an hour." : Leading(who, paper));
            if (step == "word")
            {
                // what the whole city has got hold of by now, as it sounds third hand
                var item = r.Rumours.Items.Where(i => i.Kind != "lie" && Telling(i, 2) != null).OrderByDescending(i => i.Id).FirstOrDefault();
                return With(item == null ? "Nothing that'd stand up. Half of it isn't even lies, it's just people being dull at each other."
                    : $"One source, and he was drunk, so it stays in my purse. {Telling(item, 2)} Any comment?");
            }
            foreach (var a in v.Asks) if (a.id == step) return With(a.answer);
            return With(x.New ? v.Hello : v.Again);
        }

        static string Leading(string who, Newspaper.Edition paper) => who switch
        {
            "nora" => paper.Real ? $"\"{paper.Headline}.\" She turns the sheet in the roller so you can read it. \"Mine. You wouldn't know anything about that, would you? No. Nobody ever does.\""
                : $"\"{paper.Headline}.\" She makes a face. \"That's what we run when nobody's shot anybody. Give me time.\"",
            "mccrae" => paper.Real ? $"\"{paper.Headline}.\" He raps the dummy with a pencil. \"Eight columns. It's an ill wind.\""
                : $"\"{paper.Headline}.\" He sighs through his nose. \"I've seen more news round a fish.\"",
            _ => paper.Real ? $"\"{paper.Headline}.\" He says it slowly, as if it might come out better. \"I should like, one evening, to have nothing to put there.\""
                : $"\"{paper.Headline}.\" He almost smiles. \"A quiet night. You've no idea how I look forward to boring people.\""
        };

        /// <summary>What one of the residents says as Danny goes by, or null.</summary>
        public static string Passing(string who, float minute)
        {
            if (!Neighbours.TryGetValue(who, out var v) || v.Passing.Length == 0) return null;
            return v.Passing[(int)(minute / 37f) % v.Passing.Length];
        }
    }
}
