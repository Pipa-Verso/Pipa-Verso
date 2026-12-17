// 11/11/2026 (item 8): FORA do Play — tira o nome "Chao" que um assado de teste pôs na área 5 (volta a vazia, como antes)
using UnityEditor; public static class Script { public static string Run() {
  var a = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/NavMeshAreas.asset"); var so = new SerializedObject(a[0]); var ar = so.FindProperty("areas");
  ar.GetArrayElementAtIndex(5).FindPropertyRelative("name").stringValue = ""; so.ApplyModifiedPropertiesWithoutUndo(); AssetDatabase.SaveAssets();
  return "área 3=" + ar.GetArrayElementAtIndex(3).FindPropertyRelative("name").stringValue + " 4=" + ar.GetArrayElementAtIndex(4).FindPropertyRelative("name").stringValue + " 5='" + ar.GetArrayElementAtIndex(5).FindPropertyRelative("name").stringValue + "'"; } }
