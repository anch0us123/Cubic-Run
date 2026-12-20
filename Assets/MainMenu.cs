using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

public class MainMenu : MonoBehaviour
{
    private bool showLevelSelection;
    private GUIStyle titleStyle, buttonStyle;
    public void PlayGame() { showLevelSelection = true; }
    public void QuitGame() { Application.Quit(); }
    private void Update()
    {
        if (showLevelSelection && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) showLevelSelection = false;
    }
    private void OnGUI()
    {
        if (!showLevelSelection) return;
        EnsureStyles();
        float w = Mathf.Min(460f, Screen.width - 40f), h = 400f;
        Rect panel = new Rect((Screen.width - w) / 2f, (Screen.height - h) / 2f, w, h);
        GUI.Box(panel, "");
        GUI.Label(new Rect(panel.x + 20, panel.y + 18, panel.width - 40, 55), "ВЫБОР УРОВНЯ", titleStyle);
        float bw = panel.width - 100f, x = panel.x + 50f, y = panel.y + 88f;
        int unlocked = Mathf.Clamp(PlayerPrefs.GetInt("CubicRun_UnlockedLevel", 1), 1, 3);
        for (int i = 1; i <= 3; i++)
        {
            int idx = i;
            string label = "УРОВЕНЬ " + i;
            if (i > unlocked) label += "  🔒";
            GUI.enabled = i <= unlocked;
            if (GUI.Button(new Rect(x, y, bw, 58f), label, buttonStyle)) LoadLevel(idx);
            y += 68f;
        }
        GUI.enabled = true;
        if (GUI.Button(new Rect(x, y + 3f, bw, 48f), "НАЗАД", buttonStyle)) showLevelSelection = false;
    }
    private void LoadLevel(int index)
    {
        int unlocked = Mathf.Clamp(PlayerPrefs.GetInt("CubicRun_UnlockedLevel", 1), 1, 3);
        if (index < 1 || index > unlocked) { Debug.LogWarning("Уровень закрыт. Сначала пройдите предыдущий."); return; }
        if (index < SceneManager.sceneCountInBuildSettings) SceneManager.LoadScene(index);
        else Debug.LogError("Уровень " + index + " отсутствует в Build Settings.");
    }
    private void EnsureStyles()
    {
        if (titleStyle != null) return;
        titleStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = Mathf.Clamp(Screen.width / 32, 22, 38), fontStyle = FontStyle.Bold };
        titleStyle.normal.textColor = Color.white;
        buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = Mathf.Clamp(Screen.width / 60, 14, 22), fontStyle = FontStyle.Bold };
    }
}
