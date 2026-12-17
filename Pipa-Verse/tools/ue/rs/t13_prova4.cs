// t13_prova4 (13/11 Fase D, rodada 4): eixo fixo no mundo (perpendicular ao vento), não o da câmera que segue a pipa. Saída prova4.txt.
// t13_prova3 (13/11 Fase C, rodada 3): lança como o jogador — espera 4 s e dá linha em pulsos. Saída prova3.txt.
// t13_prova2 (12/11 Fase B, rodada 2): chão seco/aberto, 11 h, diálogo fechado, pipa confirmada no ar. Saída prova2.txt.
// t13 (12/11/2026) — PROVA dentro de um Play JÁ ABERTO com a cidade carregada (não entra/sai do Play, não grava .cs, não mexe no save).
// Pipa do jogador no ar (lança e dá linha se não estiver), mouse REAL pelo Input System (delta do Mouse escrito no passo Dynamic,
// como o a9_zb faz com o teclado), SEM clique: 4 s parado, 1,5 s mouse para a DIREITA, 3 s parado, 1,5 s para a ESQUERDA, 3 s parado.
// Mede o lado da pipa (graus em volta da mão e metros no eixo direito da câmera), mão da linha e steer. Fotos ScreenCapture.
// Saída: tools/agentes_12-11/t13_pipa_mouse/prova.txt e fotos/t13_*.png. Uso: bash rs.sh t13_prova.cs 60 (o teste segue ~30–50 s sozinho).
using System.Collections; using System.Reflection; using System.Text; using UnityEngine;
using UnityEngine.InputSystem; using UnityEngine.InputSystem.LowLevel;
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  const string D = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t13_pipa_mouse/";
  const float PX_S = 450f;   // px de mouse por segundo (gesto lateral normal)
  static StringBuilder rel = new StringBuilder();
  static float vx; static bool injetado; static int quadrosComDelta;
  static void Log(string s) { rel.AppendLine(s); System.IO.File.WriteAllText(D + "prova4.txt", rel.ToString()); }
  static IEnumerator Esperar(float s) { for (float t = 0; t < s; t += Time.deltaTime) yield return null; }
  static IEnumerator Foto(string nome) { yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot(D + "fotos/t13_r4_" + nome.Substring(4) + ".png"); yield return null; }
  static float Rumo(PipaVerse.Pipa p) { var a = p.position - p.Ancora; return Mathf.Atan2(a.x, a.z) * Mathf.Rad2Deg; }
  static Vector3 eixo = Vector3.right;   // fixo no mundo: horizontal, perpendicular ao vento (direita de quem olha a favor do vento)
  static float Direita(PipaVerse.Pipa p) => Vector3.Dot(p.position - p.Ancora, eixo);

  // mouse real: no passo Dynamic do Input System o Mouse recebe o delta deste quadro (vx px/s · dt), sem botão apertado
  static void AntesDoInput() {
    var m = Mouse.current; if (m == null) return;
    if (!Application.isPlaying) { InputSystem.onBeforeUpdate -= AntesDoInput; return; }
    if (InputState.currentUpdateType != InputUpdateType.Dynamic) return;
    var st = new MouseState { position = m.position.ReadValue(), delta = new Vector2(vx * Mathf.Max(Time.unscaledDeltaTime, 1f / 240f), 0f) };
    InputState.Change(m, st, InputUpdateType.Dynamic);
  }

  public static string Run() {
    if (!Application.isPlaying) return "fora do Play — a prova roda dentro do Play já aberto com a cidade";
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (jogo == null) return "sem Jogo";
    System.IO.Directory.CreateDirectory(D + "fotos");
    InputSystem.onBeforeUpdate -= AntesDoInput; InputSystem.onBeforeUpdate += AntesDoInput;
    jogo.StartCoroutine(Rot(jogo)); return "prova t13 (rodada 4) começou (~50–90 s) → " + D + "prova4.txt";
  }

  static IEnumerator Fase(PipaVerse.Jogo jogo, PipaVerse.Pipa p, object ent, float s, float px, string nome) {
    var tj = typeof(PipaVerse.Jogo); var fMao = tj.GetField("maoLinha", F);
    var fDx = ent.GetType().GetField("mouseLinhaDX"); var fLock = ent.GetType().GetField("pointerLocked");
    float r0 = Rumo(p), d0 = Direita(p), maoMax = 0f, steerMax = 0f; int auto = 0, n = 0; bool lockOk = true;
    vx = px;
    for (float t = 0; t < s; t += Time.deltaTime) {
      Cursor.lockState = CursorLockMode.Locked;                       // como no jogo (mouse travado); o Entrada lê o Cursor a cada quadro
      if (px != 0f && Mouse.current != null && Mathf.Abs(Mouse.current.delta.ReadValue().x) > 0.01f) quadrosComDelta++;
      float mao = (float)fMao.GetValue(jogo); if (Mathf.Abs(mao) > Mathf.Abs(maoMax)) maoMax = mao;
      if (Mathf.Abs(p.direcaoPedida) > Mathf.Abs(steerMax)) steerMax = p.direcaoPedida;
      if (p.segurandoAuto) auto++; n++;
      lockOk &= (bool)fLock.GetValue(ent);
      yield return null;
    }
    vx = 0f;
    float dr = Mathf.DeltaAngle(r0, Rumo(p)), dd = Direita(p) - d0;
    Log($"[{nome}] {s:0.0} s, mouse {px:+0;-0;0} px/s sem clique: lado {dr:+0.0;-0.0}° | {dd:+0.0;-0.0} m p/ a direita da câmera | mão da linha máx {maoMax:+0.00;-0.00} | steer máx {steerMax:+0.00;-0.00} | piloto segurando {100f * auto / Mathf.Max(1, n):0}% | mouse travado {(lockOk ? "sim" : "NÃO")} | estado {p.state}");
    resultado[nome] = dd;
  }
  static readonly System.Collections.Generic.Dictionary<string, float> resultado = new System.Collections.Generic.Dictionary<string, float>();

  static IEnumerator Rot(PipaVerse.Jogo jogo) {
    rel.Clear(); resultado.Clear(); quadrosComDelta = 0;
    var tj = typeof(PipaVerse.Jogo);
    var pipa = (PipaVerse.Pipa)tj.GetField("pipa", F).GetValue(jogo);
    var jog = (PipaVerse.Jogador)tj.GetField("jogador", F).GetValue(jogo);
    var ent = tj.GetField("entrada", F).GetValue(jogo);
    bool emp = (bool)tj.GetField("empinando", F).GetValue(jogo);
    Log($"t13 prova {System.DateTime.Now:HH:mm:ss} — patch no Jogo.cs: {(tj.GetField("mouseParadoT", F) != null ? "SIM (depois)" : "NÃO (antes)")}");
    var dlg = tj.GetField("dialogo", F).GetValue(jogo) as PipaVerse.Demo.Dialogo; bool tinhaDlg = dlg != null && dlg.Ativo; if (tinhaDlg) dlg.Cancelar();
    if (dlg != null && dlg.Ativo) { Log("diálogo continua aberto: rode db_modo_livre.cs e fechar_dialogo.cs antes"); Log("FIM (erro)"); yield break; }
    PipaVerse.CicloDiaNoite.DefinirHora(11f);
    Vector3 lugar = new Vector3(385.8f, 3.2f, 65.3f);
    if (UnityEngine.AI.NavMesh.SamplePosition(lugar, out var nh, 10f, UnityEngine.AI.NavMesh.AllAreas)) lugar = nh.position;
    bool teto = Physics.Raycast(lugar + Vector3.up * 2.2f, Vector3.up, 40f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore);
    if (pipa.Active) pipa.Guardar(); tj.GetField("empinando", F).SetValue(jogo, false);
    jog.Teleportar(lugar + Vector3.up * 0.05f); yield return Esperar(1.5f);
    Log($"diálogo aberto no início={tinhaDlg} (fechado); jogador em {jog.Posicao.ToString("F1")} nadando={jog.Nadando} teto acima={teto} hora 11");
    if (jog.Nadando) { Log("PROVA INVÁLIDA: jogador na água"); Log("FIM (erro)"); yield break; }
    for (int tent = 0; tent < 2 && !(pipa.state == PipaVerse.EstadoPipa.Voando && pipa.AlturaAcimaDaMao() >= 8f); tent++) {
      if (pipa.Active) pipa.Guardar(); tj.GetField("empinando", F).SetValue(jogo, false); yield return Esperar(0.5f);
      pipa.Lancar(jog.PosicaoMao()); tj.GetField("empinando", F).SetValue(jogo, true);
      yield return Esperar(4f);                                   // sobe sozinha com a linha curta (sem afrouxar)
      for (float t = 0; t < 30f && pipa.state == PipaVerse.EstadoPipa.Voando && pipa.AlturaAcimaDaMao() < 12f && pipa.lineLength < 35f; t += 2.5f) {
        PipaVerse.Jogo.SoltarTeste = true; yield return Esperar(1f); PipaVerse.Jogo.SoltarTeste = null; yield return Esperar(1.5f); }
      PipaVerse.Jogo.SoltarTeste = null; yield return Esperar(2f);
      Log($"tentativa {tent + 1}: pipa {pipa.state}, linha {pipa.lineLength:0.0} m, altura {pipa.AlturaAcimaDaMao():0.0} m");
    }
    if (!(pipa.state == PipaVerse.EstadoPipa.Voando && pipa.AlturaAcimaDaMao() >= 8f)) { Log("PROVA INVÁLIDA: a pipa não ficou no ar (>= 8 m)"); InputSystem.onBeforeUpdate -= AntesDoInput; Log("FIM (erro)"); yield break; }
    var vt = tj.GetField("vento", F).GetValue(jogo) as PipaVerse.Vento; var wd = vt != null ? vt.DirecaoBase() : Vector3.forward; wd.y = 0f;
    eixo = Vector3.Cross(Vector3.up, wd.normalized).normalized;
    Log($"eixo fixo da medida (perpendicular ao vento) = {eixo.ToString("F2")}; 'm p/ a direita da câmera' abaixo = metros nesse eixo do mundo");
    Log($"pipa {pipa.state}, linha {pipa.lineLength:0.0} m, altura {pipa.AlturaAcimaDaMao():0.0} m, automatico={pipa.automatico}");
    yield return Fase(jogo, pipa, ent, 4f, 0f, "parado (antes)");
    yield return Foto("t13_1_antes_do_mouse");
    yield return Fase(jogo, pipa, ent, 1.5f, PX_S, "mouse DIREITA");
    yield return Fase(jogo, pipa, ent, 3f, 0f, "parado depois da direita");
    yield return Foto("t13_2_depois_mouse_direita");
    yield return Fase(jogo, pipa, ent, 1.5f, -PX_S, "mouse ESQUERDA");
    yield return Fase(jogo, pipa, ent, 3f, 0f, "parado depois da esquerda");
    yield return Foto("t13_3_depois_mouse_esquerda");
    InputSystem.onBeforeUpdate -= AntesDoInput;
    float dir = resultado["mouse DIREITA"] + resultado["parado depois da direita"];
    float esq = resultado["mouse ESQUERDA"] + resultado["parado depois da esquerda"];
    Log($"quadros com delta do mouse lido pelo Input System: {quadrosComDelta}");
    bool ok = Mathf.Abs(dir) > 2f && Mathf.Abs(esq) > 2f && Mathf.Sign(dir) != Mathf.Sign(esq);
    Log($"RESULTADO: direita {dir:+0.0;-0.0} m, esquerda {esq:+0.0;-0.0} m → {(ok ? "OK: a pipa muda de direção com o mouse (sem clique)" : "FALHOU: a pipa não seguiu o mouse")}"
      + (ok ? (dir > 0f ? " — e vai para o mesmo lado do mouse na tela" : " — ATENÇÃO: lado da tela invertido") : ""));
    Log("fotos: " + D + "fotos/t13_r4_1_antes_do_mouse.png, t13_r4_2_depois_mouse_direita.png, t13_r4_3_depois_mouse_esquerda.png");
    Log("FIM");
  }
}
