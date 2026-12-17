// 20/10/2026 (Eduardo: "quero esse jogo rodando em 60 fps"): onde o processador gasta o quadro. ARG:
//  gravar — liga o Profiler do editor por 300 quadros (Play)
//  ler    — soma o tempo PRÓPRIO (self) de cada função do thread principal nesses quadros e o tempo TOTAL dos blocos de script;
//           grava tools/otimiza/perfil_cpu.txt (média por quadro em ms)
using UnityEngine; using UnityEditor; using UnityEditorInternal; using UnityEditor.Profiling; using System.Collections.Generic; using System.Linq;
public static class Script {
  const string ARG = "@ARG@";
  static string ARQ => ARG == "arquivo" ? "D:/Pipa Verse/Pipa-Verse/tools/otimiza/perfil_exe.txt" : "D:/Pipa Verse/Pipa-Verse/tools/otimiza/perfil_cpu.txt";
  public static string Run() {
    if (ARG == "gravar") {
      ProfilerDriver.ClearAllFrames(); ProfilerDriver.profileEditor = false; ProfilerDriver.enabled = true;
      UnityEngine.Profiling.Profiler.enabled = true; return "gravando (rode ler depois de ~10 s)"; }
    ProfilerDriver.enabled = false;
    if (ARG == "arquivo") ProfilerDriver.LoadProfile("C:/pvperf/perfil.raw", false);   // perfil do .exe (build de desenvolvimento)
    int ini = ProfilerDriver.firstFrameIndex, fim = ProfilerDriver.lastFrameIndex; if (fim < 0) return "sem quadros";
    ini = ARG == "arquivo" ? Mathf.Max(ini, fim - 1500) : Mathf.Max(ini, fim - 299);   // arquivo: os últimos ~1500 quadros (cidade já carregada)
    var self = new Dictionary<string, double>(); var maxi = new Dictionary<string, double>(); var fr = new Dictionary<string, double>(); var total = new Dictionary<string, double>(); int n = 0; double quadro = 0;
    for (int f = ini; f <= fim; f++) {
      using (var v = ProfilerDriver.GetHierarchyFrameDataView(f, 0, HierarchyFrameDataView.ViewModes.MergeSamplesWithTheSameName, HierarchyFrameDataView.columnSelfTime, false)) {
        if (v == null || !v.valid) continue; n++; quadro += v.frameTimeMs;
        var pilha = new Stack<(int id, int prof)>(); pilha.Push((v.GetRootItemID(), 0)); var filhos = new List<int>();
        while (pilha.Count > 0) {
          var (id, prof) = pilha.Pop(); var nome = v.GetItemName(id);
          if (prof > 0) { self.TryGetValue(nome, out var s); double sv = v.GetItemColumnDataAsDouble(id, HierarchyFrameDataView.columnSelfTime); self[nome] = s + sv; fr.TryGetValue(nome, out var fv); fr[nome] = fv + sv;
            if (prof <= 6) { total.TryGetValue(nome, out var t); total[nome] = t + v.GetItemColumnDataAsDouble(id, HierarchyFrameDataView.columnTotalTime); } }
          filhos.Clear(); v.GetItemChildren(id, filhos); foreach (var c in filhos) pilha.Push((c, prof + 1)); }
        foreach (var kv in fr) { maxi.TryGetValue(kv.Key, out var mv); if (kv.Value > mv) maxi[kv.Key] = kv.Value; } fr.Clear(); } }
    if (n == 0) return "sem dados";
    var linhas = new List<string> { $"{n} quadros, quadro médio {quadro / n:F1} ms", "--- TEMPO PRÓPRIO (ms/quadro):" };
    linhas.AddRange(self.OrderByDescending(x => x.Value).Take(120).Select(x => $"{x.Value / n,7:F2}  pico {(maxi.TryGetValue(x.Key, out var mx) ? mx : 0),7:F1}  {x.Key}"));
    linhas.Add("--- TOTAL dos blocos (ms/quadro):");
    linhas.AddRange(total.OrderByDescending(x => x.Value).Take(120).Select(x => $"{x.Value / n,7:F2}  {x.Key}"));
    System.IO.File.WriteAllLines(ARQ, linhas);
    return linhas[0];
  }
}
