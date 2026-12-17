using UnityEditor; public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "em Play";
  AssetDatabase.ImportAsset("Assets/PipaVerse/Resources/TrabalhoPipa", ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceSynchronousImport);
  AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
  var g = AssetDatabase.FindAssets("", new[] { "Assets/PipaVerse/Resources/TrabalhoPipa" }); var t = AssetDatabase.FindAssets("t15_", new[] { "Assets/PipaVerse/Resources" });
  return "TrabalhoPipa assets=" + g.Length + " t15=" + t.Length; } }
