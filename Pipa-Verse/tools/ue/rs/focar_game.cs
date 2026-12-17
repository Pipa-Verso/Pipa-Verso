using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
    var t = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
    var ws = UnityEngine.Resources.FindObjectsOfTypeAll(t);
    if (ws.Length == 0) return "sem GameView";
    var w = (EditorWindow)ws[0]; w.Show(); w.Focus(); w.Repaint();
    return $"GameView focada ({ws.Length}) tam={w.position.size}";
} }
