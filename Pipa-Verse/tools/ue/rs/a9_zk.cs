using UnityEngine; using UnityEngine.InputSystem;
public static class Script { public static string Run(){ var kb=Keyboard.current; return $"z={kb.zKey.isPressed} a={kb.aKey.isPressed} any={kb.anyKey.isPressed} dig={PipaVerse.Entrada.Digitando}"; } }
