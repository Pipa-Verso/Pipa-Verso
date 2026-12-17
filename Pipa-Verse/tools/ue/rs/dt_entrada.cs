using System.Linq; using System.Reflection; using UnityEngine; using UnityEngine.InputSystem;
public static class Script { public static string Run() {
  var k = Keyboard.current; string s = "teclas: " + (k == null ? "sem teclado" : string.Join(",", k.allKeys.Where(x => x.isPressed).Select(x => x.name)));
  var jog = Object.FindFirstObjectByType<PipaVerse.Jogador>();
  foreach (var f in typeof(PipaVerse.Jogador).GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public))
    if (f.Name.ToLower().Contains("auto") || f.Name.ToLower().Contains("alvo") || f.Name.ToLower().Contains("piloto") || f.Name.ToLower().Contains("ir")) s += $" | {f.Name}={f.GetValue(jog)}";
  s += $" | foco app={Application.isFocused}";
  return s; } }
