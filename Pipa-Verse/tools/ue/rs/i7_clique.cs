// 11/11/2026 agente item7 — EM PLAY: diz se o clique de recaptura pode travar o mouse (PodeTravarMouse, UI sob o ponteiro no centro)
// e dá um clique no centro da tela, conferindo nos quadros seguintes se o jogo travou o mouse. Saída em i7_clique.txt.
using UnityEngine; using UnityEditor; using UnityEngine.InputSystem; using UnityEngine.InputSystem.LowLevel; using UnityEngine.EventSystems;
using System.Reflection; using System.Text; using System.Collections.Generic;
public static class Script {
  const string F = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/foco-controles-2026-11-11/i7_clique.txt";
  static StringBuilder sb; static int q0, fase; static Object jogo;
  public static string Run() {
    if (!EditorApplication.isPlaying) return "fora do Play";
    jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); sb = new StringBuilder($"clique {System.DateTime.Now:HH:mm:ss}\n");
    Linha("antes");
    var m = Mouse.current; var c = new Vector2(Screen.width / 2f, Screen.height / 2f);
    InputSystem.QueueStateEvent(m, new MouseState { position = c }); InputSystem.Update();   // ponteiro no centro, sem botão
    fase = 0; q0 = Time.frameCount; EditorApplication.update -= Passo; EditorApplication.update += Passo; return "rodando";
  }
  static void Linha(string onde) {
    var t = jogo.GetType(); MethodInfo pm = null; for (var k = t; k != null && pm == null; k = k.BaseType) pm = k.GetMethod("PodeTravarMouse", BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly);
    var es = EventSystem.current; var res = new List<RaycastResult>();
    if (es != null) { var pe = new PointerEventData(es) { position = new Vector2(Screen.width / 2f, Screen.height / 2f) }; es.RaycastAll(pe, res); }
    var nomes = new StringBuilder(); foreach (var r in res) nomes.Append(r.gameObject.name).Append('/').Append(r.gameObject.transform.parent ? r.gameObject.transform.parent.name : "").Append(' ');
    var e = typeof(PipaVerse.Jogo).GetField("entrada", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(jogo) as PipaVerse.Entrada;
    sb.AppendLine($"[q{Time.frameCount - q0}] {onde}: Cursor {Cursor.lockState} | PodeTravarMouse={pm?.Invoke(jogo, null)} | IsPointerOverGameObject={(es != null ? es.IsPointerOverGameObject().ToString() : "sem ES")} | raycast centro: {nomes} | recapturar={e?.recapturarMouse} pointerLocked={e?.pointerLocked}");
  }
  static void Passo() {
    if (!EditorApplication.isPlaying) { EditorApplication.update -= Passo; return; }
    int q = Time.frameCount - q0;
    if (fase == 0 && q >= 2) { Linha("ponteiro no centro"); InputSystem.QueueStateEvent(Mouse.current, new MouseState { position = new Vector2(Screen.width / 2f, Screen.height / 2f) }.WithButton(MouseButton.Left)); fase = 1; q0 = Time.frameCount; return; }
    if (fase == 1 && q >= 3) { Linha("3 quadros depois do clique"); InputSystem.QueueStateEvent(Mouse.current, new MouseState { position = new Vector2(Screen.width / 2f, Screen.height / 2f) }); fase = 2; q0 = Time.frameCount; return; }
    if (fase == 2 && q >= 3) { Linha("soltou"); System.IO.File.WriteAllText(F, sb.ToString()); EditorApplication.update -= Passo; fase = 9; }
  }
}
