using ChatterbOSC.Actions;
using ChatterbOSC.Configuration;
using ChatterbOSC.Parameters;
using ChatterbOSC.Profiles;
using ChatterbOSC.Runtime;
using ChatterbOSC.Services;
using ChatterbOSC.Validation;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

const string name = "ChatterbOSC";
const string version = "0.4.0";
const string author = "1ALupis";

string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
string configDirectory = Path.Combine(appData, name);
string profilesDirectory = Path.Combine(configDirectory, "Profiles");
string universalConfigPath = Path.Combine(configDirectory, "Universal.json");
string settingsPath = Path.Combine(configDirectory, "Settings.json");

JsonSerializerOptions jsonOptions = new()
{
    WriteIndented = true,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
};

jsonOptions.Converters.Add(new JsonStringEnumConverter());
JsonStorageService storage = new(configDirectory, jsonOptions);
ProfileService profiles = new(storage, profilesDirectory, universalConfigPath);
AvatarRuntime runtime = new();

AppSettings? loadedSettings = LoadOrCreateSettings();
bool canSaveSettings = loadedSettings != null;
AppSettings settings = loadedSettings ?? new AppSettings();

// Title Change
Console.Title = $"{name} v{version}";

// Console Startup
void DisplayHeader()
{
    Console.WriteLine("================================");
    Console.WriteLine($"          {name}");
    Console.WriteLine("================================");
    Console.WriteLine();
    Console.WriteLine($"Version: {version}");
    Console.WriteLine($"Developer: {author}");
    Console.WriteLine();
}

void DisplayStartup()
{
    Console.WriteLine("Initializing application...");
    Console.WriteLine("Loading configuration...");
    Console.WriteLine();
}

void ListProfiles()
{
    var result = profiles.GetProfiles();

    if (!result.Success)
    {
        Console.WriteLine("Unable to list profiles:");
        Console.WriteLine(result.Error);
        return;
    }

    if (result.Profiles.Count == 0)
    {
        Console.WriteLine("No profiles found.");
        return;
    }

    Console.WriteLine("--- Available Profiles ---");
    foreach (var profile in result.Profiles)
    {
        Console.WriteLine($" - {profile}");
    }

    Console.WriteLine($"Profiles found: {result.Profiles.Count}");
}

bool RestoreLastProfile()
{
    if (!settings.RestoreLastProfile) return false;
    if (string.IsNullOrWhiteSpace(settings.LastProfile)) return false;

    return LoadAndApplyConfig(settings.LastProfile);
}

bool ApplyUniversalConfig()
{
    var config = profiles.LoadOrCreateUniversalConfig();
    if (!config.Success || config.Data == null)
    {
        Console.WriteLine(config.Error);
        return false;
    }

    return ApplyConfig(config.Data);
}

AppSettings? LoadOrCreateSettings()
{
    if (File.Exists(settingsPath))
    {
        var (success, data, loadError) = storage.LoadJson<AppSettings>(settingsPath);
        if (!success)
        {
            Console.WriteLine(loadError);
            return null;
        }

        return data;
    }

    AppSettings settings = new();
    var (saved, error) = storage.SaveJson(settings, settingsPath);
    if (!saved)
    {
        Console.WriteLine($"Unable to save application settings");
        Console.WriteLine(error);
        return null;
    }

    return settings;
}

bool LoadAndApplyConfig(string profileName)
{
    var (success, config, loadError) = profiles.LoadProfile(profileName);
    if (!success || config == null)
    {
        Console.WriteLine(loadError);
        return false;
    }

    if (!config.InheritUniversal) return ApplyConfig(config);

    var universalConfig = profiles.LoadOrCreateUniversalConfig();

    if (!universalConfig.Success || universalConfig.Data == null)
    {
        Console.WriteLine(universalConfig.Error);
        return false;
    }

    return ApplyMergedConfig(universalConfig.Data, config);
}

bool ApplyMergedConfig(AvatarConfig universalConfig, AvatarConfig avatarConfig)
{
    List<ValidationMessage> messages = new();

    messages.AddRange(ConfigValidator.ValidateAvatarConfig(universalConfig, false));
    messages.AddRange(ConfigValidator.ValidateAvatarConfig(avatarConfig, false));

    DisplayValidationResults(messages);

    if (!ConfigValidator.IsConfigValid(messages)) return false;

    var mergedConfig = ProfileService.MergeConfigs(universalConfig, avatarConfig);
    return ApplyConfig(mergedConfig);
}

bool ApplyConfig(AvatarConfig config)
{
    var messages = ConfigValidator.ValidateAvatarConfig(config);
    DisplayValidationResults(messages);
    if (!ConfigValidator.IsConfigValid(messages)) return false;

    runtime.ApplyConfig(config);

    return true;
}

void DisplayValidationSection(string heading, IReadOnlyList<ValidationMessage> messages)
{
    if (messages.Count == 0)
    {
        return;
    }

    Console.WriteLine($"--- {heading} ---");
    foreach (ValidationMessage message in messages)
    {
        Console.WriteLine(message.Message);
    }
    Console.WriteLine();
}

void DisplayValidationResults(IReadOnlyList<ValidationMessage> messages)
{
    var errors = messages.Where(message => message.Severity == ValidationSeverity.Error).ToList();
    var warnings = messages.Where(message => message.Severity == ValidationSeverity.Warning).ToList();
    var infos = messages.Where(message => message.Severity == ValidationSeverity.Info).ToList();

    DisplayValidationSection("Errors", errors);
    DisplayValidationSection("Warnings", warnings);
    DisplayValidationSection("Information", infos);

    Console.WriteLine($"Total messages: {messages.Count}");
    Console.WriteLine($"Errors: {errors.Count}");
    Console.WriteLine($"Warnings: {warnings.Count}");
    Console.WriteLine($"Information: {infos.Count}");

    if (errors.Count > 0)
    {
        Console.WriteLine("Configuration contains errors.");
    }
    else if (warnings.Count > 0)
    {
        Console.WriteLine("Configuration is valid with warnings.");
    }
    else
    {
        Console.WriteLine("Configuration is valid.");
    }
}

// Avatar State Entry
void DisplayAvatarState()
{
    Console.WriteLine("--- Avatar State ---");
    foreach (IAvatarParameter parameter in runtime.Parameters.Values)
    {
        Console.WriteLine($"{parameter.Name}: {parameter.GetFormattedValue()}");
    }
    Console.WriteLine($"Triggers: {runtime.TriggerCount}");
    Console.WriteLine();
}

// Avatar Await Input
void AwaitTrigger()
{
    while (true)
    {
        Console.Write("Enter keyword: ");
        string? input = Console.ReadLine()?.Trim();

        if (input == null)
        {
            Console.WriteLine("why would you do that, night");
            break;
        }

        if (input == "")
        {
            continue;
        }

        string[] parts = input.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
        string command = parts[0].ToLowerInvariant();
        string? argument = parts.Length == 2 ? parts[1] : null;

        switch (command)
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
                DisplayHeader();
                DisplayAvatarState();
                break;

            case "createprofile":
            case "createempty":
                if (string.IsNullOrWhiteSpace(argument))
                {
                    Console.WriteLine($"Usage: {command} <profile name>");
                    break;
                }

                bool inheritUniversal = command == "createprofile";
                var createResult = profiles.CreateProfile(argument, inheritUniversal);

                if (createResult.Success)
                {
                    Console.WriteLine($"Profile {argument} created successfully, use loadprofile {argument} to use it.");
                }
                else
                {
                    Console.WriteLine(createResult.Error);
                }
                break;

            case "loadprofile":
                if (string.IsNullOrWhiteSpace(argument))
                {
                    Console.WriteLine("Usage: loadprofile <profile name>");
                    break;
                }

                if (LoadAndApplyConfig(argument))
                {
                    settings.LastProfile = argument;
                    if (canSaveSettings)
                    {
                        var (saved, error) = storage.SaveJson(settings, settingsPath);
                        if (!saved)
                        {
                            Console.WriteLine("Unable to save file");
                            Console.WriteLine(error);
                        }
                    }

                    Console.WriteLine("Profile loaded successfully.");
                    DisplayAvatarState();
                }
                else
                {
                    Console.WriteLine("Failed to load profile.");
                }

                break;

            case "duplicateprofile":
                if (string.IsNullOrWhiteSpace(argument))
                {
                    Console.WriteLine("Usage: duplicateprofile \"source\" \"destination\"");
                    break;
                }

                string regex = "^\"([^\"]+)\"\\s+\"([^\"]+)\"$";

                var match = Regex.Match(argument, regex);

                if (!match.Success)
                {
                    Console.WriteLine("Usage: duplicateprofile \"source\" \"destination\"");
                    break;
                }

                var source = match.Groups[1].Value;
                var destination = match.Groups[2].Value;
                var duplicateResult = profiles.DuplicateProfile(source, destination);

                if (duplicateResult.Success)
                {
                    Console.WriteLine($"Profile {destination} created successfully, use loadprofile {destination} to use it.");
                }
                else
                {
                    Console.WriteLine(duplicateResult.Error);
                }

                break;

            case "list":
                ListProfiles();
                break;

            case "exit":
            case "quit":
            case "close":
                Console.WriteLine("gud nai :3");
                return;

            default:
                if (runtime.Triggers.TryGetValue(input, out IReadOnlyList<TriggerAction>? actions))
                {
                    ExecuteTrigger(input, actions);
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
void ExecuteTrigger(string trigger, IReadOnlyList<TriggerAction> actions)
{
    int successfulActions = 0;
    int skippedActions = 0;
    int failedActions = 0;

    Console.WriteLine($"Keyword detected: {trigger}");
    Console.WriteLine();

    var results = runtime.ExecuteTrigger(actions);

    foreach (var (rAction, rResult) in results)
    {
        switch (rResult)
        {
            case ActionResult.Success:
                Console.WriteLine($"[OK] {rAction.Action} -> {rAction.Target}");
                successfulActions++;
                break;

            case ActionResult.Skipped:
                Console.WriteLine($"[SKIPPED] {rAction.Action} -> {rAction.Target}");
                skippedActions++;
                break;

            case ActionResult.Failed:
                Console.WriteLine($"[ERROR] {rAction.Action} -> {rAction.Target}");
                failedActions++;
                break;
        } 
    }

    Console.WriteLine($"Successful: {successfulActions}/{actions.Count}");
    if (skippedActions > 0) Console.WriteLine($"Skipped: {skippedActions}");
    if (failedActions > 0) Console.WriteLine($"Unsuccessful: {failedActions}");

    DisplayAvatarState();
}

void ExecuteReset()
{
    runtime.Reset();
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
    Console.WriteLine(" list");
    Console.WriteLine(" loadprofile <profile name>");
    Console.WriteLine(" createprofile <profile name>");
    Console.WriteLine(" createempty <profile name>");
    Console.WriteLine(" duplicateprofile \"source\" \"destination\"");
    Console.WriteLine(" help");
    Console.WriteLine(" exit");
    Console.WriteLine();
    Console.WriteLine("Available keywords:");
    foreach (var trigger in runtime.Triggers)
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
    foreach (var trigger in runtime.Triggers)
    {
        ExecuteTrigger(trigger.Key, trigger.Value);
    }
}

DisplayHeader();
DisplayStartup();

if (!RestoreLastProfile() && !ApplyUniversalConfig())
{
    Console.WriteLine("Failed to initialize configuration.");
    return;
}

Console.WriteLine($"{name} is ready!");
Console.WriteLine();

DisplayAvatarState();
AwaitTrigger();