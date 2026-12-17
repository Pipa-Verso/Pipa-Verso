// 09/12/2026: tempo do 2º aperto do Espaço (segurado) até a pipa abrir e o planador planar, com a ENTRADA REAL (teclado e controle
// virtual, InputState.Change no passo Dynamic). Grava tempo_planar_antes30.txt.
using UnityEngine; using UnityEditor; using UnityEngine.InputSystem; using UnityEngine.InputSystem.LowLevel; using PipaVerse;
public static class Script {
  const string ARQ = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-09/planar_rapido/play/tempo_planar_antes30.txt";
  const System.Reflection.BindingFlags BF = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
  static Jogador jog; static Planador pl; static Gamepad gp; static int rodada; static bool controle; static double c0; static float tAtivo, tAberta, tPlanando, vyPl; static bool estava; static EditorApplication.CallbackFunction cb;
  static void Log(string s) { System.IO.File.AppendAllText(ARQ, s + "\n"); }
  static bool Apertado(double t) => (t >= 0 && t < 0.10) || (t >= 0.30 && t < 2.0);
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    PipaVerse.Demo.EstadoDemo.SemGravar = true; Jogo.DirTeste = null; Jogo.PularSegurandoTeste = null; Jogo.PularTeste = false;
    jog = Object.FindFirstObjectByType<Jogador>(); pl = jog.GetComponent<Planador>(); pl.fpsPegar = 30f;   // como era antes (comparação)
    foreach (var d in Object.FindObjectsByType<PipaVerse.Demo.Dialogo>(FindObjectsSortMode.None)) { var fm = typeof(PipaVerse.Demo.Dialogo).GetField("mostrando", BF); var pr = typeof(PipaVerse.Demo.Dialogo).GetMethod("Proxima", BF); for (int i = 0; i < 20 && (bool)fm.GetValue(d); i++) pr.Invoke(d, new object[] { true }); }
    System.IO.File.WriteAllText(ARQ, $"podePlanar={pl.podePlanar} fpsPegar={pl.fpsPegar} quadros pegar={PoseCalculadaGenies.Quadros("pose_pegar_pipa")}\n");
    rodada = 0; controle = false; c0 = -1; InputSystem.onBeforeUpdate -= B; InputSystem.onBeforeUpdate += B;
    if (cb != null) EditorApplication.update -= cb; cb = Medir; EditorApplication.update += cb; return "instalado";
  }
  static void Soltar() { if (Keyboard.current != null) InputState.Change(Keyboard.current, new KeyboardState(), InputUpdateType.Dynamic); if (gp != null) InputState.Change(gp, new GamepadState(), InputUpdateType.Dynamic); }
  static void B() {
    if (!Application.isPlaying) { InputSystem.onBeforeUpdate -= B; return; }
    if (InputState.currentUpdateType != InputUpdateType.Dynamic || c0 < 0) return;
    bool ap = Apertado(EditorApplication.timeSinceStartup - c0);
    if (!controle) InputState.Change(Keyboard.current, ap ? new KeyboardState(Key.Space) : new KeyboardState(), InputUpdateType.Dynamic);
    else InputState.Change(gp, ap ? new GamepadState(GamepadButton.South) : new GamepadState(), InputUpdateType.Dynamic);
  }
  static void Medir() {
    if (!Application.isPlaying || jog == null) { Fim(); return; }
    if (c0 < 0) { if (jog.grounded && !pl.Ativo && Time.time - PipaVerse.Demo.Dialogo.UltimaFala > 0.7f) { c0 = EditorApplication.timeSinceStartup; tAtivo = tAberta = tPlanando = -1; estava = false; } return; }
    float t = (float)(EditorApplication.timeSinceStartup - c0) - 0.30f;   // desde o 2º aperto
    if (pl.Ativo) {
      if (tAtivo < 0) tAtivo = t;
      float tp = (float)typeof(Planador).GetField("t", BF).GetValue(pl); string est = typeof(Planador).GetField("estado", BF).GetValue(pl).ToString();
      if (tAberta < 0 && (est == "Planando" || tp * pl.fpsPegar >= 15f)) tAberta = t;
      if (tPlanando < 0 && est == "Planando") { tPlanando = t; vyPl = (float)typeof(Planador).GetField("vy", BF).GetValue(pl); }
    }
    if (!jog.grounded) estava = true;
    if (t > 2.2f && (tPlanando > 0 || (estava && jog.grounded)) || t > 8) {
      Log($"{(controle ? "CONTROLE (A)" : "TECLADO (Espaço)")} rodada {rodada + 1}: planador ativou {tAtivo:0.00} s | pipa aberta acima da cabeça {tAberta:0.00} s | planando {tPlanando:0.00} s (vy {vyPl:0.0} m/s) — depois do 2º aperto");
      Soltar(); c0 = -1; rodada++;
      // pousa antes da próxima rodada: espera no chão
      if (rodada >= 2) { if (controle) { Log("FIM"); pl.fpsPegar = 62f; Fim(); return; } controle = true; rodada = 0; gp = InputSystem.AddDevice<Gamepad>("ControleTeste"); gp.MakeCurrent(); }
    }
  }
  static void Fim() { InputSystem.onBeforeUpdate -= B; Soltar(); if (gp != null) { InputSystem.RemoveDevice(gp); gp = null; } if (cb != null) EditorApplication.update -= cb; cb = null; }
}
