// 19/10/2026 (chuva 2c): EM PLAY (depois de rodas_entrar.cs). Fotos pela câmera do jogo (ScreenCapture) + números em
// tools/chuva/fotos4: noite com chuva perto de poste (com e sem as gotas acesas), tempestade à noite perto do jogador,
// marquise da Reelo Pipas na chuva (vista da rua e debaixo dela), parede de pipas (luz 1,0 agora × 1,3 antes, só em memória),
// e ms/quadro (limpo × chuva × tempestade, à noite no poste).
using System.Collections; using System.Reflection; using System.Text; using UnityEngine;
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  const string D = "D:/Pipa Verse/Pipa-Verse/tools/chuva/fotos4/";
  static object G(object o, string n) => o.GetType().GetField(n, F).GetValue(o);
  static object rig; static PipaVerse.Jogador jog; static StringBuilder rel;
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (jogo == null) return "sem Jogo";
    if (PipaVerse.GTA4.ChuvaClima.Instancia == null) return "sem ChuvaClima";
    System.IO.Directory.CreateDirectory(D); foreach (var f in System.IO.Directory.GetFiles(D)) System.IO.File.Delete(f);
    jogo.StartCoroutine(Rot(jogo)); return "fotos começaram (~3 min)";
  }
  static void Cam(float yaw, float pitch, float dist) { var t = rig.GetType(); t.GetField("yaw").SetValue(rig, yaw); t.GetField("pitch").SetValue(rig, pitch); t.GetField("distancia").SetValue(rig, dist); }
  static IEnumerator Segurar(float s, float yaw, float pitch, float dist) { for (float t = 0; t < s; t += Time.unscaledDeltaTime) { Cam(yaw, pitch, dist); yield return null; } }
  static IEnumerator Foto(string nome) { yield return new WaitForEndOfFrame(); var tx = ScreenCapture.CaptureScreenshotAsTexture(); System.IO.File.WriteAllBytes(D + nome + ".png", tx.EncodeToPNG()); Object.Destroy(tx); }
  static void Ja(PipaVerse.GTA4.ChuvaClima.Teste t) {
    PipaVerse.GTA4.ChuvaClima.Forcar(t); var c = PipaVerse.GTA4.ChuvaClima.Instancia;
    c.GetType().GetField("nublado", F).SetValue(c, G(c, "alvoTesteN")); c.GetType().GetField("chuva", F).SetValue(c, G(c, "alvoTesteC")); }
  static void Ir(Vector3 p) {
    float y = p.y; foreach (var h in Physics.RaycastAll(new Vector3(p.x, p.y + 1.6f, p.z), Vector3.down, 4f, ~0, QueryTriggerInteraction.Ignore)) if (!h.collider.isTrigger) { y = Mathf.Max(h.point.y, y); }
    jog.Teleportar(new Vector3(p.x, y + 0.05f, p.z)); }
  static float YawPara(Vector3 de, Vector3 para) { var d = para - de; return Mathf.Atan2(d.x, -d.z); }
  static string Telhado() {
    var sc = Object.FindFirstObjectByType<PipaVerse.Audio.SonsCidade>(); var sb = new StringBuilder();
    if (sc) foreach (var a in sc.GetComponentsInChildren<AudioSource>()) if (a.clip != null && (a.gameObject.name.Contains("Rain") || a.gameObject.name.Contains("rain"))) sb.Append($"[{a.gameObject.name} v={a.volume:0.00}] ");
    return sb.ToString(); }
  static string Num() =>
    $"hora={PipaVerse.CicloDiaNoite.Hora:0.0} chuva={PipaVerse.GTA4.ClimaHorario.Chuva:0.00} gotas={PipaVerse.GTA4.ChuvaGotas.Vivas} luzesNasGotas={PipaVerse.GTA4.ChuvaGotas.LuzesNasGotasAgora} " +
    $"marquises={PipaVerse.GTA4.ChuvaGotas.Marquises} paradas/s={PipaVerse.GTA4.ChuvaGotas.ParadasPorSegundo} coberto={PipaVerse.GTA4.ChuvaClima.Coberto} metal={PipaVerse.GTA4.ChuvaClima.CobertoMetal} lona={PipaVerse.GTA4.ChuvaClima.CobertoLona} | {Telhado()}";
  static IEnumerator Ms(string nome, float s, float yaw, float pitch, float dist) {
    float soma = 0; int n = 0; float max = 0;
    for (float t = 0; t < s; t += Time.unscaledDeltaTime) { Cam(yaw, pitch, dist); yield return null; soma += Time.unscaledDeltaTime; n++; max = Mathf.Max(max, Time.unscaledDeltaTime); }
    rel.AppendLine($"DESEMPENHO {nome}: {soma / n * 1000f:0.00} ms/quadro (média de {n}), pior {max * 1000f:0.0} ms, gotas {PipaVerse.GTA4.ChuvaGotas.Vivas}"); }
  static Light Poste(Vector3 perto) {
    Light m = null; float md = 1e9f;
    foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.name == "luz_poste" && l.isActiveAndEnabled) { float d = (l.transform.position - perto).sqrMagnitude; if (d < md) { md = d; m = l; } }
    return m; }
  static IEnumerator Rot(PipaVerse.Jogo jogo) {
    rel = new StringBuilder(); rig = G(jogo, "rig"); jog = (PipaVerse.Jogador)G(jogo, "jogador");
    var hud = Object.FindFirstObjectByType<PipaVerse.UI.HudUI>(); if (hud) hud.EsconderInicio = true;
    float hora0 = PipaVerse.CicloDiaNoite.Hora;
    rel.AppendLine("marquises: " + PipaVerse.GTA4.ChuvaGotas.ListaMarquises);
    // ---------- noite, poste
    PipaVerse.CicloDiaNoite.DefinirHora(22f); Ja(PipaVerse.GTA4.ChuvaClima.Teste.Chuva);
    Ir(new Vector3(14f, 0.2f, 62f)); yield return Segurar(2f, Mathf.PI, 0.1f, 4f);
    var poste = Poste(jog.Posicao);
    if (poste == null) rel.AppendLine("SEM POSTE ACESO PERTO");
    else {
      var pp = poste.transform.position; var chao = new Vector3(pp.x, 0f, pp.z);
      var dir = (new Vector3(jog.Posicao.x, 0f, jog.Posicao.z) - chao); dir = dir.sqrMagnitude > 0.1f ? dir.normalized : Vector3.forward;
      Ir(chao + dir * 6f); float yaw = YawPara(jog.Posicao, chao);
      rel.AppendLine($"poste em {pp} (alcance {poste.range:0.0}, força {poste.intensity:0.00}); jogador {jog.Posicao}");
      yield return Segurar(3f, yaw, 0.18f, 3.5f);
      yield return Foto("01_noite_chuva_poste"); rel.AppendLine("01_noite_chuva_poste: " + Num());
      // sem as gotas acesas (como era) — só nesta foto
      var cg = Object.FindFirstObjectByType<PipaVerse.GTA4.ChuvaGotas>();
      var mg = (Material)G(cg, "matGota"); var mr = (Material)G(cg, "matRespingo");
      mg.SetFloat("_Brilho", 0f); mg.SetFloat("_Espalha", 0f); mr.SetFloat("_Brilho", 0f); mr.SetFloat("_Espalha", 0f);
      yield return Segurar(1.2f, yaw, 0.18f, 3.5f);
      yield return Foto("02_noite_chuva_poste_SEM_luz_nas_gotas"); rel.AppendLine("02_sem_luz: " + Num());
      mg.SetFloat("_Brilho", 0.55f); mg.SetFloat("_Espalha", 1.2f); mr.SetFloat("_Brilho", 0.55f); mr.SetFloat("_Espalha", 1.2f);
      Ja(PipaVerse.GTA4.ChuvaClima.Teste.Tempestade); yield return Segurar(2.5f, yaw, 0.12f, 3f);
      yield return Foto("03_noite_tempestade_jogador"); rel.AppendLine("03_noite_tempestade_jogador: " + Num());
      // desempenho à noite no poste
      Ja(PipaVerse.GTA4.ChuvaClima.Teste.Limpo); yield return Segurar(1.5f, yaw, 0.12f, 3f); yield return Ms("noite limpo", 5f, yaw, 0.12f, 3f);
      Ja(PipaVerse.GTA4.ChuvaClima.Teste.Chuva); yield return Segurar(1.5f, yaw, 0.12f, 3f); yield return Ms("noite chuva", 5f, yaw, 0.12f, 3f);
      Ja(PipaVerse.GTA4.ChuvaClima.Teste.Tempestade); yield return Segurar(1.5f, yaw, 0.12f, 3f); yield return Ms("noite tempestade", 5f, yaw, 0.12f, 3f);
    }
    // ---------- marquise da Reelo Pipas (x 22..30, z 55..56,45, topo 2,40), de dia na chuva
    PipaVerse.CicloDiaNoite.DefinirHora(12f); Ja(PipaVerse.GTA4.ChuvaClima.Teste.Chuva);
    Ir(new Vector3(26f, 0.2f, 59.8f)); yield return Segurar(3f, 0f, -0.42f, 3.2f);
    yield return Foto("04_marquise_pipas_vista_da_rua"); rel.AppendLine("04_marquise_vista_rua: " + Num());
    Ir(new Vector3(26f, 0.2f, 55.75f)); yield return Segurar(3f, Mathf.PI, 0.25f, 0.6f);
    yield return Foto("05_debaixo_da_marquise"); rel.AppendLine("05_debaixo_da_marquise: " + Num());
    // ---------- debaixo de um toldo que JÁ tinha colisor (Toldo_Casa_G124_lona.001, x 45,4..48,2, z 54,8..56,5): som de telhado?
    Ir(new Vector3(46.76f, 0.2f, 55.6f)); yield return Segurar(3f, Mathf.PI, 0.25f, 0.6f);
    yield return Foto("06_debaixo_toldo_com_colisor"); rel.AppendLine("06_debaixo_toldo_com_colisor: " + Num());
    // ---------- parede de pipas (dentro da Reelo Pipas, loja no mapa), céu limpo de dia
    Ja(PipaVerse.GTA4.ChuvaClima.Teste.Limpo);
    Light luz2 = null; foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.name == "Loja_Pipas_Luz_2") luz2 = l;
    rel.AppendLine($"Loja_Pipas_Luz_2 = {(luz2 ? luz2.intensity : -1):0.00}");
    Ir(new Vector3(27.4f, 0.2f, 53.1f)); float yp = YawPara(new Vector3(27.4f, 0f, 53.1f), new Vector3(29.7f, 0f, 53.1f));
    yield return Segurar(2.5f, yp, 0.12f, 1.6f);
    yield return Foto("07_parede_pipas_luz_1_0"); rel.AppendLine("07_parede_pipas_luz_1_0: " + Num());
    if (luz2) { luz2.intensity = 1.3f; yield return Segurar(1.2f, yp, 0.12f, 1.6f); yield return Foto("08_parede_pipas_luz_1_3_ANTES"); luz2.intensity = 1.0f; }
    PipaVerse.GTA4.ChuvaClima.VoltarAoSorteio(); PipaVerse.CicloDiaNoite.DefinirHora(hora0);
    if (hud) hud.EsconderInicio = false;
    rel.AppendLine("FIM");
    System.IO.File.WriteAllText(D + "relatorio.txt", rel.ToString());
  }
}
