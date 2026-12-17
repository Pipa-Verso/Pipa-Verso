// 12/11/2026 t21 (Eduardo: "objeto estranho em cima do asfalto, limpar e deixar só o asfalto"). Fora do Play.
// Lê tools/agentes_12-11/t21_asfalto/alvos.txt (um FIM de caminho de objeto por linha; tem que achar exatamente 1) e, na ReeloCity:
//  medir   -> para cada alvo: existe? quantos filhos/componentes, área virada p/ cima, e se há chão (outra malha) até 0,6 m abaixo
//             de cada ponto amostrado (para não abrir buraco). Não muda nada.
//  aplicar -> apaga os alvos (DestroyImmediate), limpa LODGroups que ficaram com renderer nulo, salva a cena.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic; using System.Text;
public static class Script {
  static string Cam(Transform t){ var s=t.name; while(t.parent!=null){t=t.parent; s=t.name+"/"+s;} return s; }
  public static string Run() {
    if (EditorApplication.isPlaying) return "em Play";
    const string MODO = "@ARG@"; const string caminho = "Assets/PipaVerse/Cenas/ReeloCity.unity";
    var alvosTxt = System.IO.File.ReadAllLines("D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t21_asfalto/alvos.txt").Select(l => l.Trim()).Where(l => l.Length > 0 && !l.StartsWith("#")).ToList();
    var cena = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(caminho); bool ja = cena.IsValid() && cena.isLoaded;
    if (ja && cena.isDirty) return "ReeloCity aberta com mudança não salva (não mexi)";
    if (!ja) cena = EditorSceneManager.OpenScene(caminho, OpenSceneMode.Additive);
    var todos = cena.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToList();
    var porCam = new Dictionary<string, List<Transform>>(); foreach (var t in todos) { var c = Cam(t); if (!porCam.ContainsKey(c)) porCam[c] = new List<Transform>(); porCam[c].Add(t); }
    var sb = new StringBuilder(); var apagar = new List<GameObject>();
    Physics.SyncTransforms(); bool bf = Physics.queriesHitBackfaces; Physics.queriesHitBackfaces = true;
    foreach (var a in alvosTxt) {
      var ls = porCam.Where(kv => a.EndsWith("*") ? kv.Key.Contains(a.TrimEnd('*')) : kv.Key.EndsWith(a)).SelectMany(kv => kv.Value).ToList();
      if (ls.Count == 0) { sb.AppendLine("NÃO ACHEI: " + a); continue; }
      if (ls.Count > 1) { sb.AppendLine($"AMBÍGUO ({ls.Count}): " + a); continue; }
      var t = ls[0]; var go = t.gameObject;
      if (PrefabUtility.IsPartOfPrefabInstance(go)) { sb.AppendLine("É PREFAB (não apago): " + a); continue; }
      var r = go.GetComponent<MeshRenderer>(); var mf = go.GetComponent<MeshFilter>(); string med = ""; float semChaoFr = 0;
      if (r && mf && mf.sharedMesh) {
        var m = mf.sharedMesh; var M = t.localToWorldMatrix; var v = new List<Vector3>(); m.GetVertices(v); var idx = m.triangles;
        int amos = 0, semChao = 0; float area = 0; var meus = go.GetComponents<Collider>();
        for (int k = 0; k + 2 < idx.Length; k += 3) {
          var p0 = M.MultiplyPoint3x4(v[idx[k]]); var p1 = M.MultiplyPoint3x4(v[idx[k+1]]); var p2 = M.MultiplyPoint3x4(v[idx[k+2]]);
          var n = Vector3.Cross(p1 - p0, p2 - p0); if (n.magnitude < 1e-6f || Mathf.Abs(n.normalized.y) < 0.85f) continue; area += n.magnitude / 2;
          foreach (var (u, w) in new[] { (1/3f, 1/3f), (0.7f, 0.15f), (0.15f, 0.7f), (0.15f, 0.15f) }) {
            var q = p0 + u * (p1 - p0) + w * (p2 - p0); amos++;
            var hs = Physics.RaycastAll(q + Vector3.up * 0.05f, Vector3.down, 0.65f, ~0, QueryTriggerInteraction.Ignore);
            if (!hs.Any(h => !meus.Contains(h.collider) && h.collider.transform != t && !h.collider.attachedRigidbody)) semChao++;
          }
        }
        semChaoFr = amos > 0 ? semChao / (float)amos : 0; var bb = r.bounds;
        med = $"caixa c=({bb.center.x:F1},{bb.center.y:F2},{bb.center.z:F1}) s=({bb.size.x:F1},{bb.size.y:F2},{bb.size.z:F1}) | mats {string.Join(",", r.sharedMaterials.Where(x => x).Select(x => x.name))} | área p/ cima {area:F1} m², pontos sem outro chão até 0,6 m abaixo {semChao}/{amos}";
      }
      sb.AppendLine($"OK: {a} | filhos {t.childCount} | comps {string.Join(",", go.GetComponents<Component>().Select(c => c.GetType().Name))} | {med}");
      if (t.childCount > 0) sb.AppendLine("   (tem filhos — não apago)");
      else if (semChaoFr > 0.15f) sb.AppendLine("   (mais de 15% sem chão embaixo — não apago, abriria buraco)");
      else apagar.Add(go);
    }
    Physics.queriesHitBackfaces = bf;
    string res = sb.ToString();
    if (MODO == "aplicar" && apagar.Count > 0) {
      var lods = apagar.SelectMany(g => g.GetComponentsInParent<LODGroup>(true)).Distinct().ToList();
      foreach (var g in apagar) Object.DestroyImmediate(g);
      int lodFix = 0;
      foreach (var lg in lods) { if (!lg) continue; var L = lg.GetLODs(); bool mud = false;
        for (int i = 0; i < L.Length; i++) { var rs = L[i].renderers.Where(x => x != null).ToArray(); if (rs.Length != L[i].renderers.Length) { L[i].renderers = rs; mud = true; } }
        if (mud) { lg.SetLODs(L); lg.RecalculateBounds(); lodFix++; } }
      EditorSceneManager.MarkSceneDirty(cena); bool ok = EditorSceneManager.SaveScene(cena);
      res += $"APAGADOS {apagar.Count}, LODGroups ajustados {lodFix}, salvo {ok}\n";
    }
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t21_asfalto/apagar_" + MODO + ".txt", res);
    if (!ja) EditorSceneManager.CloseScene(cena, true);
    return MODO + " ok, alvos " + alvosTxt.Count + ", a apagar " + apagar.Count;
  }
}
