using UnityEngine; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal; using System.Linq;
public static class Script { public static string Run() {
  var rp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset; var q = QualitySettings.renderPipeline as UniversalRenderPipelineAsset; var a = q ?? rp;
  var sol = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Where(l => l.type == LightType.Directional).ToList();
  var s = $"asset {a.name}: dist {a.shadowDistance} cascatas {a.shadowCascadeCount} split2 {a.cascade2Split} split4 {a.cascade4Split} res {a.mainLightShadowmapResolution} depthBias {a.shadowDepthBias} normalBias {a.shadowNormalBias} soft {a.supportsSoftShadows} borda {a.cascadeBorder} | GRD {a.gpuResidentDrawerMode} oclusão {a.gpuResidentDrawerEnableOcclusionCullingInCameras} | ";
  foreach (var l in sol) s += $"luz {l.name} ativa {l.isActiveAndEnabled} sombras {l.shadows} força {l.shadowStrength} bias {l.shadowBias} nbias {l.shadowNormalBias} near {l.shadowNearPlane} rot {l.transform.eulerAngles} ; ";
  var cam = Camera.main; if (cam) { var d = cam.GetUniversalAdditionalCameraData(); s += $"| câmera near {cam.nearClipPlane} far {cam.farClipPlane} AA {d.antialiasing} TAA? {d.antialiasing == AntialiasingMode.TemporalAntiAliasing}"; }
  return s; } }
