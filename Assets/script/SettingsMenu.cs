using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Put on the SettingsPanel (Tools > Build Level Menus does it for you).
// Two sliders: one for the music, one for the sound effects.
public class SettingsMenu : MonoBehaviour
{
    public Slider musicSlider;
    public Slider sfxSlider;
    public TMP_Text musicText;      // shows "40%"
    public TMP_Text sfxText;

    private float nextTestSound;    // so dragging the slider doesn't play a sound every frame

    // Every time the panel opens: put the sliders where the volumes are now
    private void OnEnable()
    {
        // WithoutNotify = move the slider without calling OnMusicChanged / OnSfxChanged
        musicSlider.SetValueWithoutNotify(AudioManager.instance.musicVolume);
        sfxSlider.SetValueWithoutNotify(AudioManager.instance.sfxVolume);
        UpdateTexts();
    }

    // Every time the panel closes: save
    private void OnDisable()
    {
        SaveSystem.SaveVolumes(musicSlider.value, sfxSlider.value);
    }

    // The sliders call these while you drag them (Slider > On Value Changed)
    public void OnMusicChanged(float value)
    {
        AudioManager.instance.SetMusicVolume(value);
        UpdateTexts();
    }

    public void OnSfxChanged(float value)
    {
        AudioManager.instance.SetSfxVolume(value);
        UpdateTexts();

        // play a sound so you can hear the new volume, at most 5 times a second
        // (unscaled time, because the game is frozen in the menus)
        if (Time.unscaledTime >= nextTestSound)
        {
            AudioManager.instance.PlayCollect();
            nextTestSound = Time.unscaledTime + 0.2f;
        }
    }

    private void UpdateTexts()
    {
        musicText.text = Mathf.RoundToInt(musicSlider.value * 100f) + "%";
        sfxText.text = Mathf.RoundToInt(sfxSlider.value * 100f) + "%";
    }
}
