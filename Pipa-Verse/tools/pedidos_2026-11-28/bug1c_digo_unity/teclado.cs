using UnityEngine.InputSystem;
public static class Script { public static string Run() { var kb = Keyboard.current; string s = "kb=" + (kb == null ? "null" : kb.name + " added=" + kb.added + " enabled=" + kb.enabled + " E=" + kb.eKey.isPressed);
  s += " devs=" + InputSystem.devices.Count + " in=" + InputSystem.settings.editorInputBehaviorInPlayMode + " bg=" + InputSystem.settings.backgroundBehavior + " upd=" + InputSystem.settings.updateMode + " focus=" + UnityEngine.Application.isFocused;
  foreach (var d in InputSystem.devices) s += " | " + d.name + (d.enabled ? "" : "(off)"); return s; } }
