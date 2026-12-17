using UnityEngine; using System.Collections;
public static class Script { public static string Run() {
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
  IEnumerator R() { yield return new WaitForEndOfFrame(); var tx = ScreenCapture.CaptureScreenshotAsTexture(); System.IO.File.WriteAllBytes("D:/Pipa Verse/Pipa-Verse/production/qa/evidence/build-final-2026-11-12/editor_praca.png", tx.EncodeToPNG()); Object.Destroy(tx); }
  j.StartCoroutine(R()); return "foto"; } }
