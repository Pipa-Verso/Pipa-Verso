// ARG "nome|0/1": liga/desliga (só renderers, em memória) os objetos com esse nome e seus filhos
using UnityEngine; using System.Linq;
public static class Script { public static string Run() { var a = "@ARG@".Split('|'); bool on = a[1] == "1"; int n = 0;
  foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t => t.name == a[0])) foreach (var r in t.GetComponentsInChildren<Renderer>(true)) { r.enabled = on; n++; }
  return "renderers " + n; } }
