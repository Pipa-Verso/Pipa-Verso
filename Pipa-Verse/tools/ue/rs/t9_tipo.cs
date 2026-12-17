public static class Script { public static string Run() {
  var t = System.Type.GetType("PipaVerse.Audio.MusicaCutscene, Assembly-CSharp");
  return "MusicaCutscene=" + (t != null) + " play=" + UnityEditor.EditorApplication.isPlaying;
} }
