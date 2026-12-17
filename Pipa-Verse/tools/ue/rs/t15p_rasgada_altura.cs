// T15 (21/10): SÓ LEITURA — menor altura da pipa rasgada como o Conserto() a põe (sem rabiola) × topo do engradado
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  var pf = Resources.Load<GameObject>("PipaRealista/Pipa_Rasgada");
  var T = Matrix4x4.TRS(new Vector3(-22.28f, 0.337f, 46.69f), Quaternion.LookRotation(Vector3.up, Vector3.forward), Vector3.one);
  float ymin = 9, ymax = -9; string quem = "";
  foreach (var mf in pf.GetComponentsInChildren<MeshFilter>(true)) {
    if (mf.sharedMesh == null || mf.sharedMesh.bounds.min.y < -0.5f) continue;
    var M = T * mf.transform.localToWorldMatrix;
    foreach (var v in mf.sharedMesh.vertices) { var w = M.MultiplyPoint3x4(v); if (w.y < ymin) { ymin = w.y; quem = mf.name + " x=" + w.x.ToString("F3") + " z=" + w.z.ToString("F3"); } ymax = Mathf.Max(ymax, w.y); }
  }
  var crate = GameObject.Find("ReeloCityBairros/Bairro_Vila/Oficina_Quintal_G125/OF_eng_mad").GetComponentsInChildren<MeshFilter>().First(m => m.name.StartsWith("crate_2"));
  float ctop = -9; foreach (var v in crate.sharedMesh.vertices) ctop = Mathf.Max(ctop, crate.transform.TransformPoint(v).y);
  return $"pipa y min={ymin:F4} ({quem}) max={ymax:F4} ; engradado2 topo={ctop:F4}";
} }
