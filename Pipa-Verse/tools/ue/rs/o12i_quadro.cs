// o12i (cópia do medir_quadro.cs do agente J + triângulos/vértices): 120 quadros na posição atual — desenhos/batches/setpass, ms da thread principal e da render thread (FrameTiming)
// e o tempo nos marcadores de desenho (SRP batcher x GPU Resident Drawer). Roda em Play: guarda um componente que mede e grava no log.
using UnityEngine; using Unity.Profiling; using UnityEngine.Profiling;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "ERRO: fora do Play";
  var go = new GameObject("_MedirQuadroO12I"); go.hideFlags = HideFlags.HideAndDontSave; go.AddComponent<MedirQuadroO12I>(); return "medindo 120 quadros → Editor.log [MedirQuadroO12I]";
} }
public class MedirQuadroO12I : MonoBehaviour {
  ProfilerRecorder dr, ba, sp, tr, vx; Recorder srp, grd, sched, cull, shad; FrameTiming[] ft = new FrameTiming[1];
  int n; double sTr, sVx, sDr, sBa, sSp, sMain, sRend, sGpu, sSrp, sGrd, sSched, sCull, sShad; int nt;
  void Start() { dr = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count"); ba = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count"); sp = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count"); tr = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count"); vx = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Vertices Count");
    srp = Rec("RenderLoop.DrawSRPBatcher"); grd = Rec("GPUResidentDrawer"); sched = Rec("RenderLoop.ScheduleDraw"); cull = Rec("CullScriptable"); shad = Rec("Shadows.Draw"); }
  static Recorder Rec(string s) { var r = Recorder.Get(s); r.enabled = true; return r; }
  static double Ms(Recorder r) => r.isValid ? r.elapsedNanoseconds / 1e6 : 0;
  void Update() {
    if (n++ < 10) return;
    sDr += dr.LastValue; sTr += tr.LastValue; sVx += vx.LastValue; sBa += ba.LastValue; sSp += sp.LastValue; sSrp += Ms(srp); sGrd += Ms(grd); sSched += Ms(sched); sCull += Ms(cull); sShad += Ms(shad);
    FrameTimingManager.CaptureFrameTimings(); if (FrameTimingManager.GetLatestTimings(1, ft) > 0) { sMain += ft[0].cpuMainThreadFrameTime; sRend += ft[0].cpuRenderThreadFrameTime; sGpu += ft[0].gpuFrameTime; nt++; }
    if (n < 130) return; int k = n - 10;
    Debug.Log($"[MedirQuadroO12I] {k} quadros: triangulos {sTr / k:F0} vertices {sVx / k:F0} desenhos {sDr / k:F0} batches {sBa / k:F0} setpass {sSp / k:F0} | main {sMain / Mathf.Max(1, nt):F1} ms render {sRend / Mathf.Max(1, nt):F1} ms GPU {sGpu / Mathf.Max(1, nt):F1} ms | DrawSRPBatcher {sSrp / k:F2} GPUResidentDrawer {sGrd / k:F2} ScheduleDraw {sSched / k:F2} CullScriptable {sCull / k:F2} Shadows.Draw {sShad / k:F2} | lodBias {QualitySettings.lodBias}");
    dr.Dispose(); tr.Dispose(); vx.Dispose(); ba.Dispose(); sp.Dispose(); Destroy(gameObject);
  }
}
