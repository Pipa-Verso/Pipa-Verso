// 16/10/2026: aperta R (atalho de teste "voltar à entrada") pelo Input System e diz se há campo de texto com o cursor
using UnityEngine; using UnityEngine.InputSystem; using UnityEngine.InputSystem.LowLevel;
public static class Script { public static string Run() {
  var kb = Keyboard.current; if (kb == null) return "sem teclado";
  InputSystem.QueueStateEvent(kb, new KeyboardState(Key.R)); InputSystem.Update();
  var j = Object.FindFirstObjectByType<PipaVerse.Jogador>();
  string r = $"digitando={PipaVerse.Entrada.Digitando} R={kb.rKey.isPressed} pos={j.transform.position}";
  return r; } }
