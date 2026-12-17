// 20/10/2026: o .exe cai de ~46 para ~31 fps sempre na mesma direção da câmera. Em Play, vira a câmera do jogo para 8 direções
// (45° cada), espera 1,5 s, grava ~60 quadros no Profiler e, por direção, lista o quadro médio e as 10 funções de maior tempo
// próprio. Resultado em tools/otimiza/perfil_direcoes.txt.
using UnityEngine; using UnityEditor; using UnityEditorInternal; using UnityEditor.Profiling; using System.Collections.Generic; using System.Linq; using System.Reflection;
public static class Script {
  const string ARQ = "D:/Pipa Verse/Pipa-Verse/tools/otimiza/perfil_direcoes.txt";
  static int dir, fase; static double t0; static int f0; static List<string> saida; static object rig; static FieldInfo fYaw;
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); rig = typeof(PipaVerse.Jogo).GetField("rig", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(j);
    dir = 0; fase = 0; t0 = EditorApplication.timeSinceStartup; saida = new List<string>();
    ProfilerDriver.ClearAllFrames(); ProfilerDriver.profileEditor = false; ProfilerDriver.enabled = false;
    EditorApplication.update -= Passo; EditorApplication.update += Passo; return "medindo 8 direções (~30 s)";
  }
  static void Yaw(float graus) { var r = (PipaVerse.CameraRig)rig; r.yaw = graus * Mathf.Deg2Rad; }
  static void Passo() {
    if (!Application.isPlaying) { EditorApplication.update -= Passo; return; }
    double t = EditorApplication.timeSinceStartup - t0;
    if (fase == 0) { Yaw(dir * 45f); fase = 1; t0 = EditorApplication.timeSinceStartup; return; }
    if (fase == 1 && t > 1.5) { f0 = ProfilerDriver.lastFrameIndex; ProfilerDriver.enabled = true; fase = 2; t0 = EditorApplication.timeSinceStartup; return; }
    if (fase == 2 && t > 1.5) {
      ProfilerDriver.enabled = false; int ini = Mathf.Max(f0 + 1, ProfilerDriver.firstFrameIndex), fim = ProfilerDriver.lastFrameIndex;
      var self = new Dictionary<string, double>(); int n = 0; double quadro = 0;
      for (int f = ini; f <= fim; f++) using (var v = ProfilerDriver.GetHierarchyFrameDataView(f, 0, HierarchyFrameDataView.ViewModes.MergeSamplesWithTheSameName, HierarchyFrameDataView.columnSelfTime, false)) {
        if (v == null || !v.valid) continue; n++; quadro += v.frameTimeMs;
        var pilha = new Stack<int>(); pilha.Push(v.GetRootItemID()); var filhos = new List<int>();
        while (pilha.Count > 0) { int id = pilha.Pop(); var nome = v.GetItemName(id); self.TryGetValue(nome, out var s); self[nome] = s + v.GetItemColumnDataAsDouble(id, HierarchyFrameDataView.columnSelfTime);
          filhos.Clear(); v.GetItemChildren(id, filhos); foreach (var c in filhos) pilha.Push(c); } }
      saida.Add($"== direção {dir * 45}°: {n} quadros, quadro médio {(n > 0 ? quadro / n : 0):F1} ms, batches {UnityStats.batches}, tri {UnityStats.triangles / 1000}k");
      if (n > 0) saida.AddRange(self.Where(k => k.Key != "EditorLoop" && !k.Key.StartsWith("Profiler")).OrderByDescending(k => k.Value).Take(12).Select(k => $"   {k.Value / n,6:F2}  {k.Key}"));
      dir++; fase = 0;
      if (dir >= 8) { EditorApplication.update -= Passo; System.IO.File.WriteAllLines(ARQ, saida); }
    }
  }
}
