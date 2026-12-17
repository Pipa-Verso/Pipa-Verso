// 06/12 teste: estados das 26 crianças da Arena (só lê)
using UnityEngine; using System.Linq; using System.Reflection; using System.Collections;
public static class Script { const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  static object G(object o, string n) { for (var t = o.GetType(); t != null; t = t.BaseType) { var f = t.GetField(n, F); if (f != null) return f.GetValue(o); var p = t.GetProperty(n, F); if (p != null) return p.GetValue(o); } return null; }
  public static string Run() {
    var mis = Object.FindFirstObjectByType<PipaVerse.Demo.Missao>(); if (mis == null) return "sem missao";
    var lista = (IList)G(mis, "praca_"); var sb = new System.Text.StringBuilder(); var hist = new System.Collections.Generic.Dictionary<string,int>();
    foreach (var e in lista) { if ((int)G(e, "grupo") != 2) continue; var k = (PipaVerse.Pipa)G(e, "kite");
      string s = $"{k.state}|desc={G(k,"Descarregada")}|cor={G(e,"correndo")}|volt={G(e,"voltando")}|casa={G(e,"etapaCasa")}|par={G(e,"parada")}|peg={((float)G(e,"pegando")):0.0}|L={k.lineLength:0}";
      string ch = $"{k.state} desc={G(k,"Descarregada")} casa={G(e,"etapaCasa")} cor={G(e,"correndo")}"; hist[ch] = hist.TryGetValue(ch, out var c) ? c + 1 : 1; sb.Append(s).Append(" ; "); }
    return string.Join(" / ", hist.Select(kv => kv.Value + "x " + kv.Key)) + " ## " + sb;
  } }
