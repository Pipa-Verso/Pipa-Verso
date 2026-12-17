// T14 (20/10/2026) — só leitura (editor ou Play): mede a Rua do Pátio nova por raios verticais.
// A cada 0,5 m do eixo (T14/saida/zona14.json), laterais de -borda a +borda a cada 0,25 m: 1º colisor atingido e a altura.
// Saída T14/saida/medicao.txt: alturas da pista/calçada, altura da guia (6 cm de cada lado da guia), o que mais aparece na pegada.
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using Newtonsoft.Json.Linq;
public static class Script { public static string Run() {
  const string T14 = "D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/T14/";
  var Z = JObject.Parse(System.IO.File.ReadAllText(T14 + "saida/zona14.json"));
  var E = Z["eixo"].Select(p => new Vector2((float)p[0], (float)p[1])).ToArray(); var N = Z["normal"].Select(p => new Vector2((float)p[0], (float)p[1])).ToArray();
  var C = Z["calcada"].Select(c => (float)c).ToArray();
  Physics.SyncTransforms(); var sb = new System.Text.StringBuilder(); var cont = new Dictionary<string, int>(); var estranhos = new Dictionary<string, string>();
  float aMin = 99, aMax = -99, cMin = 99, cMax = -99, gMin = 99, gMax = -99; int nA = 0, nC = 0, nG = 0, falhas = 0;
  float H(Vector2 p, out string nome) { nome = "-"; var hits = Physics.RaycastAll(new Vector3(p.x, 30, p.y), Vector3.down, 40f, ~0, QueryTriggerInteraction.Ignore);
    if (hits.Length == 0) return float.NaN; var h = hits.OrderBy(x => x.distance).First(); var t = h.collider.transform; nome = t.name; for (var q = t.parent; q && q.name != "ReeloCityBairros"; q = q.parent) nome = q.name + "/" + nome; return h.point.y; }
  for (int i = 1; i < E.Length - 1; i++) {
    float borda = 3.5f + C[i];
    for (float t = -borda + 0.05f; t <= borda - 0.05f + 1e-4f; t += 0.25f) {
      var p = E[i] + N[i] * t; float y = H(p, out var nome);
      cont[nome] = cont.TryGetValue(nome, out var k) ? k + 1 : 1;
      bool pista = Mathf.Abs(t) < 3.45f, calc = Mathf.Abs(t) > 3.55f;
      bool nosso = nome.EndsWith("_Rua_do_Patio_T14");
      if (!nosso) { if (!estranhos.ContainsKey(nome)) estranhos[nome] = $"s={i * 0.5f:F1} t={t:F2} y={y:F3}"; falhas++; continue; }
      if (pista) { aMin = Mathf.Min(aMin, y); aMax = Mathf.Max(aMax, y); nA++; }
      if (calc) { cMin = Mathf.Min(cMin, y); cMax = Mathf.Max(cMax, y); nC++; }
    }
    foreach (var lado in new[] { -1f, 1f }) { var pa = E[i] + N[i] * lado * 3.44f; var pc = E[i] + N[i] * lado * 3.56f;
      float ya = H(pa, out var na), yc = H(pc, out var nc); if (float.IsNaN(ya) || float.IsNaN(yc)) continue; float g = yc - ya; gMin = Mathf.Min(gMin, g); gMax = Mathf.Max(gMax, g); nG++; }
  }
  sb.Append($"play={Application.isPlaying}\npista: {nA} raios, y {aMin:F3}..{aMax:F3}\ncalçada: {nC} raios, y {cMin:F3}..{cMax:F3}\nguia (altura): {nG} medidas, {gMin:F3}..{gMax:F3} m\n");
  sb.Append($"raios que bateram em OUTRA coisa dentro da pegada: {falhas}\n");
  foreach (var kv in estranhos) sb.Append($"  {kv.Key}: {cont[kv.Key]}x (1º em {kv.Value})\n");
  sb.Append("contagem por colisor:\n"); foreach (var kv in cont.OrderByDescending(x => x.Value)) sb.Append($"  {kv.Key}: {kv.Value}\n");
  System.IO.File.WriteAllText(T14 + "saida/medicao.txt", sb.ToString());
  return sb.ToString().Split('\n').Take(6).Aggregate((a, b) => a + " | " + b);
} }
