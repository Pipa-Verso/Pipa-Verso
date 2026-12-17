// 09/12/2026: pulo duplo com a ENTRADA REAL — Espaço do teclado e botão Sul (A) de um controle virtual mudados no Input System
// (InputState.Change no passo Dynamic, como o a9_zb), passando pelo Entrada.cs. 3 casos por dispositivo. Grava tecla_real_controle.txt.
using UnityEngine; using UnityEditor; using UnityEngine.InputSystem; using UnityEngine.InputSystem.LowLevel; using PipaVerse;
public static class Script {
  const string ARQ = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-09/pulo_duplo/play/tecla_real_controle.txt";
  static readonly string[] NOME = { "toque-toque", "toque + 2º segurado 0,9 s", "toque + 2º solto cedo (0,15 s)" };
  static readonly float[] FIM2 = { 0.40f, 1.20f, 0.45f };   // o 2º aperto vai de 0,30 s até FIM2
  static Jogador jog; static Planador pl; static Gamepad gp; static int caso; static bool controle; static double c0; static float y0, yMax, tPlan; static bool estava; static EditorApplication.CallbackFunction cb;
  static void Log(string s) { System.IO.File.AppendAllText(ARQ, s + "\n"); }
  static bool Apertado(double t) => (t >= 0 && t < 0.10) || (t >= 0.30 && t < FIM2[caso]);
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    PipaVerse.Demo.EstadoDemo.SemGravar = true; Jogo.DirTeste = null; Jogo.PularSegurandoTeste = null; Jogo.PularTeste = false;
    jog = Object.FindFirstObjectByType<Jogador>(); pl = jog.GetComponent<Planador>();
    var BF = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
    foreach (var d in Object.FindObjectsByType<PipaVerse.Demo.Dialogo>(FindObjectsSortMode.None)) { var fm = typeof(PipaVerse.Demo.Dialogo).GetField("mostrando", BF); var pr = typeof(PipaVerse.Demo.Dialogo).GetMethod("Proxima", BF); for (int i = 0; i < 20 && (bool)fm.GetValue(d); i++) pr.Invoke(d, new object[] { true }); }
    System.IO.File.WriteAllText(ARQ, $"teclado={Keyboard.current != null} podePlanar={pl.podePlanar}\n");
    caso = 0; controle = true; c0 = -1; gp = InputSystem.AddDevice<Gamepad>("ControleTeste"); gp.MakeCurrent(); Log($"controle virtual: {gp.name} atual={Gamepad.current == gp}"); InputSystem.onBeforeUpdate -= B; InputSystem.onBeforeUpdate += B;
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
    float y = jog.transform.position.y;
    if (c0 < 0) { FecharFala(); if (jog.grounded && !pl.Ativo && Time.time - PipaVerse.Demo.Dialogo.UltimaFala > 0.7f) { c0 = EditorApplication.timeSinceStartup; y0 = y; yMax = y; tPlan = -1; estava = false; } return; }
    double t = EditorApplication.timeSinceStartup - c0; yMax = Mathf.Max(yMax, y);
    if (pl.Ativo && tPlan < 0) tPlan = (float)t;
    if (!jog.grounded) estava = true;
    if (t > 1.3 && estava && jog.grounded && !pl.Ativo || t > 8) {
      Log($"{(controle ? "CONTROLE (A)" : "TECLADO (Espaço)")} — {NOME[caso]}: subiu {yMax - y0:0.00} m; planador {(tPlan > 0 ? $"ABRIU ({tPlan - 0.30f:0.00} s depois do 2º aperto)" : "não abriu")}");
      Soltar(); c0 = -1; caso++;
      if (caso > 2) { if (controle) { Log("FIM"); Fim(); return; } controle = true; caso = 0; gp = InputSystem.AddDevice<Gamepad>("ControleTeste"); gp.MakeCurrent(); Log($"controle virtual: {gp.name} atual={Gamepad.current == gp}"); }
    }
  }
  static void FecharFala() { var BF = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
    foreach (var d in Object.FindObjectsByType<PipaVerse.Demo.Dialogo>(FindObjectsSortMode.None)) { var fm = typeof(PipaVerse.Demo.Dialogo).GetField("mostrando", BF); var pr = typeof(PipaVerse.Demo.Dialogo).GetMethod("Proxima", BF); for (int i = 0; i < 20 && (bool)fm.GetValue(d); i++) { pr.Invoke(d, new object[] { true }); Log("  (fala fechada antes do caso)"); } } }
  static void Fim() { InputSystem.onBeforeUpdate -= B; Soltar(); if (gp != null) { InputSystem.RemoveDevice(gp); gp = null; } if (cb != null) EditorApplication.update -= cb; cb = null; }
}
