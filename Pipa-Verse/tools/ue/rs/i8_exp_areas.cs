// 11/11/2026 (item 8): FORA do Play — experimento: recorte de 120x120 m da Vila assado na memória com combinações de área para
// grama (markup), asfalto (markup) e caixa modificadora; mede m² por área e quanto da pista fica andável.
using System.Collections.Generic; using UnityEngine; using UnityEngine.AI;
public static class Script {
  static int padrao = 0; static string Rodar(int aGrama, int aAsf, int aCaixa, bool caixas) {
    var c = new Vector3(-150f, 0f, 30f); var lim = new Bounds(c + Vector3.up * 20f, new Vector3(120f, 80f, 120f));
    var cfg = NavMesh.GetSettingsByID(0); cfg.overrideVoxelSize = true; cfg.voxelSize = 0.2f; cfg.overrideTileSize = true; cfg.tileSize = 256;
    var marcas = new List<NavMeshBuildMarkup>();
    foreach (var col in Physics.OverlapBox(lim.center, lim.extents, Quaternion.identity, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) {
      var n = col.name.ToLowerInvariant();
      if (n == "asfalto" && aAsf >= 0) marcas.Add(new NavMeshBuildMarkup { root = col.transform, overrideArea = true, area = aAsf });
      else if (n.Contains("grama") && aGrama >= 0) marcas.Add(new NavMeshBuildMarkup { root = col.transform, overrideArea = true, area = aGrama }); }
    var fontes = new List<NavMeshBuildSource>();
    NavMeshBuilder.CollectSources(lim, PipaVerse.Tri.MascaraCenario, NavMeshCollectGeometry.PhysicsColliders, padrao, marcas, fontes);
    if (caixas) { // uma caixa grande cobrindo a pista: 40 x 40 m em volta de um ponto de asfalto
      fontes.Add(new NavMeshBuildSource { shape = NavMeshBuildSourceShape.ModifierBox, area = aCaixa, transform = Matrix4x4.TRS(new Vector3(-172.6f, 0f, 56.4f), Quaternion.identity, Vector3.one), size = new Vector3(6f, 3f, 30f) }); }
    var d = NavMeshBuilder.BuildNavMeshData(cfg, fontes, lim, Vector3.zero, Quaternion.identity);
    var inst = NavMesh.AddNavMeshData(d); string r = "";
    try { var t = NavMesh.CalculateTriangulation(); var a = new Dictionary<int, float>(); float pista = 0f, pistaNao = 0f; var ex = new List<string>();
      for (int i = 0; i < t.indices.Length / 3; i++) { var p0 = t.vertices[t.indices[3 * i]]; var p1 = t.vertices[t.indices[3 * i + 1]]; var p2 = t.vertices[t.indices[3 * i + 2]];
        var m = (p0 + p1 + p2) / 3f; if (!lim.Contains(m)) continue; float ar = Vector3.Cross(p1 - p0, p2 - p0).magnitude * 0.5f; int k = t.areas[i]; a[k] = a.TryGetValue(k, out var x) ? x + ar : ar;
        if (PipaVerse.NavegacaoNpc.NaPista(m)) { if (k == aAsf) pista += ar; else { pistaNao += ar; if (ex.Count < 8 && ar > 3f) { string sob = ""; foreach (var hh in Physics.RaycastAll(m + Vector3.up * 2f, Vector3.down, 4f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) sob += hh.collider.name + "(" + hh.collider.GetInstanceID() + ")@" + hh.point.y.ToString("F2") + " "; ex.Add($"{m:F1} k={k} {ar:F0}m2 {sob}"); } } } }
      foreach (var kv in a) r += $"a{kv.Key}={kv.Value:F0} "; r += $"| na pista: com área do asfalto {pista:F0}, outra {pistaNao:F0} ex: " + string.Join(" || ", ex);
      // a caixa
      if (NavMesh.SamplePosition(new Vector3(-172.6f, 0.2f, 56.4f), out var h, 0.5f, NavMesh.AllAreas)) { int ar2 = 0; for (int b = 0; b < 32; b++) if ((h.mask & (1 << b)) != 0) ar2 = b; r += $" | no ponto da caixa: área {ar2}"; }
    } finally { NavMesh.RemoveNavMeshData(inst); Object.DestroyImmediate(d); }
    return r; }
  public static string Run() { if (Application.isPlaying) return "em Play";
    var sb = new System.Text.StringBuilder();
    padrao = 3; sb.Append("G padrão3 asf4 caixa4: " + Rodar(-1, 4, 4, true) + " ;; ");
    padrao = 3; sb.Append("H padrão3 asf6 caixa6: " + Rodar(-1, 6, 6, true) + " ;; ");
    return sb.ToString(); } }
