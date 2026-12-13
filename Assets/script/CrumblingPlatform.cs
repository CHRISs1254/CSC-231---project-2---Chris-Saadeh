using UnityEngine;

// A platform that shakes when the player lands on it, falls, and comes back later.
public class CrumblingPlatform : MonoBehaviour
{
    public float shakeTime = 0.6f;      // seconds between landing and falling
    public float respawnTime = 2.5f;    // seconds until it comes back
    public Transform picture;           // the child with the sprite (only the picture shakes, not the collider)
    public ParticleSystem crumbs;       // small stones that drop while it shakes

    private enum State
    { Solid, Shaking, Gone }

    private State state = State.Solid;
    private float timer;
    private float fallSpeed;
    private Collider2D col;
    private SpriteRenderer sr;

    private void Start()
    {
        col = GetComponent<Collider2D>();
        sr = picture.GetComponent<SpriteRenderer>();
    }

    // Runs while something touches the platform
    private void OnCollisionStay2D(Collision2D collision)
    {
        if (state != State.Solid) return;
        if (collision.collider.GetComponent<PlayerHealth>() == null) return;

        // Only when the player's feet are on top, not when he bumps it from the side or below
        if (collision.collider.bounds.min.y < col.bounds.max.y - 0.1f) return;

        state = State.Shaking;
        timer = shakeTime;
        crumbs.Play();
        AudioManager.Play("platform crumble");
    }

    private void Update()
    {
        timer -= Time.deltaTime;

        if (state == State.Shaking)
        {
            picture.localPosition = new Vector3(Random.Range(-0.07f, 0.07f), 0f, 0f);

            if (timer <= 0f)
            {
                state = State.Gone;
                timer = respawnTime;
                fallSpeed = 0f;
                col.enabled = false;         // nothing to stand on anymore
                crumbs.Stop();
            }
        }
        else if (state == State.Gone)
        {
            // Fall faster and faster, and fade out
            fallSpeed += 30f * Time.deltaTime;
            picture.localPosition += Vector3.down * fallSpeed * Time.deltaTime;
            float alpha = Mathf.MoveTowards(sr.color.a, 0f, 2f * Time.deltaTime);
            sr.color = new Color(1f, 1f, 1f, alpha);

            if (timer <= 0f)
            {
                state = State.Solid;         // back to normal
                picture.localPosition = Vector3.zero;
                sr.color = Color.white;
                col.enabled = true;
            }
        }
    }
}
