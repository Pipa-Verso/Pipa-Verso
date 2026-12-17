// 06/11/2026 agente NN (copia do II_prof_fisica.cs) — (d) quanto a física (MeshCollider/BoxCollider/cooking) custa no quadro da ativação da cidade.
// Para o Profiler (ligado por FF_prof_on.cs antes do Continuar), pega o maior quadro e, em TODAS as threads, soma os marcadores
// com Physics/Collider/Cook/PhysX/Mesh.Bake no nome; lista também os 40 maiores marcadores da thread principal (≥ 1 ms).
using UnityEditor.Profiling; using UnityEditorInternal; using System.Collections.Generic; using System.Text; using System.Linq;
public static class Script {
  static readonly string[] CHAVES = { "Physics", "Collider", "Cook", "PhysX", "BakeMesh", "Bake Mesh", "Shape" };
  static void Somar(HierarchyFrameDataView v, int id, Dictionary<string, float> fis, Dictionary<string, float> todos, bool dentroFis) {
    var filhos = new List<int>(); v.GetItemChildren(id, filhos);
    foreach (var c in filhos) {
      var nm = v.GetItemName(c); float tot = v.GetItemColumnDataAsFloat(c, HierarchyFrameDataView.columnTotalTime);
      bool f = !dentroFis && CHAVES.Any(k => nm.Contains(k));
      if (f) fis[nm] = (fis.TryGetValue(nm, out var x) ? x : 0) + tot;
      if (tot >= 1f) todos[nm] = (todos.TryGetValue(nm, out var y) ? y : 0) + v.GetItemColumnDataAsFloat(c, HierarchyFrameDataView.columnSelfTime);
      Somar(v, c, fis, todos, dentroFis || f);
    }
  }
  public static string Run() {
    ProfilerDriver.enabled = false;
    int a = ProfilerDriver.firstFrameIndex, b = ProfilerDriver.lastFrameIndex; int maior = -1; float ms = 0;
    for (int f = a; f <= b; f++) using (var v = ProfilerDriver.GetHierarchyFrameDataView(f, 0, HierarchyFrameDataView.ViewModes.MergeSamplesWithTheSameName, HierarchyFrameDataView.columnTotalTime, false))
      if (v != null && v.valid && v.frameTimeMs > ms) { ms = v.frameTimeMs; maior = f; }
    var sb = new StringBuilder($"maior quadro {maior}: {ms:F0} ms\n"); float somaFis = 0;
    for (int th = 0; th < 128; th++) {
      using (var v = ProfilerDriver.GetHierarchyFrameDataView(maior, th, HierarchyFrameDataView.ViewModes.MergeSamplesWithTheSameName, HierarchyFrameDataView.columnTotalTime, false)) {
        if (v == null || !v.valid) { if (th > 8) break; continue; }
        var fis = new Dictionary<string, float>(); var todos = new Dictionary<string, float>();
        Somar(v, v.GetRootItemID(), fis, todos, false);
        float s = fis.Values.Sum(); somaFis += s;
        if (fis.Count > 0) sb.Append($"thread {th} {v.threadName}: fisica {s:F0} ms -> " + string.Join(", ", fis.OrderByDescending(k => k.Value).Take(8).Select(k => $"{k.Key}={k.Value:F0}")) + "\n");
        if (th == 0) sb.Append("principal, maiores self: " + string.Join(", ", todos.OrderByDescending(k => k.Value).Take(40).Select(k => $"{k.Key}={k.Value:F0}")) + "\n");
      }
    }
    sb.Append($"TOTAL fisica no quadro (todas as threads): {somaFis:F0} ms\n");
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-06/NN_malhas/medicoes/prof_fisica_" + System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-06/NN_malhas/rotulo.txt").Trim() + ".txt", sb.ToString());
    return sb.ToString(); } }
