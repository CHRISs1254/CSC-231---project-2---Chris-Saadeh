using UnityEngine;
using UnityEngine.Rendering.Universal;   // for Light2D

// The hell-gato: walks around until it sees the player, glows as a warning, charges very fast
// in a straight line, then is tired for a moment (that's when you hit it).
public class HellGato : MonoBehaviour
{
    public float walkSpeed = 2f;        // speed while walking around
    public float seeRange = 9f;         // sees the player this far left or right
    public float seeHeight = 2.5f;      // only if the player is on about the same floor
    public float warningTime = 0.6f;    // glows this long before charging, so the player can react
    public float chargeSpeed = 15f;     // faster than the player runs (8), slower than the dash (20)
    public float chargeTime = 0.8f;     // longest charge, in seconds
    public float tiredTime = 1.5f;      // rests this long after a charge, and can't hurt you
    public LayerMask groundLayer;       // set to "ground", like on the player

    public Light2D glow;                // the red light on its head: blinking = warning, steady = charging
    public float glowBrightness = 4f;
    public Color tiredColor = new Color(0.75f, 0.75f, 0.9f);

    // The 4 things the gato can be doing
    private enum State
    { Walk, Warning, Charge, Tired }

    private const float FeetHeight = 1.65f;   // from the middle of the picture down to the feet
    private const float FrontPaws = 1.5f;     // from the middle of the picture to the front paws

    private State state = State.Walk;
    private float timer;                // counts down the time left in this state
    private float dir = -1f;            // 1 = right, -1 = left
    private Transform player;
    private SpriteRenderer sr;
    private Animator anim;
    private Collider2D col;

    private void Start()
    {
        player = FindFirstObjectByType<PlayerMovement>().transform;
        sr = GetComponent<SpriteRenderer>();
        anim = GetComponent<Animator>();
        col = GetComponent<Collider2D>();

        glow.intensity = 0f;             // no light until the warning

        // Stand exactly on the floor, even if it was placed a bit too high in the level
        RaycastHit2D floor = Physics2D.Raycast(transform.position, Vector2.down, 6f, groundLayer);
        if (floor.collider != null)
            transform.position = new Vector3(transform.position.x, floor.point.y + FeetHeight, transform.position.z);

        Enter(State.Walk, 0f, "gato run", 0.5f);
    }

    private void Update()
    {
        timer -= Time.deltaTime;

        switch (state)
        {
            case State.Walk:
                if (CanSeePlayer())
                {
                    Face(Mathf.Sign(player.position.x - transform.position.x));
                    Enter(State.Warning, warningTime, "gato crouch", 1f);
                }
                else if (PathIsClear()) Move(walkSpeed);
                else Face(-dir);                         // edge or wall: turn around
                break;

            case State.Warning:
                // PingPong goes 0 -> 1 -> 0 -> 1..., so the red light blinks
                glow.intensity = Mathf.PingPong(timer * 8f, 1f) * glowBrightness;
                if (timer <= 0f)
                {
                    glow.intensity = glowBrightness;
                    Enter(State.Charge, chargeTime, "gato run", 1.5f);
                    if (AudioManager.instance != null)
                        AudioManager.instance.PlayGhostAttack();    // SOUND: swoop
                }
                break;

            case State.Charge:
                // It doesn't turn during the charge, so jumping or dashing over to the other side works
                if (timer > 0f && PathIsClear()) Move(chargeSpeed);
                else
                {
                    glow.intensity = 0f;
                    sr.color = tiredColor;
                    col.enabled = false;                 // harmless while tired
                    Enter(State.Tired, tiredTime, "gato idle", 1f);
                }
                break;

            case State.Tired:
                if (timer <= 0f)
                {
                    sr.color = Color.white;
                    col.enabled = true;
                    Enter(State.Walk, 0f, "gato run", 0.5f);
                }
                break;
        }
    }

    // Switch to a new state: how long it lasts, which animation, and how fast the animation plays
    private void Enter(State newState, float time, string clip, float animSpeed)
    {
        state = newState;
        timer = time;
        anim.speed = animSpeed;
        anim.Play(clip);
    }

    private bool CanSeePlayer()
    {
        Vector2 toPlayer = player.position - transform.position;
        return Mathf.Abs(toPlayer.x) < seeRange && Mathf.Abs(toPlayer.y) < seeHeight;
    }

    // True if there is floor in front of the paws and no wall in the way
    private bool PathIsClear()
    {
        Vector2 paws = (Vector2)transform.position + new Vector2(dir * FrontPaws, -1f);
        bool floor = Physics2D.Raycast(paws, Vector2.down, 1.2f, groundLayer);
        bool wall = Physics2D.Raycast(transform.position, Vector2.right * dir, FrontPaws + 0.3f, groundLayer);
        return floor && !wall;
    }

    private void Move(float speed)
    {
        transform.position += new Vector3(dir * speed * Time.deltaTime, 0f, 0f);
    }

    private void Face(float newDir)
    {
        dir = newDir;
        Vector3 scale = transform.localScale;
        scale.x = Mathf.Abs(scale.x) * -dir;             // minus because the art faces left
        transform.localScale = scale;
    }
}
