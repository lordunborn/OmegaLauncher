using OmegaLauncher.Updates.Client;

namespace OmegaLauncher.Updates.Tests
{
    /// <summary>2026-12-26: a Steam Deck player with 200 GB free was refused an update with "835 MB available". The free-space check looked at
    /// Path.GetPathRoot = "/" (the small SteamOS system partition) instead of the partition holding the game folder.</summary>
    public class FreeSpaceMountTests
    {
        private static readonly string[] DeckMounts = { "/", "/home", "/var", "/run/media/deck/SDCARD", "/proc", "/tmp" };

        [Fact]
        public void SteamDeck_GameInHome_UsesHomeNotRoot()
        {
            Assert.Equal("/home", UpdateApplier.PickMount("/home/deck/Games/Marvel Heroes Omega", DeckMounts, StringComparison.Ordinal));
        }

        [Fact]
        public void SteamDeck_GameOnSdCard_UsesTheCard()
        {
            Assert.Equal("/run/media/deck/SDCARD", UpdateApplier.PickMount("/run/media/deck/SDCARD/MHO", DeckMounts, StringComparison.Ordinal));
        }

        [Fact]
        public void PrefixThatIsNotAFolder_DoesNotCount()
        {
            Assert.Equal("/", UpdateApplier.PickMount("/homework/mho", DeckMounts, StringComparison.Ordinal));
            Assert.False(UpdateApplier.IsUnder("/homework", "/home", StringComparison.Ordinal));
            Assert.True(UpdateApplier.IsUnder("/home", "/home", StringComparison.Ordinal));
        }

        [Fact]
        public void Windows_DriveLetters_StillWork()
        {
            string[] drives = { "C:\\", "D:\\" };
            Assert.Equal("D:\\", UpdateApplier.PickMount("d:\\Games\\MHO", drives, StringComparison.OrdinalIgnoreCase));
            Assert.Equal("C:\\", UpdateApplier.PickMount("C:\\Marvel Heroes Omega", drives, StringComparison.OrdinalIgnoreCase));
        }

        [Fact]
        public void FreeSpaceOf_ThisMachine_ReturnsAValue()
        {
            Assert.NotNull(UpdateApplier.FreeSpaceOf(AppContext.BaseDirectory));
        }
    }
}
