// T31 (22/11/2026): fotos dos postes no Play (cópia adaptada do t16_medir). ARG = "<rotulo>;<tomadas>", tomadas separadas por '|',
// cada uma "nome,px,pz,tx,tz,altAlvo,dist" — teleporta o jogador para (px,pz), câmera do jogo olhando (tx, chão+altAlvo, tz); dist > 0 =
// câmera atrás do jogador a dist m (como o Eduardo joga), 0 = 1ª pessoa. Hora 12. Espera os setores (Fixar 120 m, 30 s). Sem câmera extra.
// Foto: production/qa/evidence/pedidos_2026-11-22/t31_postes/<nome>_<rotulo>.png ; andamento em tools/pedidos_2026-11-22/t31_postes/andamento_t31_fotos.txt
using UnityEngine; using System.Collections; using System.Reflection;
public static class Script {
  const BindingFlags T = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (j == null) return "sem Jogo";
    var jog = PipaVerse.Jogador.Atual; if (jog == null) return "sem jogador";
    var ci = System.Globalization.CultureInfo.InvariantCulture;
    var partes = "alta;p40_5m,275,-84,270.76,-79.48,4,4|p40_30m,295,-100,270.76,-79.48,4,6|p40_60m,320,-117,270.76,-79.48,5,6|p41_5m,467,-84,471.24,-79.48,4,4|p41_30m,447,-100,471.24,-79.48,4,6|p40_5m_grdoff,275,-84,270.76,-79.48,4,4,grdoff|p41_30m_grdoff,447,-100,471.24,-79.48,4,6,grdoff".Split(';'); string rotulo = partes[0]; var tomadas = partes[1].Split('|');
    string dir = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-22/t31_postes/"; System.IO.Directory.CreateDirectory(dir);
    string and = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-22/t31_postes/andamento_t31_fotos.txt";
    var mi = typeof(PipaVerse.Jogo).GetMethod("ConferirOlhar", T);
    System.IO.File.WriteAllText(and, "inicio " + System.DateTime.Now + "\n");
    void FecharMenu() {
      var mn = typeof(PipaVerse.Jogo).GetField("menu", T)?.GetValue(j) as PipaVerse.Demo.MenuInicial;
      if (mn != null && mn.Aberto) (typeof(PipaVerse.Demo.MenuInicial).GetField("aoVoltar", T)?.GetValue(mn) as System.Action)?.Invoke(); }
    float Chao(float x, float z) {
      float best = float.NaN;
      foreach (var hh in Physics.RaycastAll(new Vector3(x, 400f, z), Vector3.down, 800f, ~0, QueryTriggerInteraction.Ignore)) {
        var tr = hh.collider.transform; if (tr.parent != null && tr.parent.name.StartsWith("FlorestaColisores")) continue;
        if (hh.collider.attachedRigidbody != null && !hh.collider.attachedRigidbody.isKinematic) continue;
        if (hh.collider.bounds.size.y > 1.5f && Mathf.Max(hh.collider.bounds.size.x, hh.collider.bounds.size.z) < 1.6f) continue;   // não pousa em cima de poste
        if (float.IsNaN(best) || hh.point.y > best) best = hh.point.y; }
      return float.IsNaN(best) ? 0f : best; }
    void EsconderCartao() {
      var hud = Object.FindFirstObjectByType<PipaVerse.UI.HudUI>();
      var st = hud != null ? typeof(PipaVerse.UI.HudUI).GetField("start", T)?.GetValue(hud) as Component : null;
      if (st != null) st.gameObject.SetActive(false); }
    IEnumerator R() {
      var dono = new object();
      foreach (var tom in tomadas) {
        var a = tom.Split(','); string nome = a[0]; float F(int i) => float.Parse(a[i], ci); float dist = a.Length > 6 ? F(6) : 0f; string vari = a.Length > 7 ? a[7] : "";
        var urp = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset;
        var grd0 = urp != null ? urp.gpuResidentDrawerMode : default; float smc0 = urp != null ? urp.smallMeshScreenPercentage : 0f;
        if (urp != null && vari == "grdoff") urp.gpuResidentDrawerMode = UnityEngine.Rendering.GPUResidentDrawerMode.Disabled;
        if (urp != null && vari == "smc0") urp.smallMeshScreenPercentage = 0f;
        var pe = new Vector3(F(1), 0, F(2));
        jog.Teleportar(new Vector3(F(1), Chao(F(1), F(2)) + 0.05f, F(2)));
        var alvo = new Vector3(F(3), Chao(F(1), F(2)) + F(5), F(4));
        PipaVerse.CicloDiaNoite.DefinirHora(12f);
        for (float t = 0; t < 30f; t += Time.unscaledDeltaTime) { PipaVerse.Mundo.StreamingSetores.Fixar(dono, pe, 120f, 2f); FecharMenu(); mi.Invoke(j, new object[] { alvo, false, dist }); yield return null; }
        jog.Teleportar(new Vector3(F(1), Chao(F(1), F(2)) + 0.05f, F(2)));
        alvo = new Vector3(F(3), Chao(F(1), F(2)) + F(5), F(4));
        PipaVerse.CicloDiaNoite.DefinirHora(12f);
        for (float t = 0; t < 4f; t += Time.unscaledDeltaTime) { PipaVerse.Mundo.StreamingSetores.Fixar(dono, pe, 120f, 2f); FecharMenu(); mi.Invoke(j, new object[] { alvo, false, dist }); yield return null; }
        EsconderCartao();
        yield return new WaitForEndOfFrame(); var tx = ScreenCapture.CaptureScreenshotAsTexture();
        System.IO.File.WriteAllBytes(dir + nome + "_" + rotulo + ".png", tx.EncodeToPNG()); Object.Destroy(tx);
        var cam = Camera.main; var cp = cam != null ? cam.transform.position : Vector3.zero;
        if (urp != null) { urp.gpuResidentDrawerMode = grd0; urp.smallMeshScreenPercentage = smc0; }
        System.IO.File.AppendAllText(and, $"{nome}_{rotulo} ok grd={grd0} smc={smc0} vari={vari} cam=({cp.x:F1},{cp.y:F1},{cp.z:F1}) alvo=({alvo.x:F1},{alvo.y:F1},{alvo.z:F1})\n");
      }
      typeof(PipaVerse.Jogo).GetMethod("ConferirFim", T)?.Invoke(j, null);
      System.IO.File.AppendAllText(and, "fim\n");
    }
    j.StartCoroutine(R()); return $"indo {tomadas.Length} tomadas";
  }
}
