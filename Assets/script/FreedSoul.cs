using UnityEngine;

// A soul the boss had trapped. It floats up slowly, sways and fades away.
public class FreedSoul : MonoBehaviour
{
    public float riseSpeed = 2f;
    public float sway = 0.8f;           // how far it moves left and right
    public float lifeTime = 4f;

    private SpriteRenderer sr;
    private Color startColor;
    private float startX;
    private float age;
    private float offset;               // random, so they don't all sway together

    private void Start()
    {
        sr = GetComponent<SpriteRenderer>();
        startColor = sr.color;
        startX = transform.position.x;
        offset = Random.value * 6f;
        riseSpeed *= Random.Range(0.8f, 1.3f);
    }

    private void Update()
    {
        age += Time.deltaTime;

        float x = startX + (Mathf.Sin(age * 2f + offset) - Mathf.Sin(offset)) * sway;
        float y = transform.position.y + riseSpeed * Time.deltaTime;
        transform.position = new Vector3(x, y, 0f);

        // Fade in quickly, fade out in the last half
        Color c = startColor;
        c.a *= Mathf.Min(age / 0.3f, (lifeTime - age) / (lifeTime * 0.5f), 1f);
        sr.color = c;

        if (age >= lifeTime)
            Destroy(gameObject);
    }
}
