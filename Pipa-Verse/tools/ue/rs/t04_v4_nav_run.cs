// T04 v4: NavMesh depois dos colisores novos. (1) Vila (NavMeshSurface "Navegacao" da cena): refaz SÓ os tiles do campinho/canteiro
// e das lojas Reelo (NavMeshBuilder.UpdateNavMeshData, mesmas configurações/fontes da surface) — o bake inteiro leva 30 min;
// (2) Navegacao_PracaVento (cena): tiles em volta do Hall e das casas com guarda-corpo novo; (3) bairros em Resources/NavMeshBairros
// (Arena,Praca,LajeNova = lista separada por vírgula) refeitos com a mesma receita do Editor/NavMeshBairros.Assar. Backups em T04_muros/antes2/.
using UnityEngine; using UnityEditor; using UnityEngine.AI; using System.Linq; using System.Collections.Generic;
public static class Script {
  const string BAIRROS = "Arena,Praca,LajeNova";
  const string BK = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T04_muros/antes2/";
  static List<NavMeshBuildSource> Fontes(Unity.AI.Navigation.NavMeshSurface s, Bounds mundo) {
    var f = new List<NavMeshBuildSource>();
    NavMeshBuilder.CollectSources(mundo, s.layerMask, s.useGeometry, s.defaultArea, new List<NavMeshBuildMarkup>(), f);
    // como a NavMeshSurface: ignora agentes e obstáculos (NavMeshAgent/NavMeshObstacle)
    f.RemoveAll(x => x.component != null && (x.component.gameObject.GetComponentInParent<NavMeshAgent>() != null || x.component.gameObject.GetComponentInParent<NavMeshObstacle>() != null));
    return f;
  }
  static string Parcial(string nome, Bounds regiaoMundo) {
    var g = GameObject.Find(nome); var s = g.GetComponent<Unity.AI.Navigation.NavMeshSurface>(); var d = s.navMeshData; var cam = AssetDatabase.GetAssetPath(d);
    System.IO.File.Copy(System.IO.Path.GetFullPath(cam), BK + System.IO.Path.GetFileName(cam), true);
    var cfg = s.GetBuildSettings(); var t0 = System.Diagnostics.Stopwatch.StartNew();
    var coleta = new Bounds(regiaoMundo.center, regiaoMundo.size + new Vector3(70f, 0f, 70f));
    var fontes = Fontes(s, coleta);
    var local = new Bounds(s.transform.InverseTransformPoint(regiaoMundo.center), regiaoMundo.size);
    bool ok = NavMeshBuilder.UpdateNavMeshData(d, cfg, fontes, local);
    EditorUtility.SetDirty(d); AssetDatabase.SaveAssets();
    return $"{nome}: tiles de {regiaoMundo.min:F0}..{regiaoMundo.max:F0} refeitos={ok} ({fontes.Count} fontes, voxel {cfg.voxelSize:F3}, {t0.Elapsed.TotalSeconds:F0} s) -> {cam}";
  }
  public static string Run() {
    if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "ABORTADO: play/compilando";
    var sb = new System.Text.StringBuilder();
    var mor = GameObject.Find("Moradores"); bool estava = mor != null && mor.activeSelf; if (mor != null) mor.SetActive(false);
    Physics.SyncTransforms();
    try {
      // (1) Vila: campinho + canteiro (x 15..60, z -16..28) e lojas Reelo (x -16..45, z 48..60) -> uma região
      var vila = new Bounds(); vila.SetMinMax(new Vector3(-18f, -5f, -20f), new Vector3(62f, 30f, 62f));
      sb.AppendLine(Parcial("Navegacao", vila));
      // (2) PracaVento: região que cobre o Hall e as casas da Praça com guarda-corpo novo dentro do volume da surface
      var pv = GameObject.Find("Navegacao_PracaVento").GetComponent<Unity.AI.Navigation.NavMeshSurface>();
      var vol = new Bounds(pv.transform.TransformPoint(pv.center), pv.size); var reg = new Bounds(); bool tem = false;
      var pontos = new List<Vector3>();
      var pg = GameObject.Find("ReeloCityBairros/Bairro_Praca/Hall_da_Fama/Hall_Exposicao/Painel_Exposicao_Fundo"); if (pg) pontos.Add(pg.transform.position);
      foreach (var mc in Object.FindObjectsByType<MeshCollider>(FindObjectsSortMode.None)) { var r = mc.GetComponent<MeshRenderer>(); if (!r) continue; var mt = r.sharedMaterials.FirstOrDefault(x => x); if (mt && mt.name.StartsWith("Fer_forg")) pontos.Add(r.bounds.center); }
      foreach (var p in pontos) { if (!vol.Contains(new Vector3(p.x, vol.center.y, p.z))) continue; var b = new Bounds(p, new Vector3(16f, 30f, 16f)); if (!tem) { reg = b; tem = true; } else reg.Encapsulate(b); }
      if (tem) { reg.SetMinMax(Vector3.Max(reg.min, vol.min), Vector3.Min(reg.max, vol.max)); sb.AppendLine(Parcial("Navegacao_PracaVento", reg)); }
      else sb.AppendLine("Navegacao_PracaVento: nada mexido dentro do volume dela");
      // (3) bairros (Resources) — mesma receita do NavMeshBairros.Assar
      var bt = System.Type.GetType("PipaVerse.EditorTools.NavMeshBairros, Assembly-CSharp-Editor");
      var dic = (Dictionary<string, (Vector3 centro, Vector2 meia)>)bt.GetField("Bairros").GetValue(null);
      var mask = (int)System.Type.GetType("PipaVerse.Tri, Assembly-CSharp").GetField("MascaraCenario").GetValue(null);
      foreach (var nome in BAIRROS.Split(',').Select(x => x.Trim()).Where(x => dic.ContainsKey(x))) {
        var (c, m) = dic[nome]; var cfg = NavMesh.GetSettingsByID(0); cfg.overrideVoxelSize = true; cfg.voxelSize = 0.2f; cfg.overrideTileSize = true; cfg.tileSize = 256;
        var t0 = System.Diagnostics.Stopwatch.StartNew(); var lim = new Bounds(c + new Vector3(0f, 40f, 0f), new Vector3(m.x * 2f, 140f, m.y * 2f));
        var fontes = new List<NavMeshBuildSource>(); NavMeshBuilder.CollectSources(lim, mask, NavMeshCollectGeometry.PhysicsColliders, 0, new List<NavMeshBuildMarkup>(), fontes);
        var dados = NavMeshBuilder.BuildNavMeshData(cfg, fontes, lim, Vector3.zero, Quaternion.identity); dados.name = "NavMesh_" + nome;
        var cam = "Assets/PipaVerse/Resources/NavMeshBairros/" + nome + ".asset"; System.IO.File.Copy(System.IO.Path.GetFullPath(cam), BK + "NavMeshBairros_" + nome + ".asset", true);
        if (AssetDatabase.LoadAssetAtPath<Object>(cam) != null) AssetDatabase.DeleteAsset(cam); AssetDatabase.CreateAsset(dados, cam); AssetDatabase.SaveAssets();
        sb.AppendLine($"bairro {nome}: {fontes.Count} fontes, {t0.Elapsed.TotalSeconds:F0} s -> {cam}"); }
    } finally { if (mor != null) mor.SetActive(estava); }
    var cena = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene(); sb.AppendLine("cena suja depois do NavMesh=" + cena.isDirty);
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T04_muros/v4_navmesh.txt", sb.ToString());
    return sb.ToString();
  }
}
