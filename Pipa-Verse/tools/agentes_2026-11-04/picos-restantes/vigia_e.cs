// 04/11/2026 agente E (picos-restantes), cópia do vigia do agente B + tempo do PlayerLoop (sem o custo do editor/profiler).
// Vigia de quadros pesados. Liga o profiler e, a cada atualização do editor, lê os quadros
// novos; todo quadro acima de LIMITE ms tem a hierarquia (itens >= 2 ms, até 30 níveis) gravada em ARQ. Para sozinho fora do Play.
// ARG: on_<rotulo> | off
using UnityEngine; using UnityEditor; using UnityEditorInternal; using UnityEditor.Profiling; using System.Collections.Generic; using System.Text; using System.Linq;
public static class Script {
  const string ARG = "@ARG@";
  const float LIMITE = 100f;
  static string ARQ; static int ultimo = -1; static List<float> tempos = new List<float>(); static List<float> loops = new List<float>(); static int picosPL; static int picos; static float t0;
  public static string Run() {
    var dom = System.AppDomain.CurrentDomain;
    if (ARG == "off") { dom.SetData("vigia_parar", true); ProfilerDriver.enabled = false; return "off"; }
    dom.SetData("vigia_parar", false);
    ARQ = "D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-04/picos-restantes/medidas/picos_" + ARG.Substring(3) + ".txt";
    System.IO.File.WriteAllText(ARQ, "vigia " + ARG + " " + System.DateTime.Now + "\n");
    ProfilerDriver.ClearAllFrames(); ProfilerDriver.profileEditor = false; Profiler_on();
    ultimo = ProfilerDriver.lastFrameIndex; tempos.Clear(); loops.Clear(); picos = 0; picosPL = 0; t0 = Time.realtimeSinceStartup;
    EditorApplication.update += Tick;
    return "vigiando -> " + ARQ;
  }
  static void Profiler_on() { UnityEngine.Profiling.Profiler.enabled = true; ProfilerDriver.enabled = true; }
  static void Tick() {
    var parar = System.AppDomain.CurrentDomain.GetData("vigia_parar");
    if ((parar is bool b && b) || !EditorApplication.isPlaying) { Fechar(); EditorApplication.update -= Tick; return; }
    int fim = ProfilerDriver.lastFrameIndex; if (fim < 0) return;
    int ini = Mathf.Max(ultimo + 1, ProfilerDriver.firstFrameIndex);
    for (int f = ini; f <= fim; f++) {
      using (var v = ProfilerDriver.GetHierarchyFrameDataView(f, 0, HierarchyFrameDataView.ViewModes.MergeSamplesWithTheSameName, HierarchyFrameDataView.columnTotalTime, false)) {
        if (v == null || !v.valid) continue;
        float ms = v.frameTimeMs; tempos.Add(ms);
        float pl = PlayerLoop(v); loops.Add(pl); if (pl >= LIMITE) picosPL++;
        if (ms < LIMITE) continue;
        picos++;
        var sb = new StringBuilder();
        string pos = "";
        try { var j = GameObject.Find("Jogador"); if (j != null) pos = j.transform.position.ToString("F0"); } catch { }
        sb.AppendLine($"===== quadro {f}: {ms:F1} ms, PlayerLoop {pl:F1} ms  (t={Time.realtimeSinceStartup - t0:F1}s, jogador {pos}, animados {Animados()})");
        Despejar(v, v.GetRootItemID(), 0, sb);
        System.IO.File.AppendAllText(ARQ, sb.ToString());
      }
    }
    ultimo = fim;
  }
  static float PlayerLoop(HierarchyFrameDataView v) {
    var filhos = new List<int>(); v.GetItemChildren(v.GetRootItemID(), filhos); double t = 0;
    foreach (var c in filhos) if (v.GetItemName(c) == "PlayerLoop") t += v.GetItemColumnDataAsDouble(c, HierarchyFrameDataView.columnTotalTime);
    return (float)t;
  }
  static int Animados() { int n = 0; foreach (var a in Object.FindObjectsByType<Animator>(FindObjectsSortMode.None)) if (a.isActiveAndEnabled) n++; return n; }
  static void Despejar(HierarchyFrameDataView v, int id, int prof, StringBuilder sb) {
    var filhos = new List<int>(); v.GetItemChildren(id, filhos);
    foreach (var c in filhos) {
      double t = v.GetItemColumnDataAsDouble(c, HierarchyFrameDataView.columnTotalTime);
      if (t < 2.0) continue;
      double self = v.GetItemColumnDataAsDouble(c, HierarchyFrameDataView.columnSelfTime);
      double calls = v.GetItemColumnDataAsDouble(c, HierarchyFrameDataView.columnCalls);
      double gc = v.GetItemColumnDataAsDouble(c, HierarchyFrameDataView.columnGcMemory);
      sb.AppendLine($"{new string(' ', 2 * prof)}{t,8:F1} (self {self:F1}, x{calls:F0}, gc {gc / 1024:F0} KB) {v.GetItemName(c)}");
      if (prof < 30) Despejar(v, c, prof + 1, sb);
    }
  }
  static void Fechar() {
    if (tempos.Count == 0) { System.IO.File.AppendAllText(ARQ, "sem quadros\n"); return; }
    var s = tempos.OrderBy(x => x).ToList();
    float P(float q) => s[Mathf.Clamp((int)(q * (s.Count - 1)), 0, s.Count - 1)];
    System.IO.File.AppendAllText(ARQ, $"\nRESUMO: {s.Count} quadros, p50 {P(.5f):F1} p95 {P(.95f):F1} p99 {P(.99f):F1} máx {s[s.Count - 1]:F1} ms; >{LIMITE} ms: {picos}; >300 ms: {s.Count(x => x > 300)}\n");
    var lp = loops.OrderBy(x => x).ToList();
    float Q(float q) => lp[Mathf.Clamp((int)(q * (lp.Count - 1)), 0, lp.Count - 1)];
    System.IO.File.AppendAllText(ARQ, $"PLAYERLOOP: p50 {Q(.5f):F1} p95 {Q(.95f):F1} p99 {Q(.99f):F1} máx {lp[lp.Count - 1]:F1} ms; >={LIMITE} ms: {picosPL}; >300 ms: {lp.Count(x => x > 300)}\n");
  }
}
