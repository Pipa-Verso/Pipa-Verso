// T15_anim_pipas (21/10): SÓ LEITURA — de onde vêm as malhas dos objetos da bancada da oficina (para usar os mesmos nas mãos)
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  var l = new List<string>();
  var raiz = GameObject.Find("ReeloCityBairros/Bairro_Vila/Oficina_Quintal_G125");
  if (raiz == null) return "sem oficina";
  foreach (Transform t in raiz.transform) {
    if (!(t.name.StartsWith("OF_cola") || t.name.StartsWith("OF_colab") || t.name.StartsWith("OF_tesoura") || t.name.StartsWith("OF_seda") || t.name.StartsWith("OF_linha") || t.name.StartsWith("OF_varetas") || t.name.StartsWith("OF_eng") || t.name.StartsWith("OF_estilete") || t.name.StartsWith("OF_faca") || t.name.StartsWith("OF_canivete") || t.name.StartsWith("OF_pincel"))) { l.Add("  (outro) " + t.name); continue; }
    l.Add("== " + t.name + " pos=" + t.position.ToString("F3") + " rot=" + t.eulerAngles.ToString("F1") + " esc=" + t.lossyScale.ToString("F3"));
    foreach (var mf in t.GetComponentsInChildren<MeshFilter>(true)) if (mf.sharedMesh) l.Add("   mf " + mf.name + " -> " + AssetDatabase.GetAssetPath(mf.sharedMesh) + " v=" + mf.sharedMesh.vertexCount + " b=" + mf.sharedMesh.bounds.size.ToString("F3") + " esc=" + mf.transform.lossyScale.ToString("F4"));
  }
  return string.Join("\n", l); } }
