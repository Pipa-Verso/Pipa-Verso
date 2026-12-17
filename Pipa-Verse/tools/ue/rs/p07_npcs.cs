using UnityEngine; using System.Reflection; using System.Text;
public static class Script { public static string Run() {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
  System.Func<object,string,object> G = (o, n) => { var t = o.GetType(); var f = t.GetField(n, F); return f != null ? f.GetValue(o) : t.GetProperty(n, F)?.GetValue(o); };
  var J = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var mis = G(J, "missao"); var praca = (System.Collections.IList)G(mis, "praca_");
  var sb = new StringBuilder();
  foreach (var e in praca) { var b = (PipaVerse.Rival)G(e, "bot"); if (b.Enroscos == 0) continue; var k = (PipaVerse.Pipa)G(e, "kite");
    sb.AppendLine($"{G(e,"nome")} id={k.GetHashCode()} estado={k.state} linha={k.lineLength:F0} correndo={G(e,"correndo")} voltando={G(e,"voltando")} esperarCeu={b.esperarCeu} Enr={b.Enroscos} Soltas={b.Soltas} Caindo={b.SoltasCaindo} Fora={b.TiradasPorFora} Desist={b.Desistencias} chuva={G(e,"chuva")} descarregada={k.Descarregada}"); }
  return sb.ToString();
} }
