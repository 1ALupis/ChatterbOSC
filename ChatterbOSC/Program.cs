using System;
using System.Linq;
using ChatterbOSC;

const string name = "ChatterbOSC";
const string version = "0.2.0";
const string author = "1ALupis";

SliderParameter chestSize = new("ChestSize", 0.75f, 0.1f, 0f, 1f, ParameterFormat.Percentage);
SliderParameter tailLength = new("TailLength", 0.3f, 0.2f, 0f, 1f, ParameterFormat.Percentage);
SliderParameter earSize = new("EarSize", 0.5f, 0.05f, 0f, 1f, ParameterFormat.Percentage);
SliderParameter wingSize = new("WingSize", 0.4f, 0.15f, 0f, 1f, ParameterFormat.Percentage);
SliderParameter muscleMass = new("MuscleMass", 0.5f, 0.1f, 0f, 1f, ParameterFormat.Percentage);
SliderParameter avatarHeight = new("AvatarHeight", 1.8f, 0.1f, 0.2f, 5.0f, ParameterFormat.Meters);
SliderParameter testNumber = new("Coins", 42f, 1f, 0f, 100f, ParameterFormat.Number);
SliderParameter testState = new("TestState", 0.5f, 1f, 0f, 1f, ParameterFormat.State);

ToggleParameter wingsToggle = new("Wings", false);

Dictionary<string, IAvatarParameter> parameters = new();

parameters.Add(chestSize.Name, chestSize);
parameters.Add(tailLength.Name, tailLength);
parameters.Add(earSize.Name, earSize);
parameters.Add(wingSize.Name, wingSize);
parameters.Add(muscleMass.Name, muscleMass);
parameters.Add(avatarHeight.Name, avatarHeight);
parameters.Add(testNumber.Name, testNumber);
parameters.Add(testState.Name, testState);
parameters.Add(wingsToggle.Name, wingsToggle);

int triggerCount = 0;

Dictionary<string, List<TriggerAction>> triggers = new()
{
    { "bigger", [ new(AvatarAction.FloatIncrease, "AvatarHeight") ] },
    { "taller", [ new(AvatarAction.FloatIncrease, "AvatarHeight") ] },
    { "smaller", [ new(AvatarAction.FloatDecrease, "AvatarHeight") ] },
    { "shorter", [ new(AvatarAction.FloatDecrease, "AvatarHeight") ] },
    { "stronger", [ new(AvatarAction.FloatIncrease, "MuscleMass") ] },
    { "muscular", [ new(AvatarAction.FloatIncrease, "MuscleMass") ] },
    { "weaker", [ new(AvatarAction.FloatDecrease, "MuscleMass") ] },
    { "skinny", [ new(AvatarAction.FloatDecrease, "MuscleMass") ] },
    { "fly", [ new(AvatarAction.BoolEnable, "Wings") ] },
    { "land", [ new(AvatarAction.BoolDisable, "Wings") ] },
    { "wings", [ new(AvatarAction.BoolToggle, "Wings") ] },
    { "normal", [ new(AvatarAction.Reset, "AvatarHeight") ] },

    { "powerful", [
        new(AvatarAction.FloatIncrease, "MuscleMass"),
        new(AvatarAction.FloatIncrease, "ChestSize"),
        new(AvatarAction.FloatIncrease, "AvatarHeight"),
        new(AvatarAction.BoolEnable, "Wings")
        ] },
    { "weak", [
        new(AvatarAction.FloatDecrease, "MuscleMass"),
        new(AvatarAction.FloatDecrease, "ChestSize"),
        new(AvatarAction.FloatDecrease, "AvatarHeight"),
        new(AvatarAction.BoolDisable, "Wings")
        ] }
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
    foreach (IAvatarParameter parameter in parameters.Values)
    {
        Console.WriteLine($"{parameter.Name}: {parameter.GetFormattedValue()}");
    }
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
                if (triggers.TryGetValue(line, out List<TriggerAction>? actions))
                {
                    ExecuteTrigger(line, actions);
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
void ExecuteTrigger(string trigger, List<TriggerAction> actions)
{
    int successfulActions = 0;
    int unsuccessfulActions = 0;

    Console.WriteLine($"Keyword detected: {trigger}");
    Console.WriteLine();

    foreach (TriggerAction action in actions)
    {
        bool executed = ExecuteAction(action);
        if (executed)
        {
            Console.WriteLine($"[OK] {action.Action} -> {action.Target}");
            successfulActions++;
        }
        else
        {
            Console.WriteLine($"[ERROR] {action.Action} -> {action.Target}");
            unsuccessfulActions++;
        }
    }

    Console.WriteLine($"Successful: {successfulActions}/{actions.Count}");
    if (unsuccessfulActions > 0) Console.WriteLine($"Unsuccessful: {unsuccessfulActions}");

    triggerCount++;

    DisplayAvatarState();
}

bool ExecuteAction(TriggerAction triggerAction)
{
    if (!parameters.TryGetValue(triggerAction.Target, out IAvatarParameter? parameter))
    {
        return false;
    }
    switch (triggerAction.Action)
    {
        case AvatarAction.FloatIncrease:
            if (parameter is SliderParameter floatUp)
            {
                floatUp.Increase();

                if (floatUp.Value >= floatUp.Max)
                {
                    Console.WriteLine($"Maximum value for {triggerAction.Target} has been reached.");
                    Console.WriteLine();
                }

                return true;
            }

            return false;

        case AvatarAction.FloatDecrease:
            if (parameter is SliderParameter floatDown)
            {
                floatDown.Decrease();

                if (floatDown.Value <= floatDown.Min)
                {
                    Console.WriteLine($"Minimum value for {triggerAction.Target} has been reached.");
                    Console.WriteLine();
                }

                return true;
            }

            return false;

        case AvatarAction.BoolToggle:
            if (parameter is ToggleParameter boolToggle)
            {
                boolToggle.Toggle();
                return true;
            }
            return false;

        case AvatarAction.BoolEnable:
            if (parameter is ToggleParameter boolOn)
            {
                boolOn.Enable();
                return true;
            }
            return false;

        case AvatarAction.BoolDisable:
            if (parameter is ToggleParameter boolOff)
            {
                boolOff.Disable();
                return true;
            }
            return false;

        case AvatarAction.Reset:
            parameter.Reset();
            return true;

        default:
            Console.WriteLine("Unknown Action");
            return false;
    }
}

void ExecuteReset()
{
    triggerCount = 0;
    foreach (IAvatarParameter parameter in parameters.Values)
    {
        parameter.Reset();
    }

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
        Console.WriteLine($"{trigger.Key}");
        foreach (TriggerAction action in trigger.Value)
        {
            Console.WriteLine($" - {action.Action} -> {action.Target}");
        }
        Console.WriteLine();
    }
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