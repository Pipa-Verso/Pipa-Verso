// t01 (12/11): em Play, só na memória. ARG antes = põe de volta nas 3 pistas as malhas originais do FBX (lateral aberta),
// depois = as malhas *_lateral (corrigidas). Diz se o renderer está em static batch (aí a troca não aparece).
using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "fora do Play";
  const string FBX = "Assets/PipaVerse/Environment/SkateParks/PISTA_SkateReelo/Models/SM_Pista_PISTA_SkateReelo.fbx";
  const string PASTA = "Assets/PipaVerse/Environment/SkateParks/PISTA_SkateReelo/Models/";
  var orig = AssetDatabase.LoadAllAssetsAtPath(FBX).OfType<Mesh>().Where(x => x.name.StartsWith("SM_Concreto_")).ToDictionary(x => x.name);
  bool antes = "@ARG@" == "antes"; string s = "";
  foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
    if (!mf.sharedMesh || !mf.sharedMesh.name.StartsWith("SM_Concreto_PISTA")) continue;
    var nome = mf.sharedMesh.name.Replace("_lateral", "");
    var alvo = antes ? orig[nome] : AssetDatabase.LoadAssetAtPath<Mesh>(PASTA + nome + "_lateral.asset");
    var r = mf.GetComponent<MeshRenderer>();
    s += $"{mf.transform.root.name}/{mf.name}: {mf.sharedMesh.name} -> {(alvo ? alvo.name : "null")} batch={(r && r.isPartOfStaticBatch)}; ";
    if (alvo) mf.sharedMesh = alvo;
  }
  return s;
} }
