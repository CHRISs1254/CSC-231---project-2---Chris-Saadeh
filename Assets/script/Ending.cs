using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

// The last cutscene. The boss's portal (LevelGoal) makes this prefab when Jack walks in.
// Jack goes through, the souls are free... but he becomes the new statue of the graveyard.
public class Ending : MonoBehaviour
{
    [Header("Story (change the words here)")]
    public string line1 = "The souls are free.";
    public string line2 = "But the curse never left.";
    public string line3 = "It only needed a new statue.";
    public float readTime = 2.5f;       // how long each line stays

    [Header("Parts")]
    public RectTransform topBar;        // black bars, like in a movie
    public RectTransform bottomBar;
    public Image black;                 // covers the whole screen
    public TMP_Text text;
    public GameObject statue;           // Jack on the stone block: the stone picture, with the coloured one on top
    public Transform colorMask;         // the coloured Jack is only visible inside this square
    public ParticleSystem dust;
    public GameObject eyes;             // its red eyes, off at first
    public FreedSoul freedSoul;         // prefab: the souls that fly away
    public LayerMask groundLayer;

    private CameraFollow cam;
    private bool finished;

    // LevelGoal calls this
    public void Play(PlayerMovement player, GameObject portal)
    {
        cam = Camera.main.GetComponent<CameraFollow>();
        GameManager.instance.StartCutscene();               // no controls, no HUD
        StartCoroutine(Story(player, portal));
    }

    private void Update()
    {
        if (Keyboard.current.enterKey.wasPressedThisFrame)  // Enter = skip
            Finish();
    }

    // The whole cutscene, step by step
    private IEnumerator Story(PlayerMovement player, GameObject portal)
    {
        // 1. Jack floats into the portal and gets smaller
        player.GetComponent<Rigidbody2D>().simulated = false;         // no gravity, nothing can hurt him
        player.PlayAnim("fall");
        AudioManager.Play("portal");   // SOUND: he goes through the portal

        Vector3 from = player.transform.position;
        Vector3 size = player.transform.localScale;
        for (float t = 0f; t < 1f; t += Time.deltaTime)
        {
            player.transform.position = Vector3.Lerp(from, portal.transform.position, t);
            player.transform.localScale = size * (1f - t);
            MoveBars(t);
            yield return null;
        }
        player.gameObject.SetActive(false);

        // 2. The portal closes and the last souls fly away
        Vector3 portalSize = portal.transform.localScale;
        for (float t = 0f; t < 0.5f; t += Time.deltaTime)
        {
            portal.transform.localScale = portalSize * (1f - t / 0.5f);
            yield return null;
        }
        portal.SetActive(false);
        cam.Shake(0.3f, 0.1f);
        for (int i = 0; i < 8; i++)
        {
            Vector3 near = new Vector3(Random.Range(-4f, 4f), Random.Range(-2.5f, 0f), 0f);
            Instantiate(freedSoul, transform.position + near, Quaternion.identity);
        }
        AudioManager.Play("souls free");
        yield return Say(line1);

        // 3. Black screen
        yield return FadeBlack(0f, 1f, 1f);
        yield return Say(line2);

        // 4. The same place, but now Jack stands on a stone block
        RaycastHit2D floor = Physics2D.Raycast(transform.position, Vector2.down, 10f, groundLayer);
        statue.transform.position = new Vector3(transform.position.x, floor.point.y, 0f);
        statue.SetActive(true);
        cam.target = statue.transform;                                // the camera looks at the statue
        cam.lookAhead = 0f;
        cam.offset = new Vector2(0f, 3f);
        yield return new WaitForSeconds(0.8f);                        // time for the camera to get there
        yield return FadeBlack(1f, 0f, 1.5f);
        yield return new WaitForSeconds(0.7f);

        // 5. He turns to stone, from his feet to his head
        yield return TurnToStone(2.2f);
        yield return Say(line3);

        // 6. Its eyes open, like the boss's eyes
        eyes.SetActive(true);
        cam.Shake(0.6f, 0.08f);
        AudioManager.Play("statue eyes");   // SOUND: the statue is alive
        yield return new WaitForSeconds(2f);

        Finish();
    }

    // The End: black screen, then the win screen with its buttons
    private void Finish()
    {
        if (finished) return;
        finished = true;
        StopAllCoroutines();
        text.text = "";
        black.color = Color.black;
        topBar.gameObject.SetActive(false);
        bottomBar.gameObject.SetActive(false);

        GameManager.instance.Win();
        GameManager.instance.winPanel.GetComponentInChildren<TMP_Text>().text = "The End";   // the title of the win screen
    }

    // ---------- Helpers ----------

    // The square moves up, so the colours disappear from the feet first and the stone shows
    private IEnumerator TurnToStone(float seconds)
    {
        dust.Play();
        cam.Shake(seconds, 0.04f);
        AudioManager.Play("turn to stone");
        Vector3 start = colorMask.position;
        for (float t = 0f; t < seconds; t += Time.deltaTime)
        {
            colorMask.position = start + Vector3.up * colorMask.localScale.y * (t / seconds);
            yield return null;
        }
        colorMask.gameObject.SetActive(false);
        dust.Stop();
    }

    // Shows one line: fade in, wait, fade out
    private IEnumerator Say(string line)
    {
        text.text = line;
        for (float t = 0f; t < 0.5f; t += Time.deltaTime)
        {
            text.alpha = t / 0.5f;
            yield return null;
        }
        text.alpha = 1f;
        yield return new WaitForSeconds(readTime);
        for (float t = 0f; t < 0.5f; t += Time.deltaTime)
        {
            text.alpha = 1f - t / 0.5f;
            yield return null;
        }
        text.text = "";
    }

    // 0 = see the game, 1 = all black
    private IEnumerator FadeBlack(float from, float to, float seconds)
    {
        for (float t = 0f; t < seconds; t += Time.deltaTime)
        {
            black.color = new Color(0f, 0f, 0f, Mathf.Lerp(from, to, t / seconds));
            yield return null;
        }
        black.color = new Color(0f, 0f, 0f, to);
    }

    // 0 = bars outside the screen, 1 = bars fully in
    private void MoveBars(float amount)
    {
        float height = topBar.rect.height;
        topBar.anchoredPosition = new Vector2(0f, height * (1f - amount));
        bottomBar.anchoredPosition = new Vector2(0f, -height * (1f - amount));
    }
}
