// ARG "x0;x1;z0;z1;passo": células (centro) não cobertas pelos triângulos desenhados de Chao_Nivel_Baixo NEM da LN_R1_Q2_4_LOD0 (topo, em xz)
using UnityEngine; using System.Linq; using System.Text; using System.Collections.Generic; using System.Globalization;
public static class Script {
  public static List<Vector3[]> Tris(GameObject g, bool soTopo) { var m = g.GetComponent<MeshFilter>().sharedMesh; var W = g.transform.localToWorldMatrix; var v = m.vertices.Select(p => W.MultiplyPoint3x4(p)).ToArray(); var l = new List<Vector3[]>();
    for (int s = 0; s < m.subMeshCount; s++) { var t = m.GetTriangles(s); for (int i = 0; i < t.Length; i += 3) { var a = v[t[i]]; var b = v[t[i+1]]; var c = v[t[i+2]]; if (soTopo && Mathf.Abs(Vector3.Cross(b - a, c - a).normalized.y) < 0.3f) continue; l.Add(new[]{a,b,c}); } } return l; }
  public static bool Dentro(List<Vector3[]> l, float x, float z) { foreach (var t in l) { if (x < Mathf.Min(t[0].x,t[1].x,t[2].x) || x > Mathf.Max(t[0].x,t[1].x,t[2].x) || z < Mathf.Min(t[0].z,t[1].z,t[2].z) || z > Mathf.Max(t[0].z,t[1].z,t[2].z)) continue;
      float d1 = (x - t[1].x) * (t[0].z - t[1].z) - (t[0].x - t[1].x) * (z - t[1].z), d2 = (x - t[2].x) * (t[1].z - t[2].z) - (t[1].x - t[2].x) * (z - t[2].z), d3 = (x - t[0].x) * (t[2].z - t[0].z) - (t[2].x - t[0].x) * (z - t[0].z);
      if (!((d1 < 0 || d2 < 0 || d3 < 0) && (d1 > 0 || d2 > 0 || d3 > 0))) return true; } return false; }
  public static string Run() { var ci = CultureInfo.InvariantCulture; var a = "@ARG@".Split(';').Select(s => float.Parse(s, ci)).ToArray();
    var chao = GameObject.Find("ReeloCityBairros/Bairro_LajeNova/Chao_Nivel_Baixo"); var rua = GameObject.Find("ReeloCityBairros/MalhaViaria/LN_R1_Ruas/LN_R1_Q2_4/LN_R1_Q2_4_LOD0");
    var C = Tris(chao, false).Where(t => t.Max(q => q.x) > a[0] - 5 && t.Min(q => q.x) < a[1] + 5 && t.Max(q => q.z) > a[2] - 5 && t.Min(q => q.z) < a[3] + 5).ToList(); var R = Tris(rua, true);
    var sb = new StringBuilder(); int n = 0;
    for (float z = a[3] - a[4] / 2; z > a[2]; z -= a[4]) { for (float x = a[0] + a[4] / 2; x < a[1]; x += a[4]) { bool c = Dentro(C, x, z), r = Dentro(R, x, z); char ch = c ? (r ? 'B' : '.') : (r ? 'r' : '#'); if (ch == '#') n++; sb.Append(ch); } sb.Append("\n"); }
    return $"descoberto {n} células (tris chão na área {C.Count})\n" + sb; } }
