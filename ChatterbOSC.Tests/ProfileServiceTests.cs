using ChatterbOSC.Profiles;
using ChatterbOSC.Services;
using System;
using System.Collections.Generic;
using System.Text;

namespace ChatterbOSC.Tests
{
    public class ProfileServiceTests
    {
        [Theory]
        [InlineData("Heroid", true)]
        [InlineData("Beans", true)]
        [InlineData("Heroid Streaming", true)]
        [InlineData("../Nyom", false)]
        [InlineData("..", false)]
        [InlineData(".", false)]
        [InlineData("", false)]
        [InlineData(" ", false)]
        public void CreateProfile_VariousNames_ReturnsExpectedResult(string profileName, bool expectedSuccess)
        {
            IStorageService storage = new MemoryStorageService();
            ProfileService profiles = new(storage, "Profiles", "Universal.json");

            var create = profiles.CreateProfile(profileName);

            Assert.Equal(expectedSuccess, create.Success);
        }

        [Fact]
        public void CreateProfile_ExistingProfile_ReturnsFailure()
        {
            IStorageService storage = new MemoryStorageService();
            ProfileService profiles = new(storage, "Profiles", "Universal.json");
            var create = profiles.CreateProfile("Beans");

            var again = profiles.CreateProfile("Beans");
            var result = profiles.GetProfiles();

            Assert.True(create.Success);
            Assert.False(again.Success);
            Assert.Equal("A profile with that name already exists.", again.Error);
            Assert.True(result.Success);
            Assert.Single(result.Profiles);
        }

        [Fact]
        public void DuplicateProfile_ValidSource_CreatesIndependentCopy()
        {
            IStorageService storage = new MemoryStorageService();
            ProfileService profiles = new(storage, "Profiles", "Universal.json");
            var init = profiles.CreateProfile("Beans", false);

            var duplicate = profiles.DuplicateProfile("Beans", "Greens");
            var loadBeans = profiles.LoadProfile("Beans");
            var loadGreens = profiles.LoadProfile("Greens");
            var result = profiles.GetProfiles();

            Assert.True(init.Success);
            Assert.True(duplicate.Success);
            Assert.True(loadBeans.Success);
            Assert.NotNull(loadBeans.Data);
            Assert.False(loadBeans.Data.InheritUniversal);
            Assert.True(loadGreens.Success);
            Assert.NotNull(loadGreens.Data);
            Assert.False(loadGreens.Data.InheritUniversal);
            Assert.NotSame(loadBeans.Data, loadGreens.Data);
            Assert.Equal(2, result.Profiles.Count);
        }
    }
}
