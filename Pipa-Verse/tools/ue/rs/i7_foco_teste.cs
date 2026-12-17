// 11/11/2026 agente item7 (foco/controles) — EM PLAY: simula sair da janela e voltar (o mesmo caminho do Application.focusChanged do
// player: InputManager.OnFocusChanged false/true) e mede se o jogador anda (W) e pula (Espaço) antes e depois. Também pode simular
// o Windows soltando a trava do mouse ao perder o foco (arquivo i7_arg.txt contendo "solta_cursor").
// Resultado em production/qa/evidence/foco-controles-2026-11-11/teste_<rotulo>.txt (+ foto no fim).
using UnityEngine; using UnityEditor; using UnityEngine.InputSystem; using UnityEngine.InputSystem.LowLevel;
using System.Reflection; using System.Text;
public static class Script {
  const string DIR = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/foco-controles-2026-11-11/";
  static StringBuilder sb; static double t0; static int fase; static Vector3 pIni; static float yMax, yBase; static string rotulo; static bool soltaCursor, travaAntes;
  static MethodInfo onFocus, invokeApp; static object manager;
  static Object jogo; static PipaVerse.Jogador jog;
  static FieldInfo fEntrada, fEver, fTela;
  public static string Run() {
    if (!EditorApplication.isPlaying) return "ERRO: fora do Play";
    System.IO.Directory.CreateDirectory(DIR);
    string arg = System.IO.File.Exists(DIR + "i7_arg.txt") ? System.IO.File.ReadAllText(DIR + "i7_arg.txt").Trim() : "base";
    rotulo = arg.Split(' ')[0]; soltaCursor = arg.Contains("solta_cursor"); travaAntes = arg.Contains("trava_antes");
    manager = typeof(InputSystem).GetField("s_Manager", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
    onFocus = manager.GetType().GetMethod("OnFocusChanged", BindingFlags.NonPublic | BindingFlags.Instance);
    // o mesmo evento que o player dispara (Application.focusChanged): chega no Input System E em quem mais estiver inscrito
    invokeApp = typeof(Application).GetMethod("InvokeFocusChanged", BindingFlags.NonPublic | BindingFlags.Static);
    jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); jog = Object.FindFirstObjectByType<PipaVerse.Jogador>();
    if (!jogo || !jog || onFocus == null) return $"ERRO: jogo {(bool)jogo} jogador {(bool)jog} onFocus {(onFocus != null)}";
    var bf = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public;
    for (var t = jogo.GetType(); t != null && (fEntrada == null || fEver == null || fTela == null); t = t.BaseType) {
      fEntrada ??= t.GetField("entrada", bf | BindingFlags.DeclaredOnly); fEver ??= t.GetField("everLocked", bf | BindingFlags.DeclaredOnly); fTela ??= t.GetField("tela", bf | BindingFlags.DeclaredOnly); }
    sb = new StringBuilder($"teste {rotulo} (solta_cursor={soltaCursor}) — {System.DateTime.Now:dd/MM HH:mm:ss}\n");
    Estado("inicio");
    fase = 0; t0 = EditorApplication.timeSinceStartup;
    EditorApplication.update -= Passo; EditorApplication.update += Passo;
    return "rodando " + rotulo;
  }
  static void Tecla(params Key[] k) { var kb = Keyboard.current; if (kb == null) return; InputSystem.QueueStateEvent(kb, new KeyboardState(k)); InputSystem.Update(); }
  static void Estado(string onde) {
    var kb = Keyboard.current; var m = Mouse.current; var e = fEntrada?.GetValue(jogo) as PipaVerse.Entrada;
    sb.AppendLine($"[{EditorApplication.timeSinceStartup - t0:F2}s] {onde}: teclado enabled={kb?.enabled} bg={(kb != null && (bool)typeof(InputDevice).GetProperty("disabledWhileInBackground", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(kb))} W={kb?.wKey.isPressed} alt={kb?.altKey.isPressed} | mouse enabled={m?.enabled}"
      + $" | Cursor {Cursor.lockState} visível {Cursor.visible} | pointerLocked={e?.pointerLocked} touch={e?.touchMode} everLocked={fEver?.GetValue(jogo)} tela={fTela?.GetValue(jogo)} digitando={PipaVerse.Entrada.Digitando}"
      + $" moveY={e?.acoes.moveY} | timeScale {Time.timeScale} | jogador {jog.Posicao:F2} chão={jog.grounded}");
  }
  static void Foco(bool f) { if (invokeApp != null) invokeApp.Invoke(null, new object[] { f }); else onFocus.Invoke(manager, new object[] { f }); sb.AppendLine($"  foco={f} via {(invokeApp != null ? "Application.InvokeFocusChanged" : "InputManager.OnFocusChanged")}"); }
  static double T => EditorApplication.timeSinceStartup - t0;
  static void Passo() {
    if (!EditorApplication.isPlaying) { EditorApplication.update -= Passo; return; }
    switch (fase) {
      case 0: if (T < 0.5) return; pIni = jog.Posicao; Tecla(Key.W); Estado("ANTES: W apertado"); fase = 1; return;
      case 1: if (T < 2.0) { Tecla(Key.W); return; } Estado("ANTES: W 1,5 s"); sb.AppendLine($"  ANDOU ANTES {Vector3.Distance(Flat(pIni), Flat(jog.Posicao)):F2} m"); Tecla(); fase = 2; return;
      case 2: if (T < 2.6) return;
        if (travaAntes) { (fEntrada.GetValue(jogo) as PipaVerse.Entrada).TravarMouse(); Estado("jogando com o mouse travado"); }
        Tecla(Key.LeftAlt, Key.Tab);   // o Alt+Tab começa dentro da janela
        Foco(false);
        if (soltaCursor) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }   // o Windows solta a trava ao perder o foco
        Estado("PERDEU O FOCO"); fase = 3; return;
      case 3: if (T < 4.0) return; Foco(true); Estado("VOLTOU O FOCO"); fase = 4; return;
      case 4: if (T < 4.5) return;
        Estado("antes do clique: cartão 'Clique para jogar' visível=" + Cartao() + " recapturar=" + Recap());
        if (soltaCursor || travaAntes) { var m = Mouse.current; InputSystem.QueueStateEvent(m, new MouseState { position = new Vector2(Screen.width / 2f, Screen.height / 2f) }.WithButton(MouseButton.Left)); }
        fase = 5; return;
      case 5: if (T < 4.7) return;
        if (soltaCursor || travaAntes) { var m = Mouse.current; InputSystem.QueueStateEvent(m, new MouseState { position = new Vector2(Screen.width / 2f, Screen.height / 2f) }); Estado("depois do clique: cartão visível=" + Cartao() + " recapturar=" + Recap()); }
        pIni = jog.Posicao; Tecla(Key.W); Estado("DEPOIS: W apertado"); fase = 6; return;
      case 6: if (T < 6.2) { Tecla(Key.W); return; } Estado("DEPOIS: W 1,5 s"); sb.AppendLine($"  ANDOU DEPOIS {Vector3.Distance(Flat(pIni), Flat(jog.Posicao)):F2} m"); Tecla(); fase = 7; return;
      case 7: if (T < 6.8) return; yBase = jog.Posicao.y; yMax = yBase; InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(Key.Space)); fase = 8; return;
      case 8: yMax = Mathf.Max(yMax, jog.Posicao.y); if (T < 7.0) return; Tecla(); if (T < 7.8) return;
        sb.AppendLine($"  PULO DEPOIS: subiu {yMax - yBase:F2} m"); Estado("fim");
        ScreenCapture.CaptureScreenshot(DIR + "teste_" + rotulo + ".png");
        System.IO.File.WriteAllText(DIR + "teste_" + rotulo + ".txt", sb.ToString());
        EditorApplication.update -= Passo; fase = 99; return;
    }
  }
  static string Cartao() { var h = Object.FindFirstObjectByType<PipaVerse.UI.HudUI>(); var f = h ? typeof(PipaVerse.UI.HudUI).GetField("start", BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public) : null; var c = f?.GetValue(h) as Component; return c ? c.gameObject.activeInHierarchy.ToString() : "?"; }
  static string Recap() { var e = fEntrada.GetValue(jogo) as PipaVerse.Entrada; var f = typeof(PipaVerse.Entrada).GetField("recapturarMouse"); return f != null ? f.GetValue(e).ToString() : "(campo não existe)"; }
  static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0, v.z);
}
