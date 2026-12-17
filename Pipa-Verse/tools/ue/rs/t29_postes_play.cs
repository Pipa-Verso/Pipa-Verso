// T27 (29/10/2026): MEDIÇÃO NO PLAY das luzes dos postes (CicloDiaNoite). Só lê; não mexe em nada. ARG:
//  "foto"      grava o estado das luzes (lâmpada de cada luz + força) em tools/agentes_21-10/T27_postes_luz/v29/estado_luzes.txt
//  "comparar"  compara o estado de agora com o gravado (girar a câmera entre os dois: nenhuma lâmpada deve entrar/sair)
//  "telhado"   raios dentro do cone de cada spot acesa: quanto da luz cai no chão, em telhado/laje (vazaria para dentro) ou em parede,
//              para o cone antigo (120°/90°) e o novo (100°/80°)
//  "fps"       fps e luzes acesas
using UnityEngine; using System.Reflection; using System.Collections.Generic; using System.Linq; using System.IO;
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  const string ARQ = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T27_postes_luz/v29/estado_luzes.txt";
  static T G<T>(object o, string n) => (T)o.GetType().GetField(n, F).GetValue(o);
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var ci = PipaVerse.CicloDiaNoite.Instancia; if (ci == null) return "sem CicloDiaNoite";
    var luzes = G<List<Light>>(ci, "luzes"); var dal = G<List<int>>(ci, "luzDaLampada"); var lamp = G<List<Vector3>>(ci, "lampadas"); var alt = G<List<float>>(ci, "alturaLampada");
    int acesas = 0, sombra = 0; float fmax = 0;
    var estado = new SortedDictionary<int, float>();
    for (int k = 0; k < luzes.Count; k++) { var l = luzes[k]; if (!l.enabled || l.intensity <= 0.001f) continue; acesas++; if (l.shadows != LightShadows.None) sombra++; fmax = Mathf.Max(fmax, l.intensity); if (dal[k] >= 0) estado[dal[k]] = l.intensity; }
    var pts = ci.GetType().GetField("lampadaPertoDeSala", F)?.GetValue(ci) as List<bool>; int nPerto = pts == null ? -1 : pts.FindAll(x => x).Count;
    string cab = $"lâmpadas={lamp.Count} (perto de sala={nPerto}) hora={PipaVerse.CicloDiaNoite.Hora:F2} luzes acesas={acesas} (com sombra {sombra}) força máx={fmax:F0} cone={(luzes.Count > 0 ? luzes[0].spotAngle : 0):F0}° | fps={1f / Time.smoothDeltaTime:F0} ({Time.smoothDeltaTime * 1000f:F1} ms) cam={Camera.main.transform.position:F0} yaw={Camera.main.transform.eulerAngles.y:F0}";
    var arg = "@ARG@";
    if (arg == "foto") { File.WriteAllLines(ARQ, estado.Select(kv => kv.Key + " " + kv.Value.ToString("R"))); return "gravado " + estado.Count + " | " + cab; }
    if (arg == "comparar") {
      var antes = File.ReadAllLines(ARQ).Select(s => s.Split(' ')).ToDictionary(p => int.Parse(p[0]), p => float.Parse(p[1]));
      int sairam = antes.Keys.Count(x => !estado.ContainsKey(x)), entraram = estado.Keys.Count(x => !antes.ContainsKey(x));
      float dmax = 0; foreach (var kv in estado) if (antes.TryGetValue(kv.Key, out var v)) dmax = Mathf.Max(dmax, Mathf.Abs(kv.Value - v) / Mathf.Max(v, 0.01f));
      return $"antes={antes.Count} agora={estado.Count} lâmpadas que apagaram={sairam} que acenderam={entraram} maior mudança de força nas mesmas={dmax * 100f:F1}% | " + cab; }
    if (arg == "telhado") {
      string r = "";
      foreach (var (cone, miolo) in new[] { (120f, 90f), (100f, 80f) }) {
        double chao = 0, telhado = 0, parede = 0, nada = 0; int nLuz = 0, raios = 0;
        float cosO = Mathf.Cos(cone * 0.5f * Mathf.Deg2Rad), cosI = Mathf.Cos(miolo * 0.5f * Mathf.Deg2Rad);
        for (int k = 0; k < luzes.Count; k++) {
          var l = luzes[k]; if (!l.enabled || l.intensity <= 0.001f || l.type != LightType.Spot || dal[k] < 0) continue; nLuz++;
          var o = l.transform.position + Vector3.down * 0.3f; float solo = lamp[dal[k]].y - alt[dal[k]];
          for (float th = 1f; th < cone * 0.5f; th += 2f) for (float ph = 0; ph < 360f; ph += 10f) {
            float ct = Mathf.Cos(th * Mathf.Deg2Rad); float w = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(cosO, cosI, ct)) * Mathf.Sin(th * Mathf.Deg2Rad);
            var dir = Quaternion.Euler(0, ph, 0) * new Vector3(Mathf.Sin(th * Mathf.Deg2Rad), -ct, 0); raios++;
            if (!Physics.Raycast(o, dir, out var h, l.range, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) { nada += w; continue; }
            if (h.point.y < solo + 1.2f) chao += w; else if (h.normal.y > 0.6f) telhado += w; else parede += w; } }
        double tot = chao + telhado + parede + nada; if (tot <= 0) tot = 1;
        r += $"cone {cone:F0}°/{miolo:F0}°: {nLuz} spots, {raios} raios → chão/calçada {chao / tot * 100:F1}% | telhado/laje/toldo (vazaria para dentro) {telhado / tot * 100:F1}% | parede/fachada {parede / tot * 100:F1}% | sem bater {nada / tot * 100:F1}%\n"; }
      return r + cab; }
    return cab;
  }
}
