using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  var t = System.AppDomain.CurrentDomain.GetAssemblies().SelectMany(a => { try { return a.GetTypes(); } catch { return new System.Type[0]; } }).FirstOrDefault(x => x.FullName == "PipaVerse.UI.FotoAerea");
  var msgs = UnityEditor.Compilation.CompilationPipeline.GetAssemblies().Length;
  return $"Pv={(t != null)} Nevoa={(t?.GetMethod("AntesDeRenderizar", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic) != null)} play={EditorApplication.isPlaying}";
} }
