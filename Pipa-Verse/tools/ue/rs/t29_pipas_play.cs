// T17 (29/10/2026): MEDIÇÃO NO PLAY das pipas da molecada (Missao.praca_). Só lê; não mexe em nada. ARG = "x;z;raio" (0 = todas)
// Mede: pipas voando, menor distância pipa-pipa, pares < 12 / < 15 m, menor distância linha-linha (linha desenhada, fora dos 8 m
// das mãos), pares de linhas a < 0,5 m (cruzando), pipa/linha dentro de colisor do cenário (prédios carregados no Play).
using UnityEngine; using System.Reflection; using System.Collections; using System.Collections.Generic; using System.Globalization;
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  static float P(string s) => float.Parse(s, CultureInfo.InvariantCulture);
  static float SegSeg(Vector3 p1, Vector3 q1, Vector3 p2, Vector3 q2) {
    Vector3 d1 = q1 - p1, d2 = q2 - p2, r = p1 - p2; float a = Vector3.Dot(d1, d1), e = Vector3.Dot(d2, d2), f = Vector3.Dot(d2, r), s, t;
    float c = Vector3.Dot(d1, r), b = Vector3.Dot(d1, d2), den = a * e - b * b;
    s = den > 1e-6f ? Mathf.Clamp01((b * f - c * e) / den) : 0f; t = (b * s + f) / e;
    if (t < 0f) { t = 0f; s = Mathf.Clamp01(-c / a); } else if (t > 1f) { t = 1f; s = Mathf.Clamp01((b - c) / a); }
    return Vector3.Distance(p1 + d1 * s, p2 + d2 * t); }
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var a = "@ARG@".Split(';'); var c = new Vector3(P(a[0]), 0, P(a[1])); float raio = P(a[2]);
    var m = Object.FindFirstObjectByType<PipaVerse.Demo.Missao>(); if (m == null) return "sem Missao";
    var lista = (IList)typeof(PipaVerse.Demo.Missao).GetField("praca_", F).GetValue(m);
    var pos = new List<Vector3>(); var linhas = new List<Vector3[]>(); var grupos = new List<int>(); var excl = new List<string>(); int total = 0;
    var corte = typeof(PipaVerse.Demo.Missao).GetField("corte", F).GetValue(m); object cc = null, cv = null;
    if (corte != null && !(bool)corte.GetType().GetField("feito").GetValue(corte)) { cc = corte.GetType().GetField("cortador").GetValue(corte); cv = corte.GetType().GetField("vitima").GetValue(corte); }
    foreach (var e in lista) {
      var kite = (PipaVerse.Pipa)e.GetType().GetField("kite").GetValue(e); int g = (int)e.GetType().GetField("grupo").GetValue(e);
      total++;
      if (kite == null || kite.state != PipaVerse.EstadoPipa.Voando) continue;
      if (raio > 0 && Vector2.Distance(new Vector2(kite.position.x, kite.position.z), new Vector2(c.x, c.z)) > raio) continue;
      var pts = new Vector3[33]; int n = kite.PontosLinha(pts); if (n < 2) continue;
      System.Array.Resize(ref pts, n); pos.Add(kite.position); linhas.Add(pts); grupos.Add(g);
      excl.Add(e == cc ? "cortando" : e == cv ? "sendo cortada" : Vector3.Distance(kite.position, kite.assistTarget) > 8f ? "subindo/voltando" : ""); }
    float menor = 999; int p12 = 0, p15 = 0; string par = ""; int pe12 = 0; string parE = "";
    for (int i = 0; i < pos.Count; i++) for (int j = i + 1; j < pos.Count; j++) { float d = Vector3.Distance(pos[i], pos[j]);
      if (excl[i] != "" || excl[j] != "") { if (d < 12) { pe12++; if (parE.Length < 160) parE += $"g{grupos[i]}({excl[i]})-g{grupos[j]}({excl[j]}) {d:F1} m; "; } continue; }
      if (d < menor) { menor = d; par = $"g{grupos[i]}-g{grupos[j]}"; } if (d < 12) p12++; if (d < 15) p15++; }
    float menorL = 999; int cruz = 0; string parL = "";
    for (int i = 0; i < linhas.Count; i++) for (int j = i + 1; j < linhas.Count; j++) { if (excl[i] != "" || excl[j] != "") continue;
      var A = linhas[i]; var B = linhas[j]; float md = 999;
      for (int u = 0; u + 1 < A.Length; u++) { if (Vector3.Distance(A[u], A[0]) < 8f) continue;
        for (int v = 0; v + 1 < B.Length; v++) { if (Vector3.Distance(B[v], B[0]) < 8f) continue; md = Mathf.Min(md, SegSeg(A[u], A[u + 1], B[v], B[v + 1])); } }
      if (md < menorL) { menorL = md; parL = $"g{grupos[i]}-g{grupos[j]}"; } if (md < 0.5f) cruz++; }
    int dentro = 0; string ex = "";
    for (int i = 0; i < linhas.Count; i++) { var L = linhas[i]; bool bate = Physics.CheckSphere(pos[i], 0.6f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore);
      for (int u = 0; u + 1 < L.Length && !bate; u++) { if (Vector3.Distance(L[u], L[0]) < 3f) continue;
        if (Physics.Linecast(L[u], L[u + 1], out var h, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) { bate = true; if (ex.Length < 200) ex += h.collider.name + "@" + h.point.ToString("F0") + " "; } }
      if (bate) dentro++; }
    float alt = 0; foreach (var p in pos) alt += p.y; alt /= Mathf.Max(1, pos.Count);
    int cols = 0; foreach (var col in Physics.OverlapSphere(c, Mathf.Max(raio, 50f), PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) cols++;
    return $"pipas no total={total} voando(no raio)={pos.Count} | menor pipa-pipa={menor:F1} m ({par}) pares<12m={p12} pares<15m={p15} [fora disso, em corte/subindo: {excl.FindAll(x => x != "").Count} pipas, pares<12m={pe12} {parE}] | menor linha-linha={menorL:F2} m ({parL}) cruzando(<0,5m)={cruz} | pipa/linha batendo em colisor={dentro} {ex}| altura média={alt:F1} m | colisores do cenário no raio={cols} | fps={1f / Time.smoothDeltaTime:F0}";
  }
}
