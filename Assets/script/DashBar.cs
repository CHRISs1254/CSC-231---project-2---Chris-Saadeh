using UnityEngine;
using UnityEngine.UI;

// Put on the dash bar under the health bar (Tools > Style UI does it for you).
// The bar empties when the player dashes and fills back up during the cooldown. Full = you can dash again.
public class DashBar : MonoBehaviour
{
    public PlayerMovement player;   // the Player
    public Image fill;              // the blue bar (Image Type = Filled)
    public Color readyColor = Color.white;                          // normal blue: dash is ready
    public Color waitColor = new Color(0.55f, 0.55f, 0.65f, 1f);    // darker blue: not ready yet

    private void Update()
    {
        if (player == null || fill == null) return;

        fill.fillAmount = player.DashCharge;
        fill.color = player.DashReady ? readyColor : waitColor;
    }
}
