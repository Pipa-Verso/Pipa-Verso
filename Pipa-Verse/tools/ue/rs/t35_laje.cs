using UnityEngine; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  var s = new List<string>();
  var raiz = GameObject.Find("ReeloCityBairros/Bairro_LajeNova");
  foreach (Transform t in raiz.transform) if (t.name.Contains("Laje") || t.name.StartsWith("Patamar") || t.name.StartsWith("Chao") || t.name.StartsWith("Guarda")) {
    var r = t.GetComponent<Renderer>(); var c = t.GetComponent<Collider>(); var mf = t.GetComponent<MeshFilter>();
    s.Add($"{t.name} ativo{t.gameObject.activeInHierarchy} r{(r? r.enabled+" "+r.bounds.min.ToString("F1")+".."+r.bounds.max.ToString("F1"):"-")} col{(c? c.enabled+" "+c.GetType().Name+" "+((c as MeshCollider)?.sharedMesh?.name):"-")} mesh{(mf&&mf.sharedMesh?mf.sharedMesh.name:"-")} filhos{t.childCount}"); }
  foreach (var p in new[]{ new Vector3(-80,40,380), new Vector3(-100,40,375), new Vector3(-60,40,390), new Vector3(-106,40,372), new Vector3(-103.5f,40,371.3f)})
    s.Add($"raio {p.x},{p.z}: " + string.Join(", ", Physics.RaycastAll(p, Vector3.down, 60).OrderBy(h=>h.distance).Select(h => $"{h.collider.name}@{h.point.y:F2}")));
  return string.Join(" | ", s); } }
