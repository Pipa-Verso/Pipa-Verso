// O12G (13/11): refaz o NavMesh do bairro LajeNova (mesma receita do Editor/NavMeshBairros.Assar) depois da troca dos prédios/mansão low poly
using UnityEngine; using UnityEditor; using UnityEngine.AI; using System.Collections.Generic;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  string nome = "LajeNova"; var bt = System.Type.GetType("PipaVerse.EditorTools.NavMeshBairros, Assembly-CSharp-Editor");
  var dic = (Dictionary<string, (Vector3 centro, Vector2 meia)>)bt.GetField("Bairros").GetValue(null); var (c, m) = dic[nome];
  var cfg = NavMesh.GetSettingsByID(0); cfg.overrideVoxelSize = true; cfg.voxelSize = 0.2f; cfg.overrideTileSize = true; cfg.tileSize = 256;
  var mor = GameObject.Find("Moradores"); bool estava = mor != null && mor.activeSelf; if (mor != null) mor.SetActive(false);
  Physics.SyncTransforms(); var t0 = System.Diagnostics.Stopwatch.StartNew(); string r;
  try {
    var lim = new Bounds(c + new Vector3(0f, 40f, 0f), new Vector3(m.x * 2f, 140f, m.y * 2f));
    var fontes = new List<NavMeshBuildSource>();
    var mask = (int)System.Type.GetType("PipaVerse.Tri, Assembly-CSharp").GetField("MascaraCenario").GetValue(null);
    NavMeshBuilder.CollectSources(lim, mask, NavMeshCollectGeometry.PhysicsColliders, 0, new List<NavMeshBuildMarkup>(), fontes);
    var dados = NavMeshBuilder.BuildNavMeshData(cfg, fontes, lim, Vector3.zero, Quaternion.identity); dados.name = "NavMesh_" + nome;
    var cam = "Assets/PipaVerse/Resources/NavMeshBairros/" + nome + ".asset";
    System.IO.File.Copy(cam, "D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12g_antes/2026-11-13/NavMeshBairros/" + nome + ".asset", true);
    if (AssetDatabase.LoadAssetAtPath<Object>(cam) != null) AssetDatabase.DeleteAsset(cam);
    AssetDatabase.CreateAsset(dados, cam); AssetDatabase.SaveAssets(); r = $"{nome}: {fontes.Count} fontes, {t0.Elapsed.TotalSeconds:F0}s";
  } finally { if (mor != null) mor.SetActive(estava); }
  return r;
} }
