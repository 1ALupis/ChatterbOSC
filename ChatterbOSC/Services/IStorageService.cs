using System;
using System.Collections.Generic;
using System.Text;

namespace ChatterbOSC.Services
{
    public interface IStorageService
    {
        (bool Success, string? Error) SaveJson<T>(T data, string filePath);
        (bool Success, T? Data, string? Error) LoadJson<T>(string filePath) where T : class;
        bool FileExists(string filePath);
        (bool Success, List<string> Files, string? Error) GetFiles(string directoryPath, string searchPattern);
    }
}
