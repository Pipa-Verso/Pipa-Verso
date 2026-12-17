using UnityEngine; using UnityEditor; using System.Text; using System.Linq; using System.Collections.Generic;
public static class Script {
  static bool NaoLod0(Renderer r){ var lg=r.GetComponentInParent<LODGroup>(true); if(!lg) return false; var ls=lg.GetLODs(); for(int i=1;i<ls.Length;i++) if (ls[i].renderers.Contains(r) && !ls[0].renderers.Contains(r)) return true; return false; }
  static bool Bary(Vector3 a, Vector3 b, Vector3 c, float x, float z, out float y){ y=0; float d=(b.z-c.z)*(a.x-c.x)+(c.x-b.x)*(a.z-c.z); if(Mathf.Abs(d)<1e-10f) return false;
    float l1=((b.z-c.z)*(x-c.x)+(c.x-b.x)*(z-c.z))/d, l2=((c.z-a.z)*(x-c.x)+(a.x-c.x)*(z-c.z))/d, l3=1-l1-l2; if(l1<-1e-4f||l2<-1e-4f||l3<-1e-4f) return false; y=l1*a.y+l2*b.y+l3*c.y; return true; }
  public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO play";
  var m = GameObject.Find("Pontos/loja_bikes_laje").transform; var sb = new StringBuilder();
  var area = new Bounds(m.position + m.forward*2.5f, new Vector3(26,2,26));
  var tris = new List<(Vector3,Vector3,Vector3,string)>();
  foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) { if(!r.enabled||!r.gameObject.activeInHierarchy||!r.bounds.Intersects(area)||NaoLod0(r)) continue; if (r.GetComponentInParent<PipaVerse.Bicicleta>()) continue; var mm=r.GetComponent<MeshFilter>()?.sharedMesh; if(!mm) continue; var M=r.localToWorldMatrix; var w=mm.vertices.Select(v=>M.MultiplyPoint3x4(v)).ToArray(); var id=mm.triangles;
    for(int i=0;i<id.Length;i+=3){ var a=w[id[i]]; var b=w[id[i+1]]; var c=w[id[i+2]]; if (Vector3.Cross(b-a,c-a).normalized.y<0.6f) continue; float lo=Mathf.Min(a.y,Mathf.Min(b.y,c.y)); if (lo>m.position.y+0.6f || Mathf.Max(a.y,Mathf.Max(b.y,c.y))<m.position.y-0.5f) continue; if (!area.Contains(new Vector3(a.x,area.center.y,a.z)) && !area.Contains(new Vector3(b.x,area.center.y,b.z))&& !area.Contains(new Vector3(c.x,area.center.y,c.z))) continue; tris.Add((a,b,c,r.name)); } }
  sb.AppendLine("tris "+tris.Count);
  var nomes=new HashSet<string>();
  foreach (var x in new[]{-9f,-5f,-3f,-1f,1.5f,3.5f,5.5f,6.5f,7.5f,8.5f,9.5f,11f}) { sb.Append($"x{x,5:F1}:");
    for (float z=-0.2f; z<=5.01f; z+=0.2f) { var q=m.position+m.right*x+m.forward*z; float best=float.MinValue; string nm="";
      foreach (var t in tris){ if (Bary(t.Item1,t.Item2,t.Item3,q.x,q.z,out float y) && y<m.position.y+0.6f && y>best){best=y; nm=t.Item4;} }
      nomes.Add(nm); sb.Append($" {(best-m.position.y)*100,3:F0}{(nm.Length>0?nm.Substring(0,2):"??")}"); }
    sb.AppendLine(); }
  sb.AppendLine(string.Join(" | ", nomes)); return sb.ToString(); } }
