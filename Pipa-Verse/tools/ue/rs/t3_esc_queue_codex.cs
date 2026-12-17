using UnityEditor;
using UnityEngine.InputSystem;
public static class Script {
 static Keyboard kb; static double liberar;
 public static string Run() {
  if (!UnityEngine.Application.isPlaying) return "fora do Play";
  kb = Keyboard.current;
  if (kb == null) return "sem Keyboard.current";
  InputSystem.onAfterUpdate -= Soltar;
  InputSystem.QueueStateEvent(kb, new KeyboardState(Key.Escape));
  liberar = EditorApplication.timeSinceStartup + 0.35;
  EditorApplication.update -= Soltar;
  EditorApplication.update += Soltar;
  return "Escape enfileirado por 350ms";
 }
 static void Soltar() {
  if (EditorApplication.timeSinceStartup < liberar || kb == null) return;
  InputSystem.QueueStateEvent(kb, new KeyboardState());
  EditorApplication.update -= Soltar;
 }
}
