public static class Script { public static string Run() {
  var f = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
  return "Levantar=" + (typeof(PipaVerse.AgendaNpc).GetMethod("Levantar", f) != null) + " AssentoBanco=" + (System.Type.GetType("PipaVerse.AssentoBanco, Assembly-CSharp") != null) + " deitado(T23)=" + (typeof(PipaVerse.Avatares.PesNoChaoNpc).GetMethod("CorrigirDeitado", f) != null);
} }
