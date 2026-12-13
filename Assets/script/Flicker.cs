using UnityEngine;
using UnityEngine.Rendering.Universal;

// Put on a lantern or candle that has a Light 2D. Makes the light flicker like a real flame.
public class Flicker : MonoBehaviour
{
    public float amount = 0.25f;    // how much the light changes (0 = steady)
    public float speed = 4f;        // how fast it flickers

    private Light2D flame;
    private float normalIntensity;  // the brightness set in the Inspector
    private float offset;           // random start, so two lanterns don't flicker together

    private void Start()
    {
        flame = GetComponentInChildren<Light2D>();
        normalIntensity = flame.intensity;
        offset = Random.value * 100f;
    }

    private void Update()
    {
        // PerlinNoise = random numbers from 0 to 1 that change smoothly, so the light doesn't jump
        float noise = Mathf.PerlinNoise(Time.time * speed, offset);
        flame.intensity = normalIntensity + (noise - 0.5f) * 2f * amount;
    }
}
