using System.Text.Json;

namespace ChatterbOSC.Services
{
    public class JsonStorageService : IStorageService
    {
        private readonly string _configDirectory;
        private readonly JsonSerializerOptions _jsonOptions;

        public JsonStorageService(string configDirectory, JsonSerializerOptions jsonOptions)
        {
            _configDirectory = configDirectory;
            _jsonOptions = jsonOptions;
        }

        public bool FileExists(string filePath)
        {
            string fullPath = Path.GetFullPath(filePath, _configDirectory);
            return File.Exists(fullPath);
        }

        public (bool Success, List<string> Files, string? Error) GetFiles(string directoryPath, string searchPattern)
        {
            try
            {
                string fullPath = Path.GetFullPath(directoryPath, _configDirectory);

                Directory.CreateDirectory(fullPath);

                var files = Directory.GetFiles(fullPath, searchPattern).ToList();

                return (true, files, null);
            }
            catch (Exception err) when (
                err is IOException or UnauthorizedAccessException)
            {
                return (false, [], err.Message);
            }
        }

        public (bool Success, string? Error) SaveJson<T>(T data, string filePath)
        {
            try
            {
                string fullPath = Path.GetFullPath(filePath, _configDirectory);
                string? directory = Path.GetDirectoryName(fullPath);

                if (!string.IsNullOrWhiteSpace(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                string configJson = JsonSerializer.Serialize(data, _jsonOptions);

                File.WriteAllText(fullPath, configJson);
            }
            catch (Exception err) when (
                err is IOException or UnauthorizedAccessException)
            {
                return (false, err.Message);
            }

            return (true, null);
        }

        public (bool Success, T? Data, string? Error) LoadJson<T>(string filePath) where T : class
        {
            try
            {
                string fullPath = Path.GetFullPath(filePath, _configDirectory);
                string configJson = File.ReadAllText(fullPath);

                if (string.IsNullOrWhiteSpace(configJson))
                {
                    return (false, null, "File is empty");
                }

                T? data = JsonSerializer.Deserialize<T>(configJson, _jsonOptions);

                if (data == null)
                {
                    return (false, null, "File contains null");
                }

                return (true, data, null);
            }
            catch (Exception err) when (
                err is IOException or UnauthorizedAccessException or JsonException)
            {
                return (false, null, err.Message);
            }
        }
    }
}