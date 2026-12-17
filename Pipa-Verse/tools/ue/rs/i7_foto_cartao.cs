// 11/11/2026 agente item7 — EM PLAY: sai e volta da janela (Application.InvokeFocusChanged) com o mouse travado e fotografa a tela
// com o cartão "Clique para jogar" de volta (production/qa/evidence/foco-controles-2026-11-11/cartao_ao_voltar.png)
using UnityEngine; using System.Reflection;
public static class Script { public static string Run() {
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var e = typeof(PipaVerse.Jogo).GetField("entrada", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(j) as PipaVerse.Entrada;
  e.TravarMouse(); var inv = typeof(Application).GetMethod("InvokeFocusChanged", BindingFlags.NonPublic | BindingFlags.Static);
  inv.Invoke(null, new object[] { false }); inv.Invoke(null, new object[] { true });
  ScreenCapture.CaptureScreenshot("D:/Pipa Verse/Pipa-Verse/production/qa/evidence/foco-controles-2026-11-11/cartao_ao_voltar.png");
  return $"recapturar={e.recapturarMouse} cursor={Cursor.lockState}"; } }
