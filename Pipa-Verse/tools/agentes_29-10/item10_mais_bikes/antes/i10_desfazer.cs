using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement;
// DESFAZER o item 10: a cena antes não tinha nenhum objeto "*_bicicletario_*" — apaga só eles e salva.
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ABORTADO: em Play";
  var raiz = GameObject.Find("Bicicletas"); int n = 0;
  for (int i = raiz.transform.childCount - 1; i >= 0; i--) { var c = raiz.transform.GetChild(i); if (c.name.Contains("_bicicletario_")) { Object.DestroyImmediate(c.gameObject); n++; } }
  var cena = EditorSceneManager.GetActiveScene(); EditorSceneManager.MarkSceneDirty(cena);
  return $"apagadas {n}; cena salva=" + EditorSceneManager.SaveScene(cena);
} }
