// CQ 11/12 item 5: em Play, TODAS as linhas de pipa visíveis (LineRenderer de cada PipaVerse.Pipa) contra o cenário, segmento a segmento
// (o desenho de verdade, com a barriga); ignora 1,5 m da mão e 1 m da pipa. E os empinadores com teto em cima do posto (dentro de prédio).
using UnityEngine; using System.Linq; using System.Text; using System.Reflection; using System.Collections;
public static class Script { const BindingFlags F = BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
 public static string Run() { if (!Application.isPlaying) return "fora do Play"; Physics.SyncTransforms();
  var sb = new StringBuilder(); int linhas = 0, batem = 0; var l = new StringBuilder();
  var m0 = Object.FindFirstObjectByType<PipaVerse.Demo.Missao>(); var todas = new System.Collections.Generic.List<PipaVerse.Pipa>();
  foreach (var e0 in (IList)typeof(PipaVerse.Demo.Missao).GetField("praca_", F).GetValue(m0)) { var k0 = (PipaVerse.Pipa)e0.GetType().GetField("kite", F).GetValue(e0); if (k0 != null && k0.state == PipaVerse.EstadoPipa.Voando) todas.Add(k0); }
  foreach (var k in todas) {
    var lr = k.Linha; if (lr == null || !lr.enabled || !lr.gameObject.activeInHierarchy || lr.positionCount < 2) continue;
    var pts = new Vector3[lr.positionCount]; lr.GetPositions(pts); if (!lr.useWorldSpace) for (int i = 0; i < pts.Length; i++) pts[i] = lr.transform.TransformPoint(pts[i]);
    float tot = 0; for (int i = 1; i < pts.Length; i++) tot += Vector3.Distance(pts[i - 1], pts[i]); if (tot < 4f) continue; linhas++;
    float s = 0; string onde = null;
    for (int i = 1; i < pts.Length && onde == null; i++) { var a = pts[i - 1]; var b = pts[i]; float d = Vector3.Distance(a, b); float s0 = s; s += d; if (d < 1e-4f) continue;
      float ini = Mathf.Max(0, 1.5f - s0), fim = Mathf.Min(d, tot - 1f - s0); if (fim <= ini) continue; var dir = (b - a) / d;
      if (Physics.Linecast(a + dir * ini, a + dir * fim, out var h, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) onde = $"{h.collider.name}@{h.point:F1}"; }
    if (onde != null) { batem++; if (l.Length < 2500) l.Append($"[{k.owner} mão{pts[0]:F0} -> {onde}] "); } }
  sb.Append($"linhas={linhas} batendo no cenário={batem} {l} | ");
  var m = Object.FindFirstObjectByType<PipaVerse.Demo.Missao>(); var lst = (IList)typeof(PipaVerse.Demo.Missao).GetField("praca_", F).GetValue(m);
  int voando = 0, cobertos = 0; var lc = new StringBuilder();
  foreach (var e in lst) { var t = e.GetType(); var kk = (PipaVerse.Pipa)t.GetField("kite", F).GetValue(e); var go = (GameObject)t.GetField("go", F).GetValue(e);
    if (kk == null || go == null || !go.activeInHierarchy || kk.state != PipaVerse.EstadoPipa.Voando) continue; voando++;
    var p = go.transform.position; if (Physics.Raycast(p + Vector3.up * 0.3f, Vector3.up, out var h, 60f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) { cobertos++; if (lc.Length < 1500) lc.Append($"{t.GetField("nome", F).GetValue(e)}{p:F0} teto={h.collider.name} a {h.distance:F1}m; "); } }
  sb.Append($"empinadores com pipa no ar={voando}, com algo em cima (dentro/embaixo de construção)={cobertos} {lc} | replanejadas={m.LinhasReplanejadasNaParede}");
  return sb.ToString(); } }
