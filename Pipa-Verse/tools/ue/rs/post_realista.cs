// [07/10/2026] Pós-processamento realista: o Volume global estava VAZIO (sem tonemapping/cor). ACES, contraste e saturação
// moderados, bloom suave, vinheta leve, balanço de branco levemente quente; SSAO mais forte (contato nas quinas e no chão).
using UnityEngine; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal; using UnityEditor; using System.Linq; using System.Reflection;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  var v = Object.FindObjectsByType<Volume>(FindObjectsInactive.Include, FindObjectsSortMode.None).First(x => x.name == "PosProcessamento");
  var p = v.sharedProfile; var log = "perfil " + AssetDatabase.GetAssetPath(p) + "; ";
  T Pega<T>() where T : VolumeComponent { if (!p.TryGet<T>(out var c)) { c = p.Add<T>(true); AssetDatabase.AddObjectToAsset(c, p); } c.active = true; return c; }
  var tm = Pega<Tonemapping>(); tm.mode.Override(TonemappingMode.ACES);
  var ca = Pega<ColorAdjustments>(); ca.postExposure.Override(0.15f); ca.contrast.Override(12f); ca.saturation.Override(-6f);
  var bl = Pega<Bloom>(); bl.intensity.Override(0.25f); bl.threshold.Override(1.1f); bl.scatter.Override(0.6f);
  var vg = Pega<Vignette>(); vg.intensity.Override(0.18f); vg.smoothness.Override(0.45f);
  var wb = Pega<WhiteBalance>(); wb.temperature.Override(6f);
  var sm = Pega<ShadowsMidtonesHighlights>(); sm.shadows.Override(new Vector4(0.97f, 0.98f, 1.02f, -0.03f));
  EditorUtility.SetDirty(p);
  // SSAO
  var rp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
  var lista = (ScriptableRendererData[])typeof(UniversalRenderPipelineAsset).GetField("m_RendererDataList", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(rp);
  foreach (var rd in lista) foreach (var f in rd.rendererFeatures) if (f && f.GetType().Name == "ScreenSpaceAmbientOcclusion") {
    var campo = f.GetType().GetField("m_Settings", BindingFlags.NonPublic | BindingFlags.Instance); var st = campo.GetValue(f);
    void Set(string n, object val) { var fi = st.GetType().GetField(n, BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance); if (fi != null) { fi.SetValue(st, val); log += n + "=" + val + " "; } }
    Set("Intensity", 1.6f); Set("Radius", 0.6f); Set("DirectLightingStrength", 0.35f);
    campo.SetValue(f, st); EditorUtility.SetDirty(f); EditorUtility.SetDirty(rd);
  }
  AssetDatabase.SaveAssets(); UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(v.gameObject.scene);
  return log + "pós: ACES, cor, bloom, vinheta, balanço";
} }
