using System.Linq; using UnityEngine;
public static class Script { public static string Run() { var s = "";
  foreach (var nome in new[] { "Biruta", "Beacon" }) { var g = GameObject.Find(nome); if (g) s += $"{nome} {g.transform.position.ToString("F1")} | "; }
  var c = new Vector3(-26, 0, -26);
  var vila = GameObject.Find("ReeloCityBairros").transform.Find("Bairro_Vila");
  var perto = vila.GetComponentsInChildren<Renderer>().Select(r => (r.name, b: r.bounds)).Where(x => Vector2.Distance(new Vector2(x.b.center.x, x.b.center.z), new Vector2(c.x, c.z)) < 22f && x.b.size.magnitude > 1.5f)
     .OrderBy(x => Vector2.Distance(new Vector2(x.b.center.x, x.b.center.z), new Vector2(c.x, c.z))).Take(30);
  foreach (var x in perto) s += $"{x.name} c{x.b.center.ToString("F0")} t{x.b.size.ToString("F0")} | ";
  return s; } }
