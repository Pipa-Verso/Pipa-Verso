using UnityEngine; using System.Linq;
public static class Script { public static string Run() { var sb=new System.Text.StringBuilder(); var p=GameObject.Find("ReeloCityBairros/Bairro_Parque").transform;
  foreach(Transform c in p){ if(!c.name.StartsWith("Rua_saida")) continue; var m=c.GetComponent<MeshFilter>().sharedMesh; var W=c.localToWorldMatrix; var v=m.vertices; var t=m.triangles; float up=0, tot=0; var xs=new System.Collections.Generic.List<float>();
    for(int i=0;i<t.Length;i+=3){ var A=W.MultiplyPoint3x4(v[t[i]]); var B=W.MultiplyPoint3x4(v[t[i+1]]); var C=W.MultiplyPoint3x4(v[t[i+2]]); var n=Vector3.Cross(B-A,C-A); float ar=n.magnitude*0.5f; tot+=ar; if(n.normalized.y>0.7f) up+=ar; }
    sb.Append($"{c.name}: tris={t.Length/3} área topo={up:F1} m² total={tot:F1} caixa={c.GetComponent<Renderer>().bounds.size:F1} col={(c.GetComponent<Collider>()?c.GetComponent<Collider>().GetType().Name:"-")} | "); }
  return sb.ToString(); } }
