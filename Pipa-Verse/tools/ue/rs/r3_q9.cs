using UnityEngine; using System.Linq; using System.Text;
public static class Script { public static string Run(){ var sb=new StringBuilder(); var vila=GameObject.Find("ReeloCityBairros/Bairro_Vila");
  foreach(var r in vila.GetComponentsInChildren<MeshRenderer>().Where(r=>r.name.StartsWith("Casa_G49_"))) sb.AppendLine(r.name+" b="+r.bounds.min.ToString("F2")+".."+r.bounds.max.ToString("F2")+" col="+(r.GetComponent<Collider>()?"s":"n"));
  var c=new Vector3(-35.01f,10.0f,-46.34f);
  foreach(var d in new[]{Vector3.forward,Vector3.back,Vector3.left,Vector3.right}) foreach(var h in Physics.RaycastAll(c-d*0.8f,d,1.6f).OrderBy(h=>h.distance)) sb.AppendLine($"raio {d}: {h.collider.name} em {h.point:F3} n={h.normal:F2}");
  return sb.ToString(); } }
