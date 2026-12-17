// [20/10 T16] só leitura: forma das manchas de óleo (submalha 0 da rampa da mecânica)
using UnityEngine; using System.Collections.Generic; using System.Linq;
public static class Script { public static string Run() {
  var go = GameObject.Find("ReeloCityBairros/Bairro_Vila/Lojas_Reelo/PF_Shop_ReeloMecanica/SM_Shop_ReeloMecanica/SM_Rampa_ReeloMecanica");
  var m = go.GetComponent<MeshFilter>().sharedMesh; var v = m.vertices; var uv = new List<Vector2>(); m.GetUVs(0, uv); var nrm = m.normals;
  var t0 = m.GetTriangles(0); var t1 = new HashSet<int>(m.GetTriangles(1));
  var vs = new HashSet<int>(t0); int comp = 0; var s = $"uv0={uv.Count} verts sub0={vs.Count} compartilhados com sub1={vs.Count(i=>t1.Contains(i))}\n";
  // componentes por adjacência
  var pai = new Dictionary<int,int>(); foreach (var i in vs) pai[i]=i; int F(int x){ while(pai[x]!=x) x=pai[x]=pai[pai[x]]; return x; }
  for (int k=0;k<t0.Length;k+=3){ pai[F(t0[k+1])]=F(t0[k]); pai[F(t0[k+2])]=F(t0[k]); }
  foreach (var g in vs.GroupBy(F)) { comp++; var p = g.Select(i=>v[i]).ToList();
    s += $"mancha{comp}: n={p.Count} x {p.Min(q=>q.x):F2}..{p.Max(q=>q.x):F2} z {p.Min(q=>q.z):F2}..{p.Max(q=>q.z):F2} y {p.Min(q=>q.y):F3}..{p.Max(q=>q.y):F3} nrmY={nrm[g.First()].y:F2}\n"; }
  return s; } }
