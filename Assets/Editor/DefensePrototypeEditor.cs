using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(DefensePrototype))]
public sealed class DefensePrototypeEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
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
