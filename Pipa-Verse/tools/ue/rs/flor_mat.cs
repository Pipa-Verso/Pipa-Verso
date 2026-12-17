using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  var c = GameObject.Find("ReeloCityBairros/Floresta").GetComponents<MonoBehaviour>().First(m => m.GetType().Name == "FlorestaReelo");
  var so = new SerializedObject(c); var pm = so.FindProperty("Modelos"); Material copia = null; int n = 0;
  for (int i = 0; i < pm.arraySize; i++) { var mm = pm.GetArrayElementAtIndex(i).FindPropertyRelative("Materiais");
    for (int k = 0; k < mm.arraySize; k++) { var m = mm.GetArrayElementAtIndex(k).objectReferenceValue as Material; if (!m || m.name != "mata_folha_A") continue;
      if (!copia) { copia = new Material(m) { name = "mata_folha_A_floresta" }; copia.SetFloat("_AlphaClip", 1); copia.EnableKeyword("_ALPHATEST_ON"); copia.SetFloat("_Cutoff", 0.45f); copia.SetFloat("_Cull", 0); copia.enableInstancing = true;
        AssetDatabase.CreateAsset(copia, "Assets/PipaVerse/Cenario/ReeloCity/Floresta/mata_folha_A_floresta.mat"); }
      mm.GetArrayElementAtIndex(k).objectReferenceValue = copia; n++; } }
  so.ApplyModifiedProperties(); c.enabled = false; c.enabled = true; AssetDatabase.SaveAssets();
  UnityEditor.SceneManagement.EditorSceneManager.SaveScene(c.gameObject.scene); return "trocados " + n;
} }
