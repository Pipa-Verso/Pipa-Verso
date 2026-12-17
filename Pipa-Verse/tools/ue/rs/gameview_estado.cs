using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  var t = typeof(Editor).Assembly.GetType("UnityEditor.GameView");
  var ws = Resources.FindObjectsOfTypeAll(t).Cast<EditorWindow>().ToArray();
  var sb = new System.Text.StringBuilder($"gameviews {ws.Length}\n");
  foreach (var w in ws) sb.AppendLine($"{w.titleContent.text} pos {w.position} docked {w.docked} hasFocus {w.hasFocus} maximized {w.maximized}");
  sb.AppendLine("focado: " + (EditorWindow.focusedWindow != null ? EditorWindow.focusedWindow.GetType().Name : "-") + " | mouseOver " + (EditorWindow.mouseOverWindow?.GetType().Name));
  return sb.ToString(); } }
