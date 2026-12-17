// 10/12/2026 (CQ: provar com teclado e mouse FÍSICOS) — este script NÃO injeta entrada nenhuma. Só prepara (jogador na Praça do Vento,
// pipa subida pelo piloto até ~35 m de linha) e MEDE. O Espaço e o mouse vêm do teclado/mouse de verdade (SendInput do Windows, janela
// do Unity em foco, fisico/entrada.ps1). A fase em curso é lida de fase_fisico.txt (escrita pelo condutor); "-" = não medir.
// Grava puxada_fisico.txt: por fase, velocidade média no plano da pipa (lado/cima), ângulo, menor altura, puxões do Espaço contados pelo
// jogo, soma do mouse vertical que chegou à Entrada (mouseLinhaDY) e Application.isFocused.
using System.Reflection; using UnityEngine; using UnityEditor; using PipaVerse; using PipaVerse.Demo;
public static class Script {
  const string DIR = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-10/puxada_mouse/play/";
  const string ARQ = DIR + "puxada_fisico.txt", FASE = DIR + "fase_fisico.txt";
  const BindingFlags F = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
  static object G(object o, string n) { for (var t = o.GetType(); t != null; t = t.BaseType) { var f = t.GetField(n, F); if (f != null) return f.GetValue(o); var p = t.GetProperty(n, F); if (p != null) return p.GetValue(o); } return null; }
  static void S(object o, string n, object v) { for (var t = o.GetType(); t != null; t = t.BaseType) { var f = t.GetField(n, F); if (f != null) { f.SetValue(o, v); return; } } }
  static void Log(string s) { System.IO.File.AppendAllText(ARQ, s + "\n"); }
  static Jogo j; static Jogador jog; static Pipa p; static Missao mis; static object en;
  static int etapa; static double t0, proxFase; static string fase = "-";
  static int n, puxoes0, nPux; static float sLado, sCima, minAlt, sDY, sDX, maoMin, maoMax; static bool focoTodo, travaTodo;
  static EditorApplication.CallbackFunction cb;
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    EstadoDemo.SemGravar = true;
    j = Object.FindFirstObjectByType<Jogo>(); mis = Object.FindFirstObjectByType<Missao>(); jog = mis.jogador; p = (Pipa)G(j, "pipa"); en = G(j, "entrada");
    var cc = jog.GetComponent<CharacterController>(); cc.enabled = false; jog.transform.position = new Vector3(743f, 0.54f, 14f); cc.enabled = true;
    System.IO.File.WriteAllText(FASE, "-");
    Log($"RODADA {System.DateTime.Now:HH:mm:ss} (entrada física; script só mede)");
    etapa = -1; t0 = EditorApplication.timeSinceStartup + 20.0;
    if (cb != null) EditorApplication.update -= cb; cb = Passo; EditorApplication.update += cb;
    return "instalado";
  }
  static void Fim() { Jogo.PilotoTeste = false; Jogo.AlvoPilotoTeste = null; CerebroEmpinador.Ligado = true; if (cb != null) EditorApplication.update -= cb; cb = null; }
  static float Alt() => p.position.y - p.Ancora.y;
  static void Fecha() {
    float l = n > 0 ? sLado / n : 0, c = n > 0 ? sCima / n : 0; float ang = Mathf.Atan2(-c, Mathf.Abs(l)) * Mathf.Rad2Deg;
    Log($"{fase}: puxões do Espaço (teclado) {p.puxoesCombate - puxoes0}; mouse que chegou à Entrada dx {sDX:0} dy {sDY:0} px; maoAltura (mouse vertical no jogo) {maoMin:+0.00;-0.00}..{maoMax:+0.00;-0.00}; foco o tempo todo={focoTodo}; cursor travado o tempo todo={travaTodo}; PuxadaEspaco no fim={G(p, "PuxadaEspaco")}");
    Log($"   → lado {l:+0.0;-0.0} m/s (+ = direita na tela), cima {c:+0.0;-0.0} m/s; {(ang >= 0 ? "abaixo" : "acima")} da horizontal {Mathf.Abs(ang):0}°; menor altura acima da mão {minAlt:0.0} m; fim altura {Alt():0.0} m linha {p.lineLength:0.0} m estado {p.state}");
  }
  static void Passo() {
    if (!Application.isPlaying) { Fim(); return; }
    double t = EditorApplication.timeSinceStartup - t0; if (t < 0) return;
    if (p.Active && !Jogo.PilotoTeste) S(j, "empinando", true);
    if (etapa == -1) { CerebroEmpinador.Ligado = false; if (!p.Active) p.Lancar(jog.PosicaoMao()); S(j, "empinando", true); etapa = 0; t0 = EditorApplication.timeSinceStartup; return; }
    if (etapa == 0)
    {
      if (p.state != EstadoPipa.Voando) { if (p.state != EstadoPipa.Recolhendo) { p.Lancar(jog.PosicaoMao()); S(j, "empinando", true); } return; }
      Jogo.AlvoPilotoTeste = null; Jogo.PilotoTeste = true;
      if ((p.lineLength >= 35f && Alt() > 18f) || t > 90) { Jogo.PilotoTeste = false; etapa = 1; Log($"PRONTO linha {p.lineLength:0.0} m altura {Alt():0.0} m"); }
      return;
    }
    if (EditorApplication.timeSinceStartup >= proxFase)
    {
      proxFase = EditorApplication.timeSinceStartup + 0.05;
      string f = "-"; try { f = System.IO.File.ReadAllText(FASE).Trim(); } catch { }
      if (f == "FIM") { if (fase != "-") Fecha(); Log("FIM"); Fim(); return; }
      if (f != fase)
      {
        if (fase != "-") Fecha();
        fase = f;
        if (fase != "-") { n = 0; sLado = sCima = sDY = sDX = 0; maoMin = 9; maoMax = -9; minAlt = 999; puxoes0 = p.puxoesCombate; focoTodo = travaTodo = true; Log($"{fase}: começo altura {Alt():0.0} m linha {p.lineLength:0.0} m"); }
      }
    }
    if (fase == "-") return;
    focoTodo &= Application.isFocused; travaTodo &= Cursor.lockState == CursorLockMode.Locked;
    { var m = G(j, "maoAltura"); if (m != null) { maoMin = Mathf.Min(maoMin, (float)m); maoMax = Mathf.Max(maoMax, (float)m); } }
    if (en != null) { var dy = G(en, "mouseLinhaDY"); var dx = G(en, "mouseLinhaDX"); if (dy != null) sDY += (float)dy; if (dx != null) sDX += (float)dx; }
    if (p.state == EstadoPipa.Voando)
    {
      var side = (Vector3)G(p, "side"); var up = (Vector3)G(p, "upPerp");
      float direita = Vector3.Dot(side, Camera.main.transform.right) >= 0f ? 1f : -1f;
      if ((bool)G(p, "PuxadaEspaco")) { sLado += Vector3.Dot(p.velocity, side) * direita; sCima += Vector3.Dot(p.velocity, up); n++; }
      minAlt = Mathf.Min(minAlt, Alt());
    }
  }
}
