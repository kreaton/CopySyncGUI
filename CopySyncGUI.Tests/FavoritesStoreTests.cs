using CopySyncGUI.Models;
using CopySyncGUI.Services;

namespace CopySyncGUI.Tests;

public class FavoritesStoreTests
{
    [Fact]
    public void Favorites_survive_save_and_load()
    {
        var folder = Path.Combine(Path.GetTempPath(), "CopySyncGUI.Tests", Guid.NewGuid().ToString("N"));
        try
        {
            var store = new FavoritesStore(folder);
            var fav = new Favorite
            {
                Name = "Backup",
                Settings = CommandParser.Parse(@"robocopy C:\a D:\b /MIR /XD bin obj /R:3"),
            };
            store.SaveFavorites([fav]);

            var loaded = Assert.Single(store.LoadFavorites());
            Assert.Equal("Backup", loaded.Name);
            Assert.Equal(CommandBuilder.BuildCommandLine(fav.Settings), CommandBuilder.BuildCommandLine(loaded.Settings));
            Assert.True(loaded.Settings.Options.ContainsKey("mode"));   // case-insensitive after loading
        }
        finally
        {
            try { Directory.Delete(folder, true); } catch { }
        }
    }
}
