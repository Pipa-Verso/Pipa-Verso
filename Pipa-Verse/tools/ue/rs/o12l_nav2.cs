// O12L (16/11, v2): refaz o NavMesh de um bairro com as construções NÃO ANDÁVEIS por dentro, sem estragar as portas:
//  - prédios LP_ (caixa maciça): NavMeshBuildMarkup área 1;
//  - casas (CasaNova_* e cada casa de Bairro_Vila/Vila_Casas): uma caixa MACIÇA NÃO ANDÁVEL (Box área 1; a ModifierBox não pegava nos bairros grandes) no volume da casa, 0,6 m
//    para dentro de cada lado — o miolo some, a faixa da porta (por fora) continua como era. (A v1 marcava os colisores da casa e o
//    ponto de chegada da porta virava ilha: os moradores desistiam a 1,5 m da porta.)
// ARG = Centro | Praca | Parque | Arena | LajeNova (Resources/NavMeshBairros) ou Navegacao | Navegacao_PracaVento (NavMeshSurface da cena).
// Cópia de antes em tools/agentes_2026-11-12/o12l_antes/2026-11-16_nav2/. Não grava a cena.
using UnityEngine; using UnityEngine.AI; using UnityEditor; using Unity.AI.Navigation; using System.Collections.Generic; using System.Linq;
public static class Script {
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    string arg = "@ARG@"; NavMeshSurface sup = null; string cam; NavMeshBuildSettings cfg; Bounds limLocal, limMundo; Vector3 pos = Vector3.zero; Quaternion rot = Quaternion.identity; int mask; NavMeshCollectGeometry geo; int areaPadrao = 0;
    if (arg.StartsWith("Navegacao")) {
      sup = Object.FindObjectsByType<NavMeshSurface>(FindObjectsInactive.Include, FindObjectsSortMode.None).First(x => x.name == arg);
      cam = AssetDatabase.GetAssetPath(sup.navMeshData); cfg = sup.GetBuildSettings(); limLocal = new Bounds(sup.center, sup.size); limMundo = new Bounds(sup.transform.TransformPoint(sup.center), sup.size);
      pos = sup.transform.position; rot = sup.transform.rotation; mask = sup.layerMask; geo = sup.useGeometry; areaPadrao = sup.defaultArea;
    } else {
      var bt = System.Type.GetType("PipaVerse.EditorTools.NavMeshBairros, Assembly-CSharp-Editor");
      var dic = (Dictionary<string, (Vector3 centro, Vector2 meia)>)bt.GetField("Bairros").GetValue(null); var (c, m) = dic[arg];
      cfg = NavMesh.GetSettingsByID(0); cfg.overrideVoxelSize = true; cfg.voxelSize = 0.2f; cfg.overrideTileSize = true; cfg.tileSize = 256;
      limLocal = limMundo = new Bounds(c + new Vector3(0f, 40f, 0f), new Vector3(m.x * 2f, 140f, m.y * 2f));
      mask = PipaVerse.Tri.MascaraCenario; geo = NavMeshCollectGeometry.PhysicsColliders; cam = $"Assets/PipaVerse/Resources/NavMeshBairros/{arg}.asset";
    }
    var antes = "D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12l_antes/2026-11-16_nav2"; System.IO.Directory.CreateDirectory(antes);
    System.IO.File.Copy(cam, antes + "/" + System.IO.Path.GetFileName(cam), true);
    var marc = Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None).Where(l => l.name.StartsWith("LP_")).Select(l => new NavMeshBuildMarkup { root = l.transform, overrideArea = true, area = 1 }).ToList();
    var mor = GameObject.Find("Moradores"); bool estava = mor != null && mor.activeSelf; if (mor != null) mor.SetActive(false);
    var fontes = new List<NavMeshBuildSource>(); int caixas = 0; var t0 = System.Diagnostics.Stopwatch.StartNew();
    try {
      Physics.SyncTransforms();
      NavMeshBuilder.CollectSources(limMundo, mask, geo, areaPadrao, marc, fontes);
      var casas = new List<Transform>();
      foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)) {
        if (t.name.StartsWith("CasaNova_") && (t.parent == null || !t.parent.name.StartsWith("CasaNova_"))) casas.Add(t);
        if (t.name == "Vila_Casas" && t.parent != null && t.parent.name == "Bairro_Vila") foreach (Transform k in t) casas.Add(k); }
      foreach (var h in casas) {
        var cols = h.GetComponentsInChildren<Collider>().Where(c => !c.isTrigger && c.enabled && c.bounds.size.y > 2f).ToList(); if (cols.Count == 0) continue;
        var bb = cols[0].bounds; foreach (var c in cols) bb.Encapsulate(c.bounds); if (!bb.Intersects(limMundo)) continue;
        var tam = new Vector3(bb.size.x - 1.2f, bb.size.y, bb.size.z - 1.2f); if (tam.x < 0.5f || tam.z < 0.5f) continue;
        fontes.Add(new NavMeshBuildSource { shape = NavMeshBuildSourceShape.Box, transform = Matrix4x4.TRS(bb.center, Quaternion.identity, Vector3.one), size = tam, area = 1 }); caixas++;
      }
      var dados = NavMeshBuilder.BuildNavMeshData(cfg, fontes, limLocal, pos, rot); dados.name = System.IO.Path.GetFileNameWithoutExtension(cam);
      if (sup != null) sup.RemoveData();
      AssetDatabase.DeleteAsset(cam); AssetDatabase.CreateAsset(dados, cam); AssetDatabase.SaveAssets();
      if (sup != null) { Undo.RecordObject(sup, "o12l"); sup.navMeshData = dados; sup.AddData(); UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(sup.gameObject.scene); }
    } finally { if (mor != null) mor.SetActive(estava); }
    return $"{arg}: {fontes.Count} fontes, {marc.Count} prédios marcados, {caixas} caixas de casa, {t0.Elapsed.TotalSeconds:F0}s -> {cam}";
  }
}
