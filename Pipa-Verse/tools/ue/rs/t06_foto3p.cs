using UnityEngine; using System.Reflection; using System.Collections; using System.Linq;
public static class Script { const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  public static string Run() { var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var rig = (PipaVerse.CameraRig)j.GetType().GetField("rig", F).GetValue(j);
    typeof(PipaVerse.Jogo).GetMethod("ConferirFim", F).Invoke(j, null); rig.primeiraPessoa = false; j.StartCoroutine(R());
    var ss = Object.FindFirstObjectByType<PipaVerse.Mundo.StreamingSetores>(); int cenas = UnityEngine.SceneManagement.SceneManager.sceneCount;
    var c = rig.camera; return $"cenas carregadas {cenas}; far {c.farClipPlane}; clear {c.clearFlags}; sky {RenderSettings.skybox?.name}; fog {RenderSettings.fog} {RenderSettings.fogColor} {RenderSettings.fogStartDistance}-{RenderSettings.fogEndDistance}; amb {RenderSettings.ambientIntensity}; sol {RenderSettings.sun?.intensity}"; }
  static IEnumerator R() { yield return new WaitForSeconds(2f); yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-06/correcoes_2005/provas/diag/agora_3p.png"); } }
