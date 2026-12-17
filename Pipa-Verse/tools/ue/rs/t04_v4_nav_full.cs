// T04 v4 — CONSERTO do NavMesh da Vila. O NavMeshBuilder.UpdateNavMeshData que usei para refazer "só os tiles do campinho" RECORTA
// o NavMeshData no volume pedido (descarta o resto): o NavMesh da Vila ficou só em volta do campinho (117 KB em vez de 8,2 MB).
// Aqui: (1) devolve o NavMesh da Vila salvo antes da minha mudança (antes2/, 18:52) para o caso de o editor reiniciar no meio;
// (2) refaz o NavMesh da Vila INTEIRO (volume completo da surface Navegacao, mesmas configurações, com os colisores novos e o volume
// "não andável" do muro do canteiro) em SEGUNDO PLANO (UpdateNavMeshDataAsync: o editor continua livre para os outros);
// ao terminar, grava o asset e escreve T04_muros/nav_full_ok.txt; (3) PracaVento refeita com o volume inteiro (síncrono, segundos).
using UnityEngine; using UnityEditor; using UnityEngine.AI; using System.Linq; using System.Collections.Generic;
public static class Script {
  const string BK = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T04_muros/antes2/";
  const string OK = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T04_muros/nav_full_ok.txt";
  static List<NavMeshBuildSource> Fontes(Unity.AI.Navigation.NavMeshSurface s, Bounds mundo) {
    var f = new List<NavMeshBuildSource>();
    NavMeshBuilder.CollectSources(mundo, s.layerMask, s.useGeometry, s.defaultArea, new List<NavMeshBuildMarkup>(), f);
    f.RemoveAll(x => x.component != null && (x.component.gameObject.GetComponentInParent<NavMeshAgent>() != null || x.component.gameObject.GetComponentInParent<NavMeshObstacle>() != null));
    foreach (var v in Object.FindObjectsByType<Unity.AI.Navigation.NavMeshModifierVolume>(FindObjectsSortMode.None)) {
      var c = v.transform.TransformPoint(v.center); if (!mundo.Contains(c)) continue;
      f.Add(new NavMeshBuildSource { shape = NavMeshBuildSourceShape.ModifierBox, transform = Matrix4x4.TRS(c, v.transform.rotation, Vector3.one), size = Vector3.Scale(v.size, v.transform.lossyScale), area = v.area }); }
    return f;
  }
  static int Cobertura(int mask) { int com = 0; for (float x = -150; x <= 150; x += 10) for (float z = -250; z <= 130; z += 10) {
      if (!Physics.Raycast(new Vector3(x, 60, z), Vector3.down, out var h, 120f, mask, QueryTriggerInteraction.Ignore) || Vector3.Dot(h.normal, Vector3.up) < 0.9f) continue;
      if (NavMesh.SamplePosition(h.point, out var n, 1f, NavMesh.AllAreas)) com++; } return com; }
  public static string Run() {
    if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "ABORTADO";
    var sb = new System.Text.StringBuilder(); var mask = (int)System.Type.GetType("PipaVerse.Tri, Assembly-CSharp").GetField("MascaraCenario").GetValue(null);
    if (System.IO.File.Exists(OK)) System.IO.File.Delete(OK);
    var s = GameObject.Find("Navegacao").GetComponent<Unity.AI.Navigation.NavMeshSurface>(); var cam = AssetDatabase.GetAssetPath(s.navMeshData);
    sb.AppendLine($"cobertura antes (pontos de chão da Vila com NavMesh): {Cobertura(mask)}");
    // (1) devolve o asset salvo antes (18:52)
    System.IO.File.Copy(BK + "NavMesh_ReeloCity_Novo.asset", System.IO.Path.GetFullPath(cam), true);
    AssetDatabase.ImportAsset(cam, ImportAssetOptions.ForceUpdate);
    s.RemoveData(); s.navMeshData = AssetDatabase.LoadAssetAtPath<NavMeshData>(cam); s.AddData();
    sb.AppendLine($"NavMesh da Vila devolvido do backup (antes2, 18:52): {new System.IO.FileInfo(System.IO.Path.GetFullPath(cam)).Length} bytes; cobertura {Cobertura(mask)}");
    // (2) refaz inteiro em segundo plano
    var mor = GameObject.Find("Moradores"); bool estava = mor != null && mor.activeSelf; if (mor != null) mor.SetActive(false);
    Physics.SyncTransforms(); List<NavMeshBuildSource> f;
    var volLocal = new Bounds(s.center, s.size); var volMundo = new Bounds(s.transform.TransformPoint(s.center), s.size);
    try { f = Fontes(s, volMundo); } finally { if (mor != null) mor.SetActive(estava); }
    var d = s.navMeshData; var cfg = s.GetBuildSettings(); var t0 = System.DateTime.Now;
    var op = NavMeshBuilder.UpdateNavMeshDataAsync(d, cfg, f, volLocal);
    op.completed += (_) => { try { EditorUtility.SetDirty(d); AssetDatabase.SaveAssets();
        System.IO.File.WriteAllText(OK, $"NavMesh da Vila inteiro refeito em {(System.DateTime.Now - t0).TotalSeconds:F0} s ({f.Count} fontes) e gravado em {cam} às {System.DateTime.Now:HH:mm:ss}"); } catch (System.Exception e) { System.IO.File.WriteAllText(OK, "ERRO " + e); } };
    sb.AppendLine($"Vila: bake INTEIRO em segundo plano iniciado ({f.Count} fontes, volume {volMundo.min:F0}..{volMundo.max:F0}, voxel {cfg.voxelSize:F2}); aviso ao terminar em nav_full_ok.txt");
    // (3) PracaVento com o volume inteiro
    var pv = GameObject.Find("Navegacao_PracaVento").GetComponent<Unity.AI.Navigation.NavMeshSurface>(); var pvMundo = new Bounds(pv.transform.TransformPoint(pv.center), pv.size);
    if (mor != null) mor.SetActive(false); List<NavMeshBuildSource> f2; try { Physics.SyncTransforms(); f2 = Fontes(pv, pvMundo); } finally { if (mor != null) mor.SetActive(estava); }
    var t1 = System.Diagnostics.Stopwatch.StartNew(); bool ok2 = NavMeshBuilder.UpdateNavMeshData(pv.navMeshData, pv.GetBuildSettings(), f2, new Bounds(pv.center, pv.size));
    EditorUtility.SetDirty(pv.navMeshData); AssetDatabase.SaveAssets();
    sb.AppendLine($"PracaVento: volume inteiro refeito={ok2} ({f2.Count} fontes, {t1.Elapsed.TotalSeconds:F0} s) -> {AssetDatabase.GetAssetPath(pv.navMeshData)} {new System.IO.FileInfo(System.IO.Path.GetFullPath(AssetDatabase.GetAssetPath(pv.navMeshData))).Length} bytes");
    return sb.ToString();
  }
}
