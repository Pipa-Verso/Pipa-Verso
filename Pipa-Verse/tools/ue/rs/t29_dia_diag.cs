// 29/10/2026 (diagnóstico "meio-dia escuro e sem sombra de sol", só LEITURA no Play): sol, ambiente, exposição, modo do CicloDiaNoite.
using UnityEngine; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal; using System.Reflection; using System.Linq;
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;
  public static string Run() {
    var ci = PipaVerse.CicloDiaNoite.Instancia; if (ci == null) return "sem CicloDiaNoite";
    var t = typeof(PipaVerse.CicloDiaNoite); string s = $"play={Application.isPlaying} hora={PipaVerse.CicloDiaNoite.Hora:F2} Noite={PipaVerse.CicloDiaNoite.Noite:F2} ciEnabled={ci.enabled}";
    var pm = t.GetProperty("Modo", F); if (pm != null) s += $" Modo={pm.GetValue(null)}";
    foreach (var n in new[] { "horaForcada", "horaTrocaDe", "solForca0", "posExpo0", "temperatura0", "ceuExpo0" }) { var f = t.GetField(n, F); if (f != null) s += $" {n}={f.GetValue(ci)}"; }
    s += $" PlayerPrefs diaNoite={(PlayerPrefs.HasKey("pipaverse.diaNoite") ? PlayerPrefs.GetInt("pipaverse.diaNoite").ToString() : "(não tem)")}";
    var sol = RenderSettings.sun;
    s += sol == null ? " | SEM RenderSettings.sun" : $" | sol '{sol.name}' ativo={sol.isActiveAndEnabled} força={sol.intensity:F3} cor={sol.color} rot={sol.transform.eulerAngles:F1} sombras={sol.shadows} força_sombra={sol.shadowStrength:F2} cullingMask={sol.cullingMask}";
    var dirs = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Where(l => l.type == LightType.Directional).Select(l => $"{l.name}(on={l.isActiveAndEnabled},I={l.intensity:F2},sh={l.shadows})");
    s += " | direcionais: " + string.Join(", ", dirs);
    s += $" | ambiente modo={RenderSettings.ambientMode} céu={RenderSettings.ambientSkyColor} força={RenderSettings.ambientIntensity:F2} reflexo={RenderSettings.reflectionIntensity:F2} névoa={RenderSettings.fog}/{RenderSettings.fogColor}";
    var ajuste = t.GetField("ajuste", F)?.GetValue(ci) as ColorAdjustments; if (ajuste != null) s += $" | postExposure={ajuste.postExposure.value:F2}";
    var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
    if (urp != null) s += $" | URP '{urp.name}' shadowDistance={urp.shadowDistance} mainLightShadows={urp.supportsMainLightShadows} cascatas={urp.shadowCascadeCount} sombraAdicional={urp.supportsAdditionalLightShadows}";
    s += $" | QualitySettings nível={QualitySettings.names[QualitySettings.GetQualityLevel()]} shadows={QualitySettings.shadows}";
    var cam = Camera.main; if (cam != null) s += $" | câmera {cam.transform.position:F0} far={cam.farClipPlane}";
    var luzes = t.GetField("luzes", F)?.GetValue(ci) as System.Collections.Generic.List<Light>; if (luzes != null) s += $" | luzes de poste acesas={luzes.Count(l => l.enabled)} com sombra={luzes.Count(l => l.enabled && l.shadows != LightShadows.None)}";
    return s;
  }
}
