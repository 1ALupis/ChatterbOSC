using System;
using System.Linq;

// Initialized Strings
// These values are all const since they're not being changed by the program itself
const string name = "ChatterbOSC";
const string version = "0.1.0";
const string author = "1ALupis";

// Controller Variables
// Default values can be const since they're not supposed to be changed by the program itself
float growthAmount = 0.1f;
const bool wingsDefault = false;
bool wingsEnabled = wingsDefault;
int triggerCount = 0;

const float MuscleMassDefault = 0.5f;
float MuscleMass = MuscleMassDefault;

const float AvatarHeightDefault = 1.8f;
const float AvatarHeightMin = 0.2f;
const float AvatarHeightMax = 5.0f;
float AvatarHeight = AvatarHeightDefault;

const float sliderMin = 0f;
const float sliderMax = 1f;

Dictionary<string, string> triggers = new()
{
    { "bigger", "Grow" },
    { "taller", "Grow" },
    { "smaller", "Shrink" },
    { "shorter", "Shrink" },
    { "stronger", "MuscleMore" },
    { "muscular", "MuscleMore" },
    { "weaker", "MuscleLess" },
    { "skinny", "MuscleLess" },
    { "wings", "ToggleWings" }
};

// Title Change
Console.Title = $"{name} v{version}";

// Console Startup
void DisplayStartup()
{
    Console.WriteLine("================================");
    Console.WriteLine($"          {name}");
    Console.WriteLine("================================");
    Console.WriteLine();
    Console.WriteLine($"Version: {version}");
    Console.WriteLine($"Developer: {author}");
    Console.WriteLine();
    Console.WriteLine("Initializing application...");
    Console.WriteLine("Loading configuration...");
    Console.WriteLine("Starting OSC service...");
    Console.WriteLine();
    Console.WriteLine($"{name} is ready!");
    Console.WriteLine();
}

// Avatar State Entry
void DisplayAvatarState()
{
    Console.WriteLine("--- Avatar State ---");
    Console.WriteLine($"Current Height: {AvatarHeight:F2}");
    Console.WriteLine($"Muscle Mass: {MuscleMass:P0}");
    Console.WriteLine($"Wings Enabled: {wingsEnabled}");
    Console.WriteLine($"Triggers: {triggerCount}");
    Console.WriteLine();
}

// Avatar Await Input
void AwaitTrigger()
{
    while (true)
    {
        Console.Write("Enter keyword: ");
        string? line = Console.ReadLine()?.Trim().ToLowerInvariant();

        if (line == "exit" || line == "quit" || line == "close" || line == null)
        {
            Console.WriteLine("gud nai :3");
            break;
        }

        if (line == "")
        {
            continue;
        }

        switch (line)
        {
            case "status":
            case "state":
            case "info":
                DisplayAvatarState();
                break;

            case "simulate":
            case "sim":
                SimulateTriggers();
                break;

            case "reset":
            case "restore":
                ExecuteReset();
                break;

            case "help":
            case "?":
            case "commands":
                ExecuteHelp();
                break;

            case "clear":
                Console.Clear();
                DisplayStartup();
                DisplayAvatarState();
                break;

            default:
                if (triggers.ContainsKey(line))
                {
                    string action = triggers[line];
                    ExecuteTrigger(line, action);
                }
                else
                {
                    Console.WriteLine("Not a valid keyword.");
                }
                break;
        }
    }
}

// Avatar State Keyword
void ExecuteTrigger(string trigger, string action)
{
    Console.WriteLine($"Keyword detected: {trigger}");
    Console.WriteLine();

    switch (action)
    {
        case "Grow":
            AvatarHeight = Math.Clamp(AvatarHeight + growthAmount, AvatarHeightMin, AvatarHeightMax);

            if (AvatarHeight >= AvatarHeightMax)
            {
                Console.WriteLine("Maximum height has been reached.");
                Console.WriteLine();
            }

            break;

        case "Shrink":
            AvatarHeight = Math.Clamp(AvatarHeight - growthAmount, AvatarHeightMin, AvatarHeightMax);

            if (AvatarHeight <= AvatarHeightMin)
            {
                Console.WriteLine("Minimum height has been reached.");
                Console.WriteLine();
            }

            break;

        case "MuscleMore":
            MuscleMass = Math.Clamp(MuscleMass + growthAmount, sliderMin, sliderMax);

            if (MuscleMass >= sliderMax)
            {
                Console.WriteLine("Maximum muscle mass has been reached.");
                Console.WriteLine();
            }

            break;

        case "MuscleLess":
            MuscleMass = Math.Clamp(MuscleMass - growthAmount, sliderMin, sliderMax);

            if (MuscleMass <= sliderMin)
            {
                Console.WriteLine("Minimum muscle mass has been reached.");
                Console.WriteLine();
            }

            break;

        case "ToggleWings":
            wingsEnabled = !wingsEnabled;
            break;

        default:
            Console.WriteLine("Unknown Action");
            return;
    }

    triggerCount++;

    DisplayAvatarState();
}

void ExecuteReset()
{
    triggerCount = 0;
    wingsEnabled = wingsDefault;
    AvatarHeight = AvatarHeightDefault;
    MuscleMass = MuscleMassDefault;

    DisplayAvatarState();
}

void ExecuteHelp()
{
    Console.WriteLine();
    Console.WriteLine($"--- {name} Help ---");
    Console.WriteLine();
    Console.WriteLine("Commands:");
    Console.WriteLine(" status");
    Console.WriteLine(" simulate");
    Console.WriteLine(" reset");
    Console.WriteLine(" help");
    Console.WriteLine(" exit");
    Console.WriteLine();
    Console.WriteLine("Available keywords:");
    foreach (var trigger in triggers)
    { 
        Console.WriteLine($" - {trigger.Key,-10} -> {trigger.Value}"); 
    }
    Console.WriteLine();
}

void SimulateTriggers()
{
    foreach (var trigger in triggers)
    {  
        ExecuteTrigger(trigger.Key, trigger.Value);
    }
}

DisplayStartup();
DisplayAvatarState();
AwaitTrigger();