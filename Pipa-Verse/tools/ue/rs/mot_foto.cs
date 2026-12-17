using UnityEngine;
public static class Script { public static string Run() {
  Time.timeScale = 0f;
  var b = GameObject.Find("Trafego_Onibus_Baixa_oeste"); if (b == null) return "sem onibus";
  var cam = Camera.main; var t = b.transform;
  cam.transform.position = t.TransformPoint(new Vector3(-2.3f, 2.4f, 5.6f));
  cam.transform.LookAt(t.TransformPoint(new Vector3(-0.75f, 1.8f, 4.5f)));
  ScreenCapture.CaptureScreenshot("C:/Users/USURIO~2/AppData/Local/Temp/claude/C--Users-Usu-rio-Documents-Pipa-Verse/58f9a34d-ad95-471b-b07b-e68c8df21bdc/scratchpad/mot_unity_1.png");
  return "foto pedida; cam " + cam.transform.position;
} }
