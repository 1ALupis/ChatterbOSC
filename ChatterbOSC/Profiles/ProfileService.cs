using ChatterbOSC.Actions;
using ChatterbOSC.Configuration;
using ChatterbOSC.Parameters;
using ChatterbOSC.Services;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;

namespace ChatterbOSC.Profiles
{
    public class ProfileService
    {
        private readonly IStorageService _storage;
        private readonly string _profilesDirectory;
        private readonly string _universalConfigPath;

        public ProfileService(IStorageService storage, string profilesDirectory, string universalConfigPath)
        {
            _storage = storage;
            _profilesDirectory = profilesDirectory;
            _universalConfigPath = universalConfigPath;
        }
    

        public (bool Success, string? Error) CreateProfile(string profileName, bool inheritUniversal = true)
        {
            if (!IsValidProfileName(profileName)) return (false, "Invalid profile name");

            var profile = Path.Combine(_profilesDirectory, $"{profileName}.json");
            if (_storage.FileExists(profile))
            {
                return (false, "A profile with that name already exists.");
            }

            AvatarConfig config = new()
            {
                InheritUniversal = inheritUniversal
            };

            return _storage.SaveJson(config, profile);
        }

        public (bool Success, string? Error) DuplicateProfile(string sourceName, string destinationName)
        {
            if (!IsValidProfileName(destinationName)) return (false, "Invalid destination name.");

            var destination = Path.Combine(_profilesDirectory, $"{destinationName}.json");

            if (_storage.FileExists(destination))
            {
                return (false, "A profile with the destination name already exists.");
            }

            var (success, data, loadError) = LoadProfile(sourceName);

            if (!success || data == null)
            {
                return (false, loadError);
            }

            return _storage.SaveJson(data, destination);
        }

        public (bool Success, List<string> Profiles, string? Error) GetProfiles()
        {
            var profiles = _storage.GetFiles(_profilesDirectory, "*.json");
            if (!profiles.Success) return (false, [], profiles.Error);

            var names = profiles.Files.Select(file => Path.GetFileNameWithoutExtension(file)).Order(StringComparer.OrdinalIgnoreCase).ToList();

            return (true, names, null);

        }

        public (bool Success, AvatarConfig? Data, string? Error) LoadOrCreateUniversalConfig()
        {
            if (_storage.FileExists(_universalConfigPath))
            {
                return _storage.LoadJson<AvatarConfig>(_universalConfigPath);
            }

            var config = CreateUniversalConfig();
            var (saved, error) = _storage.SaveJson(config, _universalConfigPath);

            if (!saved)
            {
                return (false, null, error);
            }

            return (true, config, null);
        }

        public (bool Success, AvatarConfig? Data, string? Error) LoadProfile(string profileName)
        {
            if (!IsValidProfileName(profileName))
            {
                return (false, null, "Invalid profile name.");
            }

            var profile = Path.Combine(_profilesDirectory, $"{profileName}.json");

            return _storage.LoadJson<AvatarConfig>(profile);
        }

        public static AvatarConfig MergeConfigs(AvatarConfig universalConfig, AvatarConfig avatarConfig)
        {
            AvatarConfig mergedConfig = new();

            mergedConfig.Sliders = MergeParameters(universalConfig.Sliders, avatarConfig.Sliders, avatarConfig.InheritUniversal, slider => new SliderConfig(slider));
            mergedConfig.Toggles = MergeParameters(universalConfig.Toggles, avatarConfig.Toggles, avatarConfig.InheritUniversal, toggle => new ToggleConfig(toggle));
            mergedConfig.Triggers = MergeTriggers(universalConfig, avatarConfig);

            return mergedConfig;
        }
        
        private static bool IsValidProfileName(string name)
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

        private static List<T> MergeParameters<T>(List<T> universalParameters, List<T> avatarParameters, bool inheritUniversal, Func<T, T> copyParameter) where T : IParameterConfig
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

        private static Dictionary<string, List<TriggerAction>> MergeTriggers(AvatarConfig universalConfig, AvatarConfig avatarConfig)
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

        private static TriggerInheritance GetInheritanceMode(AvatarConfig config, string keyword)
        {
            if (!config.InheritanceModes.TryGetValue(keyword, out TriggerInheritance mode))
            {
                return TriggerInheritance.Override;
            }

            return mode;
        }

        private static AvatarConfig CreateUniversalConfig()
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
                ]
            };

            return config;
        }
    }
}
