// O12L (15/11): ponta da casa de cada ramal (Ramal_RE_*: P = ponta alta no poste, E = ponta mais longe). Ponta "solta" = nenhum
// colisor de construção a 0,7 m de E (prédio LP_, casa, parede...). ARG: "listar" (grava ramais_soltos_<ARG2>.txt) |
// "aplicar:<nome1>,<nome2>" -> esses ramais passam a terminar na construção (LP_ ou CasaNova_) mais perto do poste, a <= 16 m:
// ponta nova = ponto do colisor mais perto do poste (na altura de E), 5 cm para fora; vértices andam (E'-E) x posição ao longo do ramal.
using UnityEngine; using UnityEditor; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script {
  const string ARG = "@ARG@"; const string PF = "Assets/PipaVerse/Cenario/LowPoly_Predios/Fios";
  static bool Construcao(Collider c) {
    if (c.isTrigger) return false; var n = c.name.ToLowerInvariant();
    if (n.Contains("poste") || n.Contains("fio") || n.Contains("ramal") || n.Contains("asfalto") || n.Contains("calcada") || n.Contains("chao") || n.Contains("arvore") || n.Contains("palmeira") || n.Contains("quarteirao")) return false;
    return c.bounds.size.y > 1.5f; }
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    Physics.SyncTransforms();
    var rede = GameObject.Find("ReeloCityBairros/RedeEletrica");
    var raizes = rede.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("Ramal_RE_") && (t.parent == null || !t.parent.name.StartsWith("Ramal_RE_"))).ToList();
    var sb = new StringBuilder(); int soltos = 0;
    var alvo = ARG.StartsWith("aplicar:") ? new HashSet<string>(ARG.Substring(8).Split(',')) : null;
    foreach (var r in raizes) {
      var mfs = r.GetComponentsInChildren<MeshFilter>(true).Where(q => q.sharedMesh != null).ToList(); if (mfs.Count == 0) continue;
      var tudo = mfs.SelectMany(q => q.sharedMesh.vertices.Select(v => q.transform.TransformPoint(v))).ToList();
      var P = tudo.OrderByDescending(v => v.y).First(); var E = tudo.OrderByDescending(v => new Vector2(v.x - P.x, v.z - P.z).sqrMagnitude).First();
      bool preso = Physics.OverlapSphere(E, 0.7f, ~0, QueryTriggerInteraction.Ignore).Any(Construcao);
      if (alvo == null) { if (!preso) { soltos++; sb.Append($"{r.name} ponta {E:F2} poste {P:F2}\n"); } continue; }
      if (!alvo.Contains(r.name)) continue;
      // construção mais perto do poste
      Collider melhor = null; Vector3 mp = default; float md = 16f;
      foreach (var c in Physics.OverlapSphere(new Vector3(P.x, E.y, P.z), 16f, ~0, QueryTriggerInteraction.Ignore)) {
        if (!Construcao(c)) continue; bool ok = c.GetComponentInParent<LODGroup>(true) is LODGroup lg && lg.name.StartsWith("LP_");
        for (var x = c.transform; x != null && !ok; x = x.parent) if (x.name.StartsWith("CasaNova_")) ok = true; if (!ok) continue;
        var q = c.ClosestPoint(new Vector3(P.x, E.y, P.z)); float d = new Vector2(q.x - P.x, q.z - P.z).magnitude; if (d < md) { md = d; melhor = c; mp = q; } }
      if (melhor == null) { sb.Append($"{r.name}: sem construção a 16 m do poste\n"); continue; }
      var dir = new Vector3(P.x - mp.x, 0, P.z - mp.z).normalized; var E2 = mp + dir * 0.05f; var dE = new Vector3(E2.x - E.x, 0, E2.z - E.z);
      var ab = new Vector2(E.x - P.x, E.z - P.z); float L2 = Mathf.Max(ab.sqrMagnitude, 1e-4f);
      foreach (var mf in mfs) {
        var m0 = mf.sharedMesh; var w = m0.vertices.Select(v => mf.transform.TransformPoint(v)).ToArray();
        for (int i = 0; i < w.Length; i++) { float t = Mathf.Clamp01(Vector2.Dot(new Vector2(w[i].x - P.x, w[i].z - P.z), ab) / L2); w[i] += dE * t; }
        var m1 = Object.Instantiate(m0); m1.name = mf.name + "_o12l"; m1.vertices = w.Select(v => mf.transform.InverseTransformPoint(v)).ToArray(); m1.RecalculateBounds();
        var cam = $"{PF}/{mf.name}.asset"; if (AssetDatabase.LoadAssetAtPath<Mesh>(cam) != null) AssetDatabase.DeleteAsset(cam);
        AssetDatabase.CreateAsset(m1, cam); Undo.RecordObject(mf, "o12l"); mf.sharedMesh = m1; }
      sb.Append($"{r.name}: ponta {E:F2} -> {E2:F2} em {melhor.name} ({md:F1} m do poste)\n");
    }
    if (alvo != null) { AssetDatabase.SaveAssets(); UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene()); }
    var res = (alvo == null ? $"ramais {raizes.Count}, pontas soltas {soltos}\n" : "") + sb;
    System.IO.File.WriteAllText($"D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12l/ramais_pontas_{(alvo == null ? "listar" : "aplicar")}_{System.DateTime.Now:HHmm}.txt", res);
    return res.Length > 5000 ? res.Substring(0, 5000) : res;
  }
}
