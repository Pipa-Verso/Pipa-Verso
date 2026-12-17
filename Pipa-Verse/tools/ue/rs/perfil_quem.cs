// 31/10/2026 (Eduardo: 60 fps): no perfil do .exe (C:/pvperf/perfil.raw), QUEM chama as consultas de física (Raycast etc.):
// soma o tempo total de cada consulta no script/bloco mais próximo acima dela. Grava tools/otimiza/perfil_quem.txt (ms/quadro).
using UnityEngine; using UnityEditor; using UnityEditorInternal; using UnityEditor.Profiling; using System.Collections.Generic; using System.Linq;
public static class Script {
  static readonly string[] Alvos = { "Physics.Raycast", "Physics.RaycastNonAlloc", "Physics.RaycastAll", "Physics.SphereCast", "Physics.SphereCastNonAlloc",
    "Physics.OverlapBoxNonAlloc", "Physics.OverlapSphereNonAlloc", "Physics.OverlapSphere", "Physics.CheckSphere", "Physics.CapsuleCast", "Physics.Linecast", "Physics.ClosestPoint" };
  static bool Script_(string n) => n.Contains("Assembly-CSharp") || n.StartsWith("PV.") || n.Contains("NVBoids");
  public static string Run() {
    ProfilerDriver.enabled = false;
    if (ProfilerDriver.lastFrameIndex < 0) ProfilerDriver.LoadProfile("C:/pvperf/perfil.raw", false);
    int fim = ProfilerDriver.lastFrameIndex, ini = Mathf.Max(ProfilerDriver.firstFrameIndex, fim - 1500); if (fim < 0) return "sem quadros";
    var soma = new Dictionary<string, double>(); var vezes = new Dictionary<string, long>(); int n = 0;
    for (int f = ini; f <= fim; f++) {
      using (var v = ProfilerDriver.GetHierarchyFrameDataView(f, 0, HierarchyFrameDataView.ViewModes.MergeSamplesWithTheSameName, HierarchyFrameDataView.columnTotalTime, false)) {
        if (v == null || !v.valid) continue; n++;
        var pilha = new Stack<(int id, string dono)>(); pilha.Push((v.GetRootItemID(), "(motor)")); var filhos = new List<int>();
        while (pilha.Count > 0) {
          var (id, dono) = pilha.Pop(); var nome = v.GetItemName(id);
          if (Alvos.Contains(nome)) {
            var k = dono + "  →  " + nome; soma.TryGetValue(k, out var s); soma[k] = s + v.GetItemColumnDataAsDouble(id, HierarchyFrameDataView.columnTotalTime);
            vezes.TryGetValue(k, out var c); vezes[k] = c + (long)v.GetItemColumnDataAsDouble(id, HierarchyFrameDataView.columnCalls); continue; }
          var d = Script_(nome) ? nome.Replace("Assembly-CSharp.dll!", "").Replace(" [Invoke]", "") : dono;
          filhos.Clear(); v.GetItemChildren(id, filhos); foreach (var ch in filhos) pilha.Push((ch, d)); } } }
    if (n == 0) return "sem dados";
    var linhas = new List<string> { $"{n} quadros; consultas de física por quem chama (ms/quadro, chamadas/quadro):" };
    linhas.AddRange(soma.OrderByDescending(x => x.Value).Take(60).Select(x => $"{x.Value / n,7:F3} ms  {vezes[x.Key] / (double)n,7:F1}×  {x.Key}"));
    System.IO.File.WriteAllLines("D:/Pipa Verse/Pipa-Verse/tools/otimiza/perfil_quem.txt", linhas);
    return linhas[0] + " | total " + (soma.Values.Sum() / n).ToString("F2") + " ms";
  }
}
