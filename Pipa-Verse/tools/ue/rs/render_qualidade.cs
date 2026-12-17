// [07/10/2026] Serrilhado e sombras (Eduardo: "malha mostrando serrilhado ... realismo máximo"): TAA (suaviza bordas, fios,
// grades e folhas que cintilam; SMAA só pega borda parada), sombras até 150 m com 4 cascatas e mapa 4096, mipmap streaming.
using UnityEngine; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal; using UnityEditor;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  var rp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset; var antes = $"MSAA={rp.msaaSampleCount} sombra={rp.shadowDistance}/{rp.shadowCascadeCount}/{rp.mainLightShadowmapResolution}";
  rp.msaaSampleCount = 1; rp.shadowDistance = 150f; rp.shadowCascadeCount = 4; rp.mainLightShadowmapResolution = 4096;
  EditorUtility.SetDirty(rp);
  QualitySettings.streamingMipmapsActive = true; QualitySettings.streamingMipmapsMemoryBudget = 2048; QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
  var cam = Camera.main; var d = cam.GetComponent<UniversalAdditionalCameraData>();
  d.antialiasing = AntialiasingMode.TemporalAntiAliasing; d.antialiasingQuality = AntialiasingQuality.High;
  var ta = d.taaSettings; ta.quality = TemporalAAQuality.VeryHigh; ta.contrastAdaptiveSharpening = 0.35f; d.taaSettings = ta;
  EditorUtility.SetDirty(d); UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(cam.gameObject.scene);
  // texturas: streaming de mip em todas as texturas do projeto que ainda não têm
  int n = 0; foreach (var g in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/PipaVerse" })) { var p = AssetDatabase.GUIDToAssetPath(g); var imp = AssetImporter.GetAtPath(p) as TextureImporter;
    if (imp && imp.mipmapEnabled && !imp.streamingMipmaps) { imp.streamingMipmaps = true; imp.anisoLevel = Mathf.Max(imp.anisoLevel, 8); imp.SaveAndReimport(); n++; } }
  AssetDatabase.SaveAssets();
  return $"antes {antes}; agora TAA alto + sombras 150 m/4 cascatas/4096; texturas com streaming de mip: {n}";
} }
