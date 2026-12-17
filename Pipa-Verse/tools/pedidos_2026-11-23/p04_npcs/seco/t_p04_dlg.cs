// P04 (teste no Play): o diálogo do Cap. 1 (save do Eduardo) deixou a câmera de conversa presa em quem falava; solta o foco
using UnityEngine; using System.Reflection;
public static class Script { public static string Run() {
  const BindingFlags B = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public; string s = "";
  foreach (var d in Object.FindObjectsByType<PipaVerse.Demo.Dialogo>(FindObjectsSortMode.None)) {
    var f = typeof(PipaVerse.Demo.Dialogo).GetField("foco", B); var v = f.GetValue(d) as Transform;
    s += $"dialogo ativo={d.Ativo} foco={(v != null ? v.name + " " + v.position.ToString("F1") : "null")}; "; f.SetValue(d, null); if (d.Ativo) d.Cancelar(); }
  return s; } }
