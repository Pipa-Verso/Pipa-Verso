using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  var mais = GameObject.Find("ReeloCityBairros").transform.Find("CasasNovas/LajeNova_mais");
  var cont = new Dictionary<string, int>(); var vizinhos = new Dictionary<string, int>();
  var todos = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r => !r.transform.IsChildOf(mais)).ToList();
  foreach (Transform t in mais) {
    var rs = t.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
    // chão sob a casa ignorando a própria casa
    var hits = Physics.RaycastAll(new Vector3(b.center.x, 200, b.center.z), Vector3.down, 400).OrderBy(h => h.distance).Where(h => !h.collider.transform.IsChildOf(t)).ToList();
    var n = hits.Count > 0 ? hits[0].collider.name : "nada"; cont[n] = cont.TryGetValue(n, out var c) ? c + 1 : 1;
    // renderers (sem colisor) que invadem a casa
    var bb = b; bb.Expand(new Vector3(-0.6f, -0.4f, -0.6f)); bb.min = new Vector3(bb.min.x, b.min.y + 0.3f, bb.min.z);
    foreach (var r in todos) { var rb = r.bounds; if (rb.size.x > 40 || rb.size.z > 40) continue; if (rb.Intersects(bb)) { var k = System.Text.RegularExpressions.Regex.Replace(r.name, @"[ ._]?\d+$", ""); vizinhos[k] = vizinhos.TryGetValue(k, out var v) ? v + 1 : 1; } }
  }
  return "chao: " + string.Join(", ", cont.Select(k => k.Key + "=" + k.Value)) + " | invadem: " + string.Join(", ", vizinhos.OrderByDescending(k => k.Value).Take(15).Select(k => k.Key + "=" + k.Value));
} }
