using UnityEngine; using System.Linq;
public static class Script { public static string Run() { string s = "";
  for (float x = 744f; x <= 786f; x += 1f) {
    var o = new Vector3(x, 1.0f, 96f);
    var h = Physics.RaycastAll(o, Vector3.forward, 12f, ~0, QueryTriggerInteraction.Ignore).Where(k => k.collider.name.StartsWith("Hall")).OrderBy(k => k.distance).FirstOrDefault();
    s += $"{x:F0}:{(h.collider ? h.collider.name.Replace("Hall_","") + "@" + h.point.z.ToString("F2") : "-")} ";
  }
  // fundo e laterais: raio de dentro (770;1;110) para os 4 lados
  foreach (var d in new[]{ Vector3.left, Vector3.right, Vector3.forward }) { var hh = Physics.Raycast(new Vector3(770,1,110), d, out var k, 40f, ~0, QueryTriggerInteraction.Ignore); s += $"\nde dentro p/ {d}: {(hh ? k.collider.name + " " + k.point.ToString("F2") : "-")}"; }
  return s; } }
