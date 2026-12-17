// lista os empinadores do grupo do gramado (posto dentro de 827±75, 378±57): nome, posição atual, pipa no ar?
using UnityEngine; using System.Linq; using System.Reflection; using System.Collections;
public static class Script { const BindingFlags F = BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
 public static string Run() { var m = Object.FindFirstObjectByType<PipaVerse.Demo.Missao>(); if (!m) return "sem Missao"; var l = (IList)typeof(PipaVerse.Demo.Missao).GetField("praca_", F).GetValue(m); string s = "total " + l.Count + " | ";
  foreach (var e in l) { var t = e.GetType(); var posto = (Vector3)t.GetField("posto", F).GetValue(e); int g = (int)t.GetField("grupo", F).GetValue(e);
    if (Mathf.Abs(posto.x - 827) > 75 || Mathf.Abs(posto.z - 378) > 57) continue; var go = t.GetField("go", F).GetValue(e) as GameObject; var kite = t.GetField("kite", F).GetValue(e) as Component; string extra = go ? $" go {go.transform.position:F0} ativo={go.activeInHierarchy}" : " sem go";
    if (kite) extra += $" pipa {kite.transform.position:F0} ativa={kite.gameObject.activeInHierarchy}"; var rs = go ? go.GetComponentsInChildren<Renderer>(true) : new Renderer[0]; extra += $" rend {rs.Count(r => r.enabled && r.gameObject.activeInHierarchy)}/{rs.Length}";
    s += $"g{g} posto {posto:F0}{extra}; "; } return s; } }
