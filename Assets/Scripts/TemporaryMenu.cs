using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class TemporaryMenu : MonoBehaviour
{
    [SerializeField] private Sprite fairy;
    private GUIStyle title;
    private GUIStyle subtitle;

    private void OnGUI()
    {
        title ??= new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 26,
            fontStyle = FontStyle.Bold
        };
        subtitle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter };

        float width = Mathf.Min(Screen.width - 20, 300);
        GUILayout.BeginArea(new Rect((Screen.width - width) * 0.5f,
            Mathf.Max(0, (Screen.height - 288) * 0.5f), width, 288), GUI.skin.box);
        GUILayout.Space(8);
        GUILayout.Label("Defensa del bosque", title);
        if (fairy != null)
        {
            Rect area = GUILayoutUtility.GetRect(60, 60, GUILayout.Height(60));
            Rect pixels = fairy.rect;
            Vector2 size = new(fairy.texture.width, fairy.texture.height);
            GUI.DrawTextureWithTexCoords(new Rect(area.center.x - 30, area.y, 60, 60), fairy.texture,
                new Rect(pixels.x / size.x, pixels.y / size.y, pixels.width / size.x, pixels.height / size.y));
        }

        if (GUILayout.Button("Tutorial", GUILayout.Height(36)))
            SceneManager.LoadScene("Tutorial");
        if (GUILayout.Button("Nivel 1 · Claro del bosque", GUILayout.Height(36)))
            SceneManager.LoadScene("ClaroDelBosque");
        if (GUILayout.Button("Nivel 2 · Sendero enredado", GUILayout.Height(36)))
            SceneManager.LoadScene("SenderoEnredado");
        GUILayout.Label("Menú temporal", subtitle);
        GUILayout.EndArea();
    }
}
