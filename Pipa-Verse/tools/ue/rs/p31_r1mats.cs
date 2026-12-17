using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  AssetDatabase.ImportAsset("Assets/PipaVerse/Environment/SkateParks/PISTA_SkateReelo/Materials/MAT_Pista_Piso.mat", ImportAssetOptions.ForceUpdate);
  var o = new System.Text.StringBuilder(); var cont = new Dictionary<string,int>();
  var raiz = GameObject.Find("ReeloCityBairros/MalhaViaria/LN_R1_Ruas");
  foreach (var r in raiz.GetComponentsInChildren<MeshRenderer>(true)) foreach (var m in r.sharedMaterials) { var k = m ? m.name + " tex=" + (m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") ? m.GetTexture("_BaseMap").name : "-") : "null"; cont[k] = cont.TryGetValue(k, out var v) ? v + 1 : 1; }
  foreach (var kv in cont) o.AppendLine(kv.Value + " " + kv.Key);
  o.AppendLine("pista tex=" + AssetDatabase.LoadAssetAtPath<Material>("Assets/PipaVerse/Environment/SkateParks/PISTA_SkateReelo/Materials/MAT_Pista_Piso.mat").GetTexture("_BaseMap").name);
  return o.ToString(); }}
