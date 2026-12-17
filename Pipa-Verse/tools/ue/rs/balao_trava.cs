// Abre o "falar com o Digo", gira a câmera 3 s e mede quanto a ponta do balão se afasta do ponto acima da cabeça (px de tela).
using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection;
public static class Script { static double t0; static PipaVerse.CameraRig rig; static float yaw0; static float pior; static int n; static RectTransform brt; static Transform cab; static int fotos;
  public static string Run() { if (!Application.isPlaying) return "fora";
    var dlg = Object.FindFirstObjectByType<PipaVerse.Demo.Dialogo>(); var mAv = typeof(PipaVerse.Demo.Dialogo).GetMethod("Avancar", BindingFlags.NonPublic | BindingFlags.Instance);
        var papo = Object.FindObjectsByType<PipaVerse.Demo.Interativo>(FindObjectsSortMode.None).FirstOrDefault(i => i.name == "interativo_papo_digo");
    if (!dlg.Ativo) { if (papo == null || !papo.ativo) return "sem diálogo e papo indisponível"; papo.aoInteragir(); }
    var jd = Object.FindFirstObjectByType<PipaVerse.Jogo>(); rig = jd.GetType().GetField("rig", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(jd) as PipaVerse.CameraRig; yaw0 = rig.yaw;
    pior = 0; n = 0; fotos = 0; brt = null; t0 = EditorApplication.timeSinceStartup; EditorApplication.update -= T; EditorApplication.update += T; return "ok"; }
  static void T() { double t = EditorApplication.timeSinceStartup - t0; rig.yaw = yaw0 + Mathf.Sin((float)t * 1.6f) * 0.7f;
    if (brt == null) { var go = GameObject.Find("BaloesDeFala"); if (go) { var b = go.GetComponentsInChildren<PipaVerse.UI.BalaoCartoon>().FirstOrDefault(x => x.name == "Balao_Digo"); if (b) brt = (RectTransform)b.transform; }
      var m = Object.FindFirstObjectByType<PipaVerse.Demo.Missao>(); cab = m.digo.GetComponentsInChildren<Transform>(true).First(x => x.name == "Head"); }
    if (brt != null && t > 0.5) { var cv = brt.GetComponentInParent<Canvas>(); var sp = Camera.main.WorldToScreenPoint(cab.position + Vector3.up * 0.26f);
      var ponta = brt.anchoredPosition * cv.scaleFactor - new Vector2(0, (22f + 26f) * cv.scaleFactor * brt.localScale.x); float d = (ponta - (Vector2)sp).magnitude; if (d > pior) pior = d; n++; }
    if ((t > 1.0 && fotos == 0) || (t > 2.4 && fotos == 1)) { fotos++; ScreenCapture.CaptureScreenshot($"D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_luta/trava_{fotos}.png", 1); }
    if (t < 3.5) return; EditorApplication.update -= T; rig.yaw = yaw0;
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/cabelo_desvio.txt", $"balão {(brt ? "achado" : "NÃO achado")}: desvio máx. {pior:F1} px em {n} medidas"); } }
