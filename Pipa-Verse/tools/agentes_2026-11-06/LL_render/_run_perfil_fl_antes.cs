// agente LL 06/11/2026 (cópia do KK_perfil.cs) (cópia do EE_perfil.cs do agente EE) — onde vai o quadro da thread principal, em Play no editor PRINCIPAL. ARG:
//  gravar        — limpa e liga o Profiler (só o jogo, sem o editor)
//  arquivo_<nome> — lê C:/pvperf/perfil.raw (build de desenvolvimento), mesmo relatório (perfil_exe_<nome>.txt)
//  ler_<nome>    — desliga e soma os últimos ~300 quadros: tempo PRÓPRIO por marcador, TOTAL dos blocos (prof ≤ 7), chamadas,
//                  e um resumo por sistema (scripts por classe, física, animação, render, UI, GC). Grava
//                  production/qa/evidence/render-2026-11-06/perfil_<nome>.txt
// Gerado por EE_rodar.sh (troca arquivo_fl_antes). Só lê o Profiler; não muda nada na cena.
using UnityEngine; using UnityEditor; using UnityEditorInternal; using UnityEditor.Profiling; using System.Collections.Generic; using System.Linq; using System.Text;
public static class Script {
  const string ARG = "arquivo_fl_antes";
  const string SAIDA = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/render-2026-11-06/";
  static readonly HashSet<string> ALVOS = new HashSet<string> { "GetComponentNullErrorMessage", "Physics.Raycast", "Physics.RaycastNonAlloc", "Physics.OverlapBoxNonAlloc", "Physics.OverlapSphereNonAlloc", "Physics.SphereCast", "Physics.SphereCastNonAlloc", "Physics.BoxCastNonAlloc", "Physics.CheckSphere", "Physics.CheckCapsule", "Physics.ComputePenetration", "Physics.ClosestPoint", "GC.Alloc", "Texture2D.Compress", "Camera.WorldToScreenPoint", "GameObject.SetActive", "Renderer.isVisible", "Animator.Update", "Transform.SetPosition", "Transform.SetLocalPosition" };
  static readonly Dictionary<string, double> quem = new Dictionary<string, double>(), quemN = new Dictionary<string, double>();
  public static string Run() {
    quem.Clear(); quemN.Clear();
    if (ARG == "gravar") {
      ProfilerDriver.ClearAllFrames(); ProfilerDriver.profileEditor = false; ProfilerDriver.deepProfiling = false; ProfilerDriver.enabled = true;
      UnityEngine.Profiling.Profiler.enabled = true; return "gravando"; }
    ProfilerDriver.enabled = false;
    // arquivo_<nome>: perfil do .exe de desenvolvimento gravado com -profiler-log-file C:/pvperf/perfil.raw (últimos 1500 quadros)
    bool arquivo = ARG.StartsWith("arquivo_");
    if (arquivo) ProfilerDriver.LoadProfile("C:/pvperf/perfil_" + ARG.Substring(8) + ".raw", false);
    string nomeArq = ARG.StartsWith("ler_") ? ARG.Substring(4) : arquivo ? "exe_" + ARG.Substring(8) : ARG;
    int ini = ProfilerDriver.firstFrameIndex, fim = ProfilerDriver.lastFrameIndex; if (fim < 0) return "sem quadros";
    ini = Mathf.Max(ini, fim - (arquivo ? 1499 : 299));
    var self = new Dictionary<string, double>(); var total = new Dictionary<string, double>(); var calls = new Dictionary<string, double>();
    var maxi = new Dictionary<string, double>(); var fr = new Dictionary<string, double>();
    int n = 0; double quadro = 0; var tempos = new List<double>();
    for (int f = ini; f <= fim; f++) {
      using (var v = ProfilerDriver.GetHierarchyFrameDataView(f, 0, HierarchyFrameDataView.ViewModes.MergeSamplesWithTheSameName, HierarchyFrameDataView.columnSelfTime, false)) {
        if (v == null || !v.valid) continue; n++; quadro += v.frameTimeMs; tempos.Add(v.frameTimeMs);
        var pilha = new Stack<(int id, int prof, string dono)>(); pilha.Push((v.GetRootItemID(), 0, "(motor)")); var filhos = new List<int>();
        while (pilha.Count > 0) {
          var (id, prof, dono) = pilha.Pop(); var nome = v.GetItemName(id);
          if (ALVOS.Contains(nome)) { var kq = dono + "  ->  " + nome; quem.TryGetValue(kq, out var q0); quem[kq] = q0 + v.GetItemColumnDataAsDouble(id, HierarchyFrameDataView.columnTotalTime); quemN.TryGetValue(kq, out var q1); quemN[kq] = q1 + v.GetItemColumnDataAsDouble(id, HierarchyFrameDataView.columnCalls); }
          string novoDono = (nome.Contains("Assembly-CSharp") || nome.StartsWith("PV.") || nome.Contains("NVBoids")) ? nome : dono;
          if (prof > 0) {
            double sv = v.GetItemColumnDataAsDouble(id, HierarchyFrameDataView.columnSelfTime);
            self.TryGetValue(nome, out var s); self[nome] = s + sv; fr.TryGetValue(nome, out var fv); fr[nome] = fv + sv;
            calls.TryGetValue(nome, out var c); calls[nome] = c + v.GetItemColumnDataAsDouble(id, HierarchyFrameDataView.columnCalls);
            if (prof <= 7) { total.TryGetValue(nome, out var t); total[nome] = t + v.GetItemColumnDataAsDouble(id, HierarchyFrameDataView.columnTotalTime); } }
          filhos.Clear(); v.GetItemChildren(id, filhos); foreach (var ch in filhos) pilha.Push((ch, prof + 1, novoDono)); }
        foreach (var kv in fr) { maxi.TryGetValue(kv.Key, out var mv); if (kv.Value > mv) maxi[kv.Key] = kv.Value; } fr.Clear(); } }
    if (n == 0) return "sem dados";
    tempos.Sort();
    double T(string k) => total.TryGetValue(k, out var x) ? x / n : 0;
    var sb = new StringBuilder();
    sb.AppendLine($"perfil {nomeArq} — {System.DateTime.Now:dd/MM HH:mm:ss}, {n} quadros, quadro médio {quadro / n:F1} ms, p50 {tempos[n / 2]:F1}, p95 {tempos[(int)(n * 0.95)]:F1}; tela {Screen.width}x{Screen.height}; qualidade {QualitySettings.names[QualitySettings.GetQualityLevel()]}; jogador {(PipaVerse.Jogador.Atual != null ? PipaVerse.Jogador.Atual.transform.position.ToString("F0") : "-")}");
    sb.AppendLine("--- RESUMO (TOTAL ms/quadro, editor; o editor infla o render e o GetComponent)");
    foreach (var k in new[] { "PlayerLoop", "Update.ScriptRunBehaviourUpdate", "PreLateUpdate.ScriptRunBehaviourLateUpdate", "FixedUpdate.ScriptRunBehaviourFixedUpdate",
        "FixedUpdate.PhysicsFixedUpdate", "Physics.Simulate", "PreLateUpdate.DirectorUpdateAnimationBegin", "PreLateUpdate.DirectorUpdateAnimationEnd",
        "PostLateUpdate.UpdateAllSkinnedMeshes", "PostLateUpdate.UpdateAllRenderers", "PostLateUpdate.FinishFrameRendering", "Inl_UniversalRenderTotal",
        "PostLateUpdate.PlayerUpdateCanvases", "PostLateUpdate.PlayerEmitCanvasGeometry", "Update.ScriptRunDelayedDynamicFrameRate", "PreUpdate.AIUpdate",
        "EarlyUpdate.UpdateTextureStreamingManager", "GC.Collect", "GC.Alloc", "Gfx.WaitForPresentOnGfxThread", "Gfx.WaitForRenderThread", "PostLateUpdate.UpdateAudio",
        "PreLateUpdate.ParticleSystemBeginUpdateAll", "PostLateUpdate.ParticleSystemEndUpdateAll", "PreUpdate.PhysicsUpdate", "FixedUpdate.DirectorFixedUpdate" })
      sb.AppendLine($"{T(k),8:F2}  {k}");
    // scripts por classe: soma do próprio de "X.Update()" etc. com filhos — usa o TOTAL dos marcadores de script
    var porClasse = new Dictionary<string, double>();
    foreach (var kv in total) { var nm = kv.Key; int p = nm.IndexOf("()"); if (p < 0) continue; if (nm.Contains("Coroutine")) { } var cls = nm.Substring(0, p); porClasse.TryGetValue(cls, out var a); porClasse[cls] = a + kv.Value; }
    sb.AppendLine("--- SCRIPTS (TOTAL ms/quadro | chamadas/quadro)");
    foreach (var kv in porClasse.OrderByDescending(x => x.Value).Take(60)) { calls.TryGetValue(kv.Key + "()", out var cc); sb.AppendLine($"{kv.Value / n,8:F3}  {kv.Key}"); }
    sb.AppendLine("--- QUEM CHAMA (ms/quadro | chamadas/quadro)");
    foreach (var x in quem.OrderByDescending(x => x.Value).Take(60)) sb.AppendLine($"{x.Value / n,7:F3}  {quemN[x.Key] / n,8:F1}x  {x.Key}");
    sb.AppendLine("--- TEMPO PRÓPRIO (ms/quadro | pico | chamadas/quadro)");
    foreach (var x in self.OrderByDescending(x => x.Value).Take(140)) sb.AppendLine($"{x.Value / n,7:F3}  pico {(maxi.TryGetValue(x.Key, out var mx) ? mx : 0),7:F1}  {calls[x.Key] / n,8:F1}x  {x.Key}");
    sb.AppendLine("--- TOTAL dos blocos (ms/quadro)");
    foreach (var x in total.OrderByDescending(x => x.Value).Take(160)) sb.AppendLine($"{x.Value / n,7:F3}  {calls[x.Key] / n,8:F1}x  {x.Key}");
    System.IO.Directory.CreateDirectory(SAIDA);
    System.IO.File.WriteAllText(SAIDA + "perfil_" + nomeArq + ".txt", sb.ToString());
    return sb.ToString().Split('\n')[0];
  }
}
