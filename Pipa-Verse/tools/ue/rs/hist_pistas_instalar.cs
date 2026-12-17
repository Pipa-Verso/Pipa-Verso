using System.Linq; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine;
// Pistas do vento (aprovadas 15/10/2026) na Pracinha da Vila: varal no canto, sacola enroscada no fio de luz real, folhas no piso.
public static class Script {
  static GameObject Por(string glb, string nome, Transform pai) {
    var p = "Assets/PipaVerse/Cenario/Vila/" + glb; AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceUpdate);
    var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(p)); go.name = nome; go.transform.SetParent(pai, true); return go;
  }
  public static string Run() {
    var vila = GameObject.Find("ReeloCityBairros").transform.Find("Bairro_Vila");
    var velho = vila.Find("Cap1_PistasVento"); if (velho != null) Object.DestroyImmediate(velho.gameObject);
    var raiz = new GameObject("Cap1_PistasVento").transform; raiz.SetParent(vila, false);
    var varal = Por("Varal_Vento.glb", "Varal_Vento", raiz); varal.transform.position = new Vector3(-38.5f, 6.03f, -36.5f);
    varal.AddComponent<PipaVerse.Historia.AlinharAoVento>();
    foreach (var mf in varal.GetComponentsInChildren<MeshFilter>()) if (mf.name.StartsWith("Varal_Poste")) { var mc = mf.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh; }
    // ponto mais baixo do fio Fios_15_20 perto de x = −25
    var fio = vila.GetComponentsInChildren<MeshFilter>().First(m => m.name.StartsWith("Fios_15_20"));
    var vs = fio.sharedMesh.vertices.Select(v => fio.transform.TransformPoint(v)).Where(v => Mathf.Abs(v.x + 25f) < 0.4f).ToList();
    var pf = vs.Count > 0 ? vs.OrderBy(v => v.y).First() : new Vector3(-25f, 16f, -47f);
    var sac = Por("Sacola_Fio.glb", "Sacola_Fio", raiz); sac.transform.position = pf + Vector3.down * 0.01f;
    sac.AddComponent<PipaVerse.Historia.AlinharAoVento>();
    foreach (var t in sac.GetComponentsInChildren<Transform>(true)) if (t.name.StartsWith("Sacola_Fio_Trecho")) t.gameObject.SetActive(false);   // o fio é o da rua
    var fol = Por("Folhas_Secas.glb", "Folhas_Secas", raiz); fol.transform.position = new Vector3(-25f, 6.03f, -29f);
    fol.AddComponent<PipaVerse.Historia.FolhasNoVento>();
    EditorSceneManager.MarkSceneDirty(raiz.gameObject.scene); EditorSceneManager.SaveScene(raiz.gameObject.scene);
    return $"pistas instaladas: varal {varal.transform.position}, sacola no fio {pf.ToString("F2")} ({vs.Count} pontos do fio perto), folhas {fol.transform.position}";
  } }
