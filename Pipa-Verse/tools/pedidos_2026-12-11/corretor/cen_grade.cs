using UnityEngine; using System.Linq;
public static class Script { public static string Run() { Physics.SyncTransforms(); var sb=new System.Text.StringBuilder();
  for (float z=379f; z>=366f; z-=0.5f) { sb.Append($"{z,6:F1} "); for (float x=-61f; x<=-48f; x+=0.5f) { var h=Physics.RaycastAll(new Vector3(x,40,z),Vector3.down,80).OrderBy(q=>q.distance).FirstOrDefault(); string c=h.collider==null?" ":h.collider.name.StartsWith("Laje_Principal")?"L":h.collider.name.StartsWith("Escada_Laje")?(h.point.y>15.3f?"M":"e"):h.collider.name.StartsWith("Patamar")?"p":h.collider.name.StartsWith("LN_R1")?"r":h.collider.name.StartsWith("T35")?"T":h.collider.name.StartsWith("Arvore")?"a":"?"; sb.Append(c); } sb.Append(" | "); }
  return sb.ToString(); } }
