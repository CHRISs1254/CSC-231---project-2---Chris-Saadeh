using UnityEngine;

// Put this on the goal at the end of the level (needs a Collider 2D with Is Trigger ticked).
public class LevelGoal : MonoBehaviour
{
    public Ending ending;       // prefab: the last cutscene. Only the boss's portal has one, the other goals leave it empty

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponent<PlayerHealth>() == null) return;  // only the player can finish

        // The last level: play the ending. It calls Win() when it's done
        if (ending != null)
        {
            Ending scene = Instantiate(ending, transform.position, Quaternion.identity);
            scene.Play(other.GetComponent<PlayerMovement>(), gameObject);
            return;
        }

        AudioManager.Play("win");

        GameManager.instance.Win();
    }
}