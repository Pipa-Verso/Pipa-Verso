// [11/10/2026] Só leitura: estado completo dos carros parados há mais de 60 s.
using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection; using System.Text;
public static class Script { const BindingFlags BF = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public;
 static object F(object o, string n) => o.GetType().GetField(n, BF)?.GetValue(o);
 static object M(object o, string n, params object[] a) => o.GetType().GetMethod(n, BF).Invoke(o, a);
 public static string Run() { var sb = new StringBuilder(); var tr = PipaVerse.TrafegoCidade.Instancia;
  foreach (var m in tr.Motoristas.Where(x => x != null && x.isActiveAndEnabled && (float)F(x, "parado") > 100f)) {
   var a = m.Atual; var b = F(m, "barrado") as PipaVerse.Motorista;
   // quem está à frente pelo caminho
   var frente = tr.Motoristas.Where(o => o != null && o != m && Vector3.Dot(o.pos - m.pos, m.frenteV) > 0 && (o.pos - m.pos).magnitude < 15).OrderBy(o => (o.pos - m.pos).magnitude).FirstOrDefault();
   sb.AppendLine($"{m.name} parado {F(m,"parado"):0} pos {m.pos} trecho {(a.conexao ? "conv:" + a.tipo : a.classe)}#{a.id} s {m.s:0.0}/{a.L:0.0} desvio {m.desvio:0.00}/{F(m,"desvioAlvo")} regras {(float)M(m,"Regras",20f):0.0} cruz {(float)M(m,"Cruzamento"):0.0} gente {(float)F(m,"limGente"):0.0} bloq {(float)F(m,"bloqueioAbs") - (float)F(m,"sAbs"):0.0} barrado {(b != null ? b.name : "-")} | à frente: {(frente != null ? $"{frente.name} {(frente.pos - m.pos).magnitude:0.0} m v{frente.v:0.0} parado {F(frente,"parado"):0} desvio {frente.desvio:0.0}" : "ninguém")}");
  }
  return sb.ToString(); } }
