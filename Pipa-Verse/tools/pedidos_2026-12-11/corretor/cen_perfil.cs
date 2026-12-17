// ARG = "x0,z0,x1,z1,passo" : ao longo do segmento, lista TODOS os colisores e altura (e renderers sem colisor por raycast de malha não dá) 
using UnityEngine; using System.Linq; using System.Globalization;
public static class Script { public static string Run() { Physics.SyncTransforms(); var a="@ARG@".Split(',').Select(x=>float.Parse(x,CultureInfo.InvariantCulture)).ToArray(); var sb=new System.Text.StringBuilder();
  var p0=new Vector2(a[0],a[1]); var p1=new Vector2(a[2],a[3]); int n=Mathf.CeilToInt((p1-p0).magnitude/a[4]);
  for(int i=0;i<=n;i++){ var p=Vector2.Lerp(p0,p1,i/(float)n); var hs=Physics.RaycastAll(new Vector3(p.x,5,p.y),Vector3.down,8).Where(h=>!h.collider.name.StartsWith("Chao_grama")).OrderBy(h=>h.distance);
    sb.Append($"({p.x:F1},{p.y:F1}) "+string.Join(" ",hs.Select(h=>{ string mat="?"; var mc=h.collider as MeshCollider; var r=h.collider.GetComponent<Renderer>(); if(mc&&mc.sharedMesh&&r&&mc.sharedMesh.isReadable){ int t=h.triangleIndex; var m=mc.sharedMesh; int acc=0; for(int s=0;s<m.subMeshCount;s++){ int c=(int)m.GetSubMesh(s).indexCount/3; if(t<acc+c){ mat=s<r.sharedMaterials.Length&&r.sharedMaterials[s]?r.sharedMaterials[s].name:"-"; break;} acc+=c; } } return h.collider.name.Replace("Calcadas_Parque_beirarua","CPB")+"["+mat+"]@"+h.point.y.ToString("F3"); }))+"\n"); }
  return sb.ToString(); } }
