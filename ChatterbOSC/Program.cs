using ChatterbOSC;
using System;
using System.Diagnostics.Metrics;
using System.IO;
using System.Linq;
using System.Reflection.Metadata.Ecma335;
using System.Text.Json;
using System.Text.Json.Serialization;

const string name = "ChatterbOSC";
const string version = "0.2.1";
const string author = "1ALupis";

string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
string configDirectory = Path.Combine(appData, name);
string triggersPath = Path.Combine(configDirectory, "triggers.json");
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

void SaveTriggers()
{
    try
    {
        string triggerJson = JsonSerializer.Serialize(triggers, jsonOptions);

        Directory.CreateDirectory(configDirectory);

        File.WriteAllText(triggersPath, triggerJson);
        Console.WriteLine("Settings saved successfully");
        Console.WriteLine(triggersPath);
    }
    catch (Exception err) when (
        err is IOException or UnauthorizedAccessException)
    {
        Console.WriteLine("Unable to save file");
        Console.WriteLine(err.Message);
    }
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

void LoadTriggers()
{
    try
    {
        string triggerJson = File.ReadAllText(triggersPath);

        if (string.IsNullOrWhiteSpace(triggerJson))
        {
            Console.WriteLine("Settings file is empty");
            return;
        }

        Dictionary<string, List<TriggerAction>>? loadedTriggers =
        JsonSerializer.Deserialize<Dictionary<string, List<TriggerAction>>>(
            triggerJson, jsonOptions);

        if (loadedTriggers == null)
        {
            Console.WriteLine("Settings file contains null");
            return;
        }

        triggers = new(loadedTriggers, StringComparer.OrdinalIgnoreCase);
        Console.WriteLine("Settings loaded successfully");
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

void TestAppSettings()
{
    AppSettings settings = new()
    {
        LastProfile = "Heroid",
        RestoreLastProfile = true
    };

    if (!SaveJson(settings, settingsPath)) return;
    var loadedSettings = LoadJson<AppSettings>(settingsPath);
    if (loadedSettings == null) return;

    Console.WriteLine($"Last profile: {loadedSettings.LastProfile}");
    Console.WriteLine($"Restore last profile: {loadedSettings.RestoreLastProfile}");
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

    if (validateTriggerReferences) messages.AddRange(ValidateTriggers(config.Triggers, parameterTypes, sliderConfigs));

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

void TestApplyMergedConfig()
{
    AvatarConfig universalConfig = new()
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
        ]
    };

    AvatarConfig avatarConfig = new()
    {
        InheritUniversal = true,

        Sliders =
        [
            new()
            {
                Name = "MuscleMass",
                DefaultValue = 0.5f,
                Step = 0.1f
            }
        ],

        Toggles =
        [
            new()
            {
                Name = "Wings",
                DefaultValue = false
            }
        ],

        Triggers = new()
        {
            {
                "bigger",
                [new(AvatarAction.FloatIncrease, "AvatarHeight")]
            },
            {
                "powerful",
                [
                    new(AvatarAction.FloatIncrease, "MuscleMass"),
                    new(AvatarAction.BoolEnable, "Wings")
                ]
            }
        }
    };

    // Test 1 - Apply valid configuration
    Console.WriteLine("=== TEST 1: Valid Configuration ===");

    bool applied = ApplyMergedConfig(universalConfig, avatarConfig);

    Console.WriteLine($"Applied: {applied}");
    DisplayAvatarState();

    if (!applied) return;

    // Test 2 - Execute multi-action keyword
    Console.WriteLine("=== TEST 2: Execute Trigger ===");

    ExecuteTrigger("powerful", triggers["powerful"]);

    // Test 3 - Introduce duplicate slider
    Console.WriteLine("=== TEST 3: Invalid Configuration ===");

    avatarConfig.Sliders.Add(new()
    {
        Name = "MuscleMass",
        DefaultValue = 0.9f,
        Step = 0.2f
    });

    applied = ApplyMergedConfig(universalConfig, avatarConfig);

    Console.WriteLine($"Applied: {applied}");
    DisplayAvatarState();
}

void TestMergedValidation()
{
    AvatarConfig universalConfig = new()
    {
        Sliders =
        [
            new()
            {
                Name = "AvatarHeight",
                Step = 0.1f,
                Min = 0.2f,
                Max = 5f,
                Format = ParameterFormat.Meters
            }
        ]
    };

    AvatarConfig avatarConfig = new()
    {
        Triggers = new()
        {
            {
                "bigger", [new(AvatarAction.FloatIncrease, "AvatarHeight", 0.1f)]
            },
            {
                "massive", [new(AvatarAction.FloatIncrease, "AvatarHeight", 0.5f, 10f)]
            },
            {
                "broken", [new(AvatarAction.FloatIncrease, "Beans")]
            },
            {
                "negative", [new(AvatarAction.FloatDecrease, "AvatarHeight", -0.5f)]
            }
        }
    };

    var beforeMerge = ValidateAvatarConfig(avatarConfig, false);

    Console.WriteLine("-- Validation before merge ---");
    DisplayValidationResults(beforeMerge);
    Console.WriteLine();

    var merged = MergeConfigs(universalConfig, avatarConfig);

    var afterMerge = ValidateAvatarConfig(merged);

    Console.WriteLine("-- Validation after merge ---");
    DisplayValidationResults(afterMerge);
    Console.WriteLine();
}

/*
void TestValidationMessages()
{
    List<ValidationMessage> messages = new();

    messages.Add(new(ValidationSeverity.Info, "dont worry about it"));
    messages.Add(new(ValidationSeverity.Warning, "uh oh"));
    messages.Add(new(ValidationSeverity.Error, "OH SHIT OH FUCK."));

    foreach (ValidationMessage message in messages)
    {
        Console.WriteLine($"[{message.Severity}] {message.Message}");
    }
}
*/

AvatarConfig CreateDefaultConfig()
{
    AvatarConfig config = new()
    {
        Sliders = 
        [
            new()
            {
                Name = "ChestSize",
                DefaultValue = 0.75f,
                Step = 0.1f
            },
            new()
            {
                Name = "TailLength",
                DefaultValue = 0.3f,
                Step = 0.2f
            },
            new()
            {
                Name = "EarSize",
                DefaultValue = 0.5f,
                Step = 0.05f
            },
            new()
            {
                Name = "WingSize",
                DefaultValue = 0.4f,
                Step = 0.15f
            },
            new()
            {
                Name = "MuscleMass",
                DefaultValue = 0.5f,
                Step = 0.1f
            },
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
        Toggles = 
        [
            new()
            {
                Name = "Wings",
                DefaultValue = false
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
                "stronger", [new(AvatarAction.FloatIncrease, "MuscleMass")]
            },
            {
                "muscular", [new(AvatarAction.FloatIncrease, "MuscleMass")]
            },
            {
                "weaker", [new(AvatarAction.FloatDecrease, "MuscleMass")]
            },
            {
                "skinny", [new(AvatarAction.FloatDecrease, "MuscleMass")]
            },
            {
                "wings", [new(AvatarAction.BoolToggle, "Wings")]
            },
            {
                "fly", [new(AvatarAction.BoolEnable, "Wings")]
            },
            {
                "land", [new(AvatarAction.BoolDisable, "Wings")]
            },
            {
                "normal", [new(AvatarAction.Reset, "AvatarHeight")]
            },
            {
                "medium", [new(AvatarAction.FloatIncrease, "MuscleMass", 0.1f, 0.75f)]
            },
            {
                "huge",
                [
                    new(AvatarAction.FloatIncrease, "MuscleMass", 0.2f, 1f),
                    new(AvatarAction.FloatIncrease, "AvatarHeight", 0.3f)
                ]
            },
        }
    };

    return config;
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

List<SliderConfig> MergeSliders(AvatarConfig universalConfig, AvatarConfig avatarConfig)
{
    Dictionary<string, SliderConfig> mergedSliders = new(StringComparer.Ordinal);

    if (avatarConfig.InheritUniversal)
    {
        foreach (var universalSlider in universalConfig.Sliders)
        {
            mergedSliders[universalSlider.Name] = new(universalSlider);
        }
    }

    foreach (var avatarSlider in avatarConfig.Sliders)
    {
        mergedSliders[avatarSlider.Name] = new(avatarSlider);
    }

    return mergedSliders.Values.ToList();
}

List<ToggleConfig> MergeToggles(AvatarConfig universalConfig, AvatarConfig avatarConfig)
{
    Dictionary<string, ToggleConfig> mergedToggles = new(StringComparer.Ordinal);

    if (avatarConfig.InheritUniversal)
    {
        foreach (var universalToggle in universalConfig.Toggles)
        {
            mergedToggles[universalToggle.Name] = new(universalToggle);
        }
    }

    foreach (var avatarToggle in avatarConfig.Toggles)
    {
        mergedToggles[avatarToggle.Name] = new(avatarToggle);
    }

    return mergedToggles.Values.ToList();
}

List<T> MergeParameters<T>(List <T> universalParameters, List<T> avatarParameters, bool inheritUniversal, Func<T, T> copyParameter) where T : IParameterConfig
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

void TestParameterMerging()
{
    AvatarConfig universalConfig = new()
    {
        Sliders =
        [
            new()
            {
                Name = "AvatarHeight",
                Step = 0.1f,
                Min = 0.2f,
                Max = 5f
            },
            new()
            {
                Name = "TestSlider",
                Step = 0.05f,
                Min = 0f,
                Max = 1f
            }
        ],
    };

    AvatarConfig avatarConfig = new()
    {
        InheritUniversal = true,

        Sliders =
        [
            new()
            {
                Name = "AvatarHeight",
                Step = 0.25f,
                Min = 0.5f,
                Max = 10f
            },
            new()
            {
                Name = "MuscleMass",
                Step = 0.1f
            }
        ],
    };

    var merged = MergeParameters(
    universalConfig.Sliders,
    avatarConfig.Sliders,
    avatarConfig.InheritUniversal,
    slider => slider);

    foreach (var param in merged)
    {
        Console.WriteLine($"Name: {param.Name}");
        Console.WriteLine($"Step: {param.Step}");
        Console.WriteLine($"Min: {param.Min}");
        Console.WriteLine($"Max: {param.Max}");
    }

    var mergedHeight = merged.First(s => s.Name == "AvatarHeight");
    var originalHeight = avatarConfig.Sliders.First(s => s.Name == "AvatarHeight");

    mergedHeight.Step = 0.99f;

    Console.WriteLine(mergedHeight.Step);
    Console.WriteLine(originalHeight.Step);
    Console.WriteLine(ReferenceEquals(mergedHeight, originalHeight));
}

void DisplayValue<T>(T value)
{
    Console.WriteLine($"Value: {value}");
    Console.WriteLine($"Type: {typeof(T).Name}");
    Console.WriteLine();
}

void DisplayNames<T>(List<T> items) where T : IParameterConfig
{
    foreach (T item in items)
    {
        Console.WriteLine(item.Name);
    }
}

int CountItems<T>(List<T> items)
{
    return items.Count;
}

void TestTriggerInheritance()
{
    AvatarConfig universalConfig = new()
    {
        Triggers = new()
        {
            {
                "bigger", [new(AvatarAction.FloatIncrease, "AvatarHeight")]
            },
            {
                "smaller", [new(AvatarAction.FloatDecrease, "AvatarHeight")]
            },
            {
                "normal", [new(AvatarAction.Reset, "AvatarHeight")]
            },
        }
    };

    AvatarConfig avatarConfig = new()
    {
        InheritUniversal = false,

        Triggers = new()
        {
            {
                "bigger", [new(AvatarAction.FloatIncrease, "MuscleMass")]
            },
            {
                "smaller", [new(AvatarAction.FloatDecrease, "MuscleMass")]
            },
            {
                "wings", [new(AvatarAction.BoolToggle, "Wings")]
            },
        },

        InheritanceModes = new(StringComparer.OrdinalIgnoreCase)
        {
            { "bigger", TriggerInheritance.Extend },
            { "smaller", TriggerInheritance.Override }
        }
    };

    var merged = MergeTriggers(universalConfig, avatarConfig);

    foreach (var keyword in merged)
    {
        Console.WriteLine($"{keyword.Key}");
        foreach (TriggerAction action in keyword.Value)
        {
            Console.WriteLine($" - {action.Action} -> {action.Target}");
        }
        Console.WriteLine();
    }

    Console.WriteLine(universalConfig.Triggers["bigger"].Count);
    Console.WriteLine(avatarConfig.Triggers["bigger"].Count);
    Console.WriteLine(merged["bigger"].Count);

    Console.WriteLine(ReferenceEquals(
    universalConfig.Triggers["bigger"],
    merged["bigger"]));

    Console.WriteLine(ReferenceEquals(
        universalConfig.Triggers["bigger"][0],
        merged["bigger"][0]));

    Console.WriteLine($"Total keywords: {merged.Count}");
    Console.WriteLine($"Total actions: {merged.Sum(keyword => keyword.Value.Count)}");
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

/*
void TestDefaultConfig()
{
    int totalActions = 0;

    var config = CreateDefaultConfig();
    var messages = ValidateAvatarConfig(config);
    DisplayValidationResults(messages);
    if (!IsConfigValid(messages)) return;

    Console.WriteLine();
    Console.WriteLine($"Sliders: {config.Sliders.Count}");
    Console.WriteLine($"Toggles: {config.Toggles.Count}");
    Console.WriteLine();
    foreach (var trigger in config.Triggers)
    {
        Console.WriteLine($"{trigger.Key} -> {trigger.Value.Count} actions");
        totalActions += trigger.Value.Count;
    }
    Console.WriteLine();
    Console.WriteLine($"Keywords: {config.Triggers.Count}");
    Console.WriteLine($"Multi-Action Keywords: {config.Triggers.Count(trigger => trigger.Value.Count > 1)}");
    Console.WriteLine($"Total actions: {config.Triggers.Sum(trigger => trigger.Value.Count)}");

    var runtimeParameters = CreateRuntimeParameters(config);
    foreach (var parameter in runtimeParameters)
    {
        Console.WriteLine($"{parameter.Key}: {parameter.Value.GetFormattedValue()}");
    }
    Console.WriteLine();
    Console.WriteLine($"Total runtime parameters: {runtimeParameters.Count}");

    var heightConfig = config.Sliders.First(slider => slider.Name == "AvatarHeight");

    Console.WriteLine($"Name: {heightConfig.Name}");
    Console.WriteLine($"Default value: {heightConfig.DefaultValue}");
    Console.WriteLine($"Minimum: {heightConfig.Min}");
    Console.WriteLine($"Maximum: {heightConfig.Max}");
    Console.WriteLine($"Step: {heightConfig.Step}");
    Console.WriteLine($"Format: {heightConfig.Format}");
}
*/

// SliderConfig? FindSliderConfig(AvatarConfig config, string name) => config.Sliders.FirstOrDefault(slider => slider.Name == name);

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

/*
void TestAvatarConfig()
{
    AvatarConfig config = new()
    {
        Sliders =
        [
            new()
            {
                Name = "MuscleMass",
                DefaultValue = 0.5f,
                Step = 0.1f,
            },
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

        Toggles =
        [
            new()
            {
                Name = "Wings",
                DefaultValue = false
            },
            new()
            {
                Name = "Shirt",
                DefaultValue = true
            }
        ],

        Triggers = new()
        {
            { 
                "bigger", [new(AvatarAction.FloatIncrease, "AvatarHeight")]
            },
            {
                "stronger", [new(AvatarAction.FloatIncrease, "MuscleMass")]
            },
            {
                "wings", [new(AvatarAction.BoolToggle, "Wings")]
            },
            {
                "broken", [new(AvatarAction.FloatIncrease, "Wings")]
            },
            {
                "confused", [new(AvatarAction.BoolToggle, "MuscleMass")]
            },
            {
                "missing", [new(AvatarAction.FloatDecrease, "TailLength")]
            },
            {
                "empty", [new(AvatarAction.BoolEnable, "")]
            },
            {
                "normal", [new(AvatarAction.Reset, "AvatarHeight")]
            },
            {
                "powerful", 
                [
                    new(AvatarAction.FloatIncrease, "AvatarHeight"),
                    new(AvatarAction.FloatIncrease, "MuscleMass"),
                    new(AvatarAction.BoolToggle, "Wings")
                ]
            }
        }
    };

    List<ValidationMessage> messages = ValidateAvatarConfig(config);

    DisplayValidationResults(messages);
    if (!IsConfigValid(messages))
    {
        Console.WriteLine("Configuration rejected.");
        return;
    }

    string triggerJson = JsonSerializer.Serialize(config, jsonOptions);
    Console.WriteLine(triggerJson);
}
*/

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

            case "save":
                SaveTriggers();
                break;

            case "load":
                LoadTriggers();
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
                    Console.WriteLine("Profile loaded successfully.");
                    DisplayAvatarState();
                }
                else
                {
                    Console.WriteLine("Failed to load profile.");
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
    Console.WriteLine(" save");
    Console.WriteLine(" load");
    Console.WriteLine(" list");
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

// TestApplyMergedConfig();

DisplayStartup();

AvatarConfig defaultConfig = CreateDefaultConfig();

if (!ApplyConfig(defaultConfig))
{
    Console.WriteLine("Failed to initialize default configuration.");
    return;
}

DisplayAvatarState();
AwaitTrigger();