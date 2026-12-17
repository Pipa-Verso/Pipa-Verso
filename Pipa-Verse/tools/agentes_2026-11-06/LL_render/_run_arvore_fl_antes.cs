// agente LL 06/11/2026 (cópia do KK_arvore.cs) — árvore do perfil da build dev (C:/pvperf/perfil.raw): TOTAL por CAMINHO na hierarquia (thread principal),
// média por quadro dos últimos 1500 quadros; só caminhos >= 0,03 ms/quadro, até 14 níveis. ARG = nome do arquivo de saída.
// Só lê o Profiler; não muda nada na cena. Saída: production/qa/evidence/render-2026-11-06/arvore_<ARG>.txt
using UnityEngine; using UnityEditor; using UnityEditorInternal; using UnityEditor.Profiling; using System.Collections.Generic; using System.Linq; using System.Text;
public static class Script {
  const string ARG = "fl_antes";
  const string SAIDA = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/render-2026-11-06/";
  public static string Run() {
    ProfilerDriver.enabled = false;
    if (ProfilerDriver.lastFrameIndex < 0) ProfilerDriver.LoadProfile("C:/pvperf/perfil_" + ARG + ".raw", false);
    int fim = ProfilerDriver.lastFrameIndex; if (fim < 0) return "sem quadros";
    int ini = Mathf.Max(ProfilerDriver.firstFrameIndex, fim - 1499);
    var tot = new Dictionary<string, double>(); var cal = new Dictionary<string, double>(); int n = 0;
    for (int f = ini; f <= fim; f++) {
      using (var v = ProfilerDriver.GetHierarchyFrameDataView(f, 0, HierarchyFrameDataView.ViewModes.MergeSamplesWithTheSameName, HierarchyFrameDataView.columnTotalTime, false)) {
        if (v == null || !v.valid) continue; n++;
        var pilha = new Stack<(int id, int prof, string cam)>(); pilha.Push((v.GetRootItemID(), 0, "")); var filhos = new List<int>();
        while (pilha.Count > 0) {
          var (id, prof, cam) = pilha.Pop();
          string c = cam;
          if (prof > 0) {
            var nome = v.GetItemName(id); if (nome.Length > 90) nome = nome.Substring(nome.Length - 90);
            c = cam.Length == 0 ? nome : cam + " / " + nome;
            double t = v.GetItemColumnDataAsDouble(id, HierarchyFrameDataView.columnTotalTime);
            if (t < 0.002) continue;
            tot.TryGetValue(c, out var a); tot[c] = a + t;
            cal.TryGetValue(c, out var b); cal[c] = b + v.GetItemColumnDataAsDouble(id, HierarchyFrameDataView.columnCalls);
          }
          if (prof >= 14) continue;
          filhos.Clear(); v.GetItemChildren(id, filhos); foreach (var ch in filhos) pilha.Push((ch, prof + 1, c)); } } }
    var sb = new StringBuilder();
    sb.AppendLine($"árvore {ARG} — {n} quadros (ms/quadro TOTAL | chamadas/quadro | caminho)");
    foreach (var kv in tot.Where(x => x.Value / n >= 0.03).OrderBy(x => x.Key, System.StringComparer.Ordinal)) {
      int nivel = kv.Key.Split(new[] { " / " }, System.StringSplitOptions.None).Length - 1;
      var folha = kv.Key.Substring(kv.Key.LastIndexOf(" / ") < 0 ? 0 : kv.Key.LastIndexOf(" / ") + 3);
      sb.AppendLine($"{kv.Value / n,7:F3} {cal[kv.Key] / n,7:F1}x {new string(' ', nivel * 2)}{folha}"); }
    System.IO.Directory.CreateDirectory(SAIDA);
    System.IO.File.WriteAllText(SAIDA + "arvore_" + ARG + ".txt", sb.ToString());
    return $"ok {n} quadros, {tot.Count} caminhos";
  }
}
