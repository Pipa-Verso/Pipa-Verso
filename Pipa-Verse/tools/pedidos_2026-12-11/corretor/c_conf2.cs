public static class Script { public static string Run() {
  var t = System.Type.GetType("PipaVerse.AvatarProprio.EmUsoVivo, Assembly-CSharp");
  var f = typeof(PipaVerse.Jogo).GetField("casaGaragem", System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
  return $"EmUsoVivo={(t!=null)} casaGaragem={(f!=null)}"; } }
