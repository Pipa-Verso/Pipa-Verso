using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var asm = System.AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == "Assembly-CSharp");
  var g = asm?.GetType("PipaVerse.DicaPipaCeuGancho"); var j = asm?.GetType("PipaVerse.Jogo"); var cfgT = asm?.GetType("PipaVerse.ConfigDicaPipaCeu");
  var m = j?.GetMethod("PassoDicaPipaCeu");
  var ta = Resources.Load<TextAsset>("Hud/dica_pipa_ceu"); string s = "json=" + (ta != null);
  if (ta != null && cfgT != null) { var c = JsonUtility.FromJson(ta.text, cfgT);
    var ang = cfgT.GetField("anguloCeuGraus").GetValue(c); var ds = (System.Collections.IList)cfgT.GetField("dicas").GetValue(c);
    s += $" angulo={ang} dicas={ds.Count}:";
    foreach (var d in ds) { var t = d.GetType(); var tec = t.GetField("teclado").GetValue(d); s += " " + t.GetField("id").GetValue(d) + "[" + tec.GetType().GetField("tecla").GetValue(tec) + "]"; } }
  return $"gancho={g != null} metodo={m != null} " + s; } }
