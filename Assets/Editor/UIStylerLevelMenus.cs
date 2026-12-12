using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using TMPro;

// EDITOR TOOL ONLY - not part of the game. Second half of UIStyler.
// Unity top menu > Tools > Build Level Menus makes the level select and settings screens,
// and adds the Settings and Next Level buttons to the other menus. Running it again is safe.
public static partial class UIStyler
{
    const int LevelCount = 3;
    const string SliderFrameSprite = "32x32-Tilesheet_10";   // dark bar with gold ends
    const string SliderHandleSprite = "32x32-Tilesheet_34";  // red gem
    const float SliderScale = 7f;

    [MenuItem("Tools/Build Level Menus")]
    static void BuildLevelMenus()
    {
        Canvas canvas = Object.FindFirstObjectByType<Canvas>();
        GameManager gm = Object.FindFirstObjectByType<GameManager>();
        if (canvas == null || gm == null || gm.titlePanel == null)
        {
            Debug.LogError("Run Tools > Build Menus first.");
            return;
        }

        Undo.RecordObject(gm, "Build Level Menus");

        // Title: Play, Settings, Quit (and a taller frame, so the 3 buttons fit)
        Place((RectTransform)gm.titlePanel.transform.Find("Frame"), new Vector2(0.5f, 0.5f), new Vector2(0, -110), new Vector2(560, 450));
        PutButton(gm.titlePanel, "Play", 0, gm.StartGame);
        PutButton(gm.titlePanel, "Settings", -110, gm.OpenSettings);
        PutButton(gm.titlePanel, "Quit", -220, gm.QuitGame);

        // Pause: Resume, Restart, Settings, Quit
        PutButton(gm.pausePanel, "Resume", 70, gm.Resume);
        PutButton(gm.pausePanel, "Restart", -35, gm.Restart);
        PutButton(gm.pausePanel, "Settings", -140, gm.OpenSettings);
        PutButton(gm.pausePanel, "Quit", -245, gm.QuitToTitle);

        // Win: Next Level, Play Again, Menu
        gm.nextLevelButton = PutButton(gm.winPanel, "Next Level", 20, gm.NextLevel);
        PutButton(gm.winPanel, "Play Again", -90, gm.Restart);
        PutButton(gm.winPanel, "Menu", -200, gm.QuitToTitle);

        gm.levelSelectPanel = BuildLevelSelect(gm, canvas);
        gm.settingsPanel = BuildSettings(gm, canvas);        // made last = drawn on top of the other menus

        // Same look as the other menus
        foreach (GameObject panel in new[] { gm.titlePanel, gm.pausePanel, gm.winPanel, gm.levelSelectPanel, gm.settingsPanel })
        {
            foreach (Button b in panel.GetComponentsInChildren<Button>(true))
                StyleButton(b, LoadSprite(ButtonSprite), LoadSprite(ButtonHoverSprite), canvas);
            foreach (TMP_Text t in panel.GetComponentsInChildren<TMP_Text>(true))
                if (!t.name.EndsWith("Percent"))             // the gothic font has no numbers
                    t.font = GetFont();
        }

        EditorUtility.SetDirty(gm);
        EditorSceneManager.MarkSceneDirty(canvas.gameObject.scene);
        Debug.Log("Level menus built! Press Ctrl+S to save the scene.");
    }

    // For testing: forget the unlocked levels and the volumes
    [MenuItem("Tools/Reset Saved Progress")]
    static void ResetProgress()
    {
        PlayerPrefs.DeleteAll();
        Debug.Log("Saved progress deleted.");
    }

    // ---------- Level select ----------
    static GameObject BuildLevelSelect(GameManager gm, Canvas canvas)
    {
        GameObject p = NewScreen("LevelSelectPanel", "Select Level", canvas, new Vector2(1300, 750));
        LevelSelect select = p.AddComponent<LevelSelect>();
        select.buttons = new Button[LevelCount];
        select.statusTexts = new TMP_Text[LevelCount];

        for (int i = 0; i < LevelCount; i++)
        {
            // big square buttons side by side: -370, 0, 370
            GameObject b = NewUI("Level" + (i + 1) + "Button", p.transform);
            Place((RectTransform)b.transform, new Vector2(0.5f, 0.5f), new Vector2((i - 1) * 370, 0), new Vector2(330, 260));
            b.AddComponent<Image>();
            select.buttons[i] = b.AddComponent<Button>();
            UnityEventTools.AddIntPersistentListener(select.buttons[i].onClick, gm.LoadLevel, i);   // sends the level number

            TMP_Text label = NewText(b.transform, "Text", "Level " + SoulCounter.Number(i + 1), 64, gold, TextAlignmentOptions.Center);
            Place(label.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 35), new Vector2(310, 90));

            select.statusTexts[i] = NewText(b.transform, "Status", "Locked", 38, Color.white, TextAlignmentOptions.Center);
            Place(select.statusTexts[i].rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -50), new Vector2(310, 60));
        }

        NewButton(p.transform, "Back", new Vector2(0, -255), gm.BackToTitle);
        return p;
    }

    // ---------- Settings ----------
    static GameObject BuildSettings(GameManager gm, Canvas canvas)
    {
        GameObject p = NewScreen("SettingsPanel", "Settings", canvas, new Vector2(1300, 640));
        SettingsMenu menu = p.AddComponent<SettingsMenu>();

        menu.musicSlider = NewSlider(p.transform, "Music", 105, out menu.musicText);
        UnityEventTools.AddPersistentListener(menu.musicSlider.onValueChanged, menu.OnMusicChanged);

        menu.sfxSlider = NewSlider(p.transform, "Effects", 5, out menu.sfxText);
        UnityEventTools.AddPersistentListener(menu.sfxSlider.onValueChanged, menu.OnSfxChanged);

        // Sound ON / OFF button (same as pressing M). AudioManager writes the text.
        AudioManager audio = Object.FindFirstObjectByType<AudioManager>();
        if (audio != null)
        {
            NewButton(p.transform, "Sound: ON", new Vector2(0, -105), audio.ToggleMute);
            Undo.RecordObject(audio, "Build Level Menus");
            audio.muteText = p.transform.Find("Sound: ONButton").GetComponentInChildren<TMP_Text>(true);
            audio.muteText.transform.parent.name = "MuteButton";
            EditorUtility.SetDirty(audio);
        }

        NewButton(p.transform, "Back", new Vector2(0, -215), gm.CloseSettings);
        return p;
    }

    // One row: name on the left, slider in the middle, percent on the right
    static Slider NewSlider(Transform parent, string label, float y, out TMP_Text percent)
    {
        float s = SliderScale;
        TMP_Text name = NewText(parent, label + "Label", label, 56, gold, TextAlignmentOptions.Right);
        PlaceWithPivot(name.rectTransform, new Vector2(1, 0.5f), new Vector2(-310, y), new Vector2(260, 80));

        percent = NewText(parent, label + "Percent", "100%", 46, Color.white, TextAlignmentOptions.Left);
        PlaceWithPivot(percent.rectTransform, new Vector2(0, 0.5f), new Vector2(360, y), new Vector2(180, 80));

        // The bar (this picture also catches the mouse clicks)
        Sprite frameSprite = LoadSprite(SliderFrameSprite);
        GameObject bar = NewImage(label + "Slider", parent, frameSprite);
        bar.GetComponent<Image>().raycastTarget = true;
        Vector2 size = new Vector2(frameSprite.rect.width * s, frameSprite.rect.height * s);
        Place((RectTransform)bar.transform, new Vector2(0.5f, 0.5f), new Vector2(20, y), size);

        // An invisible box over the dark middle of the bar (same inside as the dash bar).
        // The Slider stretches the fill and the gem to this box, so they stay inside the frame.
        GameObject inside = NewUI("Inside", bar.transform);
        Vector2 insideSize = new Vector2(size.x - 24 * s, 5 * s);
        Place((RectTransform)inside.transform, Vector2.zero, new Vector2(12 * s, 2 * s), insideSize);

        Image fill = NewImage("Fill", inside.transform, LoadSprite(DashFillSprite)).GetComponent<Image>();
        Stretch(fill.rectTransform);
        fill.type = Image.Type.Filled;                       // the Slider changes its Fill Amount
        fill.fillMethod = Image.FillMethod.Horizontal;

        // The gem you drag
        Sprite gem = LoadSprite(SliderHandleSprite);
        Image handle = NewImage("Handle", inside.transform, gem).GetComponent<Image>();
        handle.raycastTarget = true;
        handle.rectTransform.sizeDelta = new Vector2(gem.rect.width * 4, gem.rect.height * 4 - insideSize.y);   // the Slider stretches it by the box's height

        Slider slider = bar.AddComponent<Slider>();
        slider.transition = Selectable.Transition.None;
        slider.targetGraphic = handle;
        slider.fillRect = fill.rectTransform;
        slider.handleRect = handle.rectTransform;
        slider.value = 1f;                                   // goes from 0 to 1, like the volumes
        return slider;
    }

    // ---------- Helpers ----------

    // A dark full-screen panel with a frame and a heading, hidden at the start
    static GameObject NewScreen(string name, string heading, Canvas canvas, Vector2 frameSize)
    {
        Transform old = canvas.transform.Find(name);
        if (old != null) Undo.DestroyObjectImmediate(old.gameObject);

        GameObject p = NewUI(name, canvas.transform);
        p.SetActive(false);
        Stretch((RectTransform)p.transform);
        p.AddComponent<Image>().color = dim;
        AddFrame(p, LoadSprite(PanelSprite), canvas, Vector2.zero, frameSize);

        TMP_Text t = NewText(p.transform, "TitleText", heading, 80, pink, TextAlignmentOptions.Center);
        Place(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, frameSize.y / 2 - 110), new Vector2(1100, 120));
        return p;
    }

    // Moves a menu button to a height, or makes it if the menu doesn't have it yet
    static GameObject PutButton(GameObject menu, string label, float y, UnityAction action)
    {
        string name = label.Replace(" ", "") + "Button";
        Transform b = menu.transform.Find(name);
        if (b == null)
        {
            NewButton(menu.transform, label, Vector2.zero, action);
            b = menu.transform.Find(label + "Button");
            b.name = name;

            Transform ashes = menu.transform.Find("Ashes");
            if (ashes != null) ashes.SetAsLastSibling();     // keep the ashes in front of the buttons
        }
        Place((RectTransform)b, new Vector2(0.5f, 0.5f), new Vector2(0, y), new Vector2(380, 85));
        return b.gameObject;
    }
}
