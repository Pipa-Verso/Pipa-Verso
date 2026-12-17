using System.IO;
using UnityEditor;
using UnityEngine.InputSystem;
public static class Script {
 static double ate; static bool viu;
 public static string Run() {
  InputSystem.onAfterUpdate -= Amostrar; InputSystem.onAfterUpdate += Amostrar;
  EditorApplication.update -= Finalizar; EditorApplication.update += Finalizar;
  viu = false; ate = EditorApplication.timeSinceStartup + 2.0;
  return "observacao de Escape iniciada";
 }
 static void Amostrar() { if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) viu = true; }
 static void Finalizar() {
  if (EditorApplication.timeSinceStartup < ate) return;
  InputSystem.onAfterUpdate -= Amostrar; EditorApplication.update -= Finalizar;
  File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-12b/t3_lobby/cq/escape_key_watch_codex.txt", "escapeWasPressedThisFrame=" + viu);
 }
}
