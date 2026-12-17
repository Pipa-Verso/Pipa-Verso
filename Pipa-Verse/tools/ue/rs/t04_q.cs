using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() { var sb=new System.Text.StringBuilder();
  foreach(var n in new[]{"Objeto_81_Laje","Objeto_80_Laje","Objeto_82_Laje"}){ var t=GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_Rua/"+n); if(!t) continue; var r=t.GetComponent<Renderer>(); var c=t.GetComponent<Collider>(); sb.AppendLine($"{n} r={r.bounds.min}..{r.bounds.max} col={c.bounds.min}..{c.bounds.max} mat={r.sharedMaterial.name} v={t.GetComponent<MeshFilter>().sharedMesh.vertexCount}"); }
  return sb.ToString(); }}
