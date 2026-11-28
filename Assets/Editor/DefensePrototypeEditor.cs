using UnityEditor;
using UnityEditor.Overlays;
using UnityEngine.SceneManagement;
using UnityEngine;

[CustomEditor(typeof(DefensePrototype))]
public sealed class DefensePrototypeEditor : Editor
{
    public override void OnInspectorGUI()
    {
        if (DrawDefaultInspector())
            SceneView.RepaintAll();
        if (GUILayout.Button("Ver panel de hadas"))
            FairyPanelPreview.Open((DefensePrototype)target);
    }
}

public sealed class FairyPanelPreview : EditorWindow
{
    [SerializeField] private DefensePrototype level;

    public static void Open(DefensePrototype source)
    {
        FairyPanelPreview window = GetWindow<FairyPanelPreview>("Panel de hadas");
        window.level = source;
        window.minSize = new Vector2(180, 415);
        window.Repaint();
    }

    private void OnInspectorUpdate() => Repaint();

    private void OnGUI()
    {
        level = (DefensePrototype)EditorGUILayout.ObjectField(level, typeof(DefensePrototype), true);
        if (level != null)
        {
            float width = Mathf.Min(position.width, level.SidebarPreviewWidth);
            level.DrawSidebarPreview(new Rect((position.width - width) * 0.5f, 24, width, position.height - 24));
        }
    }
}

[Overlay(typeof(SceneView), "tower-defense-fairy-panel", "Panel de hadas", defaultDisplay = true,
    defaultWidth = 224, defaultHeight = 400, defaultDockZone = DockZone.RightColumn)]
public sealed class FairyPanelOverlay : IMGUIOverlay, ITransientOverlay
{
    private DefensePrototype level;

    public bool visible
    {
        get
        {
            Scene activeScene = SceneManager.GetActiveScene();
            if (!activeScene.IsValid() || !activeScene.isLoaded)
                return false;
            if (level == null || level.gameObject.scene != activeScene)
            {
                level = null;
                foreach (GameObject root in activeScene.GetRootGameObjects())
                {
                    if (root.TryGetComponent(out level))
                        break;
                }
            }
            return level != null;
        }
    }

    public override void OnGUI()
    {
        if (level == null)
            return;

        float width = level.SidebarPreviewWidth;
        Rect area = GUILayoutUtility.GetRect(width, 400, GUILayout.Width(width), GUILayout.Height(400));
        level.DrawSidebarPreview(area);
    }
}