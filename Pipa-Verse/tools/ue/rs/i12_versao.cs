public static class Script { public static string Run() {
  var m = typeof(PipaVerse.Jogo).GetMethod("LojasAndando", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
  var f = typeof(PipaVerse.PortaAutomatica).GetField("sempreAberta");
  return "LojasAndando=" + (m != null) + " sempreAberta=" + (f != null) + " compilando=" + UnityEditor.EditorApplication.isCompiling; } }
