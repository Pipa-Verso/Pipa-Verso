// 19/10/2026 (chuva etapa 3): EM PLAY (depois de rodas_entrar.cs). Fotos pela câmera do jogo (ScreenCapture) + números em
// tools/chuva/fotos5: rua de dia seca × molhada (chovendo, parou, secando), poça com anéis de perto, noite no poste seca ×
// molhada + poça, interior da Reelo Pipas seco na chuva, parede de pipas fosca, e ms/quadro (dia e noite; limpo, chuva, tempestade).
using System.Collections; using System.Reflection; using System.Text; using UnityEngine;
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  const string D = "D:/Pipa Verse/Pipa-Verse/tools/chuva/fotos5/";
  static object G(object o, string n) => o.GetType().GetField(n, F).GetValue(o);
  static object rig; static PipaVerse.Jogador jog; static StringBuilder rel;
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (jogo == null) return "sem Jogo";
    if (Object.FindFirstObjectByType<PipaVerse.GTA4.ChuvaChao>() == null) return "sem ChuvaChao";
    System.IO.Directory.CreateDirectory(D); foreach (var f in System.IO.Directory.GetFiles(D)) System.IO.File.Delete(f);
    jogo.StartCoroutine(Rot(jogo)); return "fotos começaram (~4 min)";
  }
  static void Cam(float yaw, float pitch, float dist) { var t = rig.GetType(); t.GetField("yaw").SetValue(rig, yaw); t.GetField("pitch").SetValue(rig, pitch); t.GetField("distancia").SetValue(rig, dist); }
  static IEnumerator Segurar(float s, float yaw, float pitch, float dist) { for (float t = 0; t < s; t += Time.unscaledDeltaTime) { Cam(yaw, pitch, dist); yield return null; } }
  static IEnumerator Foto(string nome) { yield return new WaitForEndOfFrame(); var tx = ScreenCapture.CaptureScreenshotAsTexture(); System.IO.File.WriteAllBytes(D + nome + ".png", tx.EncodeToPNG()); Object.Destroy(tx); }
  static void Ja(PipaVerse.GTA4.ChuvaClima.Teste t) {
    PipaVerse.GTA4.ChuvaClima.Forcar(t); var c = PipaVerse.GTA4.ChuvaClima.Instancia;
    c.GetType().GetField("nublado", F).SetValue(c, G(c, "alvoTesteN")); c.GetType().GetField("chuva", F).SetValue(c, G(c, "alvoTesteC")); }
  static IEnumerator Umid(float u) { PipaVerse.GTA4.ChuvaChao.UmidadeForcada = u; for (int i = 0; i < 400 && Mathf.Abs(PipaVerse.GTA4.ChuvaChao.Umidade - u) > 0.01f; i++) yield return null; }
  static void Ir(Vector3 p) {
    float y = p.y; foreach (var h in Physics.RaycastAll(new Vector3(p.x, p.y + 1.6f, p.z), Vector3.down, 4f, ~0, QueryTriggerInteraction.Ignore)) if (!h.collider.isTrigger) { y = Mathf.Max(h.point.y, y); }
    jog.Teleportar(new Vector3(p.x, y + 0.05f, p.z)); }
  static float YawPara(Vector3 de, Vector3 para) { var d = para - de; return Mathf.Atan2(d.x, -d.z); }
  static string Num() =>
    $"hora={PipaVerse.CicloDiaNoite.Hora:0.0} chuva={PipaVerse.GTA4.ClimaHorario.Chuva:0.00} umidade={PipaVerse.GTA4.ChuvaChao.Umidade:0.00} materiais={PipaVerse.GTA4.ChuvaChao.MateriaisMolhaveis} renderers={PipaVerse.GTA4.ChuvaChao.RenderersMolhaveis} pocas={PipaVerse.GTA4.ChuvaPocas.Ativas} gotas={PipaVerse.GTA4.ChuvaGotas.Vivas}";
  static IEnumerator Ms(string nome, float s, float yaw, float pitch, float dist) {
    float soma = 0; int n = 0; float max = 0;
    for (float t = 0; t < s; t += Time.unscaledDeltaTime) { Cam(yaw, pitch, dist); yield return null; soma += Time.unscaledDeltaTime; n++; max = Mathf.Max(max, Time.unscaledDeltaTime); }
    rel.AppendLine($"DESEMPENHO {nome}: {soma / n * 1000f:0.00} ms/quadro (média de {n}), pior {max * 1000f:0.0} ms | {Num()}"); }
  static Transform PocaPerto(Vector3 p) {
    Transform m = null; float md = 1e9f; var raiz = GameObject.Find("Pocas"); if (raiz == null) return null;
    foreach (Transform t in raiz.transform) { var r = t.GetComponent<Renderer>(); if (!r.enabled) continue; float d = (t.position - p).sqrMagnitude; if (d < md) { md = d; m = t; } }
    return m; }
  static Light Poste(Vector3 perto) {
    Light m = null; float md = 1e9f;
    foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.name == "luz_poste" && l.isActiveAndEnabled) { float d = (l.transform.position - perto).sqrMagnitude; if (d < md) { md = d; m = l; } }
    return m; }
  static IEnumerator Rot(PipaVerse.Jogo jogo) {
    rel = new StringBuilder(); rig = G(jogo, "rig"); jog = (PipaVerse.Jogador)G(jogo, "jogador");
    var hud = Object.FindFirstObjectByType<PipaVerse.UI.HudUI>(); if (hud) hud.EsconderInicio = true;
    float hora0 = PipaVerse.CicloDiaNoite.Hora;
    // ---------- rua de dia (Vila, x 14 z 62, olhando a rua para +z, câmera um pouco de cima)
    PipaVerse.CicloDiaNoite.DefinirHora(12f);
    Vector3 rua = new Vector3(14f, 0.2f, 62f); float yr = Mathf.PI;
    Ja(PipaVerse.GTA4.ChuvaClima.Teste.Limpo); yield return Umid(0f); Ir(rua); yield return Segurar(2.5f, yr, -0.18f, 5f);
    yield return Foto("01_dia_seco"); rel.AppendLine("01_dia_seco: " + Num());
    Ja(PipaVerse.GTA4.ChuvaClima.Teste.Chuva); yield return Umid(1f); yield return Segurar(2.5f, yr, -0.18f, 5f);
    yield return Foto("02_dia_molhado_chovendo"); rel.AppendLine("02_dia_molhado_chovendo: " + Num());
    Ja(PipaVerse.GTA4.ChuvaClima.Teste.Nublado); yield return Segurar(2f, yr, -0.18f, 5f);
    yield return Foto("03_dia_molhado_parou_de_chover"); rel.AppendLine("03_parou: " + Num());
    yield return Umid(0.45f); yield return Segurar(1.5f, yr, -0.18f, 5f);
    yield return Foto("04_dia_secando"); rel.AppendLine("04_secando: " + Num());
    // ---------- poça com anéis, de perto (chovendo)
    Ja(PipaVerse.GTA4.ChuvaClima.Teste.Chuva); yield return Umid(1f); yield return Segurar(1.5f, yr, -0.18f, 5f);
    var poca = PocaPerto(jog.Posicao);
    if (poca == null) rel.AppendLine("SEM POÇA ATIVA PERTO");
    else {
      var pp = poca.position; var de = pp + new Vector3(0f, 0f, -2.6f); Ir(de);
      float yp = YawPara(jog.Posicao, pp); rel.AppendLine($"poça em {pp} escala {poca.localScale}");
      yield return Segurar(2.5f, yp, -0.55f, 2.6f);
      yield return Foto("05_poca_com_aneis_dia"); rel.AppendLine("05_poca: " + Num());
    }
    // ---------- noite no poste: seco × molhado chovendo + poça
    PipaVerse.CicloDiaNoite.DefinirHora(22f); Ja(PipaVerse.GTA4.ChuvaClima.Teste.Limpo); yield return Umid(0f);
    Ir(rua); yield return Segurar(2f, yr, -0.1f, 4f);
    var poste = Poste(jog.Posicao);
    if (poste == null) rel.AppendLine("SEM POSTE ACESO");
    else {
      var chao = new Vector3(poste.transform.position.x, 0f, poste.transform.position.z);
      var dir = new Vector3(jog.Posicao.x, 0f, jog.Posicao.z) - chao; dir = dir.sqrMagnitude > 0.1f ? dir.normalized : Vector3.forward;
      Ir(chao + dir * 7f); float yaw = YawPara(jog.Posicao, chao);
      yield return Segurar(2.5f, yaw, -0.12f, 4f);
      yield return Foto("06_noite_seco_poste"); rel.AppendLine("06_noite_seco: " + Num());
      Ja(PipaVerse.GTA4.ChuvaClima.Teste.Chuva); yield return Umid(1f); yield return Segurar(2.5f, yaw, -0.12f, 4f);
      yield return Foto("07_noite_molhado_poste"); rel.AppendLine("07_noite_molhado: " + Num());
      var p2 = PocaPerto(jog.Posicao);
      if (p2 != null) { var de = p2.position + new Vector3(0f, 0f, -2.6f); Ir(de); float y2 = YawPara(jog.Posicao, p2.position);
        yield return Segurar(2.5f, y2, -0.5f, 2.6f); yield return Foto("08_noite_poca"); rel.AppendLine("08_noite_poca: " + Num()); }
      // desempenho à noite
      Ir(chao + dir * 7f);
      Ja(PipaVerse.GTA4.ChuvaClima.Teste.Limpo); yield return Umid(0f); yield return Segurar(1.5f, yaw, -0.12f, 4f); yield return Ms("noite limpo seco", 5f, yaw, -0.12f, 4f);
      Ja(PipaVerse.GTA4.ChuvaClima.Teste.Chuva); yield return Umid(1f); yield return Segurar(1.5f, yaw, -0.12f, 4f); yield return Ms("noite chuva molhado", 5f, yaw, -0.12f, 4f);
      Ja(PipaVerse.GTA4.ChuvaClima.Teste.Tempestade); yield return Segurar(1.5f, yaw, -0.12f, 4f); yield return Ms("noite tempestade molhado", 5f, yaw, -0.12f, 4f);
    }
    // ---------- desempenho de dia
    PipaVerse.CicloDiaNoite.DefinirHora(12f); Ir(rua);
    Ja(PipaVerse.GTA4.ChuvaClima.Teste.Limpo); yield return Umid(0f); yield return Segurar(1.5f, yr, -0.18f, 5f); yield return Ms("dia limpo seco", 5f, yr, -0.18f, 5f);
    Ja(PipaVerse.GTA4.ChuvaClima.Teste.Chuva); yield return Umid(1f); yield return Segurar(1.5f, yr, -0.18f, 5f); yield return Ms("dia chuva molhado", 5f, yr, -0.18f, 5f);
    Ja(PipaVerse.GTA4.ChuvaClima.Teste.Tempestade); yield return Segurar(1.5f, yr, -0.18f, 5f); yield return Ms("dia tempestade molhado", 5f, yr, -0.18f, 5f);
    // ---------- interior da Reelo Pipas (loja no mapa) com a rua molhada: o piso de dentro fica seco
    Ja(PipaVerse.GTA4.ChuvaClima.Teste.Chuva); yield return Umid(1f);
    Ir(new Vector3(26.5f, 0.2f, 53.0f)); float yi = YawPara(new Vector3(26.5f, 0f, 53.0f), new Vector3(26.5f, 0f, 58f));
    yield return Segurar(2.5f, yi, -0.3f, 1.8f);
    yield return Foto("09_interior_pipas_seco_rua_molhada"); rel.AppendLine("09_interior: " + Num());
    // ---------- parede de pipas fosca (céu limpo, chão seco)
    Ja(PipaVerse.GTA4.ChuvaClima.Teste.Limpo); yield return Umid(0f);
    Ir(new Vector3(27.4f, 0.2f, 53.1f)); float yp2 = YawPara(new Vector3(27.4f, 0f, 53.1f), new Vector3(29.7f, 0f, 53.1f));
    yield return Segurar(2.5f, yp2, 0.12f, 1.6f);
    yield return Foto("10_parede_pipas_fosca"); rel.AppendLine("10_parede: " + Num());
    PipaVerse.GTA4.ChuvaChao.UmidadeForcada = -1f;
    PipaVerse.GTA4.ChuvaClima.VoltarAoSorteio(); PipaVerse.CicloDiaNoite.DefinirHora(hora0);
    if (hud) hud.EsconderInicio = false;
    rel.AppendLine("FIM");
    System.IO.File.WriteAllText(D + "relatorio.txt", rel.ToString());
  }
}
