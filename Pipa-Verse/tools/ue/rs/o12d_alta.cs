// o12d (Play): volta ao perfil real desta máquina, aplica a Alta e confere que o asset/sombras voltam ao original; depois volta à Baixa
using UnityEngine; using System.Reflection; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal; using System.Linq;
public static class Script { public static string Run() {
  const BindingFlags T = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var tO = typeof(PipaVerse.Mundo.OrcamentoVideo);
  tO.GetField("vram", T).SetValue(null, -1); tO.GetField("ram", T).SetValue(null, -1); tO.GetField("emulaVram", T).SetValue(null, false);
  var q = typeof(PipaVerse.Jogo).GetMethod("Qualidade", T, null, new[] { typeof(int) }, null);
  var u = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset; var fs = typeof(UniversalRenderPipelineAsset).GetField("m_SoftShadowQuality", T);
  string E() => $"atlas {u.additionalLightsShadowmapResolution} soft {fs.GetValue(u)} HDR {u.supportsHDR} GRD {u.gpuResidentDrawerMode} postes {PipaVerse.CicloDiaNoite.SombrasPostesMax} castOn {Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Count(r => r.shadowCastingMode == ShadowCastingMode.On)} peq {typeof(PipaVerse.Jogo).GetProperty("SombrasTiradasPequenos").GetValue(j)} lod {typeof(PipaVerse.Jogo).GetProperty("SombrasTiradasLod").GetValue(j)}";
  q.Invoke(j, new object[] { 2 }); string a = "ALTA: " + E();
  q.Invoke(j, new object[] { 1 }); string m = " | MÉDIA (logo após, varredura em fatias): " + E();
  QualitySettings.globalTextureMipmapLimit = 0;
  return a + m;
} }
