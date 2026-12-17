using UnityEngine; using UnityEditor; using System.Linq; using System.IO;
public static class Script { public static string Run(){ if(EditorApplication.isPlaying) return "Play";
  var usados=new System.Collections.Generic.HashSet<string>(GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_Guarnicoes").GetComponentsInChildren<MeshFilter>().Select(m=>AssetDatabase.GetAssetPath(m.sharedMesh)));
  int n=0; foreach(var g in AssetDatabase.FindAssets("t:Mesh",new[]{"Assets/PipaVerse/Cenario/FrentesPedra/Guarnicoes"})){ var p=AssetDatabase.GUIDToAssetPath(g); if(!usados.Contains(p) && !System.Text.RegularExpressions.Regex.IsMatch(Path.GetFileName(p),@"_pd+.asset$")){ AssetDatabase.DeleteAsset(p); n++; } }
  return "apagados "+n+" módulos sem uso; em uso "+usados.Count; } }
