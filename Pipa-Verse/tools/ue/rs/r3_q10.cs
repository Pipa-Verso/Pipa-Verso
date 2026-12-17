using UnityEngine; using System.Linq; using System.Text;
public static class Script { public static string Run(){ var sb=new StringBuilder(); var vila=GameObject.Find("ReeloCityBairros/Bairro_Vila");
  foreach(var r in vila.GetComponentsInChildren<MeshRenderer>().Where(r=>r.name.StartsWith("Casa_G64_")&&!r.name.Contains("LOD"))) sb.AppendLine(r.name+" b="+r.bounds.min.ToString("F2")+".."+r.bounds.max.ToString("F2"));
  foreach(Transform t in vila.transform.Find("Vila_Guarnicoes")) if(t.name.Contains("G64")) sb.AppendLine(t.name+" p="+t.position.ToString("F2")+" fwd="+t.forward.ToString("F2")+" esc="+t.localScale.ToString("F2")+" "+t.Find("LOD0").GetComponent<MeshFilter>().sharedMesh.name);
  return sb.ToString(); } }
