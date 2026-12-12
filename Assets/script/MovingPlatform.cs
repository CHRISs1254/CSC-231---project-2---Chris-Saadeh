using UnityEngine;

// A platform that travels back and forth between two points.
// Drag the MovingPlatform prefab into the level, then change Move and Trip Time in the Inspector.
// The yellow line in the Scene view shows where it will go.
[DefaultExecutionOrder(-10)]   // moves before PlayerMovement reads its speed
public class MovingPlatform : MonoBehaviour
{
    public Vector2 move = new Vector2(6f, 0f);   // how far it goes: X = sideways, Y = up (negative = left / down)
    public float tripTime = 3f;                  // seconds to get to the other end (smaller = faster)
    [Range(0f, 1f)] public float startAt = 0f;   // 0 = starts here, 1 = starts at the other end

    // PlayerMovement reads this, so the player is carried along
    public Vector2 Velocity { get; private set; }

    private Rigidbody2D rb;
    private Vector2 startPos;
    private float timer;

    private void Start()
    {
        rb = GetComponent<Rigidbody2D>();        // Kinematic: moved by this script, not by gravity
        startPos = transform.position;
        timer = startAt * tripTime;
        rb.position = PointAt(timer);
    }

    private void FixedUpdate()
    {
        timer += Time.fixedDeltaTime;
        Vector2 next = PointAt(timer);

        Velocity = (next - rb.position) / Time.fixedDeltaTime;   // speed = distance / time
        rb.MovePosition(next);
    }

    // Where the platform should be after 'time' seconds.
    // Cos goes smoothly 1 -> -1 -> 1, so 'amount' goes 0 -> 1 -> 0 and it slows down gently at both ends.
    private Vector2 PointAt(float time)
    {
        float amount = (1f - Mathf.Cos(time / tripTime * Mathf.PI)) / 2f;
        return startPos + move * amount;
    }

    // Draws the path in the Scene view, to make placing it easy
    private void OnDrawGizmos()
    {
        Vector3 from = Application.isPlaying ? (Vector3)startPos : transform.position;
        Vector3 to = from + (Vector3)move;
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(from, to);
        Gizmos.DrawWireCube(to, new Vector3(4f, 1f, 0f));
    }
}
