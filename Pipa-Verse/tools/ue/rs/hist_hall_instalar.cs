using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine;
// Exposição do Hall da Fama (aprovada 15/10/2026) dentro do prédio Hall_da_Fama. Coordenadas da Praça: Unity = (x+771, z, y+40);
// o .glb vem como (−x, z, −y), então a raiz fica em (771, 0, 40) girada 180° em Y.
public static class Script { public static string Run() {
  var glb = "Assets/PipaVerse/Cenario/Hall/Hall_Exposicao.glb";
  AssetDatabase.ImportAsset(glb, ImportAssetOptions.ForceUpdate);
  var hall = GameObject.Find("Hall_da_Fama"); if (hall == null) return "sem Hall_da_Fama";
  var velho = hall.transform.Find("Hall_Exposicao"); if (velho != null) Object.DestroyImmediate(velho.gameObject);
  var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(glb));
  go.name = "Hall_Exposicao"; go.transform.SetParent(hall.transform, true);
  go.transform.position = new Vector3(771f, 0f, 40f); go.transform.rotation = Quaternion.Euler(0, 180, 0);
  int n = 0;
  foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true)) {
    var nm = mf.gameObject.name;
    if (nm.StartsWith("Pedestal") || nm.StartsWith("Vitrine")) { var mc = mf.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh; n++; }
  }
  var ponto = GameObject.Find("Ponto_Reservado");
  var rs = go.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
  EditorSceneManager.MarkSceneDirty(go.scene); EditorSceneManager.SaveScene(go.scene);
  return $"instalado: {rs.Length} peças, caixa {b.min.ToString("F1")}..{b.max.ToString("F1")}, colisores {n}, ponto reservado {(ponto ? ponto.transform.position.ToString("F1") : "?")}";
} }
