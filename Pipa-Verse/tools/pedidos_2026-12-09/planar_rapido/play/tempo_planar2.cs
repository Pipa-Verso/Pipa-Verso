// 09/12/2026: tempo do 2º aperto do Espaço (segurado) até a pipa abrir e o planador planar, ENTRADA REAL (teclado e controle virtual,
// InputState.Change no passo Dynamic). Um script só, rodadas em sequência: 1 de aquecimento (não conta), 3 teclado + 3 controle com a
// animação de pegar como era (30 q/s) e 3 + 3 como ficou (fpsPegar padrão do componente). Grava tempo_planar2.txt.
using UnityEngine; using UnityEditor; using UnityEngine.InputSystem; using UnityEngine.InputSystem.LowLevel; using PipaVerse;
public static class Script {
  const string ARQ = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-09/planar_rapido/play/tempo_planar2.txt";
  const System.Reflection.BindingFlags BF = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
  static Jogador jog; static Planador pl; static Gamepad gp; static int r; static float padrao; static double c0, esperando; static float tAtivo, tAberta, tPlanando, g0, gAp2 = -1, gAtivo, gPlan, y0, yMax; static int q0; static Vector3 inicio; static Quaternion rotIni; static bool estava; static EditorApplication.CallbackFunction cb;
  // rodada: (fps, controle)
  static float Fps(int i) => i == 0 ? padrao : i <= 6 ? 30f : padrao;
  static bool Ctrl(int i) => i == 0 ? false : ((i - 1) % 6) >= 3;
  const int N = 13;
  static void Log(string s) { System.IO.File.AppendAllText(ARQ, s + "\n"); }
  static bool Apertado(double t) => (t >= 0 && t < 0.10) || (t >= 0.30 && t < 2.0);
  static void FecharFalas() { foreach (var d in Object.FindObjectsByType<PipaVerse.Demo.Dialogo>(FindObjectsSortMode.None)) { var fm = typeof(PipaVerse.Demo.Dialogo).GetField("mostrando", BF); var pr = typeof(PipaVerse.Demo.Dialogo).GetMethod("Proxima", BF); for (int i = 0; i < 20 && (bool)fm.GetValue(d); i++) pr.Invoke(d, new object[] { true }); } }
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    PipaVerse.Demo.EstadoDemo.SemGravar = true; Jogo.DirTeste = null; Jogo.PularSegurandoTeste = null; Jogo.PularTeste = false;
    jog = Object.FindFirstObjectByType<Jogador>(); pl = jog.GetComponent<Planador>(); padrao = pl.fpsPegar; FecharFalas(); inicio = jog.transform.position; rotIni = jog.transform.rotation;
    System.IO.File.WriteAllText(ARQ, $"podePlanar={pl.podePlanar} fpsPegar padrão do componente={padrao} quadros pegar={PoseCalculadaGenies.Quadros("pose_pegar_pipa")}\n");
    gp = InputSystem.AddDevice<Gamepad>("ControleTeste");
    r = 0; c0 = -1; esperando = EditorApplication.timeSinceStartup; InputSystem.onBeforeUpdate -= B; InputSystem.onBeforeUpdate += B;
    if (cb != null) EditorApplication.update -= cb; cb = Medir; EditorApplication.update += cb; return "instalado";
  }
  static void Soltar() { if (Keyboard.current != null) InputState.Change(Keyboard.current, new KeyboardState(), InputUpdateType.Dynamic); if (gp != null) InputState.Change(gp, new GamepadState(), InputUpdateType.Dynamic); }
  static void B() {
    if (!Application.isPlaying) { InputSystem.onBeforeUpdate -= B; return; }
    if (InputState.currentUpdateType != InputUpdateType.Dynamic || c0 < 0) return;
    bool ap = Apertado(EditorApplication.timeSinceStartup - c0);
    if (!Ctrl(r)) InputState.Change(Keyboard.current, ap ? new KeyboardState(Key.Space) : new KeyboardState(), InputUpdateType.Dynamic);
    else InputState.Change(gp, ap ? new GamepadState(GamepadButton.South) : new GamepadState(), InputUpdateType.Dynamic);
  }
  static void Medir() {
    if (!Application.isPlaying || jog == null) { Fim(); return; }
    if (c0 < 0) {
      bool pronto = jog.grounded && !pl.Ativo && EditorApplication.timeSinceStartup - esperando > 2.0;
      if (EditorApplication.timeSinceStartup - esperando > 1.0) FecharFalas();
      if (EditorApplication.timeSinceStartup - esperando > 1.0 && EditorApplication.timeSinceStartup - esperando < 1.2 && (jog.transform.position - inicio).sqrMagnitude > 0.04f) {
        Log($"   pousou em {jog.transform.position} — de volta ao ponto inicial {inicio}");
        var cc = jog.GetComponent<CharacterController>(); cc.enabled = false; jog.transform.SetPositionAndRotation(inicio, rotIni); cc.enabled = true; }
      if (pronto) { pl.fpsPegar = Fps(r); if (Ctrl(r)) gp.MakeCurrent(); c0 = EditorApplication.timeSinceStartup; tAtivo = tAberta = tPlanando = -1; estava = false; g0 = Time.time; gAp2 = gAtivo = gPlan = -1; q0 = Time.frameCount; y0 = yMax = jog.transform.position.y; }
      return; }
    float t = (float)(EditorApplication.timeSinceStartup - c0) - 0.30f;
    yMax = Mathf.Max(yMax, jog.transform.position.y);
    if (gAp2 < 0 && t >= 0f) gAp2 = Time.time;
    if (pl.Ativo) {
      if (tAtivo < 0) { tAtivo = t; gAtivo = Time.time; }
      float tp = (float)typeof(Planador).GetField("t", BF).GetValue(pl); string est = typeof(Planador).GetField("estado", BF).GetValue(pl).ToString();
      if (tAberta < 0 && (est == "Planando" || tp * pl.fpsPegar >= 15f)) tAberta = t;
      if (tPlanando < 0 && est == "Planando") { tPlanando = t; gPlan = Time.time; }
    }
    if (!jog.grounded) estava = true;
    if (t > 1.9f && (estava && jog.grounded && !pl.Ativo) || t > 6f) {
      string F(float v) => v < 0 ? "não" : $"{v:0.00} s";
      Log($"{(r == 0 ? "aquecimento (não conta)" : $"{Fps(r):0} q/s")} {(Ctrl(r) ? "CONTROLE (A)" : "TECLADO (Espaço)")}: ativou {F(tAtivo)} | pipa aberta {F(tAberta)} | planando {F(tPlanando)} — depois do 2º aperto | tempo do JOGO: ativou {(gAtivo < 0 ? "não" : $"{gAtivo - gAp2:0.00} s")} planando {(gPlan < 0 ? "não" : $"{gPlan - gAp2:0.00} s")} | {(Time.frameCount - q0) / (float)(EditorApplication.timeSinceStartup - c0):0} q/s do editor | saiu do chão={estava} subiu {yMax - y0:0.00} m");
      Soltar(); c0 = -1; esperando = EditorApplication.timeSinceStartup; r++;
      if (r >= N) { Log("FIM"); Fim(); }
    }
  }
  static void Fim() { InputSystem.onBeforeUpdate -= B; Soltar(); if (pl != null) pl.fpsPegar = padrao; if (gp != null) { InputSystem.RemoveDevice(gp); gp = null; } if (cb != null) EditorApplication.update -= cb; cb = null; }
}
