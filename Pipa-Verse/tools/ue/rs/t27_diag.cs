// t27 (12/11/2026, "de noite tá bugado"): lê o estado da luz/pós/reflexo e os materiais visíveis perto da câmera (não altera nada)
using UnityEngine; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script {
  public static string Run() {
    var sb = new StringBuilder();
    sb.Append($"hora={PipaVerse.CicloDiaNoite.Hora:F2} noite={PipaVerse.CicloDiaNoite.Noite:F2}\n");
    var s = RenderSettings.sun;
    if (s) sb.Append($"sol int={s.intensity:F3} cor={s.color} rot={s.transform.eulerAngles} sombraForca={s.shadowStrength:F2} bias={s.shadowBias:F2}/{s.shadowNormalBias:F2} shadows={s.shadows}\n");
    sb.Append($"amb modo={RenderSettings.ambientMode} ceu={RenderSettings.ambientSkyColor} meio={RenderSettings.ambientEquatorColor} chao={RenderSettings.ambientGroundColor} int={RenderSettings.ambientIntensity}\n");
    var sh = RenderSettings.ambientProbe; sb.Append($"sonda L0 r={sh[0,0]:F3} g={sh[1,0]:F3} b={sh[2,0]:F3}\n");
    sb.Append($"reflexo modo={RenderSettings.defaultReflectionMode} int={RenderSettings.reflectionIntensity:F3} bounces={RenderSettings.reflectionBounces} custom={RenderSettings.customReflectionTexture}\n");
    sb.Append($"nevoa {RenderSettings.fog} {RenderSettings.fogMode} cor={RenderSettings.fogColor} {RenderSettings.fogStartDistance:F0}-{RenderSettings.fogEndDistance:F0}\n");
    sb.Append($"ceu {RenderSettings.skybox?.name} shader={RenderSettings.skybox?.shader.name} expo={(RenderSettings.skybox && RenderSettings.skybox.HasProperty("_Exposure") ? RenderSettings.skybox.GetFloat("_Exposure") : -1):F3}\n");
    foreach (var v in Object.FindObjectsByType<Volume>(FindObjectsSortMode.None)) {
      if (!v.isActiveAndEnabled) continue; var p = v.HasInstantiatedProfile() ? v.profile : v.sharedProfile; if (p == null) continue;
      sb.Append($"volume {v.name} global={v.isGlobal} peso={v.weight} prio={v.priority}: ");
      foreach (var c in p.components) { if (!c.active) continue; sb.Append(c.GetType().Name);
        if (c is ColorAdjustments ca) sb.Append($"(expo={ca.postExposure.value:F2} sat={ca.saturation.value:F0} con={ca.contrast.value:F0} filtro={ca.colorFilter.value})");
        if (c is WhiteBalance wb) sb.Append($"(temp={wb.temperature.value:F0} tint={wb.tint.value:F0})");
        if (c is Bloom bl) sb.Append($"(lim={bl.threshold.value:F2} int={bl.intensity.value:F2})");
        if (c is Tonemapping tm) sb.Append($"({tm.mode.value})");
        if (c is ShadowsMidtonesHighlights smh) sb.Append($"(s={smh.shadows.value} m={smh.midtones.value} h={smh.highlights.value})");
        sb.Append(' '); }
      sb.Append('\n'); }
    var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
    if (urp) sb.Append($"urp {urp.name} sombraDist={urp.shadowDistance} cascatas={urp.shadowCascadeCount} bias={urp.shadowDepthBias}/{urp.shadowNormalBias} msaa={urp.msaaSampleCount} hdr={urp.supportsHDR} escala={urp.renderScale} q={QualitySettings.GetQualityLevel()}\n");
    var cam = Camera.main;
    if (cam) {
      sb.Append($"cam {cam.transform.position} fw={cam.transform.forward} far={cam.farClipPlane} hdr={cam.allowHDR}\n");
      var ad = cam.GetUniversalAdditionalCameraData(); sb.Append($"camdata post={ad.renderPostProcessing} aa={ad.antialiasing} renderer={ad.scriptableRenderer?.GetType().Name}\n");
      foreach (var rp in Object.FindObjectsByType<ReflectionProbe>(FindObjectsSortMode.None)) sb.Append($"sondaRef {rp.name} modo={rp.mode} int={rp.intensity:F2} d={Vector3.Distance(rp.transform.position, cam.transform.position):F0} tam={rp.size}\n");
      // materiais visíveis até 250 m na frente da câmera
      var planos = GeometryUtility.CalculateFrustumPlanes(cam);
      var conta = new Dictionary<string, (int n, string info)>();
      int nr = 0;
      foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) {
        if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
        if (Vector3.Distance(r.bounds.center, cam.transform.position) > 250f || !GeometryUtility.TestPlanesAABB(planos, r.bounds)) continue;
        nr++;
        foreach (var m in r.sharedMaterials) { if (m == null) continue;
          string k = m.name; if (conta.TryGetValue(k, out var x)) { conta[k] = (x.n + 1, x.info); continue; }
          float sm = m.HasProperty("_Smoothness") ? m.GetFloat("_Smoothness") : -1, me = m.HasProperty("_Metallic") ? m.GetFloat("_Metallic") : -1;
          string inf = $"{m.shader.name} sm={sm:F2} met={me:F2} metTex={(m.HasProperty("_MetallicGlossMap") && m.GetTexture("_MetallicGlossMap") != null)} spec={(m.HasProperty("_SpecularHighlights") ? m.GetFloat("_SpecularHighlights") : -1)} env={(m.HasProperty("_EnvironmentReflections") ? m.GetFloat("_EnvironmentReflections") : -1)} emis={(m.IsKeywordEnabled("_EMISSION"))} {(m.HasProperty("_EmissionColor") ? m.GetColor("_EmissionColor").ToString() : "")} srcAlpha={(m.HasProperty("_SmoothnessTextureChannel") ? m.GetFloat("_SmoothnessTextureChannel") : -1)} kw=[{string.Join(",", m.shaderKeywords)}]";
          conta[k] = (1, inf); } }
      sb.Append($"renderers visíveis {nr}, materiais {conta.Count}\n");
      foreach (var kv in conta.OrderByDescending(k => k.Value.n).Take(60)) sb.Append($"  {kv.Value.n}x {kv.Key}: {kv.Value.info}\n");
    }
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t27_noite/diag_" + System.DateTime.Now.ToString("HHmmss") + ".txt", sb.ToString());
    return sb.ToString().Substring(0, Mathf.Min(1500, sb.Length));
  }
}
