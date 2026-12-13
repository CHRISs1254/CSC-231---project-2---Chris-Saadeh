using System.Collections;
using UnityEngine;

// The wave of smoke from the boss's big slam. It rolls over the ground to the end of the platform.
// The Hazard script on it hurts the player, so he has to jump over it.
public class SmokeWave : MonoBehaviour
{
    public float speed = 11f;

    private float direction;      // 1 = right, -1 = left
    private float endX;           // the edge of the platform

    // The boss calls this when it makes the wave
    public void Go(float newDirection, float platformEdge)
    {
        direction = newDirection;
        endX = platformEdge;
        StartCoroutine(Roll());
    }

    private IEnumerator Roll()
    {
        while (transform.position.x != endX)
        {
            float x = Mathf.MoveTowards(transform.position.x, endX, speed * Time.deltaTime);
            transform.position = new Vector3(x, transform.position.y, 0f);
            yield return null;
        }
        Stop();
    }

    // Can't hurt anymore. The smoke that is still there fades away by itself
    public void Stop()
    {
        StopAllCoroutines();
        GetComponent<Collider2D>().enabled = false;
        GetComponent<ParticleSystem>().Stop();
        Destroy(gameObject, 2f);
    }
}
