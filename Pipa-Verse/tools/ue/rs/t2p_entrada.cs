// 18/11/2026 (T2): segura teclas e mouse de verdade no Input System (no próprio passo do jogo, como o a9_zb) por N s.
// ARG = "segundos item item ..." com item = tecla (F, W, Z...), mouseL, mouseR ou dx:<px por quadro>.
using UnityEngine; using UnityEditor; using UnityEngine.InputSystem; using UnityEngine.InputSystem.LowLevel; using System.Collections.Generic;
public static class Script {
  const string ARG = "@ARG@"; static double fim; static Key[] ks; static int bot; static float dx;
  public static string Run() {
    var p = ARG.Split(' '); var l = new List<Key>(); bot = 0; dx = 0;
    for (int i = 1; i < p.Length; i++) {
      if (p[i] == "mouseL") bot |= 1; else if (p[i] == "mouseR") bot |= 2;
      else if (p[i].StartsWith("dx:")) dx = float.Parse(p[i].Substring(3), System.Globalization.CultureInfo.InvariantCulture);
      else l.Add((Key)System.Enum.Parse(typeof(Key), p[i]));
    }
    ks = l.ToArray(); Cursor.lockState = CursorLockMode.Locked;
    fim = EditorApplication.timeSinceStartup + float.Parse(p[0], System.Globalization.CultureInfo.InvariantCulture);
    InputSystem.onBeforeUpdate -= B; InputSystem.onBeforeUpdate += B; return "segurando " + ARG;
  }
  static void B() {
    var kb = Keyboard.current; var ms = Mouse.current;
    if (!Application.isPlaying) { InputSystem.onBeforeUpdate -= B; return; }
    if (EditorApplication.timeSinceStartup >= fim) {
      if (InputState.currentUpdateType != InputUpdateType.Dynamic) return;   // solta no buffer do JOGO (senão a tecla fica presa no Play)
      InputSystem.onBeforeUpdate -= B;
      if (kb != null) InputState.Change(kb, new KeyboardState(), InputUpdateType.Dynamic);
      if (ms != null) InputState.Change(ms, new MouseState(), InputUpdateType.Dynamic);
      return;
    }
    if (InputState.currentUpdateType != InputUpdateType.Dynamic) return;
    if (kb != null) InputState.Change(kb, new KeyboardState(ks), InputUpdateType.Dynamic);
    if (ms != null && (bot != 0 || dx != 0)) {
      var m = new MouseState(); if ((bot & 1) != 0) m = m.WithButton(MouseButton.Left); if ((bot & 2) != 0) m = m.WithButton(MouseButton.Right);
      m.delta = new Vector2(dx, 0); InputState.Change(ms, m, InputUpdateType.Dynamic);
    }
  }
}
