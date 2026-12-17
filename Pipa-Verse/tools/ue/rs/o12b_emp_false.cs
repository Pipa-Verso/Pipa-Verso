// o12b: A/B — liga (false) a desmontagem das crianças que empinam (false = comportamento antigo)
public static class Script { public static string Run() { var t = System.Type.GetType("PipaVerse.Avatares.NpcsGenies, Assembly-CSharp");
  var f = t?.GetField("DesmontarEmpinadores"); if (f == null) return "sem campo"; f.SetValue(null, false); return "DesmontarEmpinadores=" + f.GetValue(null); } }
