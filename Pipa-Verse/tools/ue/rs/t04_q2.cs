using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() { var sb=new System.Text.StringBuilder();
  System.Func<float,float,float,float,float,float,Bounds> B=(x0,x1,y0,y1,z0,z1)=>{var b=new Bounds(); b.SetMinMax(new Vector3(x0,y0,z0)-Vector3.one*0.05f,new Vector3(x1,y1,z1)+Vector3.one*0.05f); return b;};
  var caixas=new[]{ B(22,52,3,4.3f,-8,24), B(19,55,3,5.2f,-12,-11.2f), B(-46.4f,-30,6,6.9f,-40.4f,-12), B(-22,-6,6,6.9f,-40.4f,-40), B(-14.4f,14.4f,13,14,-96.4f,-80) };
  foreach (var r in GameObject.Find("ReeloCityBairros/Bairro_Vila").GetComponentsInChildren<Renderer>()) {
    if (!caixas.Any(c=>c.Intersects(r.bounds))) continue; var b=r.bounds; if (b.size.x>40||b.size.z>40) continue;
    if (r.name.StartsWith("Muro_")||r.name.StartsWith("Mureta_")) continue;
    var mf=r.GetComponent<MeshFilter>(); sb.AppendLine($"{r.transform.parent.name}/{r.name} {b.min.ToString("F2")}..{b.max.ToString("F2")} v={(mf?mf.sharedMesh.vertexCount:0)} mat={r.sharedMaterial.name} col={(r.GetComponent<Collider>()?"S":"N")}");
  }
  return sb.ToString(); }}
