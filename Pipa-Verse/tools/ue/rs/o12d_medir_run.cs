// 12/11/2026 o12d (Play, save de teste): ARG "px;pz;tx;tz;dist;hora;nome;perfil;forca;contraste"
// perfil: baixa | minimo | - (não mexe). forca/contraste: "-" = não mexe (senão força a sombra do sol / o contraste do pós a cada quadro).
// Teleporta o jogador para (px,pz), câmera do jogo olhando (tx,tz) a dist m, fixa a hora, espera 5 s, mede 3 s (UnityStats do
// editor: sombra, draw calls; tempo de quadro) e grava a foto da tela + medidas em tools/agentes_2026-11-12/o12d/fotos/<nome>.png/.txt.
// Sem câmera extra, sem RenderTexture. Só lê o que já existe (reflexão).
using UnityEngine; using UnityEditor; using System.Collections; using System.Reflection; using System.Linq;
using UnityEngine.Rendering; using UnityEngine.Rendering.Universal;
public static class Script {
  const BindingFlags T = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var a = "6;52;14;62;7;12;confirma_0p8;-;-;-;35".Split(';'); var ci = System.Globalization.CultureInfo.InvariantCulture; float F(int i) => float.Parse(a[i], ci);
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (j == null) return "sem Jogo";
    var jog = PipaVerse.Jogador.Atual; if (jog == null) return "sem jogador";
    string nome = a[6], perfil = a[7]; float forca = a[8] == "-" ? -1f : F(8), hora = F(5); bool mudaContr = a[9] != "-"; float contraste = mudaContr ? F(9) : 0f;
    string dir = "D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12d/fotos/"; System.IO.Directory.CreateDirectory(dir);
    // perfil
    var tOrc = typeof(PipaVerse.Mundo.OrcamentoVideo);
    if (perfil == "baixa" || perfil == "minimo") {
      tOrc.GetField("vram", T).SetValue(null, perfil == "minimo" ? 512 : -1);
      tOrc.GetField("ram", T).SetValue(null, perfil == "minimo" ? 4096 : -1);
      tOrc.GetField("emulaVram", T).SetValue(null, perfil == "minimo");
      typeof(PipaVerse.Jogo).GetMethod("Qualidade", T, null, new[] { typeof(int) }, null).Invoke(j, new object[] { 0 });
      if (perfil == "baixa") QualitySettings.globalTextureMipmapLimit = 0;   // o editor desta máquina estava em 0 antes do teste do mínimo
    }
    float y = 0; if (Physics.Raycast(new Vector3(F(0), 300f, F(1)), Vector3.down, out var h, 600f, ~0, QueryTriggerInteraction.Ignore)) y = h.point.y;
    jog.Teleportar(new Vector3(F(0), y + 0.05f, F(1)));
    float ty = 0; if (Physics.Raycast(new Vector3(F(2), 300f, F(3)), Vector3.down, out var h2, 600f, ~0, QueryTriggerInteraction.Ignore)) ty = h2.point.y;
    var mi = typeof(PipaVerse.Jogo).GetMethod("ConferirOlhar", T);
    var alvo = new Vector3(F(2), ty + 1.2f, F(3)); float dist = F(4);
    PipaVerse.CicloDiaNoite.DefinirHora(hora);
    var sol = RenderSettings.sun; if (sol == null) sol = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).FirstOrDefault(l => l.type == LightType.Directional);
    var vols = Object.FindObjectsByType<Volume>(FindObjectsSortMode.None);
    var contrOrig = new System.Collections.Generic.List<(ColorAdjustments c, float v, bool o)>();
    if (mudaContr) foreach (var v in vols) if (v.profile != null && v.profile.TryGet(out ColorAdjustments c)) { contrOrig.Add((c, c.contrast.value, c.contrast.overrideState)); c.contrast.Override(contraste); }
    float espera = a.Length > 10 ? F(10) : 5f;   // 13/11: com setores, esperar eles carregarem (até 35 s)
    void FecharMenu() {   // 13/11: o "Bem-vindo de volta" estragava fotos (O12B)
      var mn = typeof(PipaVerse.Jogo).GetField("menu", T)?.GetValue(j) as PipaVerse.Demo.MenuInicial;
      if (mn != null && mn.Aberto) (typeof(PipaVerse.Demo.MenuInicial).GetField("aoVoltar", T)?.GetValue(mn) as System.Action)?.Invoke(); }
    IEnumerator R() {
      for (float t = 0; t < espera; t += Time.unscaledDeltaTime) { FecharMenu(); mi.Invoke(j, new object[] { alvo, false, dist }); if (forca >= 0f && sol != null) sol.shadowStrength = forca; yield return null; }
      for (float t = 0; t < 0f; t += Time.unscaledDeltaTime) { mi.Invoke(j, new object[] { alvo, false, dist }); if (forca >= 0f && sol != null) sol.shadowStrength = forca; yield return null; }
      int n = 0; float soma = 0; var dts = new System.Collections.Generic.List<float>(); long sc = 0, bat = 0, dc = 0, sp = 0, tri = 0; float rt = 0;
      for (float t = 0; t < 3f; t += Time.unscaledDeltaTime) {
        mi.Invoke(j, new object[] { alvo, false, dist }); if (forca >= 0f && sol != null) sol.shadowStrength = forca;
        yield return null;
        n++; soma += Time.unscaledDeltaTime; dts.Add(Time.unscaledDeltaTime);
        sc += UnityStats.shadowCasters; bat += UnityStats.batches; dc += UnityStats.drawCalls; sp += UnityStats.setPassCalls; tri += UnityStats.triangles; rt += UnityStats.renderTime;
      }
      dts.Sort();
      var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
      var fSoft = typeof(UniversalRenderPipelineAsset).GetField("m_SoftShadowQuality", T);
      var luzes = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
      int luzSombra = luzes.Count(l => l.enabled && l.type != LightType.Directional && l.shadows != LightShadows.None);
      int luzAcesa = luzes.Count(l => l.enabled && l.type != LightType.Directional && l.intensity > 0f);
      var pMax = typeof(PipaVerse.CicloDiaNoite).GetProperty("SombrasPostesMax", T);
      var menu = typeof(PipaVerse.Jogo).GetField("menu", T)?.GetValue(j);
      object q = menu?.GetType().GetProperty("Qualidade", T)?.GetValue(menu);
      string Pj(string p) { var pr = typeof(PipaVerse.Jogo).GetProperty(p, T); return pr == null ? "n/a" : pr.GetValue(j).ToString(); }
      var mrs = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
      var cam = Camera.main; Vector3 cp = cam != null ? cam.transform.position : Vector3.zero; float sd = urp != null ? urp.shadowDistance : 0f;
      int on = 0, onPerto = 0, ativos = 0;
      foreach (var r in mrs) { if (!r.enabled) continue; ativos++; if (r.shadowCastingMode == ShadowCastingMode.On) { on++; if (r.bounds.SqrDistance(cp) < sd * sd) onPerto++; } }
      string txt = $"nome={nome} hora={PipaVerse.CicloDiaNoite.Hora:F2} perfil={perfil} qualidadeMenu={q} minimo={PipaVerse.Mundo.OrcamentoVideo.Minimo} forcaSombra={(forca >= 0f ? forca : (sol != null ? sol.shadowStrength : -1)):F2} contraste={(contrOrig.Count > 0 ? contraste.ToString() : "atual")}\n" +
        $"quadro: n={n} medio={soma / Mathf.Max(1, n) * 1000:F1} ms p95={(dts.Count > 0 ? dts[(int)(dts.Count * 0.95f)] * 1000 : 0):F1} ms renderTime(stats)={rt / Mathf.Max(1, n) * 1000:F1} ms\n" +
        $"UnityStats (média): shadowCasters={sc / Mathf.Max(1, n)} batches={bat / Mathf.Max(1, n)} drawCalls={dc / Mathf.Max(1, n)} setPass={sp / Mathf.Max(1, n)} tris={tri / Mathf.Max(1, n)}\n" +
        $"MeshRenderer ativos={ativos} castOn={on} castOn_dentro_da_dist_sombra({sd:F0} m)={onPerto}\n" +
        $"luzes (não sol): acesas={luzAcesa} comSombra={luzSombra} SombrasPostesMax={(pMax != null ? pMax.GetValue(null) : "n/a")}\n" +
        $"urp: sol {urp?.mainLightShadowmapResolution} px {urp?.shadowCascadeCount} casc {urp?.shadowDistance} m | atlas luzes {urp?.additionalLightsShadowmapResolution} | soft {fSoft?.GetValue(urp)} | HDR {urp?.supportsHDR} | GRD {urp?.gpuResidentDrawerMode} | render {urp?.renderScale:F2} | mipLimit {QualitySettings.globalTextureMipmapLimit}\n" +
        $"Jogo: tiradosPequenos={Pj("SombrasTiradasPequenos")} tiradosLod={Pj("SombrasTiradasLod")} cenasVarridas={Pj("SombrasCenasVarridas")}\n";
      if (forca >= 0f && sol != null) sol.shadowStrength = forca;   // o quadro da foto também (o CicloDiaNoite repõe no Update)
      FecharMenu();
      yield return new WaitForEndOfFrame(); var tx = ScreenCapture.CaptureScreenshotAsTexture();
      System.IO.File.WriteAllBytes(dir + nome + ".png", tx.EncodeToPNG()); Object.Destroy(tx);
      System.IO.File.WriteAllText(dir + nome + ".txt", txt);
      foreach (var c in contrOrig) { c.c.contrast.value = c.v; c.c.contrast.overrideState = c.o; }
      typeof(PipaVerse.Jogo).GetMethod("ConferirFim", T)?.Invoke(j, null);
    }
    j.StartCoroutine(R()); return $"indo {nome} chão y={y:F2} alvo y={ty:F2}";
  }
}
