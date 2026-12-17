// [09/10/2026] Diagnóstico (só leitura): por que cada carro está parado — qual limite segura (seguimento, obstáculo, gente,
// cruzamento, trava Bate/BateParado, regras/semáforo).
using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection; using System.Text; using System.Collections.Generic;
public static class Script {
  const BindingFlags BF = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public;
  static object F(object o, string n) => o.GetType().GetField(n, BF)?.GetValue(o);
  static object M(object o, string n, params object[] a) => o.GetType().GetMethod(n, BF)?.Invoke(o, a);
  public static string Run() {
    if (!EditorApplication.isPlaying) return "fora do Play";
    var tr = PipaVerse.TrafegoCidade.Instancia; var sb = new StringBuilder();
    var ms = tr.Motoristas.Where(m => m != null).ToList();
    int ativos = ms.Count(m => m.isActiveAndEnabled), parados = ms.Count(m => m.isActiveAndEnabled && m.v < 0.2f);
    sb.AppendLine($"{ms.Count} carros, {ativos} ativos, {parados} ativos parados, ts {Time.timeScale}");
    var causas = new Dictionary<string, int>(); int ex = 0;
    foreach (var m in ms.Where(m => m.isActiveAndEnabled && m.v < 0.2f)) {
      var c = new List<string>();
      if ((bool)M(m, "Bate", 0.05f, m.desvio)) c.Add("Bate(carro)");
      if ((bool)M(m, "BateParado", m.frenteV * 0.05f)) c.Add("BateParado");
      float cruz = (float)M(m, "Cruzamento"); if (cruz < 0.5f) c.Add("Cruzamento");
      if ((float)F(m, "limGente") < 0.5f) c.Add("Gente");
      float bloq = (float)F(m, "bloqueioAbs"), sAbs = (float)F(m, "sAbs"); if (bloq < float.MaxValue) c.Add($"Obstaculo({bloq - sAbs:0.0}m)");
      if ((float)F(m, "re") > 0f) c.Add("Re");
      float alvoG = (float)F(m, "alvoG"); if (c.Count == 0) c.Add($"outro(alvoG={alvoG:0.0})");
      foreach (var k in c) { var kk = k.Split('(')[0]; causas[kk] = causas.TryGetValue(kk, out var q) ? q + 1 : 1; }
      if (ex++ < 12) sb.AppendLine($"{m.name} pos {m.pos} parado {F(m, "parado"):0} -> {string.Join(", ", c)}");
    }
    sb.AppendLine("causas: " + string.Join("; ", causas.Select(k => k.Key + "=" + k.Value)));
    return sb.ToString();
  }
}
