using UnityEngine; using UnityEngine.InputSystem; using UnityEngine.InputSystem.LowLevel;
public static class Script { public static string Run() { var kb = Keyboard.current; InputSystem.QueueStateEvent(kb, new KeyboardState()); InputSystem.Update();
  var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); return $"solto digitando={PipaVerse.Entrada.Digitando} pos={j.transform.position}"; } }
