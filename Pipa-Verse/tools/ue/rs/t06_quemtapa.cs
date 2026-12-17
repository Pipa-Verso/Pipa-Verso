// 06/12 diagnóstico: foto da 1ª pessoa; depois esconde (só neste quadro de teste) cada suspeito e fotografa de novo
using UnityEngine; using System.Reflection; using System.Collections;
public static class Script { const string DIR = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-06/correcoes_2005/provas/";
  public static string Run() { var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); j.StartCoroutine(R()); return "ok"; }
  static Renderer Ach(string n) { foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) if (r.name == n) return r; return null; }
  static IEnumerator R() {
    yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot(DIR + "diag_1p_0.png"); yield return new WaitForSeconds(0.5f);
    foreach (var n in new[] { "HorizonteSilhuetas", "WardrobeGear_recnwFj2R1lC6rJhF_0" }) { var r = Ach(n); if (r == null) continue; r.forceRenderingOff = true; yield return new WaitForSeconds(0.3f); yield return new WaitForEndOfFrame();
      ScreenCapture.CaptureScreenshot(DIR + "diag_1p_sem_" + n + ".png"); yield return new WaitForSeconds(0.5f); r.forceRenderingOff = false; Debug.Log("[T06q] sem " + n); }
  } }
