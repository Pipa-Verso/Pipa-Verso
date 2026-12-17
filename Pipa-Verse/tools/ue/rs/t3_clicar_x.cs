// T3: clica (onClick) no botão do lobby pelo nome do objeto ou pelo texto dele. ARG = nome ou texto.
using UnityEngine; using UnityEngine.UI;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "fora do Play"; const string a = "fechar";
  foreach (var b in Object.FindObjectsByType<Button>(FindObjectsSortMode.None)) {
    if (!b.isActiveAndEnabled) continue; bool ok = b.name == a;
    if (!ok) foreach (var t in b.GetComponentsInChildren<Text>()) if (t.text.Replace("\n", " ") == a) { ok = true; break; }
    if (ok) { if (!b.interactable) return "inativo: " + a; b.onClick.Invoke(); return "clicou: " + a + " (" + b.transform.parent.name + "/" + b.name + ")"; } }
  return "nao achei: " + a; } }
