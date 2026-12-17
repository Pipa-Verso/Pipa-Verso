// 19/10/2026 (chuva etapa 3): EM PLAY (depois de rodas_entrar.cs). Fotos pela câmera do jogo (ScreenCapture) + números em
// tools/chuva/fotos5: rua de dia seca × molhada (chovendo, parou, secando), poça com anéis de perto, noite no poste seca ×
// molhada + poça, interior da Reelo Pipas seco na chuva, parede de pipas fosca, e ms/quadro (dia e noite; limpo, chuva, tempestade).
using System.Collections; using System.Reflection; using System.Text; using UnityEngine;
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  const string D = "D:/Pipa Verse/Pipa-Verse/tools/chuva/fotos5b/";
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
    // ---------- rodada 2 das poças: dia de perto + rua de longe (rasante) + noite no poste; ms/quadro alternado
    Vector3 rua = new Vector3(14f, 0.2f, 62f); float yr = Mathf.PI;
    PipaVerse.CicloDiaNoite.DefinirHora(12f); Ja(PipaVerse.GTA4.ChuvaClima.Teste.Chuva); yield return Umid(1f);
    Ir(rua); yield return Segurar(2f, yr, -0.18f, 5f);
    var poca = PocaPerto(jog.Posicao);
    if (poca != null) { var pp = poca.position; Ir(pp + new Vector3(0f, 0f, -2.6f)); float yp = YawPara(jog.Posicao, pp);
      yield return Segurar(2.5f, yp, -0.55f, 2.6f); yield return Foto("01_poca_dia_perto"); rel.AppendLine("01_poca_dia_perto: " + Num());
      yield return Segurar(1.5f, yp, -0.05f, 3.5f); yield return Foto("02_poca_dia_rasante"); rel.AppendLine("02_poca_dia_rasante: " + Num()); }
    Ir(rua); yield return Segurar(2f, yr - 1.57f, -0.08f, 4f); yield return Foto("03_rua_molhada_ao_longo"); rel.AppendLine("03_rua_ao_longo: " + Num());
    PipaVerse.CicloDiaNoite.DefinirHora(22f); Ir(rua); yield return Segurar(2f, yr, -0.1f, 4f);
    var p2 = PocaPerto(jog.Posicao);
    if (p2 != null) { Ir(p2.position + new Vector3(0f, 0f, -2.6f)); float y2 = YawPara(jog.Posicao, p2.position);
      yield return Segurar(2.5f, y2, -0.35f, 2.8f); yield return Foto("04_poca_noite"); rel.AppendLine("04_poca_noite: " + Num()); }
    Ir(rua); yield return Segurar(2f, yr - 1.57f, -0.08f, 4f); yield return Foto("05_rua_molhada_noite_ao_longo"); rel.AppendLine("05_noite_ao_longo: " + Num());
    PipaVerse.CicloDiaNoite.DefinirHora(12f); Ir(rua);
    for (int rep = 0; rep < 2; rep++) {
      Ja(PipaVerse.GTA4.ChuvaClima.Teste.Limpo); yield return Umid(0f); yield return Segurar(1.5f, yr, -0.18f, 5f); yield return Ms("dia limpo seco #" + rep, 4f, yr, -0.18f, 5f);
      Ja(PipaVerse.GTA4.ChuvaClima.Teste.Chuva); yield return Umid(1f); yield return Segurar(1.5f, yr, -0.18f, 5f); yield return Ms("dia chuva molhado #" + rep, 4f, yr, -0.18f, 5f);
      Ja(PipaVerse.GTA4.ChuvaClima.Teste.Limpo); yield return Segurar(1.5f, yr, -0.18f, 5f); yield return Ms("dia limpo MOLHADO (sem gotas) #" + rep, 4f, yr, -0.18f, 5f); }
    PipaVerse.GTA4.ChuvaChao.UmidadeForcada = -1f;
    PipaVerse.GTA4.ChuvaClima.VoltarAoSorteio(); PipaVerse.CicloDiaNoite.DefinirHora(hora0);
    if (hud) hud.EsconderInicio = false;
    rel.AppendLine("FIM");
    System.IO.File.WriteAllText(D + "relatorio.txt", rel.ToString());
  }
}
