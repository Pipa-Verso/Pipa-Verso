// [20/10/2026] T12 — refaz SÓ o NavMesh da Laje Nova (mesmas regras de Editor/NavMeshBairros.Assar) depois do final da rua novo.
using System.Collections.Generic; using UnityEditor; using UnityEngine; using UnityEngine.AI;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  var (c, m) = PipaVerse.EditorTools.NavMeshBairros.Bairros["LajeNova"];
  var cfg = NavMesh.GetSettingsByID(0); cfg.overrideVoxelSize = true; cfg.voxelSize = 0.2f; cfg.overrideTileSize = true; cfg.tileSize = 256;
  var mor = GameObject.Find("Moradores"); if (mor != null) mor.SetActive(false); Physics.SyncTransforms();
  var t0 = System.Diagnostics.Stopwatch.StartNew(); string r;
  try {
    var limites = new Bounds(c + new Vector3(0f, 40f, 0f), new Vector3(m.x * 2f, 140f, m.y * 2f)); var fontes = new List<NavMeshBuildSource>();
    NavMeshBuilder.CollectSources(limites, PipaVerse.Tri.MascaraCenario, NavMeshCollectGeometry.PhysicsColliders, 0, new List<NavMeshBuildMarkup>(), fontes);
    var dados = NavMeshBuilder.BuildNavMeshData(cfg, fontes, limites, Vector3.zero, Quaternion.identity); dados.name = "NavMesh_LajeNova";
    var caminho = "Assets/PipaVerse/Resources/NavMeshBairros/LajeNova.asset"; if (AssetDatabase.LoadAssetAtPath<Object>(caminho) != null) AssetDatabase.DeleteAsset(caminho);
    AssetDatabase.CreateAsset(dados, caminho); AssetDatabase.SaveAssets(); r = $"LajeNova: {fontes.Count} fontes, {t0.Elapsed.TotalSeconds:F0}s";
  } finally { if (mor != null) mor.SetActive(true); }
  return r;
} }
