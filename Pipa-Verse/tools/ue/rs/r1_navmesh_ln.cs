// R1 (20/10/2026, cópia do t7): reimporta rede_trafego.json e refaz SÓ o NavMesh da Laje Nova (mesma receita do Editor/NavMeshBairros.Assar)
using UnityEngine; using UnityEditor; using UnityEngine.AI; using System.Collections.Generic;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  AssetDatabase.ImportAsset("Assets/PipaVerse/Resources/Trafego/rede_trafego.json", ImportAssetOptions.ForceUpdate);
  var cfg = NavMesh.GetSettingsByID(0); cfg.overrideVoxelSize = true; cfg.voxelSize = 0.2f; cfg.overrideTileSize = true; cfg.tileSize = 256;
  var mor = GameObject.Find("Moradores"); bool estava = mor != null && mor.activeSelf; if (mor != null) mor.SetActive(false);
  Physics.SyncTransforms(); var t0 = System.Diagnostics.Stopwatch.StartNew(); string r;
  try {
    var c = new Vector3(-10f, 0f, 323f); var m = new Vector2(172f, 132f);
    var lim = new Bounds(c + new Vector3(0f, 40f, 0f), new Vector3(m.x * 2f, 140f, m.y * 2f));
    var fontes = new List<NavMeshBuildSource>();
    var mask = (int)System.Type.GetType("PipaVerse.Tri, Assembly-CSharp").GetField("MascaraCenario").GetValue(null);
    NavMeshBuilder.CollectSources(lim, mask, NavMeshCollectGeometry.PhysicsColliders, 0, new List<NavMeshBuildMarkup>(), fontes);
    var dados = NavMeshBuilder.BuildNavMeshData(cfg, fontes, lim, Vector3.zero, Quaternion.identity); dados.name = "NavMesh_LajeNova";
    var cam = "Assets/PipaVerse/Resources/NavMeshBairros/LajeNova.asset"; if (AssetDatabase.LoadAssetAtPath<Object>(cam) != null) AssetDatabase.DeleteAsset(cam);
    AssetDatabase.CreateAsset(dados, cam); AssetDatabase.SaveAssets(); r = $"LajeNova: {fontes.Count} fontes, {t0.Elapsed.TotalSeconds:F0}s";
  } finally { if (mor != null) mor.SetActive(estava); }
  return r;
} }
