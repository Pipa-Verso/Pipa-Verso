// 29/10 T30: refaz SÓ o NavMesh do Centro (Resources/NavMeshBairros/Centro.asset) pela MESMA receita do Editor/NavMeshBairros.Assar
// (colisores físicos na Tri.MascaraCenario, agente 0, voxel 0,2, tile 256, Moradores desligados durante o cozimento). Cópia do .asset antes.
// Depois: confere que nenhum ponto de NavMesh fica dentro da planta (miolo 60%) dos prédios do Centro.
using UnityEngine; using UnityEngine.AI; using UnityEditor; using System.Collections.Generic; using System.Linq;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO play";
  const string cam = "Assets/PipaVerse/Resources/NavMeshBairros/Centro.asset";
  var abs = System.IO.Path.GetFullPath(cam); var bk = "D:/Pipa Verse/Pipa-Verse/tools/agentes_29-10/predios/antes/NavMesh_Centro.asset.antes_t30";
  if (!System.IO.File.Exists(bk)) System.IO.File.Copy(abs, bk);
  var cfg = NavMesh.GetSettingsByID(0); cfg.overrideVoxelSize = true; cfg.voxelSize = 0.2f; cfg.overrideTileSize = true; cfg.tileSize = 256;
  var c = new Vector3(371f, 0f, 371.5f); var m = new Vector2(167f, 163f);
  var mor = GameObject.Find("Moradores"); if (mor != null) mor.SetActive(false); Physics.SyncTransforms(); var t0 = System.Diagnostics.Stopwatch.StartNew();
  NavMeshData dados; int nf;
  try { var lim = new Bounds(c + new Vector3(0f, 40f, 0f), new Vector3(m.x * 2f, 140f, m.y * 2f)); var fontes = new List<NavMeshBuildSource>();
    var marcas = new List<NavMeshBuildMarkup>(); // prédios: obstáculo, nunca chão andável (nada de NPC/bicho em laje, telhado ou base do prédio)
    foreach (var gp in new[] { "ReeloCityBairros/Bairro_Centro/PrediosNovos", "ReeloCityBairros/Bairro_Centro/PrediosReais" }) foreach (Transform u in GameObject.Find(gp).transform) marcas.Add(new NavMeshBuildMarkup { root = u, overrideArea = true, area = 1, applyToChildren = true });
    foreach (Transform u in GameObject.Find("ReeloCityBairros/Bairro_Centro").transform) if (u.name.StartsWith("Predio_")) marcas.Add(new NavMeshBuildMarkup { root = u, overrideArea = true, area = 1, applyToChildren = true });
    NavMeshBuilder.CollectSources(lim, PipaVerse.Tri.MascaraCenario, NavMeshCollectGeometry.PhysicsColliders, 0, marcas, fontes); nf = fontes.Count;
    dados = NavMeshBuilder.BuildNavMeshData(cfg, fontes, lim, Vector3.zero, Quaternion.identity); dados.name = "NavMesh_Centro"; }
  finally { if (mor != null) mor.SetActive(true); }
  // conferir antes de gravar: NavMesh dentro dos prédios
  var inst = NavMesh.AddNavMeshData(dados); int dentro = 0, pred = 0; var ruins = new List<string>();
  foreach (var gp in new[] { "ReeloCityBairros/Bairro_Centro/PrediosNovos", "ReeloCityBairros/Bairro_Centro/PrediosReais" }) foreach (Transform u in GameObject.Find(gp).transform) {
    var rs = u.GetComponentsInChildren<MeshRenderer>().Where(r => !r.name.Contains("LOD1")).ToArray(); if (rs.Length == 0) continue; var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); pred++; int k = 0;
    for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) { var p = new Vector3(b.center.x + i * b.extents.x * 0.5f, b.min.y + 0.3f, b.center.z + j * b.extents.z * 0.5f);
      if (NavMesh.SamplePosition(p, out var h, 0.5f, NavMesh.AllAreas) && Mathf.Abs(h.position.y - (b.min.y + 0.15f)) < 0.5f && new Vector2(h.position.x - p.x, h.position.z - p.z).magnitude < 0.3f) k++; }
    if (k >= 3) { dentro++; ruins.Add(u.name + " " + k + "/9"); } }
  NavMesh.RemoveNavMeshData(inst);
  if (AssetDatabase.LoadAssetAtPath<Object>(cam) != null) AssetDatabase.DeleteAsset(cam);
  AssetDatabase.CreateAsset(dados, cam); AssetDatabase.SaveAssets();
  var rel = $"Centro (prédios = não andável): {nf} fontes, {t0.Elapsed.TotalSeconds:F0}s; prédios={pred} com_navmesh_no_chao_de_dentro(>=3/9)={dentro} {string.Join(", ", ruins.Take(12))}";
  System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_29-10/predios/navmesh_centro.txt", rel); return rel; } }
