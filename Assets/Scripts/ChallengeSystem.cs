using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The five subject stations and their learning content. Every subject carries
/// three question tiers — easy, medium and hard — and the station swaps its pool
/// when the player picks a difficulty on the main menu. Each station draws a
/// random question from its pool and shuffles the options, so no two runs of the
/// same difficulty present the same set.
/// </summary>
public static class ChallengeSystem
{
    public static IEnumerable<ChallengeStation> BuildStations(Transform parent)
    {
        return new[]
        {
            ChallengeStation.Create(parent, new Vector3(-20f, 0f, -7.4f),
                "Library", "MATH", MathMedium(), new Color(0.98f, 0.76f, 0.28f)),

            ChallengeStation.Create(parent, new Vector3(20f, 0f, -7.4f),
                "Science Lab", "SCIENCE", ScienceMedium(), new Color(0.36f, 0.84f, 0.92f)),

            ChallengeStation.Create(parent, new Vector3(-20f, 0f, 20.6f),
                "History Hall", "PHILIPPINE HISTORY", HistoryMedium(), new Color(0.96f, 0.55f, 0.48f)),

            ChallengeStation.Create(parent, new Vector3(20f, 0f, 20.6f),
                "Computer Lab", "INFORMATION TECHNOLOGY", ComputerMedium(), new Color(0.62f, 0.70f, 1f)),

            ChallengeStation.Create(parent, new Vector3(0f, 0f, 21f),
                "Eco Garden", "ENVIRONMENT", EnvironmentMedium(), new Color(0.45f, 0.90f, 0.52f))
        };
    }

    /// <summary>
    /// The pool a station should be drawing from at the chosen difficulty. Keyed
    /// by the station's title, because that is the name printed on the building.
    /// </summary>
    public static ChallengeQuestion[] PoolFor(string stationTitle, QuestDifficulty difficulty)
    {
        switch (stationTitle)
        {
            case "Library":
                return difficulty == QuestDifficulty.Easy ? MathEasy()
                    : difficulty == QuestDifficulty.Hard ? MathHard() : MathMedium();
            case "Science Lab":
                return difficulty == QuestDifficulty.Easy ? ScienceEasy()
                    : difficulty == QuestDifficulty.Hard ? ScienceHard() : ScienceMedium();
            case "History Hall":
                return difficulty == QuestDifficulty.Easy ? HistoryEasy()
                    : difficulty == QuestDifficulty.Hard ? HistoryHard() : HistoryMedium();
            case "Computer Lab":
                return difficulty == QuestDifficulty.Easy ? ComputerEasy()
                    : difficulty == QuestDifficulty.Hard ? ComputerHard() : ComputerMedium();
            case "Eco Garden":
                return difficulty == QuestDifficulty.Easy ? EnvironmentEasy()
                    : difficulty == QuestDifficulty.Hard ? EnvironmentHard() : EnvironmentMedium();
            default:
                return MathMedium();
        }
    }

    // ------------------------------------------------------------------
    // Math
    // ------------------------------------------------------------------

    private static ChallengeQuestion[] MathEasy()
    {
        return new[]
        {
            new ChallengeQuestion(
                "What is 7 + 8?",
                new[] { "13", "14", "15", "16" }, 2,
                "7 plus 8 equals 15."),

            new ChallengeQuestion(
                "How many sides does a triangle have?",
                new[] { "3", "4", "5", "6" }, 0,
                "A triangle is a three-sided shape."),

            new ChallengeQuestion(
                "What is 10 × 10?",
                new[] { "20", "50", "100", "1000" }, 2,
                "Ten groups of ten make one hundred."),

            new ChallengeQuestion(
                "What is half of 60?",
                new[] { "20", "25", "30", "40" }, 2,
                "Sixty split into two equal parts is 30."),

            new ChallengeQuestion(
                "Which of these numbers is even?",
                new[] { "3", "4", "7", "9" }, 1,
                "4 divides by 2 with nothing left over, so it is even.")
        };
    }

    private static ChallengeQuestion[] MathMedium()
    {
        return new[]
        {
            new ChallengeQuestion(
                "A learner scores 18 out of 20 items on a practice quiz. What is the score as a percentage?",
                new[] { "80%", "85%", "90%", "95%" }, 2,
                "18 divided by 20 equals 0.90, so the score is 90 percent."),

            new ChallengeQuestion(
                "What is 25% of 80?",
                new[] { "15", "20", "25", "40" }, 1,
                "25% is one quarter, and one quarter of 80 is 20."),

            new ChallengeQuestion(
                "Solve for x: 2x + 6 = 14.",
                new[] { "2", "4", "8", "10" }, 1,
                "Subtract 6 to get 2x = 8, then divide by 2 to get x = 4."),

            new ChallengeQuestion(
                "A triangle has angles of 90° and 45°. What is the third angle?",
                new[] { "30°", "45°", "60°", "90°" }, 1,
                "The angles of a triangle add to 180°, so 180 minus 90 minus 45 equals 45 degrees."),

            new ChallengeQuestion(
                "Which of these numbers is prime?",
                new[] { "9", "15", "17", "21" }, 2,
                "17 has no divisors except 1 and itself, so it is prime.")
        };
    }

    private static ChallengeQuestion[] MathHard()
    {
        return new[]
        {
            new ChallengeQuestion(
                "A 500-peso shirt is discounted 20%, then the sale price gets another 10% off. What do you pay?",
                new[] { "340 pesos", "350 pesos", "360 pesos", "380 pesos" }, 2,
                "500 less 20% is 400, and 400 less 10% is 360 pesos. The discounts stack, they do not add."),

            new ChallengeQuestion(
                "Solve for x: 3(x − 4) = 21.",
                new[] { "7", "9", "11", "13" }, 2,
                "Divide by 3 to get x minus 4 equals 7, so x is 11."),

            new ChallengeQuestion(
                "A triangle has a base of 12 cm and a height of 9 cm. What is its area?",
                new[] { "36 cm²", "54 cm²", "63 cm²", "108 cm²" }, 1,
                "Area is half base times height: 12 times 9 is 108, halved is 54 square centimeters."),

            new ChallengeQuestion(
                "Five workers finish a job in 12 days. At the same rate, how long do fifteen workers take?",
                new[] { "3 days", "4 days", "6 days", "8 days" }, 1,
                "Triple the workers means a third of the time: 12 divided by 3 is 4 days."),

            new ChallengeQuestion(
                "What is the sum of the interior angles of a pentagon?",
                new[] { "360°", "450°", "540°", "720°" }, 2,
                "An n-sided polygon sums to (n − 2) × 180°, so three times 180 is 540 degrees.")
        };
    }

    // ------------------------------------------------------------------
    // Science
    // ------------------------------------------------------------------

    private static ChallengeQuestion[] ScienceEasy()
    {
        return new[]
        {
            new ChallengeQuestion(
                "Which of these animals lays eggs?",
                new[] { "Dog", "Chicken", "Cat", "Cow" }, 1,
                "Chickens are birds, and birds lay eggs. The others are mammals."),

            new ChallengeQuestion(
                "At what temperature does water freeze?",
                new[] { "0°C", "10°C", "50°C", "100°C" }, 0,
                "Pure water freezes at 0 degrees Celsius and boils at 100."),

            new ChallengeQuestion(
                "Which of these is a natural source of light?",
                new[] { "Moon", "Rock", "Sun", "Shadow" }, 2,
                "The Sun produces its own light. The Moon only reflects sunlight."),

            new ChallengeQuestion(
                "Which gas do humans need to breathe in to survive?",
                new[] { "Carbon dioxide", "Oxygen", "Nitrogen", "Smoke" }, 1,
                "The body uses oxygen to release energy from food."),

            new ChallengeQuestion(
                "How many legs does an insect have?",
                new[] { "4", "6", "8", "10" }, 1,
                "Insects have six legs. Spiders have eight, which is why they are not insects.")
        };
    }

    private static ChallengeQuestion[] ScienceMedium()
    {
        return new[]
        {
            new ChallengeQuestion(
                "What is the chemical symbol for water?",
                new[] { "CO₂", "H₂O", "O₂", "NaCl" }, 1,
                "Water is made of two hydrogen atoms and one oxygen atom: H₂O."),

            new ChallengeQuestion(
                "Which force keeps the planets in orbit around the Sun?",
                new[] { "Magnetism", "Gravity", "Friction", "Electricity" }, 1,
                "Gravity pulls the planets toward the Sun and holds them in orbit."),

            new ChallengeQuestion(
                "Which organ pumps blood around the human body?",
                new[] { "Lungs", "Heart", "Liver", "Brain" }, 1,
                "The heart is a muscle that pumps blood through the body."),

            new ChallengeQuestion(
                "What is the process called when a liquid changes into a gas?",
                new[] { "Condensation", "Evaporation", "Freezing", "Melting" }, 1,
                "Evaporation changes a liquid into a gas, such as water turning into vapor."),

            new ChallengeQuestion(
                "Which planet is known as the Red Planet?",
                new[] { "Venus", "Mars", "Jupiter", "Mercury" }, 1,
                "Mars appears reddish because of iron oxide, or rust, on its surface.")
        };
    }

    private static ChallengeQuestion[] ScienceHard()
    {
        return new[]
        {
            new ChallengeQuestion(
                "Which cell structure is called the powerhouse of the cell?",
                new[] { "Nucleus", "Ribosome", "Mitochondrion", "Vacuole" }, 2,
                "Mitochondria produce most of the cell's ATP, the energy currency of the cell."),

            new ChallengeQuestion(
                "At 25°C, what is the pH of a neutral solution?",
                new[] { "0", "7", "10", "14" }, 1,
                "A neutral solution sits at pH 7; below that is acidic and above is basic."),

            new ChallengeQuestion(
                "Newton's second law says force equals...",
                new[] { "mass × velocity", "mass × acceleration", "mass ÷ acceleration", "weight × time" }, 1,
                "F = ma: the force on an object equals its mass times its acceleration."),

            new ChallengeQuestion(
                "Which blood vessel carries blood away from the heart?",
                new[] { "Vein", "Artery", "Capillary", "Ventricle" }, 1,
                "Arteries carry blood away from the heart; veins bring it back."),

            new ChallengeQuestion(
                "Which gas is most abundant in Earth's atmosphere?",
                new[] { "Oxygen", "Nitrogen", "Carbon dioxide", "Argon" }, 1,
                "Nitrogen makes up about 78 percent of the air; oxygen is about 21 percent.")
        };
    }

    // ------------------------------------------------------------------
    // Philippine History
    // ------------------------------------------------------------------

    private static ChallengeQuestion[] HistoryEasy()
    {
        return new[]
        {
            new ChallengeQuestion(
                "What is the capital city of the Philippines?",
                new[] { "Cebu", "Manila", "Davao", "Baguio" }, 1,
                "Manila is the capital of the Philippines."),

            new ChallengeQuestion(
                "Whose face appears on the Philippine one-peso coin?",
                new[] { "Andres Bonifacio", "Jose Rizal", "Emilio Aguinaldo", "Apolinario Mabini" }, 1,
                "The one-peso coin carries the portrait of Jose Rizal."),

            new ChallengeQuestion(
                "In the Philippine flag, the blue band stands for...",
                new[] { "War", "Peace", "Blood shed", "Wealth" }, 1,
                "Blue stands for peace, red for war and courage, and white for purity."),

            new ChallengeQuestion(
                "What is the national language of the Philippines?",
                new[] { "English", "Spanish", "Filipino", "Cebuano" }, 2,
                "Filipino is the national language, based on Tagalog."),

            new ChallengeQuestion(
                "On which continent is the Philippines located?",
                new[] { "Africa", "Asia", "Europe", "Australia" }, 1,
                "The Philippines is an archipelago in Southeast Asia.")
        };
    }

    private static ChallengeQuestion[] HistoryMedium()
    {
        return new[]
        {
            new ChallengeQuestion(
                "Who composed the original melody of the Philippine national anthem, Lupang Hinirang?",
                new[] { "Jose Palma", "Julian Felipe", "Andres Bonifacio", "Juan Luna" }, 1,
                "Julian Felipe composed the melody in 1898; Jose Palma later wrote the lyrics."),

            new ChallengeQuestion(
                "In what year was Philippine independence declared in Kawit, Cavite?",
                new[] { "1896", "1898", "1901", "1946" }, 1,
                "Independence was declared on June 12, 1898."),

            new ChallengeQuestion(
                "Who is regarded as the national hero of the Philippines?",
                new[] { "Andres Bonifacio", "Jose Rizal", "Emilio Aguinaldo", "Lapu-Lapu" }, 1,
                "Jose Rizal is honored as the national hero for his writings and sacrifice."),

            new ChallengeQuestion(
                "What was the name of the secret society founded by Andres Bonifacio in 1892?",
                new[] { "Katipunan", "La Liga Filipina", "Propaganda Movement", "Hukbalahap" }, 0,
                "Bonifacio founded the Katipunan to fight for independence from Spain."),

            new ChallengeQuestion(
                "The EDSA People Power Revolution took place in which year?",
                new[] { "1972", "1986", "1991", "1998" }, 1,
                "The peaceful EDSA revolution happened in February 1986.")
        };
    }

    private static ChallengeQuestion[] HistoryHard()
    {
        return new[]
        {
            new ChallengeQuestion(
                "The Pact of Biak-na-Bato was signed in which year?",
                new[] { "1896", "1897", "1898", "1900" }, 1,
                "Aguinaldo and the Spanish authorities signed the pact in December 1897."),

            new ChallengeQuestion(
                "Who was the first woman to become President of the Philippines?",
                new[] { "Gloria Macapagal Arroyo", "Corazon Aquino", "Imelda Marcos", "Leticia Ramos-Shahani" }, 1,
                "Corazon Aquino took office in 1986 after the EDSA revolution."),

            new ChallengeQuestion(
                "The Tydings-McDuffie Act of 1934 promised independence after how many years?",
                new[] { "5", "10", "12", "20" }, 1,
                "It set a ten-year transition under the Commonwealth."),

            new ChallengeQuestion(
                "Diego and Gabriela Silang led a revolt in which region?",
                new[] { "Ilocos", "Cavite", "Batangas", "Bohol" }, 0,
                "The Silangs led the Ilocos revolt in the 1760s, after Gabriela took over when Diego was killed."),

            new ChallengeQuestion(
                "Where was the first Mass in the Philippines traditionally said in 1521?",
                new[] { "Cebu", "Limasawa", "Manila", "Bohol" }, 1,
                "It is traditionally placed on Limasawa on March 31, 1521; the Cebu claim is still debated.")
        };
    }

    // ------------------------------------------------------------------
    // Information Technology
    // ------------------------------------------------------------------

    private static ChallengeQuestion[] ComputerEasy()
    {
        return new[]
        {
            new ChallengeQuestion(
                "Which device shows the output of a computer on a screen?",
                new[] { "Mouse", "Monitor", "Keyboard", "Microphone" }, 1,
                "The monitor displays what the computer is doing."),

            new ChallengeQuestion(
                "Which of these is an input device?",
                new[] { "Monitor", "Mouse", "Printer", "Speaker" }, 1,
                "A mouse sends commands to the computer. Monitors, printers and speakers produce output."),

            new ChallengeQuestion(
                "Which part stores your files even after the computer is turned off?",
                new[] { "RAM", "Hard drive", "CPU", "Monitor" }, 1,
                "A hard drive or SSD keeps data when the power is off; RAM is cleared on shutdown."),

            new ChallengeQuestion(
                "Which of these is a web browser?",
                new[] { "Windows", "Google Chrome", "Microsoft Word", "Excel" }, 1,
                "Chrome opens web pages. Windows is an operating system and the others are applications."),

            new ChallengeQuestion(
                "What does PC stand for?",
                new[] { "Personal Computer", "Public Computer", "Program Code", "Private Cable" }, 0,
                "PC stands for Personal Computer.")
        };
    }

    private static ChallengeQuestion[] ComputerMedium()
    {
        return new[]
        {
            new ChallengeQuestion(
                "In a computer, what does CPU stand for?",
                new[] { "Central Processing Unit", "Computer Personal Unit", "Central Program Utility", "Core Processing Utility" }, 0,
                "The CPU is the Central Processing Unit: the component that executes instructions."),

            new ChallengeQuestion(
                "What does RAM stand for?",
                new[] { "Read Access Memory", "Random Access Memory", "Rapid Application Module", "Runtime Access Manager" }, 1,
                "RAM is Random Access Memory, used for temporary working data."),

            new ChallengeQuestion(
                "Which file extension usually indicates an image file?",
                new[] { ".docx", ".png", ".exe", ".mp3" }, 1,
                ".png is an image format; .docx is a document, .exe a program, and .mp3 audio."),

            new ChallengeQuestion(
                "Which of these is a programming language?",
                new[] { "Python", "JPEG", "HTTP", "PNG" }, 0,
                "Python is a programming language; JPEG and PNG are image formats and HTTP is a protocol."),

            new ChallengeQuestion(
                "What is the main purpose of an antivirus program?",
                new[] { "Speed up the internet", "Detect and remove malware", "Store files permanently", "Print documents" }, 1,
                "Antivirus software detects and removes malicious programs from a computer.")
        };
    }

    private static ChallengeQuestion[] ComputerHard()
    {
        return new[]
        {
            new ChallengeQuestion(
                "What does DNS do on a network?",
                new[] { "Stores files", "Translates domain names into IP addresses", "Encrypts traffic", "Compresses images" }, 1,
                "DNS resolves a name like snsu.edu.ph into the numeric address the network routes to."),

            new ChallengeQuestion(
                "Which sorting algorithm runs in O(n log n) on average?",
                new[] { "Bubble sort", "Merge sort", "Insertion sort", "Selection sort" }, 1,
                "Merge sort splits and merges, giving n log n. The other three are quadratic on average."),

            new ChallengeQuestion(
                "What is the decimal value of the binary number 1011?",
                new[] { "9", "10", "11", "13" }, 2,
                "8 + 2 + 1 equals 11."),

            new ChallengeQuestion(
                "What does HTTPS add over HTTP?",
                new[] { "Faster downloads", "Encryption through TLS", "Larger packets", "Offline caching" }, 1,
                "HTTPS wraps HTTP in TLS, so traffic is encrypted and the server can be authenticated."),

            new ChallengeQuestion(
                "Which OSI layer routes packets between different networks?",
                new[] { "Data link", "Network", "Transport", "Session" }, 1,
                "Layer 3, the network layer, is where IP routing happens.")
        };
    }

    // ------------------------------------------------------------------
    // Environment
    // ------------------------------------------------------------------

    private static ChallengeQuestion[] EnvironmentEasy()
    {
        return new[]
        {
            new ChallengeQuestion(
                "Which of these belongs in the recycling bin?",
                new[] { "Banana peel", "Plastic bottle", "Food scraps", "Leaves" }, 1,
                "A plastic bottle can be reprocessed. Food scraps and leaves belong in compost."),

            new ChallengeQuestion(
                "What do plants need from the Sun?",
                new[] { "Salt", "Light", "Plastic", "Noise" }, 1,
                "Plants use sunlight to make food through photosynthesis."),

            new ChallengeQuestion(
                "Which bag is kinder to the environment?",
                new[] { "A plastic bag per trip", "A reusable bag", "Burning the packaging", "Littering by the gate" }, 1,
                "One reusable bag replaces hundreds of single-use bags over a semester."),

            new ChallengeQuestion(
                "Which gas do trees release when they make food?",
                new[] { "Oxygen", "Smoke", "Carbon dust", "Helium" }, 0,
                "Trees take in carbon dioxide and release oxygen."),

            new ChallengeQuestion(
                "What is the right way to deal with your trash at school?",
                new[] { "Throw it on the ground", "Burn it in the yard", "Put it in the proper bin", "Leave it in the classroom" }, 2,
                "Sort it into the proper bin so it can be recycled, composted or disposed of safely.")
        };
    }

    private static ChallengeQuestion[] EnvironmentMedium()
    {
        return new[]
        {
            new ChallengeQuestion(
                "What do the 3R's of waste management stand for?",
                new[]
                {
                    "Reduce, Reuse, Recycle",
                    "Rebuild, Repair, Replace",
                    "Recycle, Refuse, Rot",
                    "Remove, Reduce, Restore"
                }, 0,
                "The 3R's are Reduce, Reuse, and Recycle, in that order of priority."),

            new ChallengeQuestion(
                "Which energy source is renewable?",
                new[] { "Coal", "Solar power", "Natural gas", "Diesel" }, 1,
                "Solar power is renewable because the Sun keeps supplying energy."),

            new ChallengeQuestion(
                "Which action best conserves water at school?",
                new[]
                {
                    "Leaving taps running while washing",
                    "Turning off taps when not in use",
                    "Washing hands for longer each time",
                    "Hosing the yard every day"
                }, 1,
                "Turning off taps when not in use saves the most water with the least effort."),

            new ChallengeQuestion(
                "What is the main cause of global warming?",
                new[] { "Volcanic eruptions", "Greenhouse gas emissions", "Ocean tides", "Earthquakes" }, 1,
                "Greenhouse gas emissions from human activity trap heat in the atmosphere."),

            new ChallengeQuestion(
                "Planting trees helps the environment mainly by...",
                new[] { "Producing plastic", "Absorbing carbon dioxide", "Creating noise", "Blocking all sunlight" }, 1,
                "Trees absorb carbon dioxide and release oxygen, improving air quality.")
        };
    }

    private static ChallengeQuestion[] EnvironmentHard()
    {
        return new[]
        {
            new ChallengeQuestion(
                "Which greenhouse gas is released when organic waste rots in a landfill?",
                new[] { "Methane", "Oxygen", "Nitrogen", "Helium" }, 0,
                "Food waste buried without air produces methane, which traps far more heat than carbon dioxide."),

            new ChallengeQuestion(
                "What does a carbon footprint measure?",
                new[]
                {
                    "The size of a forest",
                    "Total greenhouse gases released by an activity",
                    "The weight of plastic used",
                    "The amount of water consumed"
                }, 1,
                "It is the total greenhouse gas a person, product or event puts into the atmosphere."),

            new ChallengeQuestion(
                "Which practice best prevents soil erosion on a slope?",
                new[] { "Burning the grass", "Terracing the land", "Overgrazing", "Clear-cutting the trees" }, 1,
                "Terraces slow runoff and hold soil in place. The other three strip the cover that holds it."),

            new ChallengeQuestion(
                "What is the main cause of ocean acidification?",
                new[] { "Plastic waste", "Carbon dioxide dissolving into seawater", "Oil spills", "Sunlight" }, 1,
                "Seawater absorbs carbon dioxide, and the resulting carbonic acid lowers ocean pH."),

            new ChallengeQuestion(
                "Which of these is a non-renewable resource?",
                new[] { "Wind", "Solar", "Natural gas", "Geothermal" }, 2,
                "Natural gas took millions of years to form and is used far faster than it is replaced.")
        };
    }
}
