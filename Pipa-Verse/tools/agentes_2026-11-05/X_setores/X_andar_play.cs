// agente X: em Play, leva o jogador em linha reta a 8 m/s (bike) por um trajeto longo, com os setores ligados e depois desligados,
// e mede os quadros (p50/p95/máx ms, quadros > 50 ms acima da mediana) e as trocas de célula. Saída: evidence/setores-2026-11-05/X_andar.txt
using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using UnityEditor; using UnityEngine; using PipaVerse.Mundo;
public static class Script {
  static readonly Vector3[] ida = { new Vector3(4, 0, 62), new Vector3(371, 0, 371) };
  const float VEL = 8f;
  static int modo; static float s; static List<float> q = new List<float>(); static int trocas; static bool[] antes;
  static SetorCidade[] cel; static StreamingSetores ss; static string saida = ""; static string picos = ""; static double t0;
  public static string Run() {
    cel = Object.FindObjectsByType<SetorCidade>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
    ss = GameObject.Find("StreamingSetores").GetComponent<StreamingSetores>();
    modo = 0; Comecar(); EditorApplication.update -= Tick; EditorApplication.update += Tick; return "andando";
  }
  static void Comecar() {
    s = 0; q.Clear(); trocas = 0; ss.enabled = modo == 0;
    if (modo == 1) foreach (var c in cel) c.Mostrar(true, true);
    antes = cel.Select(c => c.Perto).ToArray(); t0 = EditorApplication.timeSinceStartup;
  }
  static void Tick() {
    if (!Application.isPlaying) { EditorApplication.update -= Tick; return; }
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>();
    var a = ida[0]; var b = ida[1]; float L = Vector3.Distance(new Vector3(a.x, 0, a.z), new Vector3(b.x, 0, b.z));
    if (EditorApplication.timeSinceStartup - t0 > 3.0) { s += VEL * Time.unscaledDeltaTime; q.Add(Time.unscaledDeltaTime * 1000f); if (Time.unscaledDeltaTime > 0.25f) picos += $"  pico {Time.unscaledDeltaTime * 1000f:F0} ms em s={s:F0} m, trocas até aqui {trocas}, perto agora {cel.Count(c => c.Perto)}
"; }
    var p = Vector3.Lerp(a, b, Mathf.Clamp01(s / L)); if (Physics.Raycast(new Vector3(p.x, 400, p.z), Vector3.down, out var h, 800, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) p.y = h.point.y;
    j.Teleportar(p + Vector3.up * 0.05f);
    for (int i = 0; i < cel.Length; i++) if (cel[i].Perto != antes[i]) { trocas++; antes[i] = cel[i].Perto; }
    if (s < L) return;
    var o = q.OrderBy(x => x).ToList(); float med = o[o.Count / 2];
    saida += $"{(modo == 0 ? "LIGADOS" : "desligados")}: {L:F0} m a {VEL} m/s, {o.Count} quadros, p50 {med:F1} p95 {o[(int)(o.Count * 0.95f)]:F1} p99 {o[(int)(o.Count * 0.99f)]:F1} máx {o[o.Count - 1]:F1} ms, quadros > mediana+50 ms: {o.Count(x => x > med + 50)}, trocas de célula {trocas}\n";
    if (modo == 0) { modo = 1; Comecar(); return; }
    ss.enabled = true; EditorApplication.update -= Tick;
    File.WriteAllText("D:/Pipa Verse/Pipa-Verse/production/qa/evidence/setores-2026-11-05/X_andar.txt", "andar em Play (editor da cópia), Vila (4,62) → Centro (371,371)\n" + saida);
  }
}
