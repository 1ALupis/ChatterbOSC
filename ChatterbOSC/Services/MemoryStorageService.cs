using System;
using System.Collections.Generic;
using System.IO.Enumeration;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;

namespace ChatterbOSC.Services
{
    public class MemoryStorageService : IStorageService
    {
        private readonly Dictionary<string, string> _files = new(StringComparer.Ordinal);

        public bool FileExists(string filePath)
        {
            return _files.ContainsKey(filePath);
        }

        public (bool Success, List<string> Files, string? Error) GetFiles(string directoryPath, string searchPattern)
        {
            List<string> files = new();

            foreach (var file in _files.Keys)
            {
                if (Path.GetDirectoryName(file) == directoryPath && FileSystemName.MatchesSimpleExpression(searchPattern, Path.GetFileName(file), ignoreCase: false))
                {
                    files.Add(file);
                }
            }

            return (true, files, null);
        }

        public (bool Success, string? Error) SaveJson<T>(T data, string filePath)
        {
            var json = JsonSerializer.Serialize(data);

            _files[filePath] = json;

            return (true, null);
        }

        public (bool Success, T? Data, string? Error) LoadJson<T>(string filePath) where T : class
        {
            if(!_files.TryGetValue(filePath, out string? json))
            {
                return (false, null, "File does not exist.");
            }

            T? data = JsonSerializer.Deserialize<T>(json);

            if (data == null)
            {
                return (false, null, "File contains null");
            }

            return (true, data, null);

        }
    }
}
