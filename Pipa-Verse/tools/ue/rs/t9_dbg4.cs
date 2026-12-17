using UnityEngine; using UnityEngine.Rendering; using System.Linq;
public static class Script { public static string Run(){
  var rp = GraphicsSettings.currentRenderPipeline; var t = rp.GetType(); var s = "pipeline " + rp.name;
  foreach (var p in new[]{ "gpuResidentDrawerMode", "smallMeshScreenPercentage", "gpuResidentDrawerEnableOcclusionCullingInCameras" }) { var pi = t.GetProperty(p); if (pi != null) s += $" {p}={pi.GetValue(rp)}"; }
  return s; } }
