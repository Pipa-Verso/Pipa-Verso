// 11/12/2026: foto da Game view (sem câmera temporária) — nome pelo arquivo sd_foto_nome.txt
using UnityEngine;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play";
  var nome = System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-11/sem_digo/play/sd_foto_nome.txt").Trim();
  var p = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/sem_digo_2026-12-11/" + nome + "_" + Time.frameCount + ".png";
  ScreenCapture.CaptureScreenshot(p); return "foto " + p; } }
