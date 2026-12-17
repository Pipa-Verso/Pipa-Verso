using System.Linq; using UnityEditor; public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "em Play: nada feito";
  var pastas = new[] { "Assets/PipaVerse/Resources/Hud", "Assets/PipaVerse/Resources/Icones", "Assets/PipaVerse/Resources/UI" }.Where(AssetDatabase.IsValidFolder).ToArray();
  var guids = AssetDatabase.FindAssets("t:Texture2D", pastas); int n = 0;
  AssetDatabase.StartAssetEditing(); try { foreach (var g in guids) { AssetDatabase.ImportAsset(AssetDatabase.GUIDToAssetPath(g), ImportAssetOptions.ForceUpdate); n++; } } finally { AssetDatabase.StopAssetEditing(); }
  return $"reimportadas {n} texturas de UI em {string.Join(",", pastas)}"; } }
