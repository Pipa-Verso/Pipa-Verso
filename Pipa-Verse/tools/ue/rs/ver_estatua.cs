using UnityEngine; using UnityEditor;
public static class Script {
    public static string Run() {
        var sv = SceneView.lastActiveSceneView ?? EditorWindow.GetWindow<SceneView>(); sv.Focus();
        sv.LookAt(new Vector3(-140f, 14f, -360f), Quaternion.LookRotation(new Vector3(-0.25f, -0.4f, -1f)), 16f, false, true); sv.Repaint();
        return "ok " + sv.position;
    }
}
