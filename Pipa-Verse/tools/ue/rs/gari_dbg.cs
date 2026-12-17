using UnityEngine; using System.Linq; using System.Reflection;
public static class Script { const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  static object G(object o, string n) => o.GetType().GetField(n, F).GetValue(o);
  public static string Run() {
  var g = Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsSortMode.None).First(m => m.name.Contains("Gari varrendo"));
  var vp = g.GetComponent<PipaVerse.VarredorPraca>();
  var mD = (Transform)G(vp, "maoD"); var mE = (Transform)G(vp, "maoE"); var vas = (Transform)G(vp, "vassoura");
  var pD = mD.TransformPoint((Vector3)G(vp, "pontoD")); var pE = mE.TransformPoint((Vector3)G(vp, "pontoE"));
  var eL = (Vector3)G(vp, "eixoLocal"); var cL = (Vector3)G(vp, "cerdasLocal"); var lL=(Vector3)G(vp,"largLocal");
  var eixoW = vas.TransformDirection(eL).normalized; var cerW = vas.TransformPoint(cL);
  var mc = vas.GetComponentsInChildren<MeshFilter>()[0].transform;
  var a0 = mc.TransformPoint(new Vector3(-0.3668f, 0.3916f, 64.48f)); var a1 = mc.TransformPoint(new Vector3(-0.3668f, 0.3916f, 195.66f));
  float DL(Vector3 p, Vector3 o, Vector3 d) { var v = p - o; return (v - d * Vector3.Dot(v, d)).magnitude; }
  var ax = (a1 - a0).normalized;
  return $"eixoLocal={eL} cerdasLocal={cL} largLocal={lL} comprLocal={(float)G(vp,"comprLocal"):F2} | ang(eixoVP,eixoMalha)={Vector3.Angle(eixoW, ax):F2} | dist pD ao eixo malha={DL(pD, a0, ax)*1000:F1}mm pE={DL(pE, a0, ax)*1000:F1}mm | pulsoD→pD={(pD-mD.position).magnitude*1000:F0}mm pulsoE→pE={(pE-mE.position).magnitude*1000:F0}mm tD={(float)G(vp,"tD"):F3} tE={(float)G(vp,"tE"):F3} comE={G(vp,"comE")} | cerdasW.y-pos.y={cerW.y-g.transform.position.y:F3} escalaMaoD={mD.lossyScale.x:F3}";
} }
