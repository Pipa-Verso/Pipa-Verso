using UnityEngine;
public static class Script { public static string Run() {
  var raiz = GameObject.Find("Interiores"); if (raiz == null) return "sem Interiores"; string s = "";
  foreach (var id in new[] { "prologo_adulto", "prologo_crianca" }) { var sala = raiz.transform.Find("Interior_" + id); if (sala == null) { s += id + "=? "; continue; }
    var e = sala.Find("entrada"); float max = 0; Bounds b = new Bounds(e.position, Vector3.zero);
    foreach (var r in sala.GetComponentsInChildren<Renderer>(true)) { b.Encapsulate(r.bounds); }
    foreach (var c in new[] { new Vector3(b.min.x,0,b.min.z), new Vector3(b.min.x,0,b.max.z), new Vector3(b.max.x,0,b.min.z), new Vector3(b.max.x,0,b.max.z) }) { var d = c - new Vector3(e.position.x,0,e.position.z); max = Mathf.Max(max, d.magnitude); }
    s += $"{id}: tamanho {b.size.x:F1}x{b.size.z:F1} m, canto mais longe da entrada {max:F1} m; "; }
  return s; } }
