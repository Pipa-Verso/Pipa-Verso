// 19/10/2026: EM PLAY (depois de rodas_entrar.cs). (1) poça à noite no poste com o reflexo esticado (tools/chuva/fotos7);
// (2) checagem rápida da etapa 5: vento do HUD limpo × tempestade (F5 = ChuvaClima.Forcar(Tempestade)) e, com pipa de PAPEL
// (equipada só em memória; save copiado antes e devolvido depois), o soltar (F → PodeSoltarPipa) deve ser recusado com aviso.
using System.Collections; using System.Reflection; using System.Text; using UnityEngine;
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  const string D = "D:/Pipa Verse/Pipa-Verse/tools/chuva/fotos7/";
  static object G(object o, string n) => o.GetType().GetField(n, F).GetValue(o);
  static object rig; static PipaVerse.Jogador jog; static StringBuilder rel;
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (jogo == null) return "sem Jogo";
    System.IO.Directory.CreateDirectory(D); foreach (var f in System.IO.Directory.GetFiles(D)) System.IO.File.Delete(f);
    jogo.StartCoroutine(Rot(jogo)); return "começou (~1,5 min)";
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
  static Transform PocaPerto(Vector3 p) {
    Transform m = null; float md = 1e9f; var raiz = GameObject.Find("Pocas"); if (raiz == null) return null;
    foreach (Transform t in raiz.transform) { var r = t.GetComponent<Renderer>(); if (!r.enabled) continue; float d = (t.position - p).sqrMagnitude; if (d < md) { md = d; m = t; } }
    return m; }
  static string Vento(PipaVerse.UI.HudUI hud) { var t = hud.GetType().GetField("windText", F)?.GetValue(hud) as UnityEngine.UI.Text; return t != null ? t.text : "?"; }
  static IEnumerator Rot(PipaVerse.Jogo jogo) {
    rel = new StringBuilder(); rig = G(jogo, "rig"); jog = (PipaVerse.Jogador)G(jogo, "jogador");
    var hud = Object.FindFirstObjectByType<PipaVerse.UI.HudUI>(); if (hud) hud.EsconderInicio = true;
    float hora0 = PipaVerse.CicloDiaNoite.Hora;
    // ---------- (1) poça à noite (mesma tomada da fotos6/04)
    Vector3 rua = new Vector3(14f, 0.2f, 62f);
    PipaVerse.CicloDiaNoite.DefinirHora(22f); Ja(PipaVerse.GTA4.ChuvaClima.Teste.Chuva); yield return Umid(1f);
    Ir(rua); yield return Segurar(2f, Mathf.PI, -0.1f, 4f);
    var p2 = PocaPerto(jog.Posicao);
    if (p2 == null) rel.AppendLine("SEM POÇA");
    else { Ir(p2.position + new Vector3(0f, 0f, 2.6f)); float y2 = YawPara(jog.Posicao, p2.position);
      yield return Segurar(2.5f, y2, -0.35f, 2.8f); yield return Foto("04_poca_noite_reflexo_esticado"); rel.AppendLine($"04: poça {p2.position}");
      yield return Segurar(1f, y2, -0.12f, 4.5f); yield return Foto("04b_poca_noite_mais_longe"); }
    // ---------- (2) etapa 5: vento do HUD
    PipaVerse.CicloDiaNoite.DefinirHora(12f); Ja(PipaVerse.GTA4.ChuvaClima.Teste.Limpo); yield return Umid(0f);
    var lim = new StringBuilder(); for (int i = 0; i < 6; i++) { yield return new WaitForSecondsRealtime(1f); lim.Append(Vento(hud)).Append(" | "); }
    rel.AppendLine("VENTO limpo: " + lim);
    PipaVerse.GTA4.ChuvaClima.Forcar(PipaVerse.GTA4.ChuvaClima.Teste.Tempestade);   // = F5 (transição de teste de 8 s)
    yield return new WaitForSecondsRealtime(10f);
    var tem = new StringBuilder(); for (int i = 0; i < 8; i++) { yield return new WaitForSecondsRealtime(1f); tem.Append(Vento(hud)).Append(" | "); }
    rel.AppendLine($"VENTO tempestade (chuva={PipaVerse.GTA4.ClimaHorario.Chuva:0.00}): " + tem);
    yield return Foto("05_hud_vento_tempestade");
    // ---------- (2b) pipa de PAPEL na tempestade: soltar deve ser recusado com aviso
    var pipa = (PipaVerse.Pipa)G(jogo, "pipa");
    if (pipa.InWorld) { pipa.Guardar(); jogo.GetType().GetField("empinando", F)?.SetValue(jogo, false); yield return new WaitForSecondsRealtime(0.5f); }
    var estado = (PipaVerse.Demo.EstadoDemo)G(jogo, "estado"); var p = PipaVerse.Demo.Equip.PipaEquipada(estado.equip);
    string antes = p != null ? $"{p.skin}/{p.material}" : "nenhuma";
    if (p != null && p.material != PipaVerse.MaterialPipa.Papel) { p.material = PipaVerse.MaterialPipa.Papel; jogo.GetType().GetMethod("AplicarPipaEquipada", F)?.Invoke(jogo, null); }
    rel.AppendLine($"pipa equipada antes={antes} agora material={pipa.MaterialAtual} chovendoParaPipa={jogo.ChovendoParaPipa}");
    var pode = jogo.GetType().GetMethod("PodeSoltarPipa", F);
    bool ok = (bool)pode.Invoke(jogo, null);
    rel.AppendLine($"F (PodeSoltarPipa) com papel na tempestade = {ok} (esperado: false + aviso)");
    yield return new WaitForSecondsRealtime(0.4f); yield return Foto("06_aviso_pipa_papel_na_chuva");
    PipaVerse.GTA4.ChuvaChao.UmidadeForcada = -1f;
    PipaVerse.GTA4.ChuvaClima.VoltarAoSorteio(); PipaVerse.CicloDiaNoite.DefinirHora(hora0);
    if (hud) hud.EsconderInicio = false;
    rel.AppendLine("FIM");
    System.IO.File.WriteAllText(D + "relatorio.txt", rel.ToString());
  }
}
