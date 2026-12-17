// T15_anim_pipas (21/10): SÓ LEITURA — matrizes da raiz da oficina e hierarquia dos prefabs da pipa (para montar a referência no Blender)
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  var l = new List<string>();
  string M(Matrix4x4 m) => string.Join(",", Enumerable.Range(0, 16).Select(i => m[i % 4, i / 4].ToString("F5", System.Globalization.CultureInfo.InvariantCulture)));
  var raiz = GameObject.Find("ReeloCityBairros/Bairro_Vila/Oficina_Quintal_G125");
  l.Add("OFICINA " + M(raiz.transform.localToWorldMatrix));
  foreach (var n in new[] { "OF_cola", "OF_eng_mad", "OF_tesoura", "OF_seda" }) { var t = raiz.transform.Find(n); l.Add(n + " " + M(t.localToWorldMatrix)); }
  foreach (var nome in new[] { "PipaRealista/Pipa_Rasgada", "PipaRealista/Pipa_classica_fina_Montagem", "PipaRealista/Pipa_LOD0" }) {
    var pf = Resources.Load<GameObject>(nome); if (pf == null) { l.Add(nome + " NULO"); continue; }
    foreach (var mf in pf.GetComponentsInChildren<MeshFilter>(true)) l.Add(nome + " :: " + mf.name + " L2W=" + M(mf.transform.localToWorldMatrix) + " b=" + mf.sharedMesh.bounds.center.ToString("F4") + "/" + mf.sharedMesh.bounds.size.ToString("F4"));
  }
  return string.Join("\n", l); } }
