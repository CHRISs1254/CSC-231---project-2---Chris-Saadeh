using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

// Plays all sound effects and the music.
// Every sound is a file in Assets/Resources/Sounds. Other scripts play one by its file name: AudioManager.Play("dash")
// Press M (or click the Mute button) to turn all sound on/off.
public class AudioManager : MonoBehaviour
{
    public static AudioManager instance;

    [Header("Music")]
    public AudioClip music;            // sci_fi_platformer04_main_loop.ogg

    [Header("Volumes")]
    [Range(0f, 1f)] public float musicVolume = 0.4f;

    [Range(0f, 1f)] public float sfxVolume = 0.8f;

    [Header("Mute button text (optional)")]
    public TMP_Text muteText;          // shows "Sound: ON" / "Sound: OFF"

    // static = stays the same after Restart reloads the scene
    private static bool muted = false;

    private static AudioSource sfxSource;      // plays the sound effects
    private static AudioSource variedSource;   // plays sounds you hear all the time (jump, sword...)

    private AudioSource musicSource;           // plays the music on loop
    private Dictionary<string, AudioClip> sounds = new Dictionary<string, AudioClip>();   // file name -> sound

    private void Awake()
    {
        instance = this;

        // Load every sound in the folder and remember it by its name
        foreach (AudioClip clip in Resources.LoadAll<AudioClip>("Sounds"))
            sounds[clip.name] = clip;

        musicSource = gameObject.AddComponent<AudioSource>();

        // The sound effects get their own object that stays when a new scene loads,
        // so the sound of a button isn't cut when the button loads a level. Made only once.
        if (sfxSource == null)
        {
            GameObject speaker = new GameObject("Sound Effects");
            DontDestroyOnLoad(speaker);
            sfxSource = speaker.AddComponent<AudioSource>();
            variedSource = speaker.AddComponent<AudioSource>();
        }
    }

    private void Start()
    {
        // use the volumes the player saved, or the Inspector values the first time
        musicVolume = SaveSystem.GetMusicVolume(musicVolume);
        sfxVolume = SaveSystem.GetSfxVolume(sfxVolume);

        musicSource.clip = music;
        musicSource.loop = true;
        musicSource.volume = musicVolume;
        musicSource.Play();

        // Every button in the level makes a click, even the ones in hidden menus
        foreach (Button button in FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            button.onClick.AddListener(() => Play("click"));

        ApplyMute();
    }

    private void Update()
    {
        if (Keyboard.current.mKey.wasPressedThisFrame)
            ToggleMute();
    }

    // ---------- Other scripts call these ----------

    // Plays one sound by its file name
    public static void Play(string soundName)
    {
        PlayOn(sfxSource, soundName);
    }

    // Same, but a little higher or lower every time, so a sound you hear often doesn't get boring
    public static void PlayVaried(string soundName)
    {
        if (variedSource != null) variedSource.pitch = Random.Range(0.92f, 1.08f);
        PlayOn(variedSource, soundName);
    }

    private static void PlayOn(AudioSource source, string soundName)
    {
        if (instance == null) return;       // no AudioManager in this scene

        if (instance.sounds.TryGetValue(soundName, out AudioClip clip))
            source.PlayOneShot(clip, instance.sfxVolume);
        else
            Debug.LogWarning("No sound called " + soundName);
    }

    // ---------- Volume (the sliders in SettingsMenu call these) ----------

    public void SetMusicVolume(float value)
    {
        musicVolume = value;
        musicSource.volume = value;     // the music is already playing, so change it right away
    }

    public void SetSfxVolume(float value)
    {
        sfxVolume = value;              // every sound effect uses this number when it plays
    }

    // ---------- Mute ----------

    public void ToggleMute()            // the Mute button calls this
    {
        muted = !muted;
        ApplyMute();
    }

    private void ApplyMute()
    {
        AudioListener.volume = muted ? 0f : 1f;   // 0 = silence everything
        if (muteText != null)
            muteText.text = muted ? "Sound: OFF" : "Sound: ON";
    }
}
