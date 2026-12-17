using UnityEngine; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal; using Unity.Profiling; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  var rp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset; var modo = System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/malha/unity/ab.txt").Trim();
  var rec = System.AppDomain.CurrentDomain.GetData("gpu_rec") is ProfilerRecorder r0 ? r0 : default;
  string s = "";
  if (rec.Valid && rec.Count > 0) { var a = new List<ProfilerRecorderSample>(rec.Capacity); rec.CopyTo(a); s = $"GPU antes {a.Average(x => x.Value) / 1e6:F1}ms; "; }
  else { rec = ProfilerRecorder.StartNew(ProfilerCategory.Render, "GPU Frame Time", 30); System.AppDomain.CurrentDomain.SetData("gpu_rec", rec); }
  var sv = SceneView.lastActiveSceneView;
  switch (modo) {
    case "sombra2048": rp.mainLightShadowmapResolution = 2048; break;
    case "cascata2": rp.shadowCascadeCount = 2; break;
    case "dist100": rp.shadowDistance = 100; break;
    case "scale08": rp.renderScale = 0.8f; break;
    case "scale1": rp.renderScale = 1f; break;
    case "semscene": if (sv) sv.Close(); break;
  }
  return s + "aplicado " + modo;
} }
