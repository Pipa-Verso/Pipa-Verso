// todas as pipas de empinador no ar: quantas têm a linha (mão → pipa) atravessando o cenário agora
using UnityEngine; using System.Reflection; using System.Collections;
public static class Script { const BindingFlags F = BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
 public static string Run() { var m = Object.FindFirstObjectByType<PipaVerse.Demo.Missao>(); var l = (IList)typeof(PipaVerse.Demo.Missao).GetField("praca_", F).GetValue(m);
  var oc = (IList)typeof(PipaVerse.Demo.Missao).GetField("pipasNoCeu", F).GetValue(m); int no = 0, bate = 0; string q = "";
  for (int i = 0; i < l.Count && i < oc.Count; i++) { var e = l[i]; var k = (PipaVerse.Pipa)e.GetType().GetField("kite", F).GetValue(e); if (k.state != PipaVerse.EstadoPipa.Voando) continue; no++;
   var mao = (Vector3)oc[i].GetType().GetField("mao", F).GetValue(oc[i]); var d = k.position - mao; float L = d.magnitude; if (L < 4f) continue;
   if (Physics.Linecast(mao + d / L * 1.5f, k.position - d / L, out var h, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) { bate++; if (q.Length < 300) q += h.collider.name + "; "; } }
  return $"no ar {no}, linha no cenário agora {bate} ({q}); replanejadas {m.LinhasReplanejadasNaParede}"; } }
