// 12/11/2026 (t33, prova — roda DENTRO de um Play já aberto com a cidade carregada; não entra/sai do Play, não grava nada, não troca o save): mede no Play a escala do relógio com o relógio REAL (Time.realtimeSinceStartup + DateTime.Now):
// trecho de dia (10h, 60 s), cruzamento 19h (entardecer→noite), trecho de noite (22h, 60 s), cruzamento 05h; prints de cada fase.
// No fim, ciclo inteiro rodando o PassarHora de verdade (reflexão, passos de 1/60 s) e devolve a hora.
using UnityEngine; using UnityEditor; using System.Reflection; using System.Text;
public static class Script {
  const string DIR = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t33_duracao_dia/";
  static int etapa; static float t0, h0, tFase; static StringBuilder log = new StringBuilder(); static bool cruzou;
  static float R => Time.realtimeSinceStartup; static float H => PipaVerse.CicloDiaNoite.Hora;
  static string Relogio() { var ci = PipaVerse.CicloDiaNoite.Instancia; if (ci == null) return "?";
    var f = typeof(PipaVerse.CicloDiaNoite).GetField("relogio", BindingFlags.NonPublic | BindingFlags.Instance); var o = f?.GetValue(ci);
    var p = o?.GetType().GetProperty("text"); return p != null ? (string)p.GetValue(o) : "?"; }
  static void L(string s) { log.AppendLine($"[{System.DateTime.Now:HH:mm:ss.fff} real={R:F2}s] {s}"); System.IO.File.WriteAllText(DIR + "medicao_play.txt", log.ToString()); }
  static string Est() => $"hora={H:F4} ({(int)H:00}:{(int)(H % 1f * 60f):00}) relogioHUD={Relogio()} Noite={PipaVerse.CicloDiaNoite.Noite:F2} timeScale={Time.timeScale} postes=[{PipaVerse.CicloDiaNoite.ContagemLampadas}] bichosNoite={PipaVerse.NoiteCidade.BichosDaNoite}";
  static void Foto(string n) { ScreenCapture.CaptureScreenshot("D:/Pipa Verse/Pipa-Verse/tools/historia/cap2/missao/fotos/" + n + ".png", 1); L("print " + n); }
  public static string Run() {
    if (!Application.isPlaying || PipaVerse.CicloDiaNoite.Instancia == null) return "fora do Play ou sem ciclo";
    var a = PipaVerse.CicloDiaNoite.Ajustes; log.Clear(); cruzou = false;
    L($"ajustes: dia {a.minutosReaisDia} min ({a.horaInicioDia}h–{a.horaFimDia}h), noite {a.minutosReaisNoite} min; s/h dia={PipaVerse.CicloDiaNoite.SegundosReaisPorHora(12f):F2} noite={PipaVerse.CicloDiaNoite.SegundosReaisPorHora(22f):F2} modo={PipaVerse.CicloDiaNoite.Modo}");
    PipaVerse.CicloDiaNoite.DefinirHora(10f); etapa = 0; tFase = R; EditorApplication.update -= T; EditorApplication.update += T; return "ok"; }
  static void T() {
    if (!Application.isPlaying) { EditorApplication.update -= T; L("saiu do Play"); return; }
    if (EditorApplication.isPaused) EditorApplication.isPaused = false;
    float t = R - tFase;
    switch (etapa) {
      case 0: if (t > 2f) { t0 = R; h0 = H; L("DIA início: " + Est()); Foto("t33_dia_10h"); etapa = 1; } break;
      case 1: if (R - t0 >= 60f) { float dr = R - t0, dh = H - h0; L($"DIA fim: {Est()} | {dr:F2} s reais → {dh:F4} h do jogo ({dh * 60f:F1} min) = {dr / dh:F2} s/h (esperado 128,57) → dia de 14 h = {dr / dh * 14f / 60f:F2} min reais");
          PipaVerse.CicloDiaNoite.DefinirHora(18.75f); tFase = R; etapa = 2; } break;
      case 2: if (t > 0.5f) { t0 = R; h0 = H; L("ENTARDECER: " + Est()); Foto("t33_entardecer_1845"); etapa = 3; } break;
      case 3: if (!cruzou && H >= 19f) { cruzou = true; float dr = R - t0; L($"CRUZOU 19h: {Est()} | {18.75f + 0f:F2}→19h: {H - h0:F4} h em {dr:F2} s reais (esperado {(19f - h0) * 128.571f:F1} s)"); t0 = R; h0 = H; }
              if (cruzou && R - t0 >= 30f) { float dr = R - t0, dh = H - h0; L($"NOITE após 19h: {Est()} | {dr:F2} s → {dh:F4} h = {dr / dh:F2} s/h (esperado 30)"); Foto("t33_noite_1930"); PipaVerse.CicloDiaNoite.DefinirHora(22f); tFase = R; etapa = 4; } break;
      case 4: if (t > 2f) { t0 = R; h0 = H; L("NOITE início: " + Est()); Foto("t33_noite_22h"); etapa = 5; } break;
      case 5: if (R - t0 >= 60f) { float dr = R - t0, dh = H - h0; L($"NOITE fim: {Est()} | {dr:F2} s reais → {dh:F4} h do jogo = {dr / dh:F2} s/h (esperado 30) → noite de 10 h = {dr / dh * 10f / 60f:F2} min reais");
          PipaVerse.CicloDiaNoite.DefinirHora(4.75f); tFase = R; cruzou = false; etapa = 6; } break;
      case 6: if (t > 0.5f) { t0 = R; h0 = H; L("MADRUGADA: " + Est()); etapa = 7; } break;
      case 7: if (!cruzou && H >= 5f && H < 12f) { cruzou = true; L($"CRUZOU 05h: {Est()} | {H - h0:F4} h em {R - t0:F2} s reais (esperado {(5f - h0) * 30f:F1} s)"); t0 = R; h0 = H; }
              if (cruzou && R - t0 >= 30f) { float dr = R - t0, dh = H - h0; L($"AMANHECER após 05h: {Est()} | {dr:F2} s → {dh:F4} h = {dr / dh:F2} s/h (esperado 128,57)"); Foto("t33_amanhecer_0515"); etapa = 8; } break;
      case 8: Ciclo(); EditorApplication.update -= T; break;
    } }
  // ciclo inteiro pelo PassarHora real: começa 05h00, conta segundos simulados até 19h e até voltar a 05h
  static void Ciclo() {
    var ci = PipaVerse.CicloDiaNoite.Instancia; var m = typeof(PipaVerse.CicloDiaNoite).GetMethod("PassarHora", BindingFlags.NonPublic | BindingFlags.Instance);
    var pH = typeof(PipaVerse.CicloDiaNoite).GetProperty("Hora", BindingFlags.Public | BindingFlags.Static);
    float hVolta = H; pH.SetValue(null, 5f); double s = 0, sDia = -1; float dt = 1f / 60f; var arg = new object[] { dt }; float ant = 5f; int marcas = 0; var sb = new StringBuilder();
    for (int i = 0; i < 400000; i++) { m.Invoke(ci, arg); s += dt; float h = H;
      if ((int)h != (int)ant) { marcas++; if ((int)h % 2 == 1 || (int)h == 0) sb.Append($"{(int)h:00}h@{s / 60:F2}min "); }
      if (sDia < 0 && h >= 19f) sDia = s;
      if (sDia >= 0 && h >= 5f && ant < 5f) break; ant = h; }
    L($"CICLO SIMULADO (PassarHora real, dt 1/60 s): dia 05h→19h = {sDia / 60:F2} min reais; noite 19h→05h = {(s - sDia) / 60:F2} min reais; total {s / 60:F2} min");
    L("tabela hora do jogo × tempo real desde 05h: " + sb);
    PipaVerse.CicloDiaNoite.DefinirHora(hVolta); L("fim; hora devolvida: " + Est()); }
}
