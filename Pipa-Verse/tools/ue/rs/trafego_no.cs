// [11/10/2026] Só leitura: carros num raio de 25 m de (165,-125): estado completo.
using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection; using System.Text;
public static class Script { const BindingFlags BF = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public;
 static object F(object o, string n) => o.GetType().GetField(n, BF)?.GetValue(o);
 public static string Run() { var c = new Vector3(165, 0, -125); var sb = new StringBuilder(); sb.AppendLine("olho " + PipaVerse.TrafegoCidade.Olho);
  foreach (var m in PipaVerse.TrafegoCidade.Instancia.Motoristas.Where(x => x != null && (x.pos - c).magnitude < 25)) {
   var a = m.Atual; var b = F(m, "barrado") as PipaVerse.Motorista;
   sb.AppendLine($"{m.name} v{m.v:0.0} parado {F(m,"parado"):0} re {F(m,"re"):0.0} proxRe {F(m,"proxRe"):0} t{Time.time:0} vis {m.GetType().GetMethod("Visivel",BF).Invoke(m,null)} trecho {(a.conexao ? "conv:" + a.tipo : a.classe)}#{a.id} s {m.s:0.0} barrado {(b != null ? b.name : "-")} cruz {m.GetType().GetMethod("Cruzamento",BF).Invoke(m,null):0.0} trasLivre {m.GetType().GetMethod("TrasLivre",BF).Invoke(m,new object[]{1.2f})} pos {m.pos} f {m.frenteV}"); }
  return sb.ToString(); } }
