using UnityEngine;
public static class Script { public static string Run() { var j=Object.FindFirstObjectByType<PipaVerse.Jogo>(); var c=Camera.main; var jog=PipaVerse.Jogador.Atual;
 ScreenCapture.CaptureScreenshot("D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-18/t6_mouse_quarto/diag_agora.png");
 return $"cam {c.transform.position:F2} fwd {c.transform.forward:F2} clear {c.clearFlags} {c.backgroundColor} near {c.nearClipPlane} | jog {(jog!=null?jog.Posicao.ToString("F2"):"-")} lock {Cursor.lockState}"; } }
