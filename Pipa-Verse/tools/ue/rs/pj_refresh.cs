using UnityEditor;
public static class Script { public static string Run() { if (!EditorApplication.isPlaying) AssetDatabase.Refresh();
  return $"play={EditorApplication.isPlaying} compilando={EditorApplication.isCompiling}"; } }
