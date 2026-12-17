// clica (onClick.Invoke) o botão da UI cujo texto contém ARG
using UnityEngine; using UnityEngine.UI;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play";
  foreach (var b in Object.FindObjectsByType<Button>(FindObjectsSortMode.None)) {
    var t = b.GetComponentInChildren<Text>(true); string s = t != null ? t.text : "";
    if (s.Contains("@ARG@")) { b.onClick.Invoke(); return "clicou '" + s + "'"; } }
  return "não achei botão '@ARG@'"; } }
