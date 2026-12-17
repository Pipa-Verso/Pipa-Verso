// [07/10/2026] As malhas combinadas das aberturas somaram 9 GB (cada janela copiada por prédio) e estouraram a memória da placa de
// vídeo (Vulkan "low memory" = travadas). Apaga os grupos Aberturas_LOD e os assets combinados; as peças voltam desenhadas por
// instância (AberturasInstanciadas), sem cópia de malha.
using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  var gs = GameObject.Find("ReeloCityBairros").GetComponentsInChildren<Transform>(true).Where(t => t.name == "Aberturas_LOD").ToList();
  foreach (var g in gs) Object.DestroyImmediate(g.gameObject);
  int n = 0; foreach (var guid in AssetDatabase.FindAssets("Combinadas_", new[] { "Assets/PipaVerse/Cenario/ReeloCity/Aberturas" })) { AssetDatabase.DeleteAsset(AssetDatabase.GUIDToAssetPath(guid)); n++; }
  UnityEditor.SceneManagement.EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
  return $"grupos apagados {gs.Count}; assets combinados apagados {n}";
} }
