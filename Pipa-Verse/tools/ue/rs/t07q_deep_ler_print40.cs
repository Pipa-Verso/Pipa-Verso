// 29/10 T30 — Deep Profile. ARG: on | off | gravar | ler_<nome>. ler: para cada script-alvo soma o TOTAL de cada descendente (por nome) nos últimos ~100 quadros.
using UnityEngine; using UnityEditor; using UnityEditorInternal; using UnityEditor.Profiling; using System.Collections.Generic; using System.Linq; using System.Text;
public static class Script {
  const string ARG = "ler_print40";
  static readonly string[] ALVOS = { "Motorista.Update", "TrafegoCidade.Update", "Jogo.Update", "PassosFixos", "LodPersonagens.Update", "FormaCorpoOssos.LateUpdate" };
  public static string Run() {
    if (ARG == "on") { ProfilerDriver.deepProfiling = true; return "deep=" + ProfilerDriver.deepProfiling; }
    if (ARG == "off") { ProfilerDriver.enabled = false; ProfilerDriver.deepProfiling = false; return "deep=" + ProfilerDriver.deepProfiling; }
    if (ARG == "gravar") { ProfilerDriver.ClearAllFrames(); ProfilerDriver.profileEditor = false; ProfilerDriver.enabled = true; UnityEngine.Profiling.Profiler.enabled = true; return "gravando deep=" + ProfilerDriver.deepProfiling; }
    ProfilerDriver.enabled = false;
    int ini = ProfilerDriver.firstFrameIndex, fim = ProfilerDriver.lastFrameIndex; if (fim < 0) return "sem quadros"; ini = Mathf.Max(ini, fim - 99);
    var tot = new Dictionary<string, Dictionary<string, double>>(); var cnt = new Dictionary<string, Dictionary<string, double>>(); var raiz = new Dictionary<string, double>(); int n = 0; double quadro = 0;
    foreach (var a in ALVOS) { tot[a] = new Dictionary<string, double>(); cnt[a] = new Dictionary<string, double>(); raiz[a] = 0; }
    for (int f = ini; f <= fim; f++) using (var v = ProfilerDriver.GetHierarchyFrameDataView(f, 0, HierarchyFrameDataView.ViewModes.MergeSamplesWithTheSameName, HierarchyFrameDataView.columnTotalTime, false)) {
      if (v == null || !v.valid) continue; n++; quadro += v.frameTimeMs; var filhos = new List<int>();
      var pilha = new Stack<(int id, string alvo, int prof)>(); pilha.Push((v.GetRootItemID(), null, 0));
      while (pilha.Count > 0) { var (id, alvo, prof) = pilha.Pop(); var nome = v.GetItemName(id); string novoAlvo = alvo; int np = prof;
        if (alvo == null) { foreach (var a in ALVOS) if (nome.Contains(a)) { novoAlvo = a; np = 0; raiz[a] += v.GetItemColumnDataAsDouble(id, HierarchyFrameDataView.columnTotalTime); break; } }
        else { np = prof + 1; var key = new string(' ', 2 * Mathf.Min(np, 6)) + nome; var d = tot[alvo]; d.TryGetValue(key, out var t); d[key] = t + v.GetItemColumnDataAsDouble(id, HierarchyFrameDataView.columnTotalTime);
          var c = cnt[alvo]; c.TryGetValue(key, out var cc); c[key] = cc + v.GetItemColumnDataAsDouble(id, HierarchyFrameDataView.columnCalls); }
        filhos.Clear(); v.GetItemChildren(id, filhos); foreach (var ch in filhos) pilha.Push((ch, novoAlvo, novoAlvo != null && alvo == null ? 0 : np)); } }
    if (n == 0) return "sem dados";
    var sb = new StringBuilder(); sb.AppendLine($"DEEP {ARG}: {n} quadros, quadro médio {quadro / n:F1} ms (deep profile infla tudo; vale a proporção)");
    foreach (var a in ALVOS) { sb.AppendLine($"=== {a}: {raiz[a] / n:F2} ms/quadro"); foreach (var kv in tot[a].OrderByDescending(x => x.Value).Take(30)) sb.AppendLine($"{kv.Value / n,8:F3} ms  {cnt[a][kv.Key] / n,8:F1} chamadas  {kv.Key}"); }
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_29-10/t07/deep_" + ARG + ".txt", sb.ToString()); return sb.ToString().Split('\n')[0]; } }
