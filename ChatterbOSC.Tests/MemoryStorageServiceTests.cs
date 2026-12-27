using ChatterbOSC.Configuration;
using ChatterbOSC.Services;

namespace ChatterbOSC.Tests
{
    public class MemoryStorageServiceTests
    {
        [Fact]
        public void SaveJson_ValidData_ReturnsSuccess()
        {
            IStorageService storage = new MemoryStorageService();

            var result = storage.SaveJson(new AvatarConfig(), "Greens.json");

            Assert.True(result.Success);
            Assert.Null(result.Error);
        }

        [Fact]
        public void LoadJson_MissingFile_ReturnsFailure()
        {
            IStorageService storage = new MemoryStorageService();

            var result = storage.LoadJson<AvatarConfig>("Beans.json");

            Assert.False(result.Success);
            Assert.Null(result.Data);
            Assert.Equal("File does not exist.", result.Error);
        }

        [Fact]
        public void SaveJson_ModifiedOriginal_PreservesSavedData()
        {
            IStorageService storage = new MemoryStorageService();
            var original = new AvatarConfig()
            {
                InheritUniversal = true
            };

            storage.SaveJson(original, "Potatoes.json");
            original.InheritUniversal = false;
            var loaded = storage.LoadJson<AvatarConfig>("Potatoes.json");

            Assert.True(loaded.Success);
            Assert.NotNull(loaded.Data);
            Assert.True(loaded.Data.InheritUniversal);
            Assert.False(original.InheritUniversal);
            Assert.NotSame(original, loaded.Data);
        }

        [Fact]
        public void SaveJson_ExistingFile_OverwritesData()
        {
            IStorageService storage = new MemoryStorageService();
            var source = new AvatarConfig()
            {
                InheritUniversal = true
            };
            var overwrite = new AvatarConfig()
            {
                InheritUniversal = false
            };

            var saveSource = storage.SaveJson(source, "Tomatoes.json");
            var saveOverwrite = storage.SaveJson(overwrite, "Tomatoes.json");
            var loaded = storage.LoadJson<AvatarConfig>("Tomatoes.json");

            Assert.True(saveSource.Success);
            Assert.True(saveOverwrite.Success);
            Assert.True(loaded.Success);
            Assert.NotNull(loaded.Data);
            Assert.Equal(overwrite.InheritUniversal, loaded.Data.InheritUniversal);
        }
    }
}
