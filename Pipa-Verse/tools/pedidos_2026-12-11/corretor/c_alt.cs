// ARG "x;z|x;z": raios de cima para baixo (todos os acertos, até 4) — altura e colisor em cada ponto
using UnityEngine; using System.Linq; using System.Globalization;
public static class Script { public static string Run() { var ci = CultureInfo.InvariantCulture; string s = "";
  foreach (var p in "@ARG@".Split('|')) { var a = p.Split(';'); float x = float.Parse(a[0], ci), z = float.Parse(a[1], ci);
    s += $"[{x},{z}] " + string.Join(", ", Physics.RaycastAll(new Vector3(x, 60, z), Vector3.down, 120f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance).Take(4).Select(h => $"{h.collider.name}@{h.point.y:F3}")) + " | "; }
  return s; } }
