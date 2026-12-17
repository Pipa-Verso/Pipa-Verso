using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  var f = GameObject.Find("ReeloCityBairros/Floresta"); var c = f.GetComponents<MonoBehaviour>().First(m => m.GetType().Name == "FlorestaReelo");
  var so = new SerializedObject(c); var s = ""; var it = so.GetIterator(); it.NextVisible(true);
  while (it.NextVisible(false)) s += it.name + "=" + (it.propertyType == SerializedPropertyType.ObjectReference ? (it.objectReferenceValue ? it.objectReferenceValue.name + "[" + AssetDatabase.GetAssetPath(it.objectReferenceValue) + "]" : "null") : it.isArray ? "arr" + it.arraySize : it.propertyType.ToString()) + "; ";
  var mod = so.FindProperty("Modelos"); for (int i = 0; i < mod.arraySize; i++) { var e = mod.GetArrayElementAtIndex(i); var p = e.FindPropertyRelative("Perto"); s += $"\n m{i}: {(p != null && p.objectReferenceValue ? p.objectReferenceValue.name + " " + ((Mesh)p.objectReferenceValue).bounds.size : "-")}"; }
  var g = GameObject.Find("ReeloCityBairros/Chao_grama_cidade"); s += "\nchao: " + g.GetComponent<Renderer>().bounds + " col " + g.GetComponent<Collider>();
  return s;
} }
