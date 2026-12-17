using System.Linq;
public static class Script { public static string Run() => "ElevadorTorre=" + System.AppDomain.CurrentDomain.GetAssemblies().SelectMany(a => { try { return a.GetTypes(); } catch { return new System.Type[0]; } }).Any(t => t.FullName == "PipaVerse.Centro.ElevadorTorre"); }
