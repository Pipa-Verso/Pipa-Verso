// P04 (teste no Play, sem gravar): solta a CameraClose presa pela cena do Cap. 1 do save do Eduardo (corrotina Mandado caiu com exceção)
using UnityEngine;
public static class Script { public static string Run() {
  int n = 0; foreach (var c in Object.FindObjectsByType<PipaVerse.CameraClose>(FindObjectsSortMode.None)) { if (c.alvo != null) n++; c.alvo = null; }
  return "CameraClose soltas: " + n + " | cam " + Camera.main.transform.position.ToString("F1"); } }
