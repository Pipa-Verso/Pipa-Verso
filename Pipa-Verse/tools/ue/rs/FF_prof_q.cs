// FF (05/11/2026): para o Profiler e despeja a árvore (>= 20 ms) dos quadros >= 150 ms da thread principal
using UnityEditor.Profiling; using UnityEditorInternal; using System.Collections.Generic; using System.Text;
public static class Script {
  static void Andar(HierarchyFrameDataView v, int id, int prof, StringBuilder sb, List<int> tmp) {
    var filhos = new List<int>(); v.GetItemChildren(id, filhos);
    foreach (var c in filhos) {
      float tot = v.GetItemColumnDataAsFloat(c, HierarchyFrameDataView.columnTotalTime);
      if (tot < LIM) continue;
      float self = v.GetItemColumnDataAsFloat(c, HierarchyFrameDataView.columnSelfTime);
      int calls = (int)v.GetItemColumnDataAsFloat(c, HierarchyFrameDataView.columnCalls);
      sb.Append(new string(' ', prof * 2)).Append(v.GetItemName(c)).Append("  tot=").Append(tot.ToString("F0")).Append(" self=").Append(self.ToString("F0")).Append(" n=").Append(calls).Append('\n');
      if (prof < 14) Andar(v, c, prof + 1, sb, tmp);
    }
  }
  public static float LIM = 3f; public static string Run() { var arg = System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-05/FF_ativacao/medicoes/quadro.txt").Trim().Split(' '); int alvo = int.Parse(arg[0]); LIM = float.Parse(arg[1], System.Globalization.CultureInfo.InvariantCulture);
    
    int a = ProfilerDriver.firstFrameIndex, b = ProfilerDriver.lastFrameIndex;
    var sb = new StringBuilder(); var resumo = new StringBuilder(); int n = 0;
    var tmp = new List<int>();
    for (int f = a; f <= b; f++) {
      using (var v = ProfilerDriver.GetHierarchyFrameDataView(f, 0, HierarchyFrameDataView.ViewModes.MergeSamplesWithTheSameName, HierarchyFrameDataView.columnTotalTime, false)) {
        if (v == null || !v.valid) continue;
        if (f != alvo) continue;
        n++; resumo.Append(f).Append(':').Append(v.frameTimeMs.ToString("F0")).Append(' ');
        sb.Append("===== quadro ").Append(f).Append("  ").Append(v.frameTimeMs.ToString("F0")).Append(" ms\n");
        Andar(v, v.GetRootItemID(), 0, sb, tmp);
      }
    }
    var arq = System.Environment.GetEnvironmentVariable("FF_SAIDA");
    if (string.IsNullOrEmpty(arq)) arq = "D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-05/FF_ativacao/medicoes/quadro_" + alvo + ".txt";
    System.IO.File.WriteAllText(arq, sb.ToString());
    return "frames " + a + ".." + b + ", " + n + " acima de 150 ms: " + resumo + " -> " + arq; } }
