using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using TMPro;

// One manager for every screen: title, level select, settings, pause, game over, level complete, and the HUD.
// Every level scene has its own GameManager.
public class GameManager : MonoBehaviour
{
    public static GameManager instance;      // lets other scripts call GameManager.instance.Win() etc.

    [Header("Screens (panels inside the Canvas)")]
    public GameObject titlePanel;

    public GameObject pausePanel;
    public GameObject gameOverPanel;
    public GameObject winPanel;
    public GameObject controlsPanel;         // "How to Play" screen, shown before Level 1
    public GameObject levelSelectPanel;      // shown after pressing Play
    public GameObject settingsPanel;         // music and sound effect volume, opened from title or pause
    public GameObject nextLevelButton;       // on the win screen, hidden when there is no next level
    public GameObject hud;                   // the in-game UI (health bar, lives, souls, objective)

    [Header("HUD")]
    public TMP_Text livesText;               // shows "Lives: 3"

    public PlayerHealth player;              // drag the Player here

    // What to show when a scene has just loaded.
    // static = survives loading a scene, so Restart can skip the title.
    private enum StartScreen
    { Title, Controls, Playing }

    private static StartScreen startScreen = StartScreen.Title;

    private bool playing;                    // true while the player is actually playing
    private bool paused;
    private PlayerMovement movement;

    // This level's number = its place in the Build Profiles scene list (0 = Level 1)
    private int CurrentLevel => SceneManager.GetActiveScene().buildIndex;

    private void Awake()
    {
        instance = this;
    }

    private void Start()
    {
        movement = player.GetComponent<PlayerMovement>();

        HideAll();
        // The title is only in the first scene. Pressing Play in Unity inside another level starts that level right away.
        if (startScreen == StartScreen.Title && CurrentLevel == 0)
        {
            titlePanel.SetActive(true);
            Freeze(true);                    // game waits behind the title
        }
        else if (startScreen == StartScreen.Controls && controlsPanel != null)
        {
            controlsPanel.SetActive(true);
            Freeze(true);                    // game waits behind the controls
        }
        else
        {
            BeginPlaying();                  // came from Restart or a later level: play right away
        }
    }

    private void Update()
    {
        // HUD: keep lives up to date (health is shown by the HealthBar at the top)
        if (livesText != null)
            livesText.text = "Lives: " + SoulCounter.Number(player.Lives);   // number in the normal font (see SoulCounter)

        // Esc goes back one screen, or opens/closes the pause menu while playing
        if (Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (settingsPanel.activeSelf) CloseSettings();
            else if (levelSelectPanel.activeSelf) BackToTitle();
            else if (paused) Resume();
            else if (playing) Pause();
        }

        // On the controls screen, Enter works like the Start button
        if (controlsPanel != null && controlsPanel.activeSelf
            && (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.numpadEnterKey.wasPressedThisFrame))
            BeginPlaying();
    }

    // ---------- Buttons call these (Button > On Click) ----------

    // Title screen > Play: choose a level (the game stays frozen behind it)
    public void StartGame()
    {
        HideAll();
        levelSelectPanel.SetActive(true);
    }

    // Level select > Back
    public void BackToTitle()
    {
        HideAll();
        titlePanel.SetActive(true);
    }

    // Level select > a level button (0 = Level 1)
    public void LoadLevel(int level)
    {
        if (!SaveSystem.IsUnlocked(level) || !LevelExists(level)) return;

        // Level 1 shows the controls first, the other levels start right away
        startScreen = level == 0 ? StartScreen.Controls : StartScreen.Playing;
        LoadScene(level);
    }

    // Win screen > Next Level
    public void NextLevel()
    {
        LoadLevel(CurrentLevel + 1);
    }

    // Title or pause > Settings. It opens on top, so closing it shows the menu you came from.
    public void OpenSettings()
    {
        settingsPanel.SetActive(true);
    }

    public void CloseSettings()
    {
        settingsPanel.SetActive(false);
    }

    // Controls screen > Start (or Enter): the game really starts
    public void BeginPlaying()
    {
        HideAll();
        hud.SetActive(true);                 // health bar, lives, souls and the objective
        playing = true;
        Freeze(false);
    }

    public void Pause()
    {
        paused = true;
        pausePanel.SetActive(true);
        Freeze(true);
    }

    public void Resume()
    {
        paused = false;
        pausePanel.SetActive(false);
        Freeze(false);
    }

    public void Restart()
    {
        startScreen = StartScreen.Playing;   // skip the title after reloading
        LoadScene(CurrentLevel);
    }

    public void QuitToTitle()
    {
        startScreen = StartScreen.Title;     // show the title after loading
        LoadScene(0);                        // the title screen is in the first scene
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;   // in the editor: stop Play mode
#else
        Application.Quit();                                 // in the built game: close the window
#endif
    }

    // ---------- Other scripts call these ----------

    public void GameOver()                   // PlayerHealth calls this when lives hit 0
    {
        playing = false;
        hud.SetActive(false);
        gameOverPanel.SetActive(true);
        AudioManager.Play("game over");
        Freeze(true);
    }

    public void StartCutscene()              // the ending calls this: no pause menu, no HUD, no controls
    {
        playing = false;
        hud.SetActive(false);
        movement.enabled = false;
    }

    public void Win()                        // LevelGoal calls this when the player reaches the end
    {
        playing = false;
        hud.SetActive(false);

        SaveSystem.UnlockLevel(CurrentLevel + 1);                    // saved, even after closing the game
        nextLevelButton.SetActive(LevelExists(CurrentLevel + 1));    // no next level = no button

        winPanel.SetActive(true);
        Freeze(true);
    }

    // ---------- Helpers ----------

    // Is there a scene with this number in Build Profiles?
    private bool LevelExists(int level)
    {
        return level < SceneManager.sceneCountInBuildSettings;
    }

    private void LoadScene(int level)
    {
        Time.timeScale = 1f;                 // the menus freeze time, so unfreeze it first
        SceneManager.LoadScene(level);
    }

    private void HideAll()
    {
        titlePanel.SetActive(false);
        pausePanel.SetActive(false);
        gameOverPanel.SetActive(false);
        winPanel.SetActive(false);
        if (controlsPanel != null) controlsPanel.SetActive(false);
        levelSelectPanel.SetActive(false);
        settingsPanel.SetActive(false);
        hud.SetActive(false);
    }

    // Stops time and turns off player input, so you can't jump or dash behind a menu
    private void Freeze(bool frozen)
    {
        Time.timeScale = frozen ? 0f : 1f;
        movement.enabled = !frozen;
    }
}