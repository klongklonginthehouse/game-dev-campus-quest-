using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The five subject stations and their learning content. Each station draws a
/// random question from a per-subject pool and shuffles the options, so no two
/// runs present the same set.
/// </summary>
public static class ChallengeSystem
{
    public static IEnumerable<ChallengeStation> BuildStations(Transform parent)
    {
        return new[]
        {
            ChallengeStation.Create(parent, new Vector3(-20f, 0f, -7.4f),
                "Library", "MATH", MathQuestions(), new Color(0.98f, 0.76f, 0.28f)),

            ChallengeStation.Create(parent, new Vector3(20f, 0f, -7.4f),
                "Science Lab", "SCIENCE", ScienceQuestions(), new Color(0.36f, 0.84f, 0.92f)),

            ChallengeStation.Create(parent, new Vector3(-20f, 0f, 20.6f),
                "History Hall", "PHILIPPINE HISTORY", HistoryQuestions(), new Color(0.96f, 0.55f, 0.48f)),

            ChallengeStation.Create(parent, new Vector3(20f, 0f, 20.6f),
                "Computer Lab", "INFORMATION TECHNOLOGY", ComputerQuestions(), new Color(0.62f, 0.70f, 1f)),

            ChallengeStation.Create(parent, new Vector3(0f, 0f, 21f),
                "Eco Garden", "ENVIRONMENT", EnvironmentQuestions(), new Color(0.45f, 0.90f, 0.52f))
        };
    }

    private static ChallengeQuestion[] MathQuestions()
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
                "A rectangle is 8 cm long and 5 cm wide. What is its area?",
                new[] { "13 cm²", "26 cm²", "40 cm²", "45 cm²" }, 2,
                "Area of a rectangle is length times width: 8 times 5 equals 40 square centimeters."),

            new ChallengeQuestion(
                "What is the value of 3² + 4²?",
                new[] { "7", "12", "25", "49" }, 2,
                "3 squared is 9 and 4 squared is 16, so 9 plus 16 equals 25."),

            new ChallengeQuestion(
                "If a dozen eggs cost 72 pesos, how much does one egg cost?",
                new[] { "4 pesos", "5 pesos", "6 pesos", "8 pesos" }, 2,
                "A dozen is 12 eggs, and 72 divided by 12 equals 6 pesos each."),

            new ChallengeQuestion(
                "Which of these numbers is prime?",
                new[] { "9", "15", "17", "21" }, 2,
                "17 has no divisors except 1 and itself, so it is prime."),

            new ChallengeQuestion(
                "Solve for x: 2x + 6 = 14.",
                new[] { "2", "4", "8", "10" }, 1,
                "Subtract 6 to get 2x = 8, then divide by 2 to get x = 4."),

            new ChallengeQuestion(
                "A triangle has angles of 90° and 45°. What is the third angle?",
                new[] { "30°", "45°", "60°", "90°" }, 1,
                "The angles of a triangle add to 180°, so 180 minus 90 minus 45 equals 45 degrees.")
        };
    }

    private static ChallengeQuestion[] ScienceQuestions()
    {
        return new[]
        {
            new ChallengeQuestion(
                "Which gas do green plants take in from the air during photosynthesis?",
                new[] { "Oxygen", "Carbon dioxide", "Nitrogen", "Helium" }, 1,
                "Plants absorb carbon dioxide and release oxygen during photosynthesis."),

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
                "Mars appears reddish because of iron oxide, or rust, on its surface."),

            new ChallengeQuestion(
                "What is the smallest unit of an element that still has its properties?",
                new[] { "Cell", "Molecule", "Atom", "Proton" }, 2,
                "The atom is the smallest unit of an element that keeps its chemical properties."),

            new ChallengeQuestion(
                "Sound cannot travel through which of the following?",
                new[] { "Water", "Air", "Steel", "A vacuum" }, 3,
                "Sound needs a medium to travel; a vacuum has no particles to carry the waves.")
        };
    }

    private static ChallengeQuestion[] HistoryQuestions()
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
                "Who was the first President of the Philippine Republic?",
                new[] { "Manuel Quezon", "Emilio Aguinaldo", "Jose Laurel", "Sergio Osmeña" }, 1,
                "Emilio Aguinaldo became the first President of the Philippine Republic."),

            new ChallengeQuestion(
                "The EDSA People Power Revolution took place in which year?",
                new[] { "1972", "1986", "1991", "1998" }, 1,
                "The peaceful EDSA revolution happened in February 1986."),

            new ChallengeQuestion(
                "Who wrote the novel Noli Me Tangere?",
                new[] { "Jose Rizal", "Juan Luna", "Graciano Lopez Jaena", "Marcelo del Pilar" }, 0,
                "Jose Rizal wrote Noli Me Tangere, a novel that exposed abuses during Spanish rule."),

            new ChallengeQuestion(
                "Which country colonized the Philippines for nearly 333 years?",
                new[] { "Spain", "Portugal", "Japan", "United States" }, 0,
                "Spain ruled the Philippines from 1565 to 1898, about 333 years.")
        };
    }

    private static ChallengeQuestion[] ComputerQuestions()
    {
        return new[]
        {
            new ChallengeQuestion(
                "In a computer, what does CPU stand for?",
                new[] { "Central Processing Unit", "Computer Personal Unit", "Central Program Utility", "Core Processing Utility" }, 0,
                "The CPU is the Central Processing Unit: the component that executes instructions."),

            new ChallengeQuestion(
                "Which of these is an example of an operating system?",
                new[] { "Microsoft Word", "Windows", "Google Chrome", "Photoshop" }, 1,
                "Windows is an operating system; the others are application programs."),

            new ChallengeQuestion(
                "What does RAM stand for?",
                new[] { "Read Access Memory", "Random Access Memory", "Rapid Application Module", "Runtime Access Manager" }, 1,
                "RAM is Random Access Memory, used for temporary working data."),

            new ChallengeQuestion(
                "Which device is used to input text into a computer?",
                new[] { "Monitor", "Printer", "Keyboard", "Speaker" }, 2,
                "The keyboard is an input device used to type text and commands."),

            new ChallengeQuestion(
                "What does the acronym WWW stand for?",
                new[] { "World Wide Web", "Wide Web World", "Web World Wide", "World Web Wide" }, 0,
                "WWW stands for World Wide Web, the system of linked pages on the internet."),

            new ChallengeQuestion(
                "Which of these is a programming language?",
                new[] { "Python", "JPEG", "HTTP", "PNG" }, 0,
                "Python is a programming language; JPEG and PNG are image formats and HTTP is a protocol."),

            new ChallengeQuestion(
                "What is the main purpose of an antivirus program?",
                new[] { "Speed up the internet", "Detect and remove malware", "Store files permanently", "Print documents" }, 1,
                "Antivirus software detects and removes malicious programs from a computer."),

            new ChallengeQuestion(
                "Which file extension usually indicates an image file?",
                new[] { ".docx", ".png", ".exe", ".mp3" }, 1,
                ".png is an image format; .docx is a document, .exe a program, and .mp3 audio.")
        };
    }

    private static ChallengeQuestion[] EnvironmentQuestions()
    {
        return new[]
        {
            new ChallengeQuestion(
                "Which school habit reduces waste the most over a full semester?",
                new[]
                {
                    "Using single-use plastic bottles every day",
                    "Burning used paper after class",
                    "Reusing containers and sorting recyclables",
                    "Buying a new notebook for every subject"
                }, 2,
                "Reuse and proper sorting keep material in circulation and out of the bin."),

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
                "Which item should you bring to school to reduce plastic waste?",
                new[]
                {
                    "A plastic cup every day",
                    "A reusable water bottle",
                    "A new plastic straw each day",
                    "A disposable bag per class"
                }, 1,
                "A reusable water bottle replaces hundreds of single-use plastic bottles."),

            new ChallengeQuestion(
                "Planting trees helps the environment mainly by...",
                new[] { "Producing plastic", "Absorbing carbon dioxide", "Creating noise", "Blocking all sunlight" }, 1,
                "Trees absorb carbon dioxide and release oxygen, improving air quality."),

            new ChallengeQuestion(
                "Which of these should go into a compost bin?",
                new[] { "Plastic wrappers", "Fruit and vegetable scraps", "Batteries", "Glass bottles" }, 1,
                "Fruit and vegetable scraps are biodegradable and break down into compost.")
        };
    }
}
