// T04 v5 (26/10): bake COMPLETO síncrono do NavMesh da Vila depois de engrossar o muro do campinho (cópia do t04_v4_nav_full_sync). v4: CONSERTO do NavMesh da Vila. O NavMeshBuilder.UpdateNavMeshData que usei para refazer "só os tiles do campinho" RECORTA
// o NavMeshData no volume pedido (descarta o resto): o NavMesh da Vila ficou só em volta do campinho (117 KB em vez de 8,2 MB).
// Aqui: (1) devolve o NavMesh da Vila salvo antes da minha mudança (antes2/, 18:52) para o caso de o editor reiniciar no meio;
// (2) refaz o NavMesh da Vila INTEIRO (volume completo da surface Navegacao, mesmas configurações, com os colisores novos e o volume
// "não andável" do muro do canteiro) em SEGUNDO PLANO (UpdateNavMeshDataAsync: o editor continua livre para os outros);
// ao terminar, grava o asset e escreve T04_muros/v5_nav_full_ok.txt; (3) PracaVento refeita com o volume inteiro (síncrono, segundos).
using UnityEngine; using UnityEditor; using UnityEngine.AI; using System.Linq; using System.Collections.Generic;
public static class Script {
  const string BK = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T04_muros/antes2/";
  const string OK = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T04_muros/v5_nav_full_ok.txt";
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
    var s = GameObject.Find("Navegacao").GetComponent<Unity.AI.Navigation.NavMeshSurface>(); var cam = AssetDatabase.GetAssetPath(s.navMeshData);
    sb.AppendLine($"cobertura antes: {Cobertura(mask)}");
    var mor = GameObject.Find("Moradores"); bool estava = mor != null && mor.activeSelf; if (mor != null) mor.SetActive(false);
    var t0 = System.Diagnostics.Stopwatch.StartNew(); bool ok; int nf;
    try {
      Physics.SyncTransforms(); var volMundo = new Bounds(s.transform.TransformPoint(s.center), s.size); var f = Fontes(s, volMundo); nf = f.Count;
      ok = NavMeshBuilder.UpdateNavMeshData(s.navMeshData, s.GetBuildSettings(), f, new Bounds(s.center, s.size));   // volume INTEIRO (nada recortado)
    } finally { if (mor != null) mor.SetActive(estava); }
    EditorUtility.SetDirty(s.navMeshData); AssetDatabase.SaveAssets();
    sb.AppendLine($"NavMesh da Vila INTEIRO refeito (síncrono) ok={ok}: {nf} fontes, {t0.Elapsed.TotalSeconds:F0} s -> {cam} {new System.IO.FileInfo(System.IO.Path.GetFullPath(cam)).Length} bytes; cobertura depois: {Cobertura(mask)}");
    System.IO.File.WriteAllText(OK, sb.ToString());
    return sb.ToString();
  }
}
