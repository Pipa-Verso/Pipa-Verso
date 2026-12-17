// 18/10/2026 (chuva, etapa 2): EM PLAY (depois de rodas_entrar.cs). Fotos pela câmera do jogo (ScreenCapture) e números:
// dia/noite × garoa/chuva/tempestade (com relâmpago), debaixo da marquise da Reelo Pipas, vitrine da Reelo Wear (limpo × chuva),
// dentro da loja (introConcluida = true SÓ em memória; save copiado antes e devolvido depois), custo (ms/quadro) limpo × tempestade.
// Grava em tools/chuva/fotos2 + relatorio.txt.
using System.Collections; using System.Reflection; using System.Text; using UnityEngine;
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  const string D = "D:/Pipa Verse/Pipa-Verse/tools/chuva/fotos2/";
  static object G(object o, string n) => o.GetType().GetField(n, F).GetValue(o);
  static object rig; static PipaVerse.Jogador jog; static StringBuilder rel;
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (jogo == null) return "sem Jogo";
    if (PipaVerse.GTA4.ChuvaClima.Instancia == null) return "sem ChuvaClima";
    System.IO.Directory.CreateDirectory(D); foreach (var f in System.IO.Directory.GetFiles(D)) System.IO.File.Delete(f);
    jogo.StartCoroutine(Rot(jogo)); return "fotos começaram (~4 min)";
  }
  static void Cam(float yaw, float pitch, float dist) { var t = rig.GetType(); t.GetField("yaw").SetValue(rig, yaw); t.GetField("pitch").SetValue(rig, pitch); t.GetField("distancia").SetValue(rig, dist); }
  static IEnumerator Segurar(float s, float yaw, float pitch, float dist) { for (float t = 0; t < s; t += Time.unscaledDeltaTime) { Cam(yaw, pitch, dist); yield return null; } }
  static IEnumerator Foto(string nome) { yield return new WaitForEndOfFrame(); var tx = ScreenCapture.CaptureScreenshotAsTexture(); System.IO.File.WriteAllBytes(D + nome + ".png", tx.EncodeToPNG()); Object.Destroy(tx); }
  static void Ja(PipaVerse.GTA4.ChuvaClima.Teste t) {
    PipaVerse.GTA4.ChuvaClima.Forcar(t); var c = PipaVerse.GTA4.ChuvaClima.Instancia;
    c.GetType().GetField("nublado", F).SetValue(c, G(c, "alvoTesteN")); c.GetType().GetField("chuva", F).SetValue(c, G(c, "alvoTesteC")); }
  static void Ir(Vector3 p) {
    float y = p.y; foreach (var h in Physics.RaycastAll(new Vector3(p.x, p.y + 2.5f, p.z), Vector3.down, 6f, ~0, QueryTriggerInteraction.Ignore)) if (!h.collider.isTrigger) { y = Mathf.Max(h.point.y, y); }
    jog.Teleportar(new Vector3(p.x, y + 0.05f, p.z)); }
  static string Sons() {
    var sb = new StringBuilder(); var sc = Object.FindFirstObjectByType<PipaVerse.Audio.SonsCidade>();
    if (sc) foreach (var a in sc.GetComponentsInChildren<AudioSource>()) { var n = a.gameObject.name; if (a.clip != null && (n.Contains("Rain") || n.Contains("Thunder") || n.Contains("trovao") || n.Contains("rain"))) sb.Append($"[{n} v={a.volume:0.00} toca={a.isPlaying}] "); }
    return sb.ToString(); }
  static string Num() {
    var sol = RenderSettings.sun;
    return $"chuva={PipaVerse.GTA4.ClimaHorario.Chuva:0.00} atual={PipaVerse.GTA4.ClimaHorario.Atual} gotas={PipaVerse.GTA4.ChuvaGotas.Vivas} abrigada={PipaVerse.GTA4.ChuvaGotas.Abrigada} coberto={PipaVerse.GTA4.ChuvaClima.Coberto} metal={PipaVerse.GTA4.ChuvaClima.CobertoMetal} teto={PipaVerse.GTA4.ChuvaClima.AlturaTeto:0.0} reflexo={RenderSettings.reflectionIntensity:0.00} clarao={PipaVerse.GTA4.ClimaHorario.Clarao:0.00} sol={(sol ? sol.intensity : 0):0.00} | {Sons()}"; }
  static IEnumerator Ms(string nome, float s) {
    float soma = 0; int n = 0; float max = 0;
    for (float t = 0; t < s; t += Time.unscaledDeltaTime) { yield return null; soma += Time.unscaledDeltaTime; n++; max = Mathf.Max(max, Time.unscaledDeltaTime); }
    rel.AppendLine($"DESEMPENHO {nome}: {soma / n * 1000f:0.00} ms/quadro (média de {n}), pior {max * 1000f:0.0} ms, gotas {PipaVerse.GTA4.ChuvaGotas.Vivas}"); }
  static IEnumerator Rot(PipaVerse.Jogo jogo) {
    rel = new StringBuilder(); rig = G(jogo, "rig"); jog = (PipaVerse.Jogador)G(jogo, "jogador");
    var hud = Object.FindFirstObjectByType<PipaVerse.UI.HudUI>(); if (hud) hud.EsconderInicio = true;
    float hora0 = PipaVerse.CicloDiaNoite.Hora;
    // ponto 1: calçada em frente à Reelo Wear, olhando a rua/escadaria (mesma vista da etapa 1)
    Vector3 rua = new Vector3(14f, 0.2f, 62f);
    Ir(rua); yield return Segurar(2f, Mathf.PI, 0.12f, 5f);
    int i = 0;
    foreach (var h in new[] { 12f, 22f }) {
      foreach (var t in new[] { PipaVerse.GTA4.ChuvaClima.Teste.Garoa, PipaVerse.GTA4.ChuvaClima.Teste.Chuva, PipaVerse.GTA4.ChuvaClima.Teste.Tempestade }) {
        PipaVerse.CicloDiaNoite.DefinirHora(h); Ja(t);
        yield return Segurar(2.5f, Mathf.PI, 0.12f, 5f);               // gotas enchem o disco
        var nome = $"{++i:00}_{(h < 18 ? "dia" : "noite")}_{t}".ToLower(); yield return Foto(nome); rel.AppendLine(nome + ": " + Num());
        if (t == PipaVerse.GTA4.ChuvaClima.Teste.Tempestade) {
          PipaVerse.GTA4.RelampagoClima.Disparar(500f); yield return null; yield return null;
          var n2 = $"{++i:00}_{(h < 18 ? "dia" : "noite")}_relampago"; yield return Foto(n2); rel.AppendLine(n2 + ": " + Num());
          yield return Segurar(2f, Mathf.PI, 0.12f, 5f); rel.AppendLine("  depois do trovão: " + Sons());
        } } }
    // desempenho (mesma vista, 12h): limpo × tempestade
    PipaVerse.CicloDiaNoite.DefinirHora(12f);
    Ja(PipaVerse.GTA4.ChuvaClima.Teste.Limpo); yield return Segurar(2f, Mathf.PI, 0.12f, 5f); yield return Ms("limpo", 5f);
    Ja(PipaVerse.GTA4.ChuvaClima.Teste.Tempestade); yield return Segurar(2f, Mathf.PI, 0.12f, 5f); yield return Ms("tempestade", 5f);
    Ja(PipaVerse.GTA4.ChuvaClima.Teste.Chuva); yield return Segurar(1.5f, Mathf.PI, 0.12f, 5f); yield return Ms("chuva", 5f);
    // vitrine da Reelo Wear (x 9..19, z 55) vista da rua: limpo × chuva
    Ir(new Vector3(14f, 0.2f, 60.5f));
    foreach (var t in new[] { PipaVerse.GTA4.ChuvaClima.Teste.Limpo, PipaVerse.GTA4.ChuvaClima.Teste.Chuva }) {
      Ja(t); yield return Segurar(2.5f, 0f, 0.02f, 3.2f);
      var n3 = $"{++i:00}_vitrine_wear_{t}".ToLower(); yield return Foto(n3); rel.AppendLine(n3 + ": " + Num()); }
    // debaixo da marquise da Reelo Pipas (x 20..30, z 55), olhando para a rua
    Ja(PipaVerse.GTA4.ChuvaClima.Teste.Chuva);
    Ir(new Vector3(25f, 0.2f, 55.9f)); yield return Segurar(3f, Mathf.PI, 0.05f, 1.6f);
    var n4 = $"{++i:00}_marquise_pipas_chuva"; yield return Foto(n4); rel.AppendLine(n4 + ": " + Num());
    // dentro da loja (só em memória: intro concluída)
    var estado = G(jogo, "estado"); var fi = estado.GetType().GetField("introConcluida"); bool intro0 = (bool)fi.GetValue(estado); fi.SetValue(estado, true);
    var entrar = typeof(PipaVerse.Jogo).GetMethod("EntrarInterior", F); var sair = typeof(PipaVerse.Jogo).GetMethod("SairInterior", F);
    foreach (var loja in new[] { "roupas" }) {
      Ja(PipaVerse.GTA4.ChuvaClima.Teste.Tempestade);
      entrar.Invoke(jogo, new object[] { loja }); yield return new WaitForSecondsRealtime(2.5f);
      if (!jogo.DentroDeLoja) { rel.AppendLine($"loja {loja}: não entrou"); continue; }
      yield return new WaitForSecondsRealtime(1f);
      var n5 = $"{++i:00}_dentro_{loja}_tempestade"; yield return Foto(n5); rel.AppendLine(n5 + ": " + Num());
      PipaVerse.GTA4.RelampagoClima.Disparar(400f); yield return null; yield return null;
      var n6 = $"{++i:00}_dentro_{loja}_relampago"; yield return Foto(n6); rel.AppendLine(n6 + ": " + Num());
      yield return new WaitForSecondsRealtime(2f); rel.AppendLine("  sons dentro: " + Sons());
      sair.Invoke(jogo, null); yield return new WaitForSecondsRealtime(2.5f);
    }
    fi.SetValue(estado, intro0);
    PipaVerse.GTA4.ChuvaClima.VoltarAoSorteio(); PipaVerse.CicloDiaNoite.DefinirHora(hora0);
    if (hud) hud.EsconderInicio = false;
    rel.AppendLine("FIM");
    System.IO.File.WriteAllText(D + "relatorio.txt", rel.ToString());
  }
}
