// T3 (13/12): clica o "+" (botão "clique") da linha do amigo cujo apelido começa com ARG, no painel de amigos do lobby.
using UnityEngine; using UnityEngine.UI;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "fora do Play"; const string a = "@ARG@";
  foreach (var b in Object.FindObjectsByType<Button>(FindObjectsSortMode.None)) {
    if (!b.isActiveAndEnabled || b.name != "clique" || b.transform.parent == null) continue;
    foreach (var t in b.transform.parent.GetComponentsInChildren<Text>()) if (t.text.StartsWith(a)) { b.onClick.Invoke(); return "convidou: " + t.text; } }
  return "nao achei: " + a; } }
