// [11/10/2026] Só leitura: carros parados por obstáculo — para cada desvio candidato, o que impede (bloqueio, contramão, carro no traço).
using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection; using System.Text;
public static class Script { const BindingFlags BF = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public;
 static object F(object o, string n) => o.GetType().GetField(n, BF)?.GetValue(o);
 static object M(object o, string n, params object[] a) => o.GetType().GetMethod(n, BF).Invoke(o, a);
 public static string Run() { var sb = new StringBuilder();
  foreach (var m in PipaVerse.TrafegoCidade.Instancia.Motoristas.Where(x => x != null && x.isActiveAndEnabled && x.v < 0.2f && (float)F(x, "parado") > 100f).Take(6)) {
   float s = m.s, mE = (float)F(m, "meioEntreEixos"); float ini = s + mE + 0.5f, fim = s + 20f;
   sb.Append($"{m.name} parado {F(m,"parado"):0} pos {m.pos} bloq {(float)F(m,"bloqueioAbs") - (float)F(m,"sAbs"):0.0} recuo {F(m,"recuoEspera"):0.0} :: ");
   foreach (float c in new[] { 1f, 1.5f, 2f, 2.5f, 3f, 3.5f, 4f }) {
     float b = (float)M(m, "Bloqueio", ini, fim, c, 0.3f); bool conf = (bool)M(m, "Conflito", c, fim); bool tr = (bool)M(m, "CarroNoTraco", ini, fim, c);
     sb.Append($"[{c}: {(b < float.MaxValue ? "bloq@" + (b - s).ToString("0") : "livre")}{(conf ? " contramão" : "")}{(tr ? " carroNoTraço" : "")}] "); }
   sb.AppendLine(); }
  return sb.ToString(); } }
