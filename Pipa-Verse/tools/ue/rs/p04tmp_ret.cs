// P04 (teste): câmera do jogo num enquadramento fixo (CameraRig.retrato). solta = "ax ay az fx fz dist" | "solta"
using UnityEngine; using System.Reflection;
public static class Script { const string ARG = "solta";
  public static string Run() {
    var g = Object.FindFirstObjectByType<PipaVerse.Jogo>(); const BindingFlags B = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public;
    var rig = g.GetType().GetField("rig", B).GetValue(g) as PipaVerse.CameraRig;
    if (ARG == "solta") { rig.retrato = null; return "retrato solto"; }
    var a = ARG.Split(' '); var ci = System.Globalization.CultureInfo.InvariantCulture; float F(int i) => float.Parse(a[i], ci);
    rig.retrato = (new Vector3(F(0), F(1), F(2)), new Vector3(F(3), 0, F(4)), F(5));
    return "retrato " + rig.retrato + " cam agora " + Camera.main.transform.position.ToString("F1"); } }
