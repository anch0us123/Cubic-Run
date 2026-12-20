using UnityEngine;
using UnityEngine.SceneManagement;

public class Finish : MonoBehaviour
{
    public GameObject winText;
    private bool levelCompleted;
    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (!collision.CompareTag("Player") || levelCompleted) return;
        CompleteLevel();
    }
    public void CompleteLevel()
    {
        if (levelCompleted) return;
        levelCompleted = true;
        int current = SceneManager.GetActiveScene().buildIndex;
        int unlocked = Mathf.Clamp(PlayerPrefs.GetInt("CubicRun_UnlockedLevel", 1), 1, 3);
        if (current >= 1 && current < 3 && unlocked < current + 1)
        {
            PlayerPrefs.SetInt("CubicRun_UnlockedLevel", current + 1);
            PlayerPrefs.Save();
        }
        if (winText) winText.SetActive(true);
        var player = GameObject.FindGameObjectWithTag("Player");
        if (player)
        {
            var rb = player.GetComponent<Rigidbody2D>();
            if (rb) { rb.linearVelocity = Vector2.zero; rb.bodyType = RigidbodyType2D.Kinematic; }
            foreach (var s in player.GetComponents<MonoBehaviour>()) s.enabled = false;
        }
        Invoke(nameof(LoadNextLevel), 2f);
    }
    private void LoadNextLevel()
    {
        int next = SceneManager.GetActiveScene().buildIndex + 1;
        if (next < SceneManager.sceneCountInBuildSettings && next <= 3) SceneManager.LoadScene(next);
        else SceneManager.LoadScene(0);
    }
}
