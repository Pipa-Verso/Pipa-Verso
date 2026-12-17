// 17/10/2026 (lojas_casas): SÓ LÊ. (1) faces térreas (vértices reais) de Terreo_lojas/Toldos/Porta/Vitrines dos prédios do Centro,
// peças das casas novas candidatas; (2) perfil do chão em frente às fachadas candidatas (raycast de cima, a cada 0,25 m).
// Grava tools/lojas_rodas/casas/frentes.txt e perfis.txt
using UnityEngine; using UnityEditor; using System.Text; using System.Linq; using System.Collections.Generic; using System.IO;
public static class Script {
  const string P = "D:/Pipa Verse/Pipa-Verse/tools/lojas_rodas/casas/";
  static List<Vector3> VertsMundo(Renderer r) {
    var L = new List<Vector3>(); var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) return L; var m = mf.sharedMesh; var V = m.vertices;
    if (r.isPartOfStaticBatch) { int ini = ((MeshRenderer)r).subMeshStartIndex; var usados = new HashSet<int>();
      for (int s = ini; s < ini + r.sharedMaterials.Length && s < m.subMeshCount; s++) foreach (var i in m.GetTriangles(s)) usados.Add(i);
      foreach (var i in usados) L.Add(V[i]); }
    else { var M = r.transform.localToWorldMatrix; foreach (var v in V) L.Add(M.MultiplyPoint3x4(v)); }
    return L;
  }
  static string Faces(List<Vector3> L, Bounds c) {
    // para cada lado da caixa do prédio (Corpo), vértices a < 0,6 m do plano: extensão ao longo do lado e altura
    var sb = new StringBuilder();
    var lados = new (string n, System.Func<Vector3, float> d, System.Func<Vector3, float> ao)[] {
      ("-x", v => Mathf.Abs(v.x - c.min.x), v => v.z), ("+x", v => Mathf.Abs(v.x - c.max.x), v => v.z),
      ("-z", v => Mathf.Abs(v.z - c.min.z), v => v.x), ("+z", v => Mathf.Abs(v.z - c.max.z), v => v.x) };
    foreach (var l in lados) { var S = L.Where(v => l.d(v) < 0.6f).ToList(); if (S.Count < 4) continue;
      sb.Append($" {l.n}[{S.Min(l.ao):F2}..{S.Max(l.ao):F2} y{S.Min(v => v.y):F2}..{S.Max(v => v.y):F2} n{S.Count}]"); }
    return sb.ToString();
  }
  static string Perfil(Vector3 o, Vector3 n, float y0) {
    var sb = new StringBuilder(); string ult = ""; float ini = 0;
    for (float d = -4.5f; d <= 16f; d += 0.25f) {
      var p = o + n * d; var hits = Physics.RaycastAll(new Vector3(p.x, y0 + 30f, p.z), Vector3.down, 60f, ~0, QueryTriggerInteraction.Ignore);
      string topo = "-"; string chao = "-";
      if (hits.Length > 0) { var t = hits.OrderByDescending(h => h.point.y).First(); topo = $"{t.collider.name}@{t.point.y:F2}";
        var g = hits.Where(h => h.point.y < y0 + 1.2f).OrderByDescending(h => h.point.y).FirstOrDefault(); if (g.collider) chao = $"{g.collider.name}@{g.point.y:F2}"; }
      string k = chao + " | topo " + topo;
      if (k != ult) { if (ult != "") sb.Append($"\n     {ini:F2}..{d - 0.25f:F2} m: {ult}"); ult = k; ini = d; }
    }
    sb.Append($"\n     {ini:F2}..16.00 m: {ult}"); return sb.ToString();
  }
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    var raiz = GameObject.Find("ReeloCityBairros").transform; var sb = new StringBuilder();
    // (1a) Centro + LN prédios
    foreach (var grupo in new[] { "Bairro_Centro", "Bairro_LajeNova" }) foreach (Transform p in raiz.Find(grupo)) {
      if (!p.name.StartsWith("Predio")) continue;
      var corpo = p.Cast<Transform>().FirstOrDefault(t => t.name.StartsWith("Corpo")); Bounds c;
      if (corpo && corpo.GetComponent<Renderer>()) c = corpo.GetComponent<Renderer>().bounds; else { c = p.GetComponentInChildren<Renderer>().bounds; foreach (var r in p.GetComponentsInChildren<Renderer>()) c.Encapsulate(r.bounds); }
      sb.AppendLine($"## {grupo}/{p.name} ativo={(p.gameObject.activeInHierarchy?1:0)} corpo x{c.min.x:F2}..{c.max.x:F2} y{c.min.y:F2}..{c.max.y:F2} z{c.min.z:F2}..{c.max.z:F2} static={(corpo?corpo.gameObject.isStatic:false)}");
      foreach (Transform f in p) { if (!(f.name.StartsWith("Terreo") || f.name.StartsWith("Toldo") || f.name.StartsWith("Porta") || f.name.StartsWith("Vitrine") || f.name.StartsWith("Janelas") || f.name.StartsWith("Sacadas"))) continue;
        var r = f.GetComponent<Renderer>(); if (!r) continue; sb.AppendLine($"   {f.name}:{Faces(VertsMundo(r), c)}"); }
    }
    // (1b) Casas novas candidatas: todas as peças com caixa
    var cn = raiz.Find("CasasNovas");
    foreach (var nome in new[] { "CasaNova_LajeNova_0653_Vila_Casa3_c3", "CasaNova_LajeNova_0655_Vila_Casa3_c5", "CasaNova_LajeNova_0602_Vila_Casa3_c3", "CasaNova_LajeNova_0691_Vila_Casa3_c5", "CasaNova_LajeNova_0692_Vila_Casa3_c2", "CasaNova_LajeNova_0579_Predio1", "CasaNova_LajeNova_0654_Vila_Casa1_c1" }) {
      var t = cn.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == nome); if (!t) { sb.AppendLine("## falta " + nome); continue; }
      sb.AppendLine($"## {nome} pos {t.position} roty {t.eulerAngles.y:F1} esc {t.lossyScale}");
      foreach (var r in t.GetComponentsInChildren<Renderer>(true)) { var b = r.bounds; sb.AppendLine($"   {r.name}|{(r.gameObject.activeInHierarchy?1:0)}|x{b.min.x:F2}..{b.max.x:F2} y{b.min.y:F2}..{b.max.y:F2} z{b.min.z:F2}..{b.max.z:F2}|lod={(r.GetComponentInParent<LODGroup>()?1:0)}"); }
    }
    // (1c) Vila: G126 e G123 — vértices de cada peça perto da face da frente (z máx da casa)
    foreach (var casa in new[] { "Casa_G126_", "Casa_G123_", "Toldo_Casa_G126_", "Toldo_Casa_G123_", "Ramal_Casa_G126_" }) {
      var vc = raiz.Find("Bairro_Vila/Vila_Casas");
      foreach (Transform t in vc) { if (!t.name.StartsWith(casa)) continue; var r = t.GetComponent<Renderer>(); if (!r) continue;
        var L = VertsMundo(r); if (L.Count == 0) continue; float zm = L.Max(v => v.z);
        var S = L.Where(v => v.z > zm - 0.4f).ToList();
        sb.AppendLine($"## VILA {t.name} n={L.Count} zmax={zm:F3} frente: x{S.Min(v => v.x):F2}..{S.Max(v => v.x):F2} y{S.Min(v => v.y):F2}..{S.Max(v => v.y):F2} z{S.Min(v => v.z):F2}..{zm:F2} static={r.isPartOfStaticBatch}");
        // perfil da face em fatias de 1 m em x: z máx de cada fatia (degraus da fachada)
        var fat = new StringBuilder("     fatias z_max:");
        for (float x = Mathf.Floor(L.Min(v => v.x)); x < L.Max(v => v.x); x += 1f) { var F = L.Where(v => v.x >= x && v.x < x + 1 && v.y < 4.5f).ToList(); if (F.Count > 0) fat.Append($" [{x:F0}:{F.Max(v => v.z):F2}]"); }
        sb.AppendLine(fat.ToString()); }
    }
    File.WriteAllText(P + "frentes.txt", sb.ToString());
    // (2) Perfis
    var pf = new StringBuilder();
    var cand = new (string n, float x, float z, float nx, float nz, float y0)[] {
      ("Vila G126 x-66", -66f, 55.25f, 0, 1, 0), ("Vila G126 x-62", -62f, 55.25f, 0, 1, 0), ("Vila G126 x-58", -58f, 55.25f, 0, 1, 0), ("Vila G126 x-54", -54f, 55.25f, 0, 1, 0),
      ("Vila G123 x68", 68f, 54.5f, 0, 1, 0), ("Vila G123 x72.5", 72.53f, 54.5f, 0, 1, 0), ("Vila G123 x77", 77f, 54.5f, 0, 1, 0),
      ("LN 0653 x-96", -96f, 271.04f, 0, -1, 0.25f), ("LN 0653 x-91.45", -91.45f, 271.04f, 0, -1, 0.25f), ("LN 0653 x-87", -87f, 271.04f, 0, -1, 0.25f),
      ("LN 0655 x-78", -78f, 270.95f, 0, -1, 0.25f), ("LN 0655 x-73.5", -73.5f, 270.95f, 0, -1, 0.25f), ("LN 0655 x-69", -69f, 270.95f, 0, -1, 0.25f),
      ("C Q15 Bikes z339", 356.88f, 339f, 1, 0, 0.15f), ("C Q15 Bikes z343.3", 356.88f, 343.3f, 1, 0, 0.15f), ("C Q15 Bikes z348", 356.88f, 348f, 1, 0, 0.15f),
      ("C Q15 Skate z353.5", 356.88f, 353.5f, 1, 0, 0.15f), ("C Q15 Skate z358.1", 356.88f, 358.1f, 1, 0, 0.15f), ("C Q15 Skate z362.6", 356.88f, 362.6f, 1, 0, 0.15f) };
    foreach (var c in cand) pf.AppendLine($"## {c.n} frente ({c.x},{c.z}) normal ({c.nx},{c.nz}):" + Perfil(new Vector3(c.x, 0, c.z), new Vector3(c.nx, 0, c.nz), c.y0));
    File.WriteAllText(P + "perfis.txt", pf.ToString());
    return "ok";
  }
}
