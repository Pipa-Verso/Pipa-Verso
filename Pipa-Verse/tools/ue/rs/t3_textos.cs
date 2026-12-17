// T3: textos visíveis do lobby (canvas Lobby e LobbyFundo) — para conferir o estado sem foto.
using UnityEngine; using UnityEngine.UI;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "fora do Play"; var s = new System.Text.StringBuilder();
  foreach (var t in Object.FindObjectsByType<Text>(FindObjectsSortMode.InstanceID)) {
    if (!t.isActiveAndEnabled || string.IsNullOrEmpty(t.text)) continue; var c = t.canvas; if (c == null) continue;
    var r = c.rootCanvas.name; if (r != "Lobby" && r != "LobbyFundo" && r != "LobbyEspelho" && r != "Menus") continue;
    s.Append(r).Append(':').Append(t.transform.parent ? t.transform.parent.name : "").Append('/').Append(t.name).Append('=').Append(t.text.Replace("\n", "\\n")).Append(" | "); }
  return s.Length > 6000 ? s.ToString(0, 6000) : s.ToString(); } }
