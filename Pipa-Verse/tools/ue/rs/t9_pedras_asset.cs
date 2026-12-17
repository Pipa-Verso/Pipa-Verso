// T9 20/10: a malha das pedras foi gravada por CopySerialized num asset já existente e o render continuou com a versão velha na GPU.
// Aqui: a malha atual vira um asset NOVO (Objeto_4_Pedras_guia_v4), ligado no MeshFilter/MeshCollider; o asset antigo (cópia em antes4) é apagado.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement;
public static class Script { public static string Run(){
  if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "ABORTADO: Play/compilando";
  var cena = EditorSceneManager.GetActiveScene();
  var pt = GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_Rua/Objeto_4_Pedras"); var mf = pt.GetComponent<MeshFilter>(); var mc = pt.GetComponent<MeshCollider>();
  var velho = mf.sharedMesh; string pv = AssetDatabase.GetAssetPath(velho);
  if (velho.name == "Objeto_4_Pedras_guia_v4") return "já feito";
  var m = Object.Instantiate(velho); m.name = "Objeto_4_Pedras_guia_v4"; m.RecalculateBounds();
  string pa = "Assets/PipaVerse/Environment/Shops/Shared/MalhasCortadas/Objeto_4_Pedras_guia_v4.asset"; AssetDatabase.CreateAsset(m, pa);
  mf.sharedMesh = m; mc.sharedMesh = null; mc.sharedMesh = m;
  EditorSceneManager.MarkSceneDirty(cena); EditorSceneManager.SaveScene(cena);
  // apaga o antigo só se nada mais usa
  int usos = 0; foreach (var f in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (f.sharedMesh == velho) usos++;
  string apagado = usos == 0 && pv.Contains("MalhasCortadas") ? (AssetDatabase.DeleteAsset(pv) ? "apagado " + pv : "falhou apagar") : "mantido (" + usos + " usos)";
  AssetDatabase.SaveAssets(); return $"pedras → {pa} ({m.triangles.Length / 3} tri); {apagado}; cena salva";
} }
