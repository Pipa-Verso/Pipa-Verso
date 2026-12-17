using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  Physics.SyncTransforms();
  string[] chaves = {"arvore","palm","bosque","ruas_ligacao","arvglb","ln_vegetacao","arbusto","vegetacao","flores"};
  var cont = new Dictionary<string,int>(); var lista = new List<string>(); int tot = 0;
  foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) {
    var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue; var n = mf.sharedMesh.name.ToLower();
    if (!chaves.Any(c => n.Contains(c))) continue; tot++;
    var b = r.bounds; var o = new Vector3(b.center.x, b.min.y + 1.0f, b.center.z);
    var hits = Physics.RaycastAll(o, Vector3.down, 3f, ~0, QueryTriggerInteraction.Ignore).Where(h => !h.collider.transform.IsChildOf(r.transform.root) || h.collider.transform.root != r.transform.root || true).OrderBy(h => h.distance).ToArray();
    hits = hits.Where(h => h.collider.gameObject != r.gameObject && !h.collider.transform.IsChildOf(r.transform)).ToArray();
    if (hits.Length == 0) continue; var h0 = hits[0]; var hr = h0.collider.GetComponent<Renderer>();
    var mats = hr ? string.Join(",", hr.sharedMaterials.Where(m => m).Select(m => m.name)) : "";
    var tag = (h0.collider.name + " " + mats).ToLower();
    bool rua = tag.Contains("asfalt") || tag.Contains("pista") || tag.Contains("road") || tag.Contains("sarjeta") || tag.Contains("_rua") || tag.Contains("rua_");
    if (!rua) continue;
    var k = h0.collider.name + " [" + mats + "]"; cont[k] = cont.TryGetValue(k, out var v) ? v + 1 : 1;
    string P(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
    lista.Add(P(r.transform) + " @" + b.center.ToString("F0"));
  }
  return $"verificadas {tot}; na rua {lista.Count}\nPOR CHÃO: " + string.Join("\n", cont.OrderByDescending(x => x.Value).Select(x => x.Value + "x " + x.Key)) + "\nLISTA:\n" + string.Join("\n", lista.Take(80));
}}
