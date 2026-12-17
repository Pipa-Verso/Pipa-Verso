using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var dv = Object.FindObjectsByType<PipaVerse.Avatares.DigoNovoVisual>(FindObjectsSortMode.None).FirstOrDefault(d => d.name == "Digo"); if (dv == null) return "sem";
  var s = ""; foreach (var a in dv.GetComponentsInChildren<Animator>(true)) s += $"{a.name} en={a.enabled} act={a.gameObject.activeInHierarchy} ctrl={(a.runtimeAnimatorController!=null)} av={a.avatar?.name} hasBound={a.hasBoundPlayables}; ";
  var p = dv.GetComponent<PipaVerse.Personagem>(); var mh = PipaVerse.Tri.Achar(dv.Motor, "RightHand");
  return s + $" | clipe={p.Animacao} maoMotorY={(mh.position.y - dv.transform.position.y):F3} t={Time.time:F1}";
} }
