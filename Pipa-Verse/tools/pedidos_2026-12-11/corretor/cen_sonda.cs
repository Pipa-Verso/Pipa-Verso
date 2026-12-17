using UnityEngine; using System.Linq;
public static class Script { public static string Run() { Physics.SyncTransforms(); var sb=new System.Text.StringBuilder(); var ci=System.Globalization.CultureInfo.InvariantCulture;
  foreach (var s in "@ARG@".Split('|')) { var a=s.Split(';'); var p=new Vector3(float.Parse(a[0],ci),120,float.Parse(a[1],ci));
    sb.Append("["+s+"] ");
    foreach (var h in Physics.RaycastAll(p,Vector3.down,240f,PipaVerse.Tri.MascaraCenario,QueryTriggerInteraction.Ignore).OrderBy(h=>h.distance).Take(3)) {
      var mc=h.collider as MeshCollider; var r=h.collider.GetComponent<Renderer>(); string mat="?";
      if (mc&&mc.sharedMesh&&r){ var m=mc.sharedMesh; int sub=0; for(int i=0;i<m.subMeshCount;i++) if(h.triangleIndex>=(int)m.GetSubMesh(i).indexStart/3) sub=i; mat=sub+"/"+m.subMeshCount+":"+(sub<r.sharedMaterials.Length&&r.sharedMaterials[sub]?r.sharedMaterials[sub].name:"-")+" rm="+r.sharedMaterials.Length+" same="+(h.collider.GetComponent<MeshFilter>()?.sharedMesh==m);}
      sb.Append(h.collider.name+" y="+h.point.y.ToString("F2")+" n="+h.normal.y.ToString("F2")+" mat="+mat+" ; "); }
    sb.Append(" || "); }
  return sb.ToString(); } }
