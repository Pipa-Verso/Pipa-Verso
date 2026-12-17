using UnityEngine; using System.Reflection;
public static class Script {
  public static string Run() {
    var g = Object.FindFirstObjectByType<PipaVerse.Jogo>(); const BindingFlags B = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public;
    var rig = g.GetType().GetField("rig", B).GetValue(g) as PipaVerse.CameraRig;
    var cam = rig.GetType().GetField("camera", B)?.GetValue(rig) as Camera;
    string s = $"rig.camera={(cam != null ? cam.name + " " + cam.transform.position.ToString("F1") + " é main=" + (cam == Camera.main) : "null")} retrato={rig.retrato.HasValue} yaw={rig.yaw:F2} dist={rig.distancia:F1}";
    foreach (var f in g.GetType().GetFields(B)) { var v = f.GetValue(g); if (v is bool b && (f.Name.ToLower().Contains("cena") || f.Name.ToLower().Contains("camera") || f.Name.ToLower().Contains("cutscene") || f.Name.ToLower().Contains("prolog"))) s += $" | {f.Name}={b}"; }
    s += $" | MotorHistoria.EmCena={PipaVerse.Historia.MotorHistoria.EmCena}";
    return s;
  }
}
