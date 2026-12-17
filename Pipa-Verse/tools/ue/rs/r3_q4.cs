using UnityEngine; using UnityEditor; using System.Linq; using System.Text;
public static class Script { public static string Run(){ var sb=new StringBuilder(); var r=GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_Guarnicoes");
  foreach(Transform t in r.transform){ if(!t.name.Contains("G125")) continue; var b=t.Find("LOD0").GetComponent<Renderer>().bounds; sb.AppendLine(t.name+" pos="+t.position.ToString("F3")+" rot="+t.eulerAngles.ToString("F0")+" esc="+t.localScale.ToString("F3")+" mesh="+t.Find("LOD0").GetComponent<MeshFilter>().sharedMesh.name+" b="+b.min.ToString("F2")+".."+b.max.ToString("F2")); }
  var m=AssetDatabase.FindAssets("Material_23 t:Material").Select(AssetDatabase.GUIDToAssetPath).ToArray(); sb.AppendLine(string.Join(",",m));
  foreach(var p in m){ var mm=AssetDatabase.LoadAssetAtPath<Material>(p); sb.AppendLine(mm.shader.name+" kw="+string.Join(",",mm.shaderKeywords)+" base="+(mm.HasProperty("_BaseColor")?mm.GetColor("_BaseColor").ToString():"")+" emis="+(mm.HasProperty("_EmissionColor")?mm.GetColor("_EmissionColor").ToString():"")); }
  var d=GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_Casas/Casa_G125_Porta_05"); sb.AppendLine("porta05 b="+d.GetComponent<Renderer>().bounds.min.ToString("F3")+".."+d.GetComponent<Renderer>().bounds.max.ToString("F3"));
  return sb.ToString(); } }
