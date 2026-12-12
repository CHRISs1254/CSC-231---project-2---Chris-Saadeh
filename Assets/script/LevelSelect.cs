using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

// Put on the LevelSelectPanel (Tools > Build Level Menus does it for you).
// Shows which levels are unlocked. Clicking a button calls GameManager.LoadLevel.
public class LevelSelect : MonoBehaviour
{
    public Button[] buttons;        // one per level, in order
    public TMP_Text[] statusTexts;  // the small text inside each button

    private readonly Color openColor = Color.white;
    private readonly Color lockedColor = new Color(0.45f, 0.45f, 0.5f, 1f);   // greyed out

    // OnEnable runs every time the panel is shown, so it is always up to date
    private void OnEnable()
    {
        for (int i = 0; i < buttons.Length; i++)
        {
            bool unlocked = SaveSystem.IsUnlocked(i);
            bool exists = i < SceneManager.sceneCountInBuildSettings;   // is the level's scene in the build?

            buttons[i].interactable = unlocked && exists;
            buttons[i].image.color = buttons[i].interactable ? openColor : lockedColor;

            if (!unlocked) statusTexts[i].text = "Locked";
            else if (!exists) statusTexts[i].text = "Coming soon";
            else statusTexts[i].text = "Unlocked";
        }
    }
}
