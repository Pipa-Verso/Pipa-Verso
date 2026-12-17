// T04 v4: o muro do fundo do canteiro tem 0,85 m de largura -> o NavMesh fazia uma "ilha" fina em cima dele (y 5,2). Corrige:
// (1) colisores das peças do T04 descem 10 cm para dentro do chão (base contínua com o piso, sem fresta no voxel do NavMesh);
// (2) NavMeshModifierVolume "Nao andavel" em cima do muro do canteiro (a surface Navegacao respeita no próximo bake inteiro);
// (3) refaz SÓ os tiles do campinho/canteiro com o mesmo volume de modificador; salva cena e NavMesh.
using UnityEngine; using UnityEditor; using UnityEngine.AI; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "ABORTADO";
  var sb = new System.Text.StringBuilder();
  var raiz = GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_Muros_T04"); int nc = 0;
  foreach (var bc in raiz.GetComponentsInChildren<BoxCollider>()) {
    if (bc.size.y > 0.5f && bc.bounds.min.y > bc.transform.position.y - 0.05f) { bc.center -= new Vector3(0, 0.05f, 0); bc.size += new Vector3(0, 0.10f, 0); nc++; } }
  sb.AppendLine($"colisores com a base 10 cm dentro do chão: {nc}");
  var muro = raiz.transform.Find("Muro_Canteiro_Fundo"); var cbox = muro.GetComponent<BoxCollider>().bounds;
  // o colisor (caixa) entra no NavMesh como CASCA: dentro do muro de 0,88 × 2,3 m sobra vão > altura do agente (1,8) e saía uma tira
  // de 6–9 cm de NavMesh no eixo do muro (isolada, ninguém chega) + uma ilha em cima. O volume "não andável" cobre o muro inteiro.
  foreach (var nm in new[] { "NaoAndavel_Topo", "NaoAndavel_Muro" }) { var velho = muro.Find(nm); if (velho) Object.DestroyImmediate(velho.gameObject); }
  var go = new GameObject("NaoAndavel_Muro"); go.transform.SetParent(muro, false); go.transform.position = new Vector3(cbox.center.x, (cbox.min.y - 0.05f + cbox.max.y + 0.4f) / 2f, cbox.center.z); go.transform.rotation = Quaternion.identity;
  var mv = go.AddComponent<Unity.AI.Navigation.NavMeshModifierVolume>(); mv.center = Vector3.zero; mv.size = new Vector3(cbox.size.x + 0.2f, cbox.size.y + 0.45f, cbox.size.z + 0.2f); mv.area = 1;   // 1 = Not Walkable
  sb.AppendLine($"NavMeshModifierVolume 'Nao andavel' cobrindo o muro do canteiro inteiro: centro {go.transform.position:F2} medida {mv.size:F2}");
  // partial update (mesma receita do t04_v4_nav.cs + o volume de modificador como fonte ModifierBox)
  var mor = GameObject.Find("Moradores"); bool estava = mor != null && mor.activeSelf; if (mor != null) mor.SetActive(false);
  Physics.SyncTransforms();
  try {
    var s = GameObject.Find("Navegacao").GetComponent<Unity.AI.Navigation.NavMeshSurface>(); var d = s.navMeshData; var cam = AssetDatabase.GetAssetPath(d); var cfg = s.GetBuildSettings();
    var reg = new Bounds(); reg.SetMinMax(new Vector3(10f, -5f, -25f), new Vector3(65f, 30f, 30f));
    var f = new List<NavMeshBuildSource>(); NavMeshBuilder.CollectSources(new Bounds(reg.center, reg.size + new Vector3(70, 0, 70)), s.layerMask, s.useGeometry, s.defaultArea, new List<NavMeshBuildMarkup>(), f);
    f.RemoveAll(x => x.component != null && (x.component.gameObject.GetComponentInParent<NavMeshAgent>() != null || x.component.gameObject.GetComponentInParent<NavMeshObstacle>() != null));
    foreach (var v in Object.FindObjectsByType<Unity.AI.Navigation.NavMeshModifierVolume>(FindObjectsSortMode.None)) {
      var src = new NavMeshBuildSource { shape = NavMeshBuildSourceShape.ModifierBox, transform = Matrix4x4.TRS(v.transform.TransformPoint(v.center), v.transform.rotation, Vector3.one), size = Vector3.Scale(v.size, v.transform.lossyScale), area = v.area };
      f.Add(src); }
    var t0 = System.Diagnostics.Stopwatch.StartNew(); bool ok = NavMeshBuilder.UpdateNavMeshData(d, cfg, f, new Bounds(s.transform.InverseTransformPoint(reg.center), reg.size));
    EditorUtility.SetDirty(d); AssetDatabase.SaveAssets(); sb.AppendLine($"Navegacao: tiles {reg.min:F0}..{reg.max:F0} refeitos={ok} ({f.Count} fontes, {t0.Elapsed.TotalSeconds:F0} s) -> {cam}");
  } finally { if (mor != null) mor.SetActive(estava); }
  // conferência imediata
  foreach (var p in new[] { new Vector3(37f, 5.2f, -11.6f), new Vector3(22.58f, 5.2f, -11.6f), new Vector3(25f, 3.05f, -11.6f), new Vector3(37f, 3.05f, -11.6f), new Vector3(50f, 3.05f, -11.6f), new Vector3(37f, 3.03f, -9.5f), new Vector3(37f, 3.0f, -13.2f) }) {
    bool achou = NavMesh.SamplePosition(p, out var h, 0.15f, NavMesh.AllAreas); sb.AppendLine($"  NavMesh em {p:F2} (r 0,15): {(achou ? "SIM " + h.position.ToString("F3") : "não")}"); }
  var path = new NavMeshPath(); if (NavMesh.SamplePosition(new Vector3(37, 3.1f, 8), out var a, 1f, NavMesh.AllAreas)) { NavMesh.CalculatePath(a.position, new Vector3(37f, 3.05f, -11.6f), NavMesh.AllAreas, path); sb.AppendLine($"  caminho campinho -> meio do muro do canteiro: {path.status} fim {(path.corners.Length > 0 ? path.corners.Last().ToString("F2") : "-")}"); }
  EditorSceneManager.MarkSceneDirty(raiz.scene); bool sv = EditorSceneManager.SaveScene(raiz.scene);
  int u115 = System.Text.RegularExpressions.Regex.Matches(System.IO.File.ReadAllText(System.IO.Path.GetFullPath(raiz.scene.path)), @"--- !u!115 ").Count;
  sb.AppendLine($"cena salva={sv} !u!115={u115}");
  System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T04_muros/v4_canteiro_nav2.txt", sb.ToString());
  return sb.ToString();
} }
