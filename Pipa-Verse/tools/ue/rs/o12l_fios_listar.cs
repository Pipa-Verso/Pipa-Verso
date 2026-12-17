// O12L (15/11): só lê. Todos os fios da rede elétrica (Fios_RE_*, Ramal_RE_*) contra os 82 prédios LP_* (caixa do colisor) e as casas
// CasaNova_* (colisores na altura do fio). Vértice a mais de 0,05 m (prédio) / 0,30 m (casa) para dentro da caixa = fio dentro.
// Também a posição dos postes de cada vão achado. Saída: tools/agentes_2026-11-12/o12l/fios_listar.txt
using UnityEngine; using UnityEditor; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script {
  static float Dentro(BoxCollider b, Vector3 w) { var l = b.transform.InverseTransformPoint(w) - b.center; var h = b.size * 0.5f;
    return Mathf.Min(h.x - Mathf.Abs(l.x), h.y - Mathf.Abs(l.y), h.z - Mathf.Abs(l.z)); }   // >0 = dentro (m, no espaço local ~ metros)
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    var rede = GameObject.Find("ReeloCityBairros/RedeEletrica"); if (rede == null) return "sem RedeEletrica";
    var fios = rede.GetComponentsInChildren<MeshFilter>(true).Where(m => m.name.StartsWith("Fios_RE_") || m.name.StartsWith("Ramal_RE_")).ToList();
    var lps = Object.FindObjectsByType<LODGroup>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(l => l.name.StartsWith("LP_")).Select(l => l.GetComponentInChildren<BoxCollider>(true)).Where(b => b != null).ToList();
    var casas = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(t => t.name.StartsWith("CasaNova_")).SelectMany(t => t.GetComponentsInChildren<BoxCollider>(true).Select(b => (t.name, b))).ToList();
    var casasMesh = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(t => t.name.StartsWith("CasaNova_")).SelectMany(t => t.GetComponentsInChildren<MeshCollider>(true).Select(m => (t.name, m))).ToList();
    var postes = rede.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("Poste_RE_")).GroupBy(t => t.name).ToDictionary(g => g.Key, g => g.First());
    var sb = new StringBuilder(); int nAchados = 0;
    foreach (var mf in fios) {
      if (mf.sharedMesh == null) continue;
      var w = mf.sharedMesh.vertices.Select(v => mf.transform.TransformPoint(v)).ToArray();
      var mn = w.Aggregate(Vector3.Min); var mx = w.Aggregate(Vector3.Max); var bb = new Bounds((mn + mx) / 2, mx - mn);
      foreach (var b in lps) {
        if (!b.bounds.Intersects(bb)) continue;
        int n = 0; float pior = 0; foreach (var v in w) { var d = Dentro(b, v); if (d > 0.05f) { n++; pior = Mathf.Max(pior, d); } }
        if (n > 0) { nAchados++; sb.Append($"PREDIO {b.GetComponentInParent<LODGroup>().name} <- {Cam(mf.transform)} : {n}/{w.Length} vértices, até {pior:F2} m dentro; fio {mn:F2}..{mx:F2}\n"); }
      }
      foreach (var (nome, b) in casas) {
        if (!b.bounds.Intersects(bb)) continue;
        int n = 0; float pior = 0; foreach (var v in w) { var d = Dentro(b, v); if (d > 0.30f) { n++; pior = Mathf.Max(pior, d); } }
        if (n > 0) { nAchados++; sb.Append($"CASA {nome}/{b.name} <- {Cam(mf.transform)} : {n} vértices, até {pior:F2} m\n"); }
      }
      foreach (var (nome, m) in casasMesh) {
        if (!m.bounds.Intersects(bb)) continue;
        int n = 0; foreach (var v in w) { if (!m.bounds.Contains(v)) continue; var cp = m.ClosestPoint(v); if ((cp - v).sqrMagnitude < 1e-8f && m.convex) n++; }
        if (n > 0) { nAchados++; sb.Append($"CASA(malha convexa) {nome}/{m.name} <- {Cam(mf.transform)} : {n} vértices\n"); }
      }
    }
    sb.Append("\nPOSTES:\n");
    foreach (var k in new[] { "0004", "0005", "0006", "0007", "0499", "0500", "0501", "0502", "0419" }) if (postes.TryGetValue("Poste_RE_" + k, out var p)) sb.Append($"Poste_RE_{k} {p.position:F2} rot {p.eulerAngles:F0} pai {p.parent.name}\n");
    var viz = fios.Where(f => f.name.Contains("0005") || f.name.Contains("0006") || f.name.Contains("0500") || f.name.Contains("0501") || f.name.Contains("0419")).Select(f => Cam(f.transform) + " mesh=" + f.sharedMesh.name + " " + AssetDatabase.GetAssetPath(f.sharedMesh));
    sb.Append("\nFIOS VIZINHOS:\n" + string.Join("\n", viz));
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12l/fios_listar.txt", sb.ToString());
    return $"fios {fios.Count}, prédios {lps.Count}, colisores de casa {casas.Count}+{casasMesh.Count}, achados {nAchados}\n" + sb;
  }
  static string Cam(Transform t) { var s = t.name; while (t.parent != null && t.parent.name != "RedeEletrica") { t = t.parent; s = t.name + "/" + s; } return s; }
}
