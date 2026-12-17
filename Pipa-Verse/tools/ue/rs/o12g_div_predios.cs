// O12G (13/11, divisas aprovadas pelo Eduardo) — reimporta os 9 .glb encolhidos e refaz cada raiz LP_<nome> na cena aberta:
// tira LOD0/LOD1/LODGroup/BoxCollider antigos, instancia os novos, materiais LP_*, BoxCollider do _COL, LODGroup, e põe a raiz
// no centro_mundo_unity de integracao_lp.json (mesmo y e giro). Não grava a cena.
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using Newtonsoft.Json.Linq;
public static class Script {
  const string P = "Assets/PipaVerse/Cenario/LowPoly_Predios";
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    var j = JObject.Parse(System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12g/exportar/integracao_lp.json"));
    var mats = AssetDatabase.FindAssets("t:Material", new[] { P + "/Materiais" }).Select(g => AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(g))).ToDictionary(m => m.name, m => m);
    var log = new List<string>();
    foreach (var p in j.Properties()) {
      var v = p.Value as JObject; if (v == null || v["divisa_13_11"] == null) continue; var nome = p.Name;
      foreach (var s in new[] { "", "_LOD1" }) AssetDatabase.ImportAsset($"{P}/Glb/LP_{nome}{s}.glb", ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
      var glb0 = AssetDatabase.LoadMainAssetAtPath($"{P}/Glb/LP_{nome}.glb") as GameObject; var glb1 = AssetDatabase.LoadMainAssetAtPath($"{P}/Glb/LP_{nome}_LOD1.glb") as GameObject;
      var raizes = Object.FindObjectsByType<LODGroup>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(l => l.name == "LP_" + nome).ToList();
      if (raizes.Count != 1 || glb0 == null || glb1 == null) { log.Add($"{nome}: ERRO raizes={raizes.Count} glb={(glb0 != null)}/{(glb1 != null)}"); continue; }
      var raiz = raizes[0].gameObject; var ant = raiz.transform.position;
      int camada = raiz.layer; var flags = GameObjectUtility.GetStaticEditorFlags(raiz.GetComponentInChildren<MeshRenderer>(true).gameObject);
      Object.DestroyImmediate(raiz.GetComponent<LODGroup>()); foreach (var bc in raiz.GetComponents<BoxCollider>()) Object.DestroyImmediate(bc);
      foreach (Transform f in raiz.transform.Cast<Transform>().ToList()) Object.DestroyImmediate(f.gameObject);
      var c = v["divisa_13_11"]["centro_mundo_unity"].ToObject<float[]>();
      raiz.transform.position = new Vector3(c[0], ant.y, c[2]);
      var l0 = (GameObject)Object.Instantiate(glb0, raiz.transform, false); l0.name = "LOD0";
      var l1 = (GameObject)Object.Instantiate(glb1, raiz.transform, false); l1.name = "LOD1";
      var col = l0.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name.EndsWith("_COL"));
      if (col != null) { var cm = col.GetComponent<MeshFilter>().sharedMesh; var lb = cm.bounds; var b = raiz.AddComponent<BoxCollider>();
        b.center = raiz.transform.InverseTransformPoint(col.TransformPoint(lb.center)); var ex = raiz.transform.InverseTransformVector(col.TransformVector(lb.size));
        b.size = new Vector3(Mathf.Abs(ex.x), Mathf.Abs(ex.y), Mathf.Abs(ex.z)); Object.DestroyImmediate(col.gameObject); }
      foreach (var mr in raiz.GetComponentsInChildren<MeshRenderer>(true)) { var ms = mr.sharedMaterials;
        for (int i = 0; i < ms.Length; i++) if (ms[i] != null && mats.TryGetValue(ms[i].name, out var nm)) ms[i] = nm; mr.sharedMaterials = ms; }
      var lg = raiz.AddComponent<LODGroup>();
      lg.SetLODs(new[] { new LOD(0.30f, l0.GetComponentsInChildren<MeshRenderer>(true).ToArray()), new LOD(0.006f, l1.GetComponentsInChildren<MeshRenderer>(true).ToArray()) }); lg.RecalculateBounds();
      foreach (var t in raiz.GetComponentsInChildren<Transform>(true)) { t.gameObject.layer = camada; GameObjectUtility.SetStaticEditorFlags(t.gameObject, flags); }
      var bx = raiz.GetComponent<BoxCollider>();
      log.Add($"{nome}: {ant} -> {raiz.transform.position} rotY {raiz.transform.eulerAngles.y:F0} caixa {bx?.size}");
    }
    UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12g/div_predios.txt", string.Join("\n", log));
    return $"refeitos {log.Count(l => !l.Contains("ERRO"))} / {log.Count}";
  }
}
