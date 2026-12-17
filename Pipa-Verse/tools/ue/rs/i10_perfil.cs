using UnityEngine; using UnityEditor; using System.Text; using System.Linq;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO play"; Physics.SyncTransforms();
  var m = GameObject.Find("Pontos/loja_bikes_laje").transform; var sb = new StringBuilder();
  foreach (var x in new[]{-9f,-7f,-5f,-4f,-3f,-2f,-1f,0f,1.5f,3.5f,5.5f,6.5f,7.5f,8.5f,9.5f,11f}) { sb.Append($"x{x,5:F1}:");
    for (float z=-0.2f; z<=5.01f; z+=0.2f) { var q=m.position+m.right*x+m.forward*z; float best=float.MinValue; string nm="";
      foreach (var h in Physics.RaycastAll(q+Vector3.up*2.5f, Vector3.down, 4f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) if (h.point.y>best && h.point.y < m.position.y+0.6f){best=h.point.y; nm=h.collider.name;}
      sb.Append($" {(best-m.position.y)*100,3:F0}{(nm.Length>0?nm.Substring(0,1):"?")}"); }
    sb.AppendLine(); }
  // nomes únicos
  var nomes = new System.Collections.Generic.HashSet<string>();
  for (float x=-10;x<=11;x+=0.5f) for (float z=-0.2f; z<=5f; z+=0.2f){ var q=m.position+m.right*x+m.forward*z; foreach (var h in Physics.RaycastAll(q+Vector3.up*2.5f, Vector3.down, 4f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) if (h.point.y < m.position.y+0.6f) nomes.Add(h.collider.name+"@"+(h.collider.transform.parent?h.collider.transform.parent.name:"")); }
  sb.AppendLine(string.Join(" | ", nomes));
  return sb.ToString(); } }
