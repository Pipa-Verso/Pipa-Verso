// O12L (16/11): refaz o NavMesh de um NavMeshSurface da cena (ARG = nome do objeto: "Navegacao" = Vila, "Navegacao_PracaVento") com
// as mesmas configurações da superfície (volume, camadas, agente, voxel, tile), mas com prédios LP_, casas CasaNova_ e as casas da Vila
// (Bairro_Vila/Vila_Casas) marcados como NÃO ANDÁVEIS (NavMeshBuildMarkup área 1). Grava o NavMeshData no mesmo caminho (cópia de antes
// em tools/agentes_2026-11-12/o12l_antes/2026-11-16_nav/) e liga na superfície. Não grava a cena.
using UnityEngine; using UnityEngine.AI; using UnityEditor; using Unity.AI.Navigation; using System.Collections.Generic; using System.Linq;
public static class Script {
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    var s = Object.FindObjectsByType<NavMeshSurface>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(x => x.name == "@ARG@");
    if (s == null) return "sem superfície @ARG@";
    var cam = AssetDatabase.GetAssetPath(s.navMeshData); if (string.IsNullOrEmpty(cam)) return "superfície sem asset";
    System.IO.Directory.CreateDirectory("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12l_antes/2026-11-16_nav");
    System.IO.File.Copy(cam, "D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12l_antes/2026-11-16_nav/" + System.IO.Path.GetFileName(cam), true);
    var cfg = s.GetBuildSettings();
    var marc = new List<NavMeshBuildMarkup>();
    foreach (var lg in Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None)) if (lg.name.StartsWith("LP_")) marc.Add(new NavMeshBuildMarkup { root = lg.transform, overrideArea = true, area = 1 });
    foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)) if (t.name.StartsWith("CasaNova_") || (t.name == "Vila_Casas" && t.parent != null && t.parent.name == "Bairro_Vila")) marc.Add(new NavMeshBuildMarkup { root = t, overrideArea = true, area = 1 });
    var mor = GameObject.Find("Moradores"); bool estava = mor != null && mor.activeSelf; if (mor != null) mor.SetActive(false);
    var t0 = System.Diagnostics.Stopwatch.StartNew(); var fontes = new List<NavMeshBuildSource>();
    try {
      Physics.SyncTransforms();
      var mundo = new Bounds(s.transform.TransformPoint(s.center), s.size);   // superfícies sem giro (conferido: rotação 0)
      NavMeshBuilder.CollectSources(mundo, s.layerMask, s.useGeometry, s.defaultArea, marc, fontes);
      // e uma caixa NÃO ANDÁVEL no volume de cada construção (casas ocas — galpão, garagem — deixavam o chão de dentro andável)
      int caixas = 0;
      foreach (var m in marc) { var cols = m.root.GetComponentsInChildren<Collider>().Where(c => !c.isTrigger && c.enabled && c.bounds.size.y > 2f).ToList(); if (cols.Count == 0) continue;
        var bb = cols[0].bounds; foreach (var c in cols) bb.Encapsulate(c.bounds); if (!bb.Intersects(mundo)) continue;
        if (m.root.name == "Vila_Casas") { foreach (Transform casa in m.root) { var cc = casa.GetComponentsInChildren<Collider>().Where(c => !c.isTrigger && c.enabled && c.bounds.size.y > 2f).ToList(); if (cc.Count == 0) continue; var cb = cc[0].bounds; foreach (var c in cc) cb.Encapsulate(c.bounds);
            fontes.Add(new NavMeshBuildSource { shape = NavMeshBuildSourceShape.ModifierBox, transform = Matrix4x4.TRS(cb.center, Quaternion.identity, Vector3.one), size = new Vector3(Mathf.Max(0.1f, cb.size.x - 0.6f), cb.size.y, Mathf.Max(0.1f, cb.size.z - 0.6f)), area = 1 }); caixas++; } continue; }
        fontes.Add(new NavMeshBuildSource { shape = NavMeshBuildSourceShape.ModifierBox, transform = Matrix4x4.TRS(bb.center, Quaternion.identity, Vector3.one), size = new Vector3(Mathf.Max(0.1f, bb.size.x - 0.6f), bb.size.y, Mathf.Max(0.1f, bb.size.z - 0.6f)), area = 1 }); caixas++; }
      var dados = NavMeshBuilder.BuildNavMeshData(cfg, fontes, new Bounds(s.center, s.size), s.transform.position, s.transform.rotation);
      dados.name = System.IO.Path.GetFileNameWithoutExtension(cam);
      s.RemoveData(); AssetDatabase.DeleteAsset(cam); AssetDatabase.CreateAsset(dados, cam); AssetDatabase.SaveAssets();
      Undo.RecordObject(s, "o12l"); s.navMeshData = dados; s.AddData();
      UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(s.gameObject.scene);
    } finally { if (mor != null) mor.SetActive(estava); }
    return $"{s.name}: {fontes.Count} fontes (caixas não-andáveis incluídas), {marc.Count} marcados não-andáveis, {t0.Elapsed.TotalSeconds:F0}s -> {cam}";
  }
}
