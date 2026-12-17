// T28: diagnóstico — solta a pipa pelo F de verdade (a pé) e registra estado/altura por 8 s (sem SoltarTeste)
using UnityEngine; using UnityEngine.InputSystem; using UnityEngine.InputSystem.LowLevel; using System.Collections; using System.Reflection; using System.Text;
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  static bool fDown; static StringBuilder sb;
  static void Antes() { if (InputState.currentUpdateType != InputUpdateType.Dynamic || Keyboard.current == null) return; InputState.Change(Keyboard.current, fDown ? new KeyboardState(Key.F) : new KeyboardState(), InputUpdateType.Dynamic); }
  public static string Run() {
    var jg = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var j = Object.FindFirstObjectByType<PipaVerse.Jogador>();
    InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
    InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
    InputSystem.onBeforeUpdate -= Antes; InputSystem.onBeforeUpdate += Antes; sb = new StringBuilder();
    j.StartCoroutine(R(jg, j)); return "diag começou";
  }
  static IEnumerator R(PipaVerse.Jogo jg, PipaVerse.Jogador j) {
    var pipa = (PipaVerse.Pipa)jg.GetType().GetField("pipa", F).GetValue(jg);
    if (pipa.state != PipaVerse.EstadoPipa.Guardada) { pipa.Guardar(); yield return null; }
    var vento = jg.GetType().GetField("vento", F)?.GetValue(jg);
    sb.AppendLine($"pos {j.Posicao:F1} chão={j.grounded} vento={(vento == null ? "?" : JsonUtility.ToJson(vento))} liberada={jg.GetType().GetMethod("PipaLiberada", F)?.Invoke(jg, null)} pode={jg.GetType().GetMethod("PodeSoltarPipa", F)?.Invoke(jg, null)}");
    fDown = true; for (int i = 0; i < 3; i++) yield return null; fDown = false;
    for (float t = 0; t < 8f; t += 0.5f) { yield return new WaitForSeconds(0.5f); sb.AppendLine($"t={t + 0.5f:0.0} {pipa.state} linha {pipa.lineLength:0.0} alt {pipa.AlturaAcimaDaMao():0.0} tensão {pipa.tension:0.0} empinando={jg.GetType().GetField("empinando", F).GetValue(jg)}"); }
    InputSystem.onBeforeUpdate -= Antes;
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-22/t28_teclas_manobras/diag_pipa.txt", sb.ToString());
  }
}
