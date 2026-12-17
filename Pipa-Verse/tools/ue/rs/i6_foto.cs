// 11/11/2026 (agente item 6): foto da tela do jogo (câmera do jogo, sem câmera extra). Nome em tools/agentes_2026-11-11/item6_foto.txt
using UnityEngine; using System.Collections;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "fora do Play";
  var nome = System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-11/item6_foto.txt").Trim();
  var pasta = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/missao-cachorro-2026-11-11/"; System.IO.Directory.CreateDirectory(pasta);
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
  IEnumerator F() { yield return new WaitForEndOfFrame(); var tx = ScreenCapture.CaptureScreenshotAsTexture(); System.IO.File.WriteAllBytes(pasta + nome + ".png", tx.EncodeToPNG()); Object.Destroy(tx); }
  if (j != null) j.StartCoroutine(F()); else return "sem Jogo";
  return "foto " + nome; } }
