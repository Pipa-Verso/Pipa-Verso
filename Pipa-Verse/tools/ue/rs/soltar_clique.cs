using UnityEngine; using UnityEngine.InputSystem; using UnityEngine.InputSystem.LowLevel;
public static class Script { public static string Run() { var s = new MouseState(); InputSystem.QueueStateEvent(Mouse.current, s); InputSystem.Update(); return "solto"; } }
