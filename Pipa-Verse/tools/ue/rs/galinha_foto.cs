using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
    ScreenCapture.CaptureScreenshot("C:/Users/USURIO~2/AppData/Local/Temp/claude/C--Users-Usu-rio-Documents-Pipa-Verse/5c2d0aaf-f85b-488f-b37a-bedc2738dbcc/scratchpad/galinhas_jogo_" + System.DateTime.Now.ToString("HHmmss") + ".png");
    var cam = Camera.main; var g = GameObject.Find("Galinhas").transform.Cast<Transform>().OrderBy(t => Vector3.Distance(t.position, cam.transform.position)).First();
    return "cam " + cam.transform.position + " galinha mais perto " + g.name + " dist " + Vector3.Distance(g.position, cam.transform.position).ToString("F1") + " viewport " + cam.WorldToViewportPoint(g.position);
} }
