using System.Linq; using System.Reflection;
public static class Script { public static string Run() {
  var t = System.AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("PipaVerse.Objetos")).FirstOrDefault(x => x != null);
  if (t == null) return "tipo nao achado";
  var m = t.GetMethod("FixarAmarelinha", BindingFlags.NonPublic | BindingFlags.Static);
  return $"Objetos em {t.Assembly.GetName().Name}; FixarAmarelinha={(m != null)} compilando={UnityEditor.EditorApplication.isCompiling}";
}}
