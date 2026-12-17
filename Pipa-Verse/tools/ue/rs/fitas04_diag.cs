using UnityEngine; using System; using System.Linq; using System.Reflection;
public static class Script { public static string Run() {
  var t = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("PipaVerse.RabiolaFitas")).First(x => x != null);
  var BF = BindingFlags.NonPublic|BindingFlags.Static;
  t.GetField("tentouPadrao", BF).SetValue(null, false);
  string s = "";
  try { var m = (Mesh)t.GetMethod("MalhaPadrao", BF).Invoke(null, null); s += $"malha={m} rd={m?.isReadable} v={m?.vertexCount} nr={m?.normals?.Length};";
    var mo = t.GetMethod("Analisar", BF).Invoke(null, new object[]{ m, true, 0.5f }); s += " molde=" + mo;
  } catch (Exception e) { var x = e.InnerException ?? e; s += " EXC " + x.GetType().Name + ": " + x.Message + " @ " + x.StackTrace.Substring(0, Math.Min(500, x.StackTrace.Length)); }
  return s; } }
