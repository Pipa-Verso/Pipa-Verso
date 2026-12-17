// t27 (só TESTE em Play, nada gravado): congela CicloDiaNoite/ClimaHorario e aplica uma noite candidata para comparar.
// ARG: "volta" (religa os dois) ou "ambR;ambG;ambB;forcaAmb;reflexo;sondas;tempDelta;expoDelta;lua;ssao"
//   amb* = tinta da luz ambiente sobre o ambiente de dia; reflexo = fração do reflexo de dia; sondas = fração das ReflectionProbes;
//   tempDelta/expoDelta = soma sobre o dia; lua = força da luz direcional; ssao = 1/0 (liga/desliga a feature SSAO — volta no "volta")
using UnityEngine; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal; using System.Reflection; using System.Linq;
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  static object G(object o, string n) => o.GetType().GetField(n, F).GetValue(o);
  static ScriptableRendererFeature Ssao() {
    var urp = (UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;
    var lista = (ScriptableRendererData[])typeof(UniversalRenderPipelineAsset).GetField("m_RendererDataList", F).GetValue(urp);
    var ad = Camera.main.GetUniversalAdditionalCameraData(); int idx = (int)typeof(UniversalAdditionalCameraData).GetField("m_RendererIndex", F).GetValue(ad);
    if (idx < 0) idx = (int)typeof(UniversalRenderPipelineAsset).GetField("m_DefaultRendererIndex", F).GetValue(urp);
    return lista[idx].rendererFeatures.FirstOrDefault(f => f != null && f.GetType().Name.Contains("AmbientOcclusion"));
  }
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var ci = PipaVerse.CicloDiaNoite.Instancia; var cl = PipaVerse.GTA4.ClimaHorario.Instancia;
    var ss = Ssao();
    var arg = "@ARG@";
    if (arg == "volta") { ci.enabled = true; if (cl) cl.enabled = true; if (ss) ss.SetActive(true); foreach (var rp in Object.FindObjectsByType<ReflectionProbe>(FindObjectsSortMode.None)) rp.intensity = 1f; return "voltou; ssao=" + (ss ? ss.isActive.ToString() : "?"); }
    var a = arg.Split(';').Select(s => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
    ci.enabled = false; if (cl) cl.enabled = false;
    var k = new Color(a[0], a[1], a[2]) * a[3];
    RenderSettings.ambientSkyColor = (Color)G(ci, "ambCeu0") * k; RenderSettings.ambientEquatorColor = (Color)G(ci, "ambMeio0") * k; RenderSettings.ambientGroundColor = (Color)G(ci, "ambChao0") * k;
    var sh = (SphericalHarmonicsL2)G(ci, "sondaAmb0"); for (int c = 0; c < 9; c++) { sh[0, c] *= k.r; sh[1, c] *= k.g; sh[2, c] *= k.b; } RenderSettings.ambientProbe = sh;
    RenderSettings.reflectionIntensity = (float)G(ci, "reflexo0") * a[4];
    foreach (var rp in Object.FindObjectsByType<ReflectionProbe>(FindObjectsSortMode.None)) rp.intensity = a[5];
    var aj = (ColorAdjustments)G(ci, "ajuste"); if (aj != null) aj.postExposure.value = (float)G(ci, "posExpo0") + a[7];
    var wb = (WhiteBalance)G(ci, "balanco"); if (wb != null) wb.temperature.value = (float)G(ci, "temperatura0") + a[6];
    var sol = RenderSettings.sun; if (sol) { sol.intensity = a[8]; sol.color = new Color(0.62f, 0.72f, 1f); }
    if (ss) ss.SetActive(a[9] > 0.5f);
    return $"teste aplicado amb={k} refl={RenderSettings.reflectionIntensity:F3} ssao={(ss ? ss.isActive.ToString() : "?")}";
  }
}
