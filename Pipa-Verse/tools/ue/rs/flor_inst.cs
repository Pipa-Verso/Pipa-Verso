using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  var c = GameObject.Find("ReeloCityBairros/Floresta").GetComponents<MonoBehaviour>().First(m => m.GetType().Name == "FlorestaReelo");
  var so = new SerializedObject(c); var pm = so.FindProperty("Modelos"); var s = "";
  for (int i = 0; i < pm.arraySize; i++) { var mm = pm.GetArrayElementAtIndex(i).FindPropertyRelative("Materiais");
    for (int k = 0; k < mm.arraySize; k++) { var m = mm.GetArrayElementAtIndex(k).objectReferenceValue as Material; if (!m) continue;
      s += $"{m.name}:{m.shader.name}:inst={m.enableInstancing}:alpha={(m.HasProperty("_AlphaClip") ? m.GetFloat("_AlphaClip") : -1)} ; "; if (!m.enableInstancing) { m.enableInstancing = true; EditorUtility.SetDirty(m); } } }
  AssetDatabase.SaveAssets(); return s;
} }
