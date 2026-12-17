using UnityEngine;
public static class Script { public static string Run() {
  var b = GameObject.Find("Trafego_Onibus_Baixa_oeste"); var cam = Camera.main; var t = b.transform;
  cam.transform.position = t.TransformPoint(new Vector3(-0.2f, 2.6f, 6.6f));
  cam.transform.LookAt(t.TransformPoint(new Vector3(-0.78f, 1.85f, 4.6f)));
  ScreenCapture.CaptureScreenshot("C:/Users/USURIO~2/AppData/Local/Temp/claude/C--Users-Usu-rio-Documents-Pipa-Verse/58f9a34d-ad95-471b-b07b-e68c8df21bdc/scratchpad/mot_unity_2.png");
  return "foto 2; cam " + cam.transform.position;
} }
