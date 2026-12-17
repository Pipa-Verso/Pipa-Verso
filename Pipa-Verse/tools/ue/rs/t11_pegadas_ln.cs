// T11 (20/10/2026) SÓ LEITURA: pegadas 2D (casco convexo dos vértices) de todo objeto em volta da rua curvada da Laje Nova
// e grade de chão (0,5 m) com a 1ª superfície de terreno (Patamar/Chao/Asfalto/Calcada) -> agentes_20-10/T11/pegadas.json, chao.tsv
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using Newtonsoft.Json.Linq;
public static class Script {
  static string Cam(Transform t) { string c = t.name; for (var p = t.parent; p; p = p.parent) c = p.name + "/" + c; return c; }
  static readonly string[] Grupos = { "CasasNovas/LajeNova", "CasasNovas/LajeNova_mais", "ReeloCityBairros/Bairro_LajeNova", "RE_Postes", "RE_Fiacao", "RE_Rabiolas", "PlacasTransito_GTA4", "Moradores", "TrafegoCidade" };
  static Transform Raiz(Transform t) { for (var x = t; x; x = x.parent) { if (!x.parent) return x; var cp = Cam(x.parent); if (Grupos.Any(g => cp.EndsWith(g))) return x; } return t; }
  static bool Terreno(string c) => c.Contains("Patamar") || c.Contains("Chao") || c.Contains("Asfalto") || c.Contains("Calcada") || c.Contains("MalhaViaria");
  static List<Vector2> Casco(List<Vector2> p) {
    p = p.Distinct().OrderBy(a => a.x).ThenBy(a => a.y).ToList(); if (p.Count < 3) return p;
    float Cr(Vector2 o, Vector2 a, Vector2 b) => (a.x - o.x) * (b.y - o.y) - (a.y - o.y) * (b.x - o.x);
    var h = new List<Vector2>();
    foreach (var q in p) { while (h.Count >= 2 && Cr(h[h.Count - 2], h[h.Count - 1], q) <= 0) h.RemoveAt(h.Count - 1); h.Add(q); }
    int lo = h.Count + 1; for (int i = p.Count - 2; i >= 0; i--) { var q = p[i]; while (h.Count >= lo && Cr(h[h.Count - 2], h[h.Count - 1], q) <= 0) h.RemoveAt(h.Count - 1); h.Add(q); }
    h.RemoveAt(h.Count - 1); return h;
  }
  public static string Run() {
    var D = "D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/T11/";
    float x0 = -205, x1 = 185, z0 = 185, z1 = 465;
    var pts = new Dictionary<Transform, List<Vector2>>(); var ys = new Dictionary<Transform, Vector2>(); var col = new Dictionary<Transform, bool>();
    foreach (var mr in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) {
      var b = mr.bounds; if (b.max.x < x0 || b.min.x > x1 || b.max.z < z0 || b.min.z > z1) continue; if (b.size.x > 60 || b.size.z > 60) continue;
      var c = Cam(mr.transform); if (Terreno(c) || c.Contains("Fios") || c.Contains("Fiacao") || c.Contains("Ramal") || c.StartsWith("Jogador") || c.Contains("TrafegoCidade") || c.Contains("Moradores")) continue;
      if (!mr.enabled || !mr.gameObject.activeInHierarchy) continue;
      var mf = mr.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue; Vector3[] V; try { V = mf.sharedMesh.vertices; } catch { continue; }
      var R = Raiz(mr.transform); if (!pts.ContainsKey(R)) { pts[R] = new List<Vector2>(); ys[R] = new Vector2(1e9f, -1e9f); }
      int passo = Mathf.Max(1, V.Length / 3000); var l = pts[R]; var yy = ys[R];
      for (int i = 0; i < V.Length; i += passo) { var w = mr.transform.TransformPoint(V[i]); l.Add(new Vector2(Mathf.Round(w.x * 20) / 20, Mathf.Round(w.z * 20) / 20)); yy.x = Mathf.Min(yy.x, w.y); yy.y = Mathf.Max(yy.y, w.y); }
      ys[R] = yy;
    }
    foreach (var R in pts.Keys) col[R] = R.GetComponentsInChildren<Collider>().Length > 0;
    var arr = new JArray();
    foreach (var kv in pts) { var h = Casco(kv.Value); if (h.Count < 3) continue;
      arr.Add(new JObject { ["raiz"] = Cam(kv.Key), ["pos"] = new JArray(kv.Key.position.x, kv.Key.position.y, kv.Key.position.z), ["rotY"] = kv.Key.eulerAngles.y,
        ["ymin"] = ys[kv.Key].x, ["ymax"] = ys[kv.Key].y, ["colisor"] = col[kv.Key], ["casco"] = new JArray(h.Select(q => new JArray(q.x, q.y))) }); }
    System.IO.File.WriteAllText(D + "pegadas_ln.json", arr.ToString(Newtonsoft.Json.Formatting.None));
    return "pegadas " + arr.Count; var sb = new System.Text.StringBuilder();
    for (float x = x0; x <= x1; x += 0.5f) for (float z = z0; z <= z1; z += 0.5f) {
      string tipo = "-"; float y = float.NaN;
      foreach (var h in Physics.RaycastAll(new Vector3(x, 60, z), Vector3.down, 120, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance)) { var c = Cam(h.collider.transform); if (!Terreno(c)) continue; y = h.point.y; tipo = c.Contains("Asfalto") ? "A" : c.Contains("Calcada") ? "C" : c.Contains("Patamar") ? "P" : "G"; break; }
      sb.Append(x.ToString("F1", System.Globalization.CultureInfo.InvariantCulture)).Append('\t').Append(z.ToString("F1", System.Globalization.CultureInfo.InvariantCulture)).Append('\t').Append(y.ToString("F2", System.Globalization.CultureInfo.InvariantCulture)).Append('\t').Append(tipo).Append('\n'); }
    System.IO.File.WriteAllText(D + "chao.tsv", sb.ToString());
    return "pegadas " + arr.Count;
  }
}
