// O12L (16/11): no Play — o teste Encosta para o carro_Centro_1 (diagnóstico).
using UnityEngine; using System.Linq; using System.Text; using System.Reflection;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play"; var sb = new StringBuilder();
  var c = GameObject.Find("PovoamentoCidade/carro_Centro_1")?.GetComponent<PipaVerse.CarroEstacionado>(); if (c == null) return "sem carro";
  bool ok = PipaVerse.VagasEstacionados.CaixaDe(c.transform, out var cx);
  var centro = new Vector3(cx.c.x, c.transform.position.y + 0.95f, cx.c.y); var giro = Quaternion.LookRotation(new Vector3(cx.u.x, 0f, cx.u.y));
  var hs = Physics.OverlapBox(centro, new Vector3(cx.hw + 0.1f, 0.7f, cx.hl + 0.1f), giro, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore);
  sb.Append($"caixa ok={ok} c={cx.c} u={cx.u} hl={cx.hl} hw={cx.hw}; hits: {string.Join(",", hs.Select(h => h.name + (h.transform.IsChildOf(c.transform) ? "(próprio)" : "")))}\n");
  var t = typeof(PipaVerse.EstacionadosPerto); var f = t.GetField("conferidos", BindingFlags.NonPublic | BindingFlags.Static);
  var set = f?.GetValue(null) as System.Collections.Generic.HashSet<PipaVerse.CarroEstacionado>; sb.Append($"conferido={set?.Contains(c)} total conferidos={set?.Count}\n");
  sb.Append($"EmAndamento={PipaVerse.Mundo.CenasSetores.EmAndamento} RaioEntra={PipaVerse.Mundo.StreamingSetores.RaioEntra}");
  return sb.ToString(); } }
