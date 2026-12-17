using System.Reflection; public static class Script { public static string Run() {
  var t = typeof(PipaVerse.ManobraPipa); return "GIRO_BICO=" + (t.GetField("GIRO_BICO", BindingFlags.NonPublic | BindingFlags.Static) != null) + " compilando=" + UnityEditor.EditorApplication.isCompiling;
} }
