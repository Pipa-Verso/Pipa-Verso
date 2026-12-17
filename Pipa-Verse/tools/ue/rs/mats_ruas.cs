using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  var raiz = GameObject.Find("ReeloCityBairros").transform; var s = "";
  foreach (var n in new[]{"Rua_asfalto","Rua_Av_Central","Rua_anel_asfalto","Asfalto_ruas","Asfalto","Calcada_externa","Calcada_quadra_1","Calcada_quadra","Canteiro_1","Rua_Vila_Norte","Faixas_pedestre","Rua_tracejado","Vila_Rua"}) {
    var t = raiz.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == n || x.name.StartsWith(n + "_"));
    if (!t) { s += n + ": -\n"; continue; }
    var mr = t.GetComponent<MeshRenderer>(); if (!mr) { s += n + ": sem MR\n"; continue; }
    s += n + " (" + t.parent.name + "): " + string.Join(", ", mr.sharedMaterials.Select(m => m ? $"{m.name} [{AssetDatabase.GetAssetPath(m)}] shader={m.shader.name} tex={(m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") ? m.GetTexture("_BaseMap").name : "-")} esc={(m.HasProperty("_BaseMap") ? m.GetTextureScale("_BaseMap").ToString() : "")}" : "null")) + "\n";
  }
  return s;
} }
