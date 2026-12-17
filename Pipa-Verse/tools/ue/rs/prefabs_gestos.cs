using UnityEngine; using UnityEditor;
public static class Script { public static string Run() {
  if (Application.isPlaying) return "em Play";
  string r = "";
  foreach (var (src, dst) in new[] { ("Assets/PipaVerse/Objetos/celular/celular.gltf", "Assets/PipaVerse/Resources/Gestos/Celular.prefab"), ("Assets/PipaVerse/Objetos/lata/lata.gltf", "Assets/PipaVerse/Resources/Gestos/Lata.prefab") }) {
    var go = AssetDatabase.LoadAssetAtPath<GameObject>(src); if (go == null) { r += src + " nulo; "; continue; }
    var inst = (GameObject)PrefabUtility.InstantiatePrefab(go); inst.transform.position = Vector3.zero; inst.transform.rotation = Quaternion.identity; inst.transform.localScale = Vector3.one;
    PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
    var p = PrefabUtility.SaveAsPrefabAsset(inst, dst); Object.DestroyImmediate(inst); r += dst + (p != null ? " ok; " : " falhou; ");
  }
  AssetDatabase.Refresh(); return r; } }
