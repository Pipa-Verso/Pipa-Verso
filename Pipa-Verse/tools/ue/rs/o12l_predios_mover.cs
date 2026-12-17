// O12L (15/11, ordem do Eduardo "nenhuma construção pode ficar na rua"): tira da rua os prédios LP_ que estavam em cima do asfalto.
//  - 8 prédios: a raiz LP_<nome> anda (dx, dz) (LOD0, LOD1 e BoxCollider são filhos/componentes dela: andam juntos). Deslocamento
//    calculado por tools/agentes_2026-11-12/o12l/mover.py (menor deslocamento com o corpo só em lote e a caixa visível fora do asfalto).
//  - 93_mega: encolhido no Blender (17,03 -> 16,43 m de largura, gerador do O12G, mesmo tipo/cor/semente) e refeito aqui como o
//    o12g_div_predios_semimport.cs (LOD0/LOD1 novos, materiais LP_*, BoxCollider do _COL, LODGroup); fachada oeste fica em x 402,6
//    (escada do Terraco_07 a 0,2 m). Também apaga do cache dos setores as malhas velhas dos .glb do 93.
// Não grava a cena. ARG não usado.
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script {
  const string P = "Assets/PipaVerse/Cenario/LowPoly_Predios";
  static readonly Dictionary<string, Vector2> MOVER = new Dictionary<string, Vector2> {
    { "LP_72_high_rise_office_building", new Vector2(0f, 10f) }, { "LP_B58_apartamento_residencial", new Vector2(10f, 0f) },
    { "LP_52_residential", new Vector2(-8.5f, 0f) }, { "LP_15_nine_story_building_of_the_post_soviet", new Vector2(0f, -5.25f) },
    { "LP_99_tower_residential_modern_apartment_build", new Vector2(5.25f, 0f) }, { "LP_residencial_a_beira-mar", new Vector2(-17.25f, 0f) },
    { "LP_sanzio_-_predio", new Vector2(-1f, 3.5f) }, { "LP_Predio_Q21_050", new Vector2(2.5f, 1.25f) } };
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    var lgs = Object.FindObjectsByType<LODGroup>(FindObjectsInactive.Include, FindObjectsSortMode.None);
    var log = new List<string>();
    foreach (var kv in MOVER) {
      var r = lgs.Where(l => l.name == kv.Key).ToList(); if (r.Count != 1) { log.Add($"{kv.Key}: ERRO raízes {r.Count}"); continue; }
      var t = r[0].transform; var a = t.position; Undo.RecordObject(t, "o12l"); t.position = a + new Vector3(kv.Value.x, 0, kv.Value.y);
      log.Add($"{kv.Key}: {a:F3} -> {t.position:F3}");
    }
    // 93_mega
    string nome = "93_mega_moduler_apartment_building";
    var mats = AssetDatabase.FindAssets("t:Material", new[] { P + "/Materiais" }).Select(g => AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(g))).GroupBy(m => m.name).ToDictionary(g => g.Key, g => g.First());
    // cache dos setores: malhas velhas destes .glb
    int apag = 0;
    foreach (var s in new[] { "", "_LOD1" }) { var guid = AssetDatabase.AssetPathToGUID($"{P}/Glb/LP_{nome}{s}.glb");
      if (System.IO.Directory.Exists("Assets/PipaVerse/Gerado/MalhasSetor")) foreach (var f in System.IO.Directory.GetFiles("Assets/PipaVerse/Gerado/MalhasSetor", guid + "_*.asset")) if (AssetDatabase.DeleteAsset(f.Replace('\\', '/'))) apag++; }
    var glb0 = AssetDatabase.LoadMainAssetAtPath($"{P}/Glb/LP_{nome}.glb") as GameObject; var glb1 = AssetDatabase.LoadMainAssetAtPath($"{P}/Glb/LP_{nome}_LOD1.glb") as GameObject;
    var raizes = lgs.Where(l => l.name == "LP_" + nome).ToList();
    if (raizes.Count != 1 || glb0 == null || glb1 == null) log.Add($"{nome}: ERRO raizes={raizes.Count} glb={(glb0 != null)}/{(glb1 != null)}");
    else {
      var raiz = raizes[0].gameObject; var ant = raiz.transform.position;
      int camada = raiz.layer; var flags = GameObjectUtility.GetStaticEditorFlags(raiz.GetComponentInChildren<MeshRenderer>(true).gameObject);
      Object.DestroyImmediate(raiz.GetComponent<LODGroup>()); foreach (var bc in raiz.GetComponents<BoxCollider>()) Object.DestroyImmediate(bc);
      foreach (Transform f in raiz.transform.Cast<Transform>().ToList()) Object.DestroyImmediate(f.gameObject);
      raiz.transform.position = new Vector3(410.815f, ant.y, ant.z);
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
      log.Add($"LP_{nome}: {ant:F3} -> {raiz.transform.position:F3} caixa {bx?.size:F2} (cache de setor apagado {apag})");
    }
    UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12l/predios_mover.txt", string.Join("\n", log));
    return string.Join("\n", log);
  }
}
