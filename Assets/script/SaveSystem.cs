using UnityEngine;

// Everything the game remembers after you close it: unlocked levels and the two volumes.
// PlayerPrefs is Unity's small built-in save file. It works in the browser (WebGL) too.
// static = no object needed in the scene, any script can call SaveSystem.IsUnlocked(1) etc.
// Levels are counted from 0, like the scene list in Build Profiles: 0 = Level 1, 1 = Level 2, 2 = Level 3.
public static class SaveSystem
{
    private const string LevelKey = "HighestLevel";
    private const string MusicKey = "MusicVolume";
    private const string SfxKey = "SfxVolume";

    // ---------- Levels ----------

    public static bool IsUnlocked(int level)
    {
        return level <= PlayerPrefs.GetInt(LevelKey, 0);   // nothing saved yet = 0 = only Level 1 is open
    }

    public static void UnlockLevel(int level)
    {
        if (IsUnlocked(level)) return;                     // replaying an old level must not lock the later ones
        PlayerPrefs.SetInt(LevelKey, level);
        PlayerPrefs.Save();                                // write it now, in case the game is closed
    }

    // ---------- Volumes (0 to 1) ----------

    // defaultValue = what to use when the player never changed it
    public static float GetMusicVolume(float defaultValue)
    {
        return PlayerPrefs.GetFloat(MusicKey, defaultValue);
    }

    public static float GetSfxVolume(float defaultValue)
    {
        return PlayerPrefs.GetFloat(SfxKey, defaultValue);
    }

    public static void SaveVolumes(float music, float sfx)
    {
        PlayerPrefs.SetFloat(MusicKey, music);
        PlayerPrefs.SetFloat(SfxKey, sfx);
        PlayerPrefs.Save();
    }
}
