using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  var c = GameObject.Find("ReeloCityBairros/Floresta").GetComponents<MonoBehaviour>().First(m => m.GetType().Name == "FlorestaReelo");
  var so = new SerializedObject(c); var pm = so.FindProperty("Modelos"); var s = "";
  var dict = new System.Collections.Generic.Dictionary<Material, Material>();
  for (int i = 0; i < pm.arraySize; i++) { var mm = pm.GetArrayElementAtIndex(i).FindPropertyRelative("Materiais");
    for (int k = 0; k < mm.arraySize; k++) { var m = mm.GetArrayElementAtIndex(k).objectReferenceValue as Material; if (!m || !m.name.StartsWith("mata_folha_A")) continue;
      if (!dict.TryGetValue(m, out var cp)) {
        cp = m.name.EndsWith("_floresta") ? m : new Material(m) { name = m.name.Replace(".", "_") + "_floresta" };
        cp.SetColor("_BaseColor", new Color(0.42f, 0.62f, 0.30f)); cp.SetFloat("_AlphaClip", 1); cp.EnableKeyword("_ALPHATEST_ON"); cp.SetFloat("_Cutoff", 0.45f); cp.enableInstancing = true;
        if (!AssetDatabase.Contains(cp)) AssetDatabase.CreateAsset(cp, "Assets/PipaVerse/Cenario/ReeloCity/Floresta/" + cp.name + ".mat"); EditorUtility.SetDirty(cp); dict[m] = cp; s += cp.name + " ";
      }
      mm.GetArrayElementAtIndex(k).objectReferenceValue = cp; } }
  so.ApplyModifiedProperties(); c.enabled = false; c.enabled = true; AssetDatabase.SaveAssets();
  UnityEditor.SceneManagement.EditorSceneManager.SaveScene(c.gameObject.scene); return s;
} }
