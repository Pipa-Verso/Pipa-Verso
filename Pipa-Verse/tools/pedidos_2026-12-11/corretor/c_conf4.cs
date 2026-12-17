public static class Script { public static string Run() {
  var a = typeof(PipaVerse.Jogo).GetMethod("LugarDoReu", System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic);
  var b = typeof(PipaVerse.Demo.Missao).GetMethod("VigiarLinhasNasParedes", System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
  var c = typeof(PipaVerse.RabiolaFitas).GetField("LARGURA_FITA", System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic);
  return $"LugarDoReu={a!=null} Vigiar={b!=null} LARGURA_FITA={c!=null}"; } }
