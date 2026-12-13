using UnityEngine;

// Looks like a normal soul, but it shakes a little. If the player comes close,
// it turns red, chases him and explodes. One sword hit kills it (EnemyHealth).
public class CursedSoul : MonoBehaviour
{
    public float wakeRange = 4f;        // wakes up when the player is this close
    public float warningTime = 0.5f;    // turns red and shakes hard before chasing
    public float speed = 5.5f;          // slower than the player (8), so you can outrun it
    public float chaseTime = 3f;        // explodes after this long, even if it didn't reach you
    public float explodeRange = 1.5f;   // the explosion hurts this far
    public Color angryColor = new Color(1f, 0.35f, 0.35f);
    public GameObject explosion;        // particle burst prefab

    private enum State
    { Waiting, Warning, Chasing }

    private State state = State.Waiting;
    private float timer;
    private Vector3 home;
    private PlayerHealth player;
    private Collider2D playerBody;
    private SpriteRenderer sr;

    private void Start()
    {
        player = FindFirstObjectByType<PlayerHealth>();
        playerBody = player.GetComponent<Collider2D>();
        sr = GetComponent<SpriteRenderer>();
        home = transform.position;
    }

    private void Update()
    {
        timer -= Time.deltaTime;

        switch (state)
        {
            case State.Waiting:
                Shake(0.04f);                        // the small shake is the clue
                if (DistanceToPlayer() < wakeRange)
                {
                    state = State.Warning;
                    timer = warningTime;
                    sr.color = angryColor;
                }
                break;

            case State.Warning:
                Shake(0.12f);
                if (timer <= 0f)
                {
                    state = State.Chasing;
                    timer = chaseTime;
                    if (AudioManager.instance != null)
                        AudioManager.instance.PlayGhostAttack();   // SOUND: swoop
                }
                break;

            case State.Chasing:
                transform.position = Vector2.MoveTowards(transform.position, playerBody.bounds.center, speed * Time.deltaTime);
                if (DistanceToPlayer() < 0.4f || timer <= 0f)
                    Explode();
                break;
        }
    }

    // Jump to a random spot very close to home, every frame
    private void Shake(float amount)
    {
        transform.position = home + (Vector3)(Random.insideUnitCircle * amount);
    }

    // Distance to the edge of the player's body, not to his middle
    private float DistanceToPlayer()
    {
        return Vector2.Distance(transform.position, playerBody.ClosestPoint(transform.position));
    }

    private void Explode()
    {
        if (DistanceToPlayer() < explodeRange)
            player.TakeDamage();                     // does nothing if he is dashing

        if (AudioManager.instance != null)
            AudioManager.instance.PlayKill();        // SOUND: explosion

        Instantiate(explosion, transform.position, Quaternion.identity);
        Destroy(gameObject);
    }
}
