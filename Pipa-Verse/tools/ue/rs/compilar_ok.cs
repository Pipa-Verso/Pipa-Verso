using UnityEngine; using UnityEditor;
public static class Script {
  public static string Run() {
    AssetDatabase.Refresh();
    var t = System.Type.GetType("PipaVerse.Skate, Assembly-CSharp");
    var f = t?.GetField("REMAR", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
    return $"compilando={EditorApplication.isCompiling} play={EditorApplication.isPlaying} Skate.REMAR={(f != null ? f.GetValue(null) : "ainda não")} pose={(Resources.Load<TextAsset>("pose_skate_remar") != null)}";
  }
}
