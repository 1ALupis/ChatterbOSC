using ChatterbOSC;
using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

const string name = "ChatterbOSC";
const string version = "0.3.0";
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

AppSettings? loadedSettings = LoadOrCreateSettings();
bool canSaveSettings = loadedSettings != null;
AppSettings settings = loadedSettings ?? new AppSettings();

Dictionary<string, IAvatarParameter> parameters = new(StringComparer.Ordinal);

Dictionary<string, List<TriggerAction>> triggers = new(StringComparer.OrdinalIgnoreCase);

int triggerCount = 0;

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

bool SaveJson<T>(T data, string filePath)
{
    try
    {
        string fullPath = Path.GetFullPath(filePath, configDirectory);
        string? directory = Path.GetDirectoryName(fullPath);

        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        string configJson = JsonSerializer.Serialize(data, jsonOptions);

        File.WriteAllText(fullPath, configJson);
        Console.WriteLine("Settings saved successfully");
        Console.WriteLine(fullPath);
    }
    catch (Exception err) when (
        err is IOException or UnauthorizedAccessException)
    {
        Console.WriteLine("Unable to save file");
        Console.WriteLine(err.Message);
        return false;
    }

    return true;
}

void ListProfiles()
{
    try
    {
        Directory.CreateDirectory(profilesDirectory);

        string[] files = Directory.GetFiles(profilesDirectory, "*.json");

        if (files.Length == 0)
        {
            Console.WriteLine("No profiles found.");
            return;
        }

        Console.WriteLine("--- Available Profiles ---");

        foreach (var file in files.OrderBy(file => Path.GetFileNameWithoutExtension(file), StringComparer.OrdinalIgnoreCase))
        {
            Console.WriteLine($" - {Path.GetFileNameWithoutExtension(file)}");
        }

        Console.WriteLine($"Profiles found: {files.Length}");
    }
    catch (Exception err) when (
        err is IOException or UnauthorizedAccessException)
    {
        Console.WriteLine("Unable to list profiles:");
        Console.WriteLine(err.Message);
    }
}

bool IsValidProfileName(string name)
{
    if (string.IsNullOrWhiteSpace(name) ||
        name is "." or ".." ||
        name.Contains('/') ||
        name.Contains('\\'))
    {
        return false;
    }

    if (name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
    {
        return false;
    }

    return true;
}

bool RestoreLastProfile()
{
    if (!settings.RestoreLastProfile) return false;
    if (string.IsNullOrWhiteSpace(settings.LastProfile)) return false;
    if (!IsValidProfileName(settings.LastProfile)) return false;

    return LoadAndApplyConfig(Path.Combine(profilesDirectory, $"{settings.LastProfile}.json"));
}

bool ApplyUniversalConfig()
{
    var config = LoadOrCreateUniversalConfig();
    if (config == null) return false;

    return ApplyConfig(config);
}

T? LoadJson<T>(string filePath) where T : class
{
    try
    {
        string fullPath = Path.GetFullPath(filePath, configDirectory);
        string configJson = File.ReadAllText(fullPath);

        if (string.IsNullOrWhiteSpace(configJson))
        {
            Console.WriteLine("Settings file is empty");
            return null;
        }

        T? data = JsonSerializer.Deserialize<T>(configJson, jsonOptions);

        if (data == null)
        {
            Console.WriteLine("Settings file contains null");
            return null;
        }

        return data;
    }
    catch (Exception err) when (
        err is IOException or UnauthorizedAccessException)
    {
        Console.WriteLine("Unable to load file");
        Console.WriteLine(err.Message);
    }
    catch (JsonException err)
    {
        Console.WriteLine("Failed to load settings, file malformed");
        Console.WriteLine(err.Message);
    }

    return null;
}

AppSettings? LoadOrCreateSettings()
{
    if (File.Exists(settingsPath))
    {
        return LoadJson<AppSettings>(settingsPath);
    }

    AppSettings settings = new();
    if (!SaveJson(settings, settingsPath)) return null;

    return settings;
}

bool CreateProfile(string profileName, bool inheritUniversal = true)
{
    if (!IsValidProfileName(profileName)) return false;

    var profile = Path.Combine(profilesDirectory, $"{profileName}.json");
    if (File.Exists(profile))
    {
        Console.WriteLine("A profile with that name already exists.");
        return false;
    }

    AvatarConfig config = new()
    {
        InheritUniversal = inheritUniversal
    };

    return SaveJson(config, profile);
}

bool DuplicateProfile(string sourceName, string destinationName)
{
    if (!IsValidProfileName(sourceName)) return false;
    if (!IsValidProfileName(destinationName)) return false;

    var source = Path.Combine(profilesDirectory, $"{sourceName}.json");
    var destination = Path.Combine(profilesDirectory, $"{destinationName}.json");

    if (!File.Exists(source))
    {
        Console.WriteLine("The source profile doesn't exist.");
        return false;
    }

    if (File.Exists(destination))
    {
        Console.WriteLine("A profile with the destination name already exists.");
        return false;
    }

    var loaded = LoadJson<AvatarConfig>(source);

    if (loaded == null) return false;

    return SaveJson(loaded, destination);
}

bool LoadAndApplyConfig(string filePath)
{
    var config = LoadJson<AvatarConfig>(filePath);
    if (config == null) return false;

    if (!config.InheritUniversal) return ApplyConfig(config);

    var universalConfig = LoadOrCreateUniversalConfig();

    if (universalConfig == null) return false;

    return ApplyMergedConfig(universalConfig, config);
}

List<ValidationMessage> ValidateSlider(SliderConfig slider)
{
    List<ValidationMessage> messages = new();

    string displayName = string.IsNullOrWhiteSpace(slider.Name) ? "Unnamed Slider" : slider.Name;

    if (string.IsNullOrWhiteSpace(slider.Name))
    {
        messages.Add(new(ValidationSeverity.Error, $"{displayName}: Slider name cannot be empty."));
    }

    if (slider.Min >= slider.Max)
    {
        messages.Add(new(ValidationSeverity.Error, $"{displayName}: Minimum must be less than maximum."));
    }
    else if (slider.Step >= (slider.Max - slider.Min))
    {
        messages.Add(new(ValidationSeverity.Warning, $"{displayName}: Step matches or exceeds the slider's entire range."));
    }

    if (slider.DefaultValue < slider.Min || slider.DefaultValue > slider.Max)
    {
        messages.Add(new(ValidationSeverity.Error, $"{displayName}: Default must be between bounds."));
    }

    if (slider.Step <= 0)
    {
        messages.Add(new(ValidationSeverity.Error, $"{displayName}: Step can't be zero or negative."));
    }

    return messages;
}

List<ValidationMessage> ValidateToggle(ToggleConfig toggle)
{
    List<ValidationMessage> messages = new();

    string displayName = string.IsNullOrWhiteSpace(toggle.Name) ? "Unnamed Toggle" : toggle.Name;

    if (string.IsNullOrWhiteSpace(toggle.Name))
    {
        messages.Add(new(ValidationSeverity.Error, $"{displayName}: Toggle name cannot be empty."));
    }

    return messages;
}

List<ValidationMessage> ValidateTriggers(
    Dictionary<string, List<TriggerAction>> triggerConfig,
    Dictionary<string, ParameterType> parameterTypes,
    Dictionary<string, SliderConfig> sliderConfigs,
    bool validateTriggerReferences = true)
{
    List<ValidationMessage> messages = new();
    HashSet<string> triggerNames = new(StringComparer.OrdinalIgnoreCase);

    foreach (var trigger in triggerConfig)
    {
        string displayName = string.IsNullOrWhiteSpace(trigger.Key) ? "Unnamed Keyword" : trigger.Key;

        if (string.IsNullOrWhiteSpace(trigger.Key))
        {
            messages.Add(new(ValidationSeverity.Error, $"{displayName}: Keyword cannot be empty."));
        }
        else if (!triggerNames.Add(trigger.Key))
        {
            messages.Add(new(ValidationSeverity.Error, $"{displayName}: Keyword already exists."));
        }

        if (trigger.Value == null || trigger.Value.Count == 0)
        {
            messages.Add(new(ValidationSeverity.Error, $"{displayName}: Keyword has no associated action."));
            continue;
        }

        foreach (var action in trigger.Value)
        {
            if (string.IsNullOrWhiteSpace(action.Target))
            {
                messages.Add(new(ValidationSeverity.Error, $"{displayName}: Action target cannot be empty."));
            }
            else if (validateTriggerReferences)
            {
                if (!parameterTypes.TryGetValue(action.Target, out ParameterType targetType))
                {
                    messages.Add(new(ValidationSeverity.Error, $"{displayName}: Target {action.Target} does not exist."));
                }
                else if (!IsActionCompatible(action.Action, targetType))
                {
                    messages.Add(new(ValidationSeverity.Error, $"{displayName}: {action.Action} is incompatible with {action.Target} ({targetType})."));
                }
            }

            if ((action.Action is AvatarAction.BoolEnable or AvatarAction.BoolDisable or AvatarAction.BoolToggle or AvatarAction.Reset)
                && (action.Step.HasValue || action.Limit.HasValue))
            {
                messages.Add(new(ValidationSeverity.Warning, $"{displayName}: {action.Action} ignores Step and Limit."));
            }
            else
            {
                if (action.Step.HasValue && action.Step <= 0)
                {
                    messages.Add(new(ValidationSeverity.Error, $"{displayName}: Step can't be zero or negative ({action.Step})."));
                }

                if (validateTriggerReferences
                    && action.Limit.HasValue
                    && !string.IsNullOrWhiteSpace(action.Target)
                    && sliderConfigs.TryGetValue(action.Target, out SliderConfig? slider))
                {
                    if (action.Limit.Value < slider.Min || action.Limit.Value > slider.Max)
                    {
                        messages.Add(new(ValidationSeverity.Error, $"{displayName}: Limit {action.Limit.Value} for {action.Target} must be between {slider.Min} and {slider.Max}."));
                    }
                }
            }
        }
    }

    return messages;
}

bool IsActionCompatible(AvatarAction action, ParameterType targetType)
{
    switch (action)
    {
        case AvatarAction.FloatIncrease:
        case AvatarAction.FloatDecrease:
            return targetType == ParameterType.Slider;

        case AvatarAction.BoolToggle:
        case AvatarAction.BoolEnable:
        case AvatarAction.BoolDisable:
            return targetType == ParameterType.Toggle;

        case AvatarAction.Reset:
            return true;

        default:
            return false;
    }
}

List<ValidationMessage> ValidateAvatarConfig(AvatarConfig config, bool validateTriggerReferences = true)
{
    List<ValidationMessage> messages = new();
    Dictionary<string, ParameterType> parameterTypes = new(StringComparer.Ordinal);
    Dictionary<string, SliderConfig> sliderConfigs = new(StringComparer.Ordinal);

    foreach (SliderConfig slider in config.Sliders)
    {
        messages.AddRange(ValidateSlider(slider));

        if (string.IsNullOrWhiteSpace(slider.Name))
        {
            continue;
        }

        if (!parameterTypes.TryAdd(slider.Name, ParameterType.Slider))
        {
            messages.Add(new(ValidationSeverity.Error, $"{slider.Name}: Name already exists."));
            continue;
        }

        sliderConfigs.Add(slider.Name, slider);
    }

    foreach (ToggleConfig toggle in config.Toggles)
    {
        messages.AddRange(ValidateToggle(toggle));

        if (!string.IsNullOrWhiteSpace(toggle.Name)
            && !parameterTypes.TryAdd(toggle.Name, ParameterType.Toggle))
        {
            messages.Add(new(ValidationSeverity.Error, $"{toggle.Name}: Name already exists."));
        }
    }

    messages.AddRange(ValidateTriggers(
        config.Triggers, parameterTypes, sliderConfigs, validateTriggerReferences));

    return messages;
}

bool ApplyMergedConfig(AvatarConfig universalConfig, AvatarConfig avatarConfig)
{
    List<ValidationMessage> messages = new();

    messages.AddRange(ValidateAvatarConfig(universalConfig, false));
    messages.AddRange(ValidateAvatarConfig(avatarConfig, false));

    DisplayValidationResults(messages);

    if (!IsConfigValid(messages)) return false;

    var mergedConfig = MergeConfigs(universalConfig, avatarConfig);
    return ApplyConfig(mergedConfig);
}

AvatarConfig CreateUniversalConfig()
{
    AvatarConfig config = new()
    {
        InheritUniversal = false,

        Sliders =
        [
            new()
            {
                Name = "AvatarHeight",
                DefaultValue = 1.8f,
                Step = 0.1f,
                Min = 0.2f,
                Max = 5f,
                Format = ParameterFormat.Meters
            }
            ],

        Triggers = new()
        {
            {
                "bigger", [new(AvatarAction.FloatIncrease, "AvatarHeight")]
            },
            {
                "taller", [new(AvatarAction.FloatIncrease, "AvatarHeight")]
            },
            {
                "smaller", [new(AvatarAction.FloatDecrease, "AvatarHeight")]
            },
            {
                "shorter", [new(AvatarAction.FloatDecrease, "AvatarHeight")]
            },
            {
                "normal", [new(AvatarAction.Reset, "AvatarHeight")]
            }
        }
    };

    return config;
}

AvatarConfig? LoadOrCreateUniversalConfig()
{
    if (File.Exists(universalConfigPath))
    {
        return LoadJson<AvatarConfig>(universalConfigPath);
    }

    var config = CreateUniversalConfig();
    if (!SaveJson(config, universalConfigPath)) return null;

    return config;
}

TriggerInheritance GetInheritanceMode(AvatarConfig config, string keyword)
{
    if (!config.InheritanceModes.TryGetValue(keyword, out TriggerInheritance mode))
    {
        return TriggerInheritance.Override;
    }

    return mode;
}

Dictionary<string, List<TriggerAction>> MergeTriggers(AvatarConfig universalConfig, AvatarConfig avatarConfig)
{
    Dictionary<string, List<TriggerAction>> mergedTriggers = new(StringComparer.OrdinalIgnoreCase);

    if (avatarConfig.InheritUniversal)
    {
        foreach (var universalTrigger in universalConfig.Triggers)
        {
            mergedTriggers[universalTrigger.Key] = universalTrigger.Value.ToList();
        }
    }

    foreach (var avatarTrigger in avatarConfig.Triggers)
    {
        var mode = GetInheritanceMode(avatarConfig, avatarTrigger.Key);

        if (mode == TriggerInheritance.Extend && mergedTriggers.TryGetValue(avatarTrigger.Key, out List<TriggerAction>? list))
        {
            list.AddRange(avatarTrigger.Value);
        }
        else
        {
            mergedTriggers[avatarTrigger.Key] = avatarTrigger.Value.ToList();
        }
    }

    return mergedTriggers;
}

List<T> MergeParameters<T>(List<T> universalParameters, List<T> avatarParameters, bool inheritUniversal, Func<T, T> copyParameter) where T : IParameterConfig
{
    Dictionary<string, T> mergedParameters = new(StringComparer.Ordinal);

    if (inheritUniversal)
    {
        foreach (var universalParameter in universalParameters)
        {
            var copy = copyParameter(universalParameter);
            mergedParameters[universalParameter.Name] = copy;
        }
    }

    foreach (var avatarParameter in avatarParameters)
    {
        var copy = copyParameter(avatarParameter);
        mergedParameters[avatarParameter.Name] = copy;
    }

    return mergedParameters.Values.ToList();
}

AvatarConfig MergeConfigs(AvatarConfig universalConfig, AvatarConfig avatarConfig)
{
    AvatarConfig mergedConfig = new();

    mergedConfig.Sliders = MergeParameters(universalConfig.Sliders, avatarConfig.Sliders, avatarConfig.InheritUniversal, slider => new SliderConfig(slider));
    mergedConfig.Toggles = MergeParameters(universalConfig.Toggles, avatarConfig.Toggles, avatarConfig.InheritUniversal, toggle => new ToggleConfig(toggle));
    mergedConfig.Triggers = MergeTriggers(universalConfig, avatarConfig);

    return mergedConfig;
}

SliderParameter CreateSliderParameter(SliderConfig config)
{
    return new SliderParameter(
        config.Name,
        config.DefaultValue ?? config.Min,
        config.Step,
        config.Min,
        config.Max,
        config.Format
       );
}

ToggleParameter CreateToggleParameter(ToggleConfig config)
{
    return new ToggleParameter(
        config.Name,
        config.DefaultValue ?? false
    );
}

Dictionary<string, IAvatarParameter> CreateRuntimeParameters(AvatarConfig config)
{
    Dictionary<string, IAvatarParameter> runtimeParameters = new(StringComparer.Ordinal);

    foreach (SliderConfig slider in config.Sliders)
    {
        var newSlider = CreateSliderParameter(slider);
        runtimeParameters.Add(newSlider.Name, newSlider);
    }

    foreach (ToggleConfig toggle in config.Toggles)
    {
        var newToggle = CreateToggleParameter(toggle);
        runtimeParameters.Add(newToggle.Name, newToggle);
    }

    return runtimeParameters;
}

bool ApplyConfig(AvatarConfig config)
{
    var messages = ValidateAvatarConfig(config);
    DisplayValidationResults(messages);
    if (!IsConfigValid(messages)) return false;

    var newParameters = CreateRuntimeParameters(config);
    Dictionary<string, List<TriggerAction>> newTriggers = new(StringComparer.OrdinalIgnoreCase);

    foreach (var trigger in config.Triggers)
    {
        newTriggers[trigger.Key] = trigger.Value.ToList();
    }

    parameters = newParameters;
    triggers = newTriggers;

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

bool IsConfigValid(IReadOnlyList<ValidationMessage> messages)
{
    return !messages.Any(message => message.Severity == ValidationSeverity.Error);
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
                DisplayStartup();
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

                if (CreateProfile(argument, inheritUniversal))
                {
                    Console.WriteLine($"Profile {argument} created successfully, use loadprofile {argument} to use it.");
                }
                break;

            case "loadprofile":
                if (string.IsNullOrWhiteSpace(argument))
                {
                    Console.WriteLine("Usage: loadprofile <profile name>");
                    break;
                }

                if (!IsValidProfileName(argument))
                {
                    Console.WriteLine("Invalid profile name.");
                    break;
                }

                var profile = Path.Combine(profilesDirectory, $"{argument}.json");

                if (LoadAndApplyConfig(profile))
                {
                    settings.LastProfile = argument;
                    if (canSaveSettings)
                    {
                        SaveJson(settings, settingsPath);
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

                if (DuplicateProfile(source, destination))
                {
                    Console.WriteLine($"Profile {destination} created successfully, use loadprofile {destination} to use it.");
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
                if (triggers.TryGetValue(input, out List<TriggerAction>? actions))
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
void ExecuteTrigger(string trigger, List<TriggerAction> actions)
{
    int successfulActions = 0;
    int skippedActions = 0;
    int failedActions = 0;

    Console.WriteLine($"Keyword detected: {trigger}");
    Console.WriteLine();

    foreach (TriggerAction action in actions)
    {
        ActionResult result = ExecuteAction(action);
        switch (result)
        {
            case ActionResult.Success:
                Console.WriteLine($"[OK] {action.Action} -> {action.Target}");
                successfulActions++;
                break;

            case ActionResult.Skipped:
                Console.WriteLine($"[SKIPPED] {action.Action} -> {action.Target}");
                skippedActions++;
                break;

            case ActionResult.Failed:
                Console.WriteLine($"[ERROR] {action.Action} -> {action.Target}");
                failedActions++;
                break;
        }
    }

    Console.WriteLine($"Successful: {successfulActions}/{actions.Count}");
    if (skippedActions > 0) Console.WriteLine($"Skipped: {skippedActions}");
    if (failedActions > 0) Console.WriteLine($"Unsuccessful: {failedActions}");

    triggerCount++;

    DisplayAvatarState();
}

ActionResult ExecuteAction(TriggerAction triggerAction)
{
    if (!parameters.TryGetValue(triggerAction.Target, out IAvatarParameter? parameter))
    {
        return ActionResult.Failed;
    }
    switch (triggerAction.Action)
    {
        case AvatarAction.FloatIncrease:
            if (parameter is SliderParameter floatUp)
            {
                return floatUp.Increase(triggerAction.Step, triggerAction.Limit);
            }

            return ActionResult.Failed;

        case AvatarAction.FloatDecrease:
            if (parameter is SliderParameter floatDown)
            {
                return floatDown.Decrease(triggerAction.Step, triggerAction.Limit);
            }

            return ActionResult.Failed;

        case AvatarAction.BoolToggle:
            if (parameter is ToggleParameter boolToggle)
            {
                return boolToggle.Toggle();
            }
            return ActionResult.Failed;

        case AvatarAction.BoolEnable:
            if (parameter is ToggleParameter boolOn)
            {
                return boolOn.Enable();
            }
            return ActionResult.Failed;

        case AvatarAction.BoolDisable:
            if (parameter is ToggleParameter boolOff)
            {
                return boolOff.Disable();
            }
            return ActionResult.Failed;

        case AvatarAction.Reset:
            return parameter.Reset();

        default:
            Console.WriteLine("Unknown Action");
            return ActionResult.Failed;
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
    Console.WriteLine(" list");
    Console.WriteLine(" loadprofile <profile name>");
    Console.WriteLine(" createprofile <profile name>");
    Console.WriteLine(" createempty <profile name>");
    Console.WriteLine(" duplicateprofile \"source\" \"destination\"");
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

if (!RestoreLastProfile() && !ApplyUniversalConfig())
{
    Console.WriteLine("Failed to initialize configuration.");
    return;
}

DisplayAvatarState();
AwaitTrigger();