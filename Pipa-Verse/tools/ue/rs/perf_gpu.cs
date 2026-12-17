using UnityEngine; using Unity.Profiling; using System.Collections.Generic; using System.Linq;
public static class Script {
  static List<(string n, ProfilerRecorder r)> recs;
  public static string Run() {
    if (!Application.isPlaying) return "não está em Play";
    recs = System.AppDomain.CurrentDomain.GetData("perf_recs2") as List<(string n, ProfilerRecorder r)>;
    if (recs == null) {
      recs = new List<(string, ProfilerRecorder)>();
      foreach (var (cat, n) in new[] { (ProfilerCategory.Internal, "Main Thread"), (ProfilerCategory.Render, "Gfx.WaitForPresentOnGfxThread"), (ProfilerCategory.Render, "Gfx.PresentFrame"), (ProfilerCategory.Render, "GPU Frame Time"), (ProfilerCategory.Render, "CPU Render Thread Frame Time"), (ProfilerCategory.Internal, "CPU Main Thread Frame Time"), (ProfilerCategory.Render, "Gfx.WaitForRenderThread"), (ProfilerCategory.Render, "RenderLoop.ScheduleDraw"), (ProfilerCategory.Render, "Shadows.Draw"), (ProfilerCategory.Render, "MainLightShadow"), (ProfilerCategory.Render, "SSAO"), (ProfilerCategory.Render, "DrawOpaqueObjects"), (ProfilerCategory.Render, "UberPostProcess"),
          (ProfilerCategory.Scripts, "Update.ScriptRunBehaviourUpdate"), (ProfilerCategory.Scripts, "PreLateUpdate.ScriptRunBehaviourLateUpdate"), (ProfilerCategory.Scripts, "FixedUpdate.ScriptRunBehaviourFixedUpdate"),
          (ProfilerCategory.Render, "PostLateUpdate.FinishFrameRendering"), (ProfilerCategory.Render, "Inl_RenderCameraStack"), (ProfilerCategory.Ai, "AI.Navigation"), (ProfilerCategory.Animation, "PreLateUpdate.DirectorUpdateAnimationEnd"),
          (ProfilerCategory.Internal, "EditorLoop"), (ProfilerCategory.Memory, "GC.Collect") })
        recs.Add((n, ProfilerRecorder.StartNew(cat, n, 60)));
      System.AppDomain.CurrentDomain.SetData("perf_recs2", recs); return "gravando; rode de novo em alguns segundos";
    }
    string s = "";
    foreach (var (n, r) in recs) { if (r.Count == 0) { s += n + "=-; "; continue; } double t = 0; var amostras = new List<ProfilerRecorderSample>(r.Capacity); r.CopyTo(amostras); foreach (var a in amostras) t += a.Value; s += $"{n}={t / amostras.Count / 1e6:F1}ms; "; }
    return s;
  }
}
