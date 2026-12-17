using UnityEngine; using UnityEditor; using System.Linq; using System.Text;
public static class Script { static string P(Transform t){ var s=t.name; while(t.parent){t=t.parent; s=t.name+"/"+s;} return s; }
 public static string Run(){ var sb=new StringBuilder(); var b=new Bounds(); b.SetMinMax(new Vector3(-25.75f,1.0f,54.55f),new Vector3(-25.35f,2.7f,54.9f));
  foreach(var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude,FindObjectsSortMode.None)){ if(!r.bounds.Intersects(b)) continue; var mf=r.GetComponent<MeshFilter>();
    sb.AppendLine(P(r.transform)+" b="+r.bounds.min.ToString("F3")+".."+r.bounds.max.ToString("F3")+" mesh="+(mf&&mf.sharedMesh?mf.sharedMesh.name:"-")+" mats="+string.Join(",",r.sharedMaterials.Select(m=>m?m.name:"-")));
    if(mf&&mf.sharedMesh&&mf.sharedMesh.isReadable&&r.name.Contains("Pedras")){ var v=mf.sharedMesh.vertices; var t=mf.sharedMesh.triangles; int n=0; for(int i=0;i<t.Length;i+=3){ var c=r.transform.TransformPoint((v[t[i]]+v[t[i+1]]+v[t[i+2]])/3); if(b.Contains(c)) n++; } sb.AppendLine("   tris de pedra na zona="+n); } }
  return sb.ToString(); } }
