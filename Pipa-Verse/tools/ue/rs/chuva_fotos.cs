// 18/10/2026 (chuva, etapa 1): EM PLAY (depois de rodas_entrar.cs), fotos de conferência do céu/clima pela câmera do jogo
// (ScreenCapture, nada de câmera própria): 12h e 22h × limpo/nublado/garoa/chuva/tempestade, e dentro de 2 lojas (chuva × limpo).
// Usa o atalho de teste do ChuvaClima (Forcar) e põe o valor na hora (reflexão) para não esperar a transição. Mexe na hora do
// ciclo só neste Play de teste e devolve. Grava em tools/chuva/fotos + relatorio.txt (números de sol, sombra, ambiente, névoa, pós).
using System.Collections; using System.Reflection; using System.Text; using UnityEngine; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal;
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  const string D = "D:/Pipa Verse/Pipa-Verse/tools/chuva/fotos/";
  static object G(object o, string n) => o.GetType().GetField(n, F).GetValue(o);
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (jogo == null) return "sem Jogo";
    if (PipaVerse.GTA4.ChuvaClima.Instancia == null) return "sem ChuvaClima (o clima não montou?)";
    System.IO.Directory.CreateDirectory(D); foreach (var f in System.IO.Directory.GetFiles(D)) System.IO.File.Delete(f);
    jogo.StartCoroutine(Rot(jogo)); return "fotos começaram (~2 min)";
  }
  static IEnumerator Esperar(float s, object rig, float pitch, float dist) {
    for (float t = 0; t < s; t += Time.unscaledDeltaTime) {
      rig.GetType().GetField("pitch").SetValue(rig, pitch); rig.GetType().GetField("distancia").SetValue(rig, dist); yield return null; } }
  static IEnumerator Foto(string nome) { yield return new WaitForEndOfFrame(); var tx = ScreenCapture.CaptureScreenshotAsTexture(); System.IO.File.WriteAllBytes(D + nome + ".png", tx.EncodeToPNG()); Object.Destroy(tx); }
  static void Ja(PipaVerse.GTA4.ChuvaClima.Teste t) {
    PipaVerse.GTA4.ChuvaClima.Forcar(t); var c = PipaVerse.GTA4.ChuvaClima.Instancia;
    c.GetType().GetField("nublado", F).SetValue(c, G(c, "alvoTesteN")); c.GetType().GetField("chuva", F).SetValue(c, G(c, "alvoTesteC")); }
  static string Numeros() {
    var sol = RenderSettings.sun; var sb = new StringBuilder();
    sb.Append($"hora={PipaVerse.CicloDiaNoite.Hora:0.00} atual={PipaVerse.GTA4.ClimaHorario.Atual} chuva={PipaVerse.GTA4.ClimaHorario.Chuva:0.00} nublado={PipaVerse.GTA4.ClimaHorario.Nublado:0.00} ");
    if (sol) sb.Append($"sol={sol.intensity:0.000} sombra={sol.shadowStrength:0.00} corSol={sol.color} ");
    sb.Append($"ambCeu={RenderSettings.ambientSkyColor} nevoa={RenderSettings.fogStartDistance:0}-{RenderSettings.fogEndDistance:0} corNevoa={RenderSettings.fogColor} ");
    var ceu = RenderSettings.skybox; if (ceu) sb.Append($"ceuShader={ceu.shader.name} ceuExpo={ceu.GetFloat("_Exposure"):0.000} ");
    foreach (var v in Object.FindObjectsByType<Volume>(FindObjectsSortMode.None)) if (v.isGlobal && v.sharedProfile != null) {
      if (v.profile.TryGet(out ColorAdjustments ca)) sb.Append($"posExpo={ca.postExposure.value:0.00} sat={ca.saturation.value:0} ");
      if (v.profile.TryGet(out WhiteBalance wb)) sb.Append($"temp={wb.temperature.value:0} "); break; }
    sb.Append($"NPC.Chovendo={PipaVerse.GTA4.AmbienteNpc.Chovendo} veiculos={PipaVerse.GTA4.ClimaVeiculos.Chuva:0.00}");
    return sb.ToString(); }
  static IEnumerator Rot(PipaVerse.Jogo jogo) {
    var rel = new StringBuilder(); var rig = G(jogo, "rig");
    var hud = Object.FindFirstObjectByType<PipaVerse.UI.HudUI>(); if (hud) hud.EsconderInicio = true;
    float hora0 = PipaVerse.CicloDiaNoite.Hora;
    var testes = new[] { PipaVerse.GTA4.ChuvaClima.Teste.Limpo, PipaVerse.GTA4.ChuvaClima.Teste.Nublado, PipaVerse.GTA4.ChuvaClima.Teste.Garoa, PipaVerse.GTA4.ChuvaClima.Teste.Chuva, PipaVerse.GTA4.ChuvaClima.Teste.Tempestade };
    yield return Esperar(2f, rig, 0.2f, 6f);
    int i = 0;
    foreach (var h in new[] { 12f, 22f }) {
      foreach (var t in testes) {
        PipaVerse.CicloDiaNoite.DefinirHora(h); Ja(t);
        yield return Esperar(1.5f, rig, 0.2f, 6f);
        var nome = $"{++i:00}_{(h < 18 ? "dia" : "noite")}_{t}".ToLower();
        yield return Foto(nome); rel.AppendLine(nome + ": " + Numeros());
      } }
    // dentro de loja: chuva × limpo
    PipaVerse.CicloDiaNoite.DefinirHora(12f);
    var entrar = typeof(PipaVerse.Jogo).GetMethod("EntrarInterior", F); var sair = typeof(PipaVerse.Jogo).GetMethod("SairInterior", F);
    foreach (var loja in new[] { "roupas", "pipas" }) {
      Ja(PipaVerse.GTA4.ChuvaClima.Teste.Chuva);
      entrar.Invoke(jogo, new object[] { loja }); yield return Esperar(3f, rig, 0.05f, 2.4f);
      if (!jogo.DentroDeLoja) { rel.AppendLine($"loja {loja}: NÃO entrou (intro não concluída?)"); continue; }
      var n1 = $"{++i:00}_loja_{loja}_chuva"; yield return Foto(n1); rel.AppendLine(n1 + ": " + Numeros());
      Ja(PipaVerse.GTA4.ChuvaClima.Teste.Limpo); yield return Esperar(1.5f, rig, 0.05f, 2.4f);
      var n2 = $"{++i:00}_loja_{loja}_limpo"; yield return Foto(n2); rel.AppendLine(n2 + ": " + Numeros());
      sair.Invoke(jogo, null); yield return Esperar(2.5f, rig, 0.2f, 6f);
    }
    PipaVerse.GTA4.ChuvaClima.VoltarAoSorteio(); PipaVerse.CicloDiaNoite.DefinirHora(hora0);
    if (hud) hud.EsconderInicio = false;
    rel.AppendLine("FIM");
    System.IO.File.WriteAllText(D + "relatorio.txt", rel.ToString());
  }
}
