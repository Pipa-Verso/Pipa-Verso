// O12L (16/11): cópia do o12g_nav_Centro2 com os prédios LP_ e as casas CasaNova_ marcados como NÃO ANDÁVEIS (NavMeshBuildMarkup área 1):
// sem isso o NavMesh passava por DENTRO das caixas dos prédios (cães/moradores dentro do 93, Q20_113, sanzio). ARG = bairro.
// Original: O12G (13/11): refaz o NavMesh do bairro Centro (mesma receita do Editor/NavMeshBairros.Assar) depois da troca dos prédios/mansão low poly
using UnityEngine; using UnityEditor; using UnityEngine.AI; using System.Collections.Generic;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  string nome = "@ARG@"; var bt = System.Type.GetType("PipaVerse.EditorTools.NavMeshBairros, Assembly-CSharp-Editor");
  var dic = (Dictionary<string, (Vector3 centro, Vector2 meia)>)bt.GetField("Bairros").GetValue(null); var (c, m) = dic[nome];
  var cfg = NavMesh.GetSettingsByID(0); cfg.overrideVoxelSize = true; cfg.voxelSize = 0.2f; cfg.overrideTileSize = true; cfg.tileSize = 256;
  var mor = GameObject.Find("Moradores"); bool estava = mor != null && mor.activeSelf; if (mor != null) mor.SetActive(false);
  Physics.SyncTransforms(); var t0 = System.Diagnostics.Stopwatch.StartNew(); string r;
  try {
    var lim = new Bounds(c + new Vector3(0f, 40f, 0f), new Vector3(m.x * 2f, 140f, m.y * 2f));
    var fontes = new List<NavMeshBuildSource>();
    var mask = (int)System.Type.GetType("PipaVerse.Tri, Assembly-CSharp").GetField("MascaraCenario").GetValue(null);
    var marc = new List<NavMeshBuildMarkup>();
    foreach (var lg in Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None)) if (lg.name.StartsWith("LP_")) marc.Add(new NavMeshBuildMarkup { root = lg.transform, overrideArea = true, area = 1 });
    foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)) if (t.name.StartsWith("CasaNova_") || (t.name == "Vila_Casas" && t.parent != null && t.parent.name == "Bairro_Vila")) marc.Add(new NavMeshBuildMarkup { root = t, overrideArea = true, area = 1 });
    NavMeshBuilder.CollectSources(lim, mask, NavMeshCollectGeometry.PhysicsColliders, 0, marc, fontes);
    var dados = NavMeshBuilder.BuildNavMeshData(cfg, fontes, lim, Vector3.zero, Quaternion.identity); dados.name = "NavMesh_" + nome;
    var cam = "Assets/PipaVerse/Resources/NavMeshBairros/" + nome + ".asset";
    System.IO.Directory.CreateDirectory("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12l_antes/2026-11-16_nav"); System.IO.File.Copy(cam, "D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12l_antes/2026-11-16_nav/" + nome + ".asset", true);
    if (AssetDatabase.LoadAssetAtPath<Object>(cam) != null) AssetDatabase.DeleteAsset(cam);
    AssetDatabase.CreateAsset(dados, cam); AssetDatabase.SaveAssets(); r = $"{nome}: {fontes.Count} fontes, {marc.Count} marcados não-andáveis, {t0.Elapsed.TotalSeconds:F0}s";
  } finally { if (mor != null) mor.SetActive(estava); }
  return r;
} }
