using UnityEngine; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal; using System.Linq;
public static class Script { public static string Run() {
  var rp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset; var s = $"URP {rp?.name} MSAA={rp?.msaaSampleCount} scale={rp?.renderScale} hdr={rp?.supportsHDR} shadowDist={rp?.shadowDistance} cascades={rp?.shadowCascadeCount} shadowRes={rp?.mainLightShadowmapResolution} softShadow={rp?.supportsSoftShadows}; ";
  s += $"quality={QualitySettings.names[QualitySettings.GetQualityLevel()]} aniso={QualitySettings.anisotropicFiltering} lodBias={QualitySettings.lodBias} mipStreaming={QualitySettings.streamingMipmapsActive} texLimit={QualitySettings.globalTextureMipmapLimit}; ";
  foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None)) { var d = c.GetComponent<UniversalAdditionalCameraData>(); s += $"cam {c.name}: AA={d?.antialiasing} q={d?.antialiasingQuality} post={d?.renderPostProcessing} far={c.farClipPlane} near={c.nearClipPlane}; "; }
  return s;
} }
