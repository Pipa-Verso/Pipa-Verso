// [11/10/2026] Só leitura: carros esperando atrás de estacionado — por amostra e desvio, se é Ocupado (o quê) ou Pista.
using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection; using System.Text;
public static class Script { const BindingFlags BF = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public | BindingFlags.Static;
 static object F(object o, string n) => o.GetType().GetField(n, BF)?.GetValue(o);
 static object M(object o, string n, params object[] a) => o.GetType().GetMethod(n, BF).Invoke(o, a);
 public static string Run() { var sb = new StringBuilder(); var buf = new Collider[16];
  foreach (var m in PipaVerse.TrafegoCidade.Instancia.Motoristas.Where(x => x != null && x.isActiveAndEnabled && (float)F(x, "parado") > 100f).Take(3)) {
   sb.AppendLine($"{m.name} s {m.s:0.0} pos {m.pos}");
   foreach (float c in new[] { 0f, 1.5f, 2.5f, 3.5f }) { sb.Append($"  c={c}: ");
    for (float d = 2f; d <= 14f; d += 2f) { var p = (Vector3)M(m, "PontoD", m.s + d, c);
      bool oc = (bool)M(m, "Ocupado", m.s + d, c, 0.3f); bool pi = c < 0.3f || (bool)M(m, "Pista", m.s + d, c);
      string q = ""; if (oc) { int n = Physics.OverlapBoxNonAlloc(p + Vector3.up * 0.95f, new Vector3(1.1f, 0.6f, 1.1f), buf, Quaternion.LookRotation(m.frenteV), PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore); q = n > 0 ? buf[0].name + "/" + buf[0].transform.root.name : "gente?"; }
      sb.Append($"{d}:{(oc ? "OC(" + q + ")" : "")}{(!pi ? "SEMPISTA" : "")}{(!oc && pi ? "ok" : "")} "); }
    sb.AppendLine(); } }
  return sb.ToString(); } }
