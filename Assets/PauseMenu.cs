using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

/// <summary>Глобальная пауза: ESC — открыть/закрыть, возврат в главное меню.</summary>
public class PauseMenu : MonoBehaviour
{
    private static PauseMenu instance;
    private bool isPaused;
    private GUIStyle headingStyle;
    private GUIStyle buttonStyle;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void CreateOnLoad()
    {
        if (instance != null) return;
        GameObject host = new GameObject("PauseMenu_Runtime");
        instance = host.AddComponent<PauseMenu>();
        DontDestroyOnLoad(host);
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            // ESC в главном меню не должен открывать игровую паузу.
            if (SceneManager.GetActiveScene().buildIndex == 0) return;
            SetPaused(!isPaused);
        }
    }

    private void SetPaused(bool value)
    {
        isPaused = value;
        Time.timeScale = isPaused ? 0f : 1f;
        AudioListener.pause = isPaused;
    }

    private void OnGUI()
    {
        if (!isPaused) return;
        EnsureStyles();
        float w = Mathf.Min(430f, Screen.width - 40f);
        float h = 300f;
        Rect panel = new Rect((Screen.width - w) / 2f, (Screen.height - h) / 2f, w, h);
        GUI.Box(panel, "");
        GUI.Label(new Rect(panel.x + 15, panel.y + 20, panel.width - 30, 55), "ПАУЗА", headingStyle);
        float x = panel.x + 55f;
        float bw = panel.width - 110f;
        if (GUI.Button(new Rect(x, panel.y + 100f, bw, 58f), "ПРОДОЛЖИТЬ", buttonStyle))
            SetPaused(false);
        if (GUI.Button(new Rect(x, panel.y + 175f, bw, 58f), "В ГЛАВНОЕ МЕНЮ", buttonStyle))
        {
            SetPaused(false);
            SceneManager.LoadScene(0);
        }
    }

    private void EnsureStyles()
    {
        if (headingStyle != null) return;
        headingStyle = new GUIStyle(GUI.skin.label);
        headingStyle.alignment = TextAnchor.MiddleCenter;
        headingStyle.fontSize = Mathf.Clamp(Screen.width / 30, 24, 40);
        headingStyle.fontStyle = FontStyle.Bold;
        headingStyle.normal.textColor = Color.white;
        buttonStyle = new GUIStyle(GUI.skin.button);
        buttonStyle.fontSize = Mathf.Clamp(Screen.width / 55, 16, 24);
        buttonStyle.fontStyle = FontStyle.Bold;
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            instance = null;
        }
    }
}
