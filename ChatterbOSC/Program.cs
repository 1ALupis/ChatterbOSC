using ChatterbOSC.Actions;
using ChatterbOSC.Configuration;
using ChatterbOSC.Listeners;
using ChatterbOSC.Parameters;
using ChatterbOSC.Profiles;
using ChatterbOSC.Runtime;
using ChatterbOSC.Services;
using ChatterbOSC.Validation;
using System.ComponentModel;
using System.Diagnostics;
using System.Diagnostics.Tracing;
using System.Linq.Expressions;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

const string name = "ChatterbOSC";
const string version = "0.4.1";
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

// Test Section Here
void TestSynchronousExecution()
{
    Stopwatch stopwatch = new();

    stopwatch.Start();

    Console.WriteLine($"Beans - {stopwatch.Elapsed.TotalSeconds:F3}s");

    Thread.Sleep(3000);

    Console.WriteLine($"Greens - {stopwatch.Elapsed.TotalSeconds:F3}s");

    Thread.Sleep(2000);

    Console.WriteLine($"Potatoes - {stopwatch.Elapsed.TotalSeconds:F3}s");
    Console.WriteLine($"Tomatoes - {stopwatch.Elapsed.TotalSeconds:F3}s");

    stopwatch.Stop();
}

async Task TestAsynchronousExecution()
{
    Task printing = PrintDelayedMessageAsync("Beans", 3000);

    Console.WriteLine("Greens");

    await printing;

    Console.WriteLine("Potatoes");

}

async Task PrintDelayedMessageAsync(string message, int milliseconds)
{
    Console.WriteLine($"Delay has started - {message}");
    await Task.Delay(milliseconds);
    Console.WriteLine($"Delay has finished - {message}");
}

async Task TestSequentialExecutionAsync()
{
    Stopwatch stopwatch = new();

    stopwatch.Start();

    await PrintDelayedMessageAsync("Beans", 3000);
    await PrintDelayedMessageAsync("Greens", 2000);
    await PrintDelayedMessageAsync("Potatoes", 1000);

    stopwatch.Stop();
    Console.WriteLine($"{stopwatch.Elapsed.TotalSeconds:F3}s");
}

async Task TestConcurrentExecutionAsync()
{
    Stopwatch stopwatch = new();

    stopwatch.Start();

    Dictionary<string, int> messages = new()
    {
        { "Beans", 3000 },
        { "Green", 2000 },
        { "Potatoes", 1000 },
        { "Tomatoes", 4000 },
    };

    List<Task<string>> tasks = new();

    foreach (var message in messages)
    {
        var task = ProcessMessageAsync(message.Key, message.Value);
        tasks.Add(task);
    }

    string[] results = await Task.WhenAll(tasks);

    foreach (var result in results) Console.WriteLine(result);

    stopwatch.Stop();
    Console.WriteLine($"{stopwatch.Elapsed.TotalSeconds:F3}s");
}

async Task<string> ProcessMessageAsync(string message, int milliseconds)
{
    await Task.Delay(milliseconds);
    return message.ToUpperInvariant();
}

async Task<string> SimulateProfileLoadAsync(string profileName)
{
    await Task.Delay(2000);
    if (profileName == "Beans" || profileName == "Greens")
    {
        throw new IOException($"screw your {profileName}");
    }
    else return profileName;
}

async Task TestExceptionHandlingAsync()
{
    /* List<string> profiles = ["Heroid", "Beans", "Greens"];
    List<Task<string>> tasks = new();

    foreach (var profile in profiles)
    {
        var task = SimulateProfileLoadAsync(profile);
        tasks.Add(task);
    }

    var combined = Task.WhenAll(tasks);

    try
    {
        string[] results = await combined;
    }
    catch (IOException)
    {
        if(combined.Exception != null)
        {
            foreach (var exception in combined.Exception.InnerExceptions)
            { Console.WriteLine(exception.Message); }
        }
    }

    foreach (var task in tasks)
    {
        if (task.IsCompletedSuccessfully) Console.WriteLine(task.Result);
    }
    Console.WriteLine($"{combined.IsCompleted}, {combined.IsCompletedSuccessfully}, {combined.IsFaulted}");*/

    var test = SimulateProfileLoadAsync("Beans");
    Console.WriteLine(test.IsFaulted);

    await Task.Delay(3000);

    Console.WriteLine(test.IsFaulted);

    try
    {
        await test;
    }
    catch (IOException err)
    {
        Console.WriteLine(err.Message);
    }
}

async Task SimulateListenerAsync(string serviceName, CancellationToken token)
{
    try
    {
        while (!token.IsCancellationRequested)
        {
            Console.WriteLine($"{serviceName} | Listening for OSC messages...");
            await Task.Delay(60000, token);
        }
    }
    catch (OperationCanceledException)
    {
        Console.WriteLine($"{serviceName} | Listener cancellation requested.");
    }
    finally
    {
        Console.WriteLine($"{serviceName} | Releasing OSC resources...");
    }

    Console.WriteLine($"{serviceName} | Listener successfully stopped.");
    
}

async Task TestCancellationAsync()
{
    using CancellationTokenSource source = new();

    CancellationToken token = source.Token;

    Stopwatch stopwatch = new();

    stopwatch.Start();

    source.CancelAfter(3500);

    var mlem = SimulateListenerAsync("mlem", token);
    var bork = SimulateListenerAsync("bork", token);
    var awu = SimulateListenerAsync("awu", token);

    var combined = Task.WhenAll(mlem, bork, awu);

    try
    {
        await combined;

        Console.WriteLine("awawawawawawawawa");
    }
    catch (OperationCanceledException)
    {
        Console.WriteLine("Listener stopped.");
    }

    stopwatch.Stop();
    Console.WriteLine($"{stopwatch.Elapsed.TotalSeconds:F3}s");
    Console.WriteLine($"{combined.IsCompletedSuccessfully}, {combined.IsCanceled}");
}

async Task TestRaceConditionAsync()
{
    int counter = 0;
    using SemaphoreSlim gate = new(10, 10);

    async Task IncrementAsync()
    {
        await gate.WaitAsync();

        try
        {
            int value = counter;
            await Task.Delay(100);
            value++;
            counter = value;
        }
        finally
        { 
            gate.Release();
        }
    }

    List<Task> list = new();

    Stopwatch stopwatch = new();

    stopwatch.Start();

    for (int i = 0; i < 10; i++)
    {
        var increment = IncrementAsync();
        list.Add(increment);
    }

    await Task.WhenAll(list);

    stopwatch.Stop();

    Console.WriteLine($"Expected: {list.Count}");
    Console.WriteLine($"Actual: {counter}");
    Console.WriteLine($"Lost: {list.Count - counter}");
    Console.WriteLine($"{stopwatch.Elapsed.TotalSeconds:F3}s");
}

async Task TestProfileProcessingAsync()
{
    using CancellationTokenSource source = new();
    CancellationToken token = source.Token;

    using SemaphoreSlim semaphore = new(5, 5);
    int completed = 0;
    List<Task> list = new();

    async Task ProcessProfileAsync(int profileId)
    {
        await semaphore.WaitAsync(token);
        try
        {
            Console.WriteLine($"Processing profile id {profileId}");
            await Task.Delay(500, token);
            Interlocked.Increment(ref completed);
            Console.WriteLine($"Finished processing {profileId}");
        }
        finally
        {
            semaphore.Release();
        }
    }

    Stopwatch stopwatch = new();

    stopwatch.Start();

    source.CancelAfter(1200);

    for (int i = 0; i < 20; i++)
    {
        var profile = ProcessProfileAsync(i);
        list.Add(profile);
    }

    var whereSuccessful = list.Where(task => task.IsCompletedSuccessfully).ToList();
    var whereCancelled = list.Where(task => task.IsCanceled).ToList();

    try
    {
        await Task.WhenAll(list);
    }
    catch (OperationCanceledException)
    {
        Console.WriteLine("Canceled");
    }

    int successful = list.Count(task => task.IsCompletedSuccessfully);
    int cancelled = list.Count(task => task.IsCanceled);
    int faulted = list.Count(task => task.IsFaulted);
    
    stopwatch.Stop();

    Console.WriteLine($"Processed profiles: {completed}");
    Console.WriteLine($"Total profiles: {list.Count}");
    Console.WriteLine($"Successful: {successful}");
    Console.WriteLine($"Cancelled: {cancelled}");
    Console.WriteLine($"Faulted: {faulted}");
    Console.WriteLine($"Semaphore permits: {semaphore.CurrentCount}");
    Console.WriteLine();
    Console.WriteLine("-- Successful tasks: --");
    foreach (var task in whereSuccessful)
    {
        Console.WriteLine($"{task.Id} - {task.Status}");
    }
    Console.WriteLine();
    Console.WriteLine("-- Cancelled tasks: --");
    foreach (var task in whereCancelled)
    {
        Console.WriteLine($"{task.Id} - {task.Status}");
    }
    Console.WriteLine($"{stopwatch.Elapsed.TotalSeconds:F3}s");

}

Task DisplayKeyword(KeywordReceivedEventArgs e)
{
    Console.WriteLine(e.Keyword);
    return Task.CompletedTask;
}

Task DisplayUppercaseKeyword(KeywordReceivedEventArgs e)
{
    Console.WriteLine(e.Keyword.ToUpperInvariant());
    return Task.CompletedTask;
}

async Task TestDelegates()
{
    InputSettings settings = new();
    KeywordListener listener = new(settings);
    await listener.SimulateKeywordAsync("Beans", "TestDelegates");

    listener.KeywordReceived += DisplayKeyword;
    listener.KeywordReceived += DisplayUppercaseKeyword;

    await listener.SimulateKeywordAsync("   Greens  ", "TestDelegates");

    listener.KeywordReceived -= DisplayKeyword;

    await listener.SimulateKeywordAsync("Potatoes", "TestDelegates");
}

void ProcessKeyword(string keyword, Func<string, bool> validator, Action<string> handler)
{
    if (string.IsNullOrWhiteSpace(keyword)) return;
    string cleaned = keyword.Trim();

    if (!validator(cleaned)) return;
    handler(cleaned);
}

bool IsKnownKeyword(string keyword)
{
    return (keyword == "Beans" || keyword == "Greens" || keyword == "Potatoes");
}

async Task TestObservers()
{
    InputSettings settings = new();
    KeywordListener listener = new(settings);
    using KeywordObserver observer1 = new("Observer 1", listener);
    using KeywordObserver observer2 = new("Observer 2", listener);
    using KeywordObserver observer3 = new("Observer 3", listener);

    await listener.SimulateKeywordAsync(" Beans ", "Console");
    await listener.SimulateKeywordAsync("Greens", "Speech Recognition");
}

async Task PrintBeansAsync()
{
    await Task.Delay(3000);
    Console.WriteLine("Beans");
}

async Task PrintGreensAsync()
{
    await Task.Delay(1000);
    Console.WriteLine("Greens");
}

void TestInputSettings()
{
    InputSettings settings = new();

    settings.KeywordDetectionChanged += enabled => Console.WriteLine($"Keyword detection: {enabled}");
    settings.GestureDetectionChanged += enabled => Console.WriteLine($"Gesture detection: {enabled}");

    settings.AvatarKeywordDetection = true;
    settings.GlobalKeywordDetection = false;
    settings.AvatarGestureDetection = true;
    settings.AvatarKeywordDetection = null;
    settings.GlobalGestureDetection = true;
    settings.AvatarGestureDetection = null;
    settings.GlobalKeywordDetection = true;
}

TestInputSettings();

// Back to regular scheduled programming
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