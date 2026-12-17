public static class Script { public static string Run() {
  var s = ""; foreach (var c in UnityEditor.EditorBuildSettings.scenes) s += (c.enabled ? "" : "(off)") + c.path + " ; ";
  return "play=" + UnityEditor.EditorApplication.isPlaying + " | " + s; } }
