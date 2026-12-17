// 10/12/2026 (Eduardo, áudio 12.48.31) — puxada do Espaço com o mouse dirigindo. Entrada DE VERDADE: Espaço do teclado tocado 3×/s e o
// mouse (delta) com o cursor preso, pelo Input System (InputState em onBeforeUpdate). Praça do Vento, pipa do jogador com 50 m.
// Fase A (sem contato): cada fase dá linha até 50 m, espera 3 s parada, toca 2,5 s e mede no plano da pipa (lado/cima) a velocidade
// média, o ângulo abaixo da horizontal, a menor altura acima da mão e se bateu no chão. Fase B (contato): o piloto de teste cruza a
// pipa com a de uma criança parada; depois a mão volta ao jogador: Espaço + mouse para o lado que EMPURRA a outra linha (de baixo =
// cima; de cima = baixo) por 6 s — conta se soltou sem corte (SaidasSemCorte), passos empurrando (EmpurroesContato) e se cortou.
// Grava puxada.txt (ARQ). Um rótulo por rodada: puxada.txt recebe "RODADA <rot>".
using System.Linq; using System.Reflection; using System.Collections.Generic; using UnityEngine; using UnityEditor;
using UnityEngine.InputSystem; using UnityEngine.InputSystem.LowLevel; using PipaVerse; using PipaVerse.Demo;
public static class Script {
  const string ARQ = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-10/puxada_mouse/play/puxada.txt";
  const BindingFlags F = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
  static object G(object o, string n) { for (var t = o.GetType(); t != null; t = t.BaseType) { var f = t.GetField(n, F); if (f != null) return f.GetValue(o); var p = t.GetProperty(n, F); if (p != null) return p.GetValue(o); } return null; }
  static void S(object o, string n, object v) { for (var t = o.GetType(); t != null; t = t.BaseType) { var f = t.GetField(n, F); if (f != null) { f.SetValue(o, v); return; } } }
  static void Log(string s) { System.IO.File.AppendAllText(ARQ, s + "\n"); }
  static Jogo j; static Jogador jog; static Pipa p; static Missao mis; static object comb;
  static int fase; static double t0; static int etapa; static bool espaco, cursorPreso; static Vector2 mouse;
  // medidas da fase
  static int n, chao; static float sLado, sCima, minAlt, sVel; static string nomeFase;
  static Pipa alvo; static int saidas0, emp0, puxoes0; static string papel;
  static EditorApplication.CallbackFunction cb;
  static readonly string[] FASES = { "A0 Espaço sem mexer o mouse", "A1 Espaço + mouse para CIMA", "A2 Espaço + mouse para BAIXO", "A3 Espaço + mouse para a DIREITA", "A4 Espaço + mouse para a ESQUERDA" };
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    EstadoDemo.SemGravar = true;
    j = Object.FindFirstObjectByType<Jogo>(); mis = Object.FindFirstObjectByType<Missao>(); jog = mis.jogador; p = (Pipa)G(j, "pipa");
    comb = G(mis, "combate");
    var cc = jog.GetComponent<CharacterController>(); cc.enabled = false; jog.transform.position = new Vector3(743f, 0.54f, 14f); cc.enabled = true;
    Log($"RODADA {System.DateTime.Now:HH:mm:ss} jogador em {jog.transform.position} pipa.PuxadaEspaco existe={typeof(Pipa).GetProperty("PuxadaEspaco") != null}");
    fase = 0; etapa = -1; t0 = EditorApplication.timeSinceStartup + 20.0;   // 20 s: setor da praça carregar
    InputSystem.onBeforeUpdate -= B; InputSystem.onBeforeUpdate += B;
    if (cb != null) EditorApplication.update -= cb; cb = Passo; EditorApplication.update += cb;
    return "instalado";
  }
  static float proxToque;
  // 10/12/2026: o Unity roda sem foco (Application.isFocused=False) e o Input System ignora o teclado/mouse injetados assim (rodada
  // 13:57: 0 puxões). O Espaço vai pelo gancho do próprio jogo (Jogo.ToqueEspacoTeste = 1 toque; RecolherSegurandoTeste=false = solto)
  // e o mouse pelo campo que a Entrada lê empinando (entrada.mouseLinhaDX/DY, px no quadro) — o mesmo caminho do mouse real dali em diante.
  static void B() {
    if (!Application.isPlaying) { Fim(); return; }
    var en = G(j, "entrada");
    if (espaco)
    {
      Jogo.RecolherSegurandoTeste = false;
      if (Time.time >= proxToque) { Jogo.ToqueEspacoTeste = true; proxToque += 0.333f; }
    }
    if (en != null && mouse != Vector2.zero)
    {
      var fx = en.GetType().GetField("mouseLinhaDX", F); var fy = en.GetType().GetField("mouseLinhaDY", F);
      fx.SetValue(en, (float)fx.GetValue(en) + mouse.x);
      if (fy != null) fy.SetValue(en, (float)fy.GetValue(en) + mouse.y);
    }
  }
  static void Fim() { InputSystem.onBeforeUpdate -= B; espaco = false; mouse = Vector2.zero; cursorPreso = false; Jogo.RecolherSegurandoTeste = null; Jogo.SoltarTeste = null; Jogo.PilotoTeste = false; Jogo.AlvoPilotoTeste = null; CerebroEmpinador.Ligado = true; if (cb != null) EditorApplication.update -= cb; cb = null; }
  static float Alt() => p.position.y - p.Ancora.y;
  static void Passo() {
    if (!Application.isPlaying) { Fim(); return; }
    double t = EditorApplication.timeSinceStartup - t0;
    if (t < 0) return;
    if (p.Active && !Jogo.PilotoTeste) S(j, "empinando", true);   // o Espaço só é da pipa com o jogo em "empinando"
    if (etapa == -1) { CerebroEmpinador.Ligado = false; if (!p.Active) { p.Lancar(jog.PosicaoMao()); S(j, "empinando", true); } cursorPreso = true; etapa = 0; t0 = EditorApplication.timeSinceStartup; return; }
    if (fase < FASES.Length)
    {
      if (etapa == 0)
      {
        if (p.state != EstadoPipa.Voando) { if (p.state != EstadoPipa.Recolhendo) { p.Lancar(jog.PosicaoMao()); S(j, "empinando", true); } return; }
        // sobe pelo piloto de teste (a IA das crianças): lançada ali e só dando linha ela não sobe, nem no código antigo (rodada 13:46)
        Jogo.AlvoPilotoTeste = null; Jogo.PilotoTeste = true;
        if ((int)(t / 10) != (int)((t - Time.deltaTime) / 10)) Log($"   preparo t={t:0} linha {p.lineLength:0.0} altura {Alt():0.0} taut {p.taut:0.00} vento {mis.vento.velocidade:0.0} estado {p.state}");
        if ((p.lineLength >= 35f && Alt() > 18f) || t > 90) { Jogo.SoltarTeste = null; Jogo.PilotoTeste = false; etapa = 1; t0 = EditorApplication.timeSinceStartup; }
        return;
      }
      if (etapa == 1) { if (t > 3.0) { etapa = 2; t0 = EditorApplication.timeSinceStartup; n = chao = 0; sLado = sCima = sVel = 0; minAlt = 999; nomeFase = FASES[fase]; espaco = true; proxToque = Time.time; puxoes0 = p.puxoesCombate; Log($"{nomeFase}: começo linha {p.lineLength:0.0} m altura {Alt():0.0} m estado {p.state}"); } return; }
      if (etapa == 2)
      {
        mouse = fase == 1 ? (t < 0.5 ? new Vector2(0, 6) : Vector2.zero) : fase == 2 ? (t < 0.5 ? new Vector2(0, -6) : Vector2.zero)
              : fase == 3 ? new Vector2(4, 0) : fase == 4 ? new Vector2(-4, 0) : Vector2.zero;
        if (p.state != EstadoPipa.Voando) chao++;
        else if (t > 0.6)
        {
          var side = (Vector3)G(p, "side"); var up = (Vector3)G(p, "upPerp");
          // lado do jogador: + = direita de quem olha a pipa (side aponta para a direita de quem empina? mede o sinal pelo x da câmera)
          float direita = Vector3.Dot(side, Camera.main.transform.right) >= 0f ? 1f : -1f;
          sLado += Vector3.Dot(p.velocity, side) * direita; sCima += Vector3.Dot(p.velocity, up); sVel += p.velocity.magnitude; n++;
          minAlt = Mathf.Min(minAlt, Alt());
        }
        if (t > 2.5)
        {
          espaco = false; mouse = Vector2.zero; Jogo.RecolherSegurandoTeste = null;
          float l = n > 0 ? sLado / n : 0, c = n > 0 ? sCima / n : 0;
          float ang = Mathf.Atan2(-c, Mathf.Abs(l)) * Mathf.Rad2Deg;
          Log($"   puxões do Espaço na pipa: {p.puxoesCombate - puxoes0}; espaço={((ControleEspacoPipa)G(j, "espacoPipa"))?.Estado}");
          Log($"   → velocidade média no plano: lado {l:+0.0;-0.0} m/s (+ = direita na tela), cima {c:+0.0;-0.0} m/s; {(ang >= 0 ? "abaixo" : "acima")} da horizontal {Mathf.Abs(ang):0} graus; rapidez {(n > 0 ? sVel / n : 0):0.0} m/s; menor altura acima da mão {minAlt:0.0} m; fim: altura {Alt():0.0} m linha {p.lineLength:0.0} m estado {p.state}; quadros fora do ar {chao}; PuxadaEspaco no fim={G(p, "PuxadaEspaco")}");
          if (p.state != EstadoPipa.Voando) Log("   (pipa saiu do ar: relança)");
          fase++; etapa = 0; t0 = EditorApplication.timeSinceStartup;
        }
        return;
      }
    }
    // ---------------- fase B: contato com a linha de uma criança (3 tentativas)
    if (fase >= FASES.Length && fase < FASES.Length + 3)
    {
      int tent = fase - FASES.Length + 1;
      if (etapa == 0)
      {
        if (p.state != EstadoPipa.Voando) { if (p.state != EstadoPipa.Recolhendo) { p.Lancar(jog.PosicaoMao()); S(j, "empinando", true); } return; }
        var kids = ((System.Collections.IEnumerable)G(mis, "praca_")).Cast<object>().Where(e => (int)G(e, "grupo") == 0).Select(e => (Pipa)G(e, "kite")).Where(k => k.state == EstadoPipa.Voando).ToList();
        alvo = kids.OrderBy(k => Vector3.Distance(k.Ancora, jog.transform.position)).FirstOrDefault();
        if (alvo == null) { Log("B: sem criança no ar"); Fim(); return; }
        Jogo.AlvoPilotoTeste = alvo; Jogo.PilotoTeste = true;
        Log($"B{tent}: piloto de teste vai cruzar com {alvo.owner} (linha {alvo.lineLength:0} m, altura {alvo.position.y - alvo.Ancora.y:0} m)");
        etapa = 1; t0 = EditorApplication.timeSinceStartup; return;
      }
      var cruz = (System.Collections.IDictionary)G(comb, "cruzados");
      object meu = null; foreach (var v in cruz.Values) { var a = (Pipa)G(v, "top"); var b = (Pipa)G(v, "baixo"); if (a == p || b == p) meu = v; }
      if (etapa == 1)
      {
        if (p.state != EstadoPipa.Voando) { Log($"B{tent}: minha pipa saiu do ar antes de cruzar ({p.state})"); fase++; etapa = 0; t0 = EditorApplication.timeSinceStartup; return; }
        if (meu != null)
        {
          papel = (Pipa)G(meu, "baixo") == p ? "BAIXO" : "CIMA";
          espaco = true; proxToque = Time.time;   // a puxada começa no 2º toque; o piloto segura até lá
          etapa = 2; t0 = EditorApplication.timeSinceStartup; return;
        }
        if (t > 60) { Log($"B{tent}: não cruzou em 60 s"); fase++; etapa = 0; t0 = EditorApplication.timeSinceStartup; }
        return;
      }
      if (etapa == 2)
      {
        if ((bool)G(p, "PuxadaEspaco") || t > 1.5)
        {
          Jogo.PilotoTeste = false; Jogo.AlvoPilotoTeste = null; S(j, "empinando", true);
          saidas0 = (int)G(comb, "SaidasSemCorte"); var e = G(comb, "EmpurroesContato"); emp0 = e != null ? (int)e : 0;
          Log($"B{tent}: cruzou com {alvo.owner}; minha linha está por {papel}; {(meu != null ? "ainda cruzadas" : "JÁ SOLTARAM antes da mão voltar")} quando a puxada começou ({t:0.0} s) → Espaço + mouse para {(papel == "BAIXO" ? "CIMA" : "BAIXO")} (empurra a outra)");
          etapa = 3; t0 = EditorApplication.timeSinceStartup;
        }
        return;
      }
      if (etapa == 3)
      {
        mouse = t < 0.5 ? new Vector2(0, papel == "BAIXO" ? 6 : -6) : Vector2.zero;
        bool acabou = meu == null || p.state != EstadoPipa.Voando || alvo.state != EstadoPipa.Voando;
        if (acabou || t > 8)
        {
          espaco = false; mouse = Vector2.zero; Jogo.RecolherSegurandoTeste = null;
          int saidas = (int)G(comb, "SaidasSemCorte") - saidas0; var e = G(comb, "EmpurroesContato"); int emp = (e != null ? (int)e : 0) - emp0;
          Log($"B{tent}: depois de {t:0.0} s: cruzamento {(meu != null ? "AINDA PRESO" : "acabou")}; soltou sem corte {saidas}x; passos empurrando {emp}; minha pipa {p.state}, a dele {alvo.state}; desgaste meu {p.lineWear:0.00} dele {alvo.lineWear:0.00}");
          fase++; etapa = 0; t0 = EditorApplication.timeSinceStartup + 4.0;
        }
        return;
      }
    }
    if (fase >= FASES.Length + 3) { Log("FIM"); Fim(); }
  }
}
