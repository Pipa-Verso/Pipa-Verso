using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  var ln = GameObject.Find("ReeloCityBairros")?.transform.Find("CasasNovas/LajeNova"); if (!ln) return "sem CasasNovas/LajeNova";
  var nomes = ln.Cast<Transform>().GroupBy(t => System.Text.RegularExpressions.Regex.Replace(t.name, @"_\d+$", "")).Select(g => g.Key + "x" + g.Count());
  var t0 = ln.GetChild(0); var rs = t0.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
  var chao = Physics.Raycast(t0.position + Vector3.up * 50, Vector3.down, out var h, 200) ? h.collider.name : "nada";
  return $"filhos {ln.childCount}: {string.Join(", ", nomes.Take(12))} | ex {t0.name} pos {t0.position} rot {t0.eulerAngles.y:F0} caixa {b.size} | chao sob ela: {chao}";
} }
