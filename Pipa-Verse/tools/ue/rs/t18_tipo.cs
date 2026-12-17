// T18: confere se VitrinesColisao compilou (tipo carregado e nº de painéis)
public static class Script { public static string Run() {
  System.Type t = null; foreach (var a in System.AppDomain.CurrentDomain.GetAssemblies()) { t = a.GetType("PipaVerse.Mundo.VitrinesColisao"); if (t != null) break; }
  if (t == null) return "SEM TIPO (erro de compilacao?)";
  var f = t.GetField("PAINEIS", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
  return "tipo ok em " + t.Assembly.GetName().Name + ", paineis=" + ((System.Array)f.GetValue(null)).Length;
} }
