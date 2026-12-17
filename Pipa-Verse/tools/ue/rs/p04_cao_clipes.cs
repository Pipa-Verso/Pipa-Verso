using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var s = ""; foreach (var n in new[] { "Cao_Praca_chihuahua_1", "Cao_Praca_cur_3", "Cao_Praca_germanshepherd_2" }) {
    var go = GameObject.Find(n); if (go == null) continue; var a = go.GetComponentInChildren<Animator>(true);
    s += n + " escala " + a.transform.lossyScale.x.ToString("0.00") + ": ";
    foreach (var c in a.runtimeAnimatorController.animationClips.Distinct()) if (c.name.Contains("Walk") || c.name.Contains("Run") || c.name.Contains("Trot")) s += $"{c.name} len={c.length:0.00}s vel={c.averageSpeed.magnitude:0.00}m/s; ";
    s += " | ";
  } return s; } }
