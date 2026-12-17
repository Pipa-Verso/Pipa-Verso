// Em Play: só ScreenCapture do que a câmera do jogo já mostra + cão mais perto da câmera.
using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
    ScreenCapture.CaptureScreenshot("C:/Users/USURIO~2/AppData/Local/Temp/claude/C--Users-Usu-rio-Documents-Pipa-Verse/5c2d0aaf-f85b-488f-b37a-bedc2738dbcc/scratchpad/caes_textura.png");
    var cam = Camera.main; var g = GameObject.Find("AnimaisCidade");
    var maisPerto = g.transform.Cast<Transform>().OrderBy(t => Vector3.Distance(t.position, cam.transform.position)).First();
    var vp = cam.WorldToViewportPoint(maisPerto.position);
    return $"cam={cam.transform.position} cao mais perto={maisPerto.name} dist={Vector3.Distance(maisPerto.position, cam.transform.position):F1} viewport={vp} mat={maisPerto.GetComponentInChildren<Renderer>().sharedMaterial.shader.name}";
} }
