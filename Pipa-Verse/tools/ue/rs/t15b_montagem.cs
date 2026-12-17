// T15 (21/10 noite): SÓ LEITURA — altura de cada etapa da montagem (Bancada) e do topo do engradado; filhos da montagem
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  var l = new List<string>();
  var pf = Resources.Load<GameObject>("PipaRealista/Pipa_classica_fina_Montagem");
  var T = Matrix4x4.TRS(new Vector3(-22.28f, 0.337f, 46.69f), Quaternion.LookRotation(Vector3.up, Vector3.forward), Vector3.one);
  foreach (Transform et in pf.transform) {
    float ymin = 9, ymax = -9; int n = 0;
    foreach (var mf in et.GetComponentsInChildren<MeshFilter>(true)) { n++;
      var M = T * mf.transform.localToWorldMatrix;
      foreach (var v in mf.sharedMesh.vertices) { var w = M.MultiplyPoint3x4(v); ymin = Mathf.Min(ymin, w.y); ymax = Mathf.Max(ymax, w.y); } }
    l.Add($"etapa {et.name} malhas={n} ymin={ymin:F4} ymax={ymax:F4} filhos=" + string.Join("|", et.GetComponentsInChildren<MeshFilter>(true).Select(m => m.name).Take(40)));
  }
  var crate = GameObject.Find("ReeloCityBairros/Bairro_Vila/Oficina_Quintal_G125/OF_eng_mad").GetComponentsInChildren<MeshFilter>().First(m => m.name.StartsWith("crate_2"));
  float ctop = -9; foreach (var v in crate.sharedMesh.vertices) ctop = Mathf.Max(ctop, crate.transform.TransformPoint(v).y);
  l.Add("engradado2 topo=" + ctop.ToString("F4"));
  return string.Join("\n", l); } }
