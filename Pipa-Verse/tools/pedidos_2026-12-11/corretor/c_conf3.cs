public static class Script { public static string Run() {
  var m = typeof(PipaVerse.Jogo).GetMethod("AtualizarMarcasPoste", System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
  return $"AtualizarMarcasPoste={(m!=null)}"; } }
