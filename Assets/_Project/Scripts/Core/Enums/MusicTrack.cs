namespace SurfAndSubmerge.Core.Enums
{
    /// <summary>
    /// Every musical mood the game can be in, decoupled from clips — the MusicLibrary asset
    /// maps each track to its loop, and the MusicDirector decides which one should play from
    /// the live game state (menu, weather, tsunami, dive) with smooth crossfades.
    /// </summary>
    public enum MusicTrack
    {
        MainMenu,   // Rahatlatıcı tropikal
        Day,        // Enerjik yaz teması
        Sunset,     // Sakin elektronik
        Night,      // Neon synthwave
        Storm,      // Gerilim
        Tsunami,    // Yüksek tempolu aksiyon
        Underwater  // Boğuk, atmosferik, gizemli ambient
    }
}
