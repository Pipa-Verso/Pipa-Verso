// [11/10/2026] Só leitura: quais carros CarroNoTraco acusa (testa removendo um vizinho por vez via v).
using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection; using System.Text;
public static class Script { const BindingFlags BF = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public;
 static object F(object o, string n) => o.GetType().GetField(n, BF)?.GetValue(o);
 public static string Run() { var sb = new StringBuilder(); var tr = PipaVerse.TrafegoCidade.Instancia;
  foreach (var m in tr.Motoristas.Where(x => x != null && x.isActiveAndEnabled && (float)F(x, "parado") > 100f)) {
   sb.Append($"{m.name}: ");
   foreach (var o in tr.Motoristas.Where(o => o != null && o != m && (o.pos - m.pos).magnitude < 25f)) {
     var d = o.pos - m.pos; float fr = Vector3.Dot(d, m.frenteV), la = Vector3.Dot(d, m.direitaV);
     sb.Append($"[{o.name.Replace("Trafego_","")} fr{fr:0.0} la{la:0.0} v{o.v:0.0} ang{Vector3.Angle(o.frenteV, m.frenteV):0}] "); }
   sb.AppendLine(); }
  return sb.ToString(); } }
