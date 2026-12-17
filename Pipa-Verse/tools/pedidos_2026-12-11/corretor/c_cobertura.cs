// ARG "x0;x1;z0;z1;passo": mapa de cobertura (topo) das calçadas do Parque: O = só na malha original, N = só na nova, B = nas duas, . = nenhuma
using UnityEngine; using UnityEditor; using System.Linq; using System.Text; using System.Collections.Generic; using System.Globalization;
public static class Script {
  static List<Vector3[]> Tops(Mesh m, Matrix4x4 W) { var v = m.vertices.Select(p => W.MultiplyPoint3x4(p)).ToArray(); var l = new List<Vector3[]>();
    for (int s = 0; s < m.subMeshCount; s++) { var t = m.GetTriangles(s); for (int i = 0; i < t.Length; i += 3) { var a = v[t[i]]; var b = v[t[i+1]]; var c = v[t[i+2]]; var n = Vector3.Cross(b - a, c - a); if (n.magnitude < 1e-6f || Mathf.Abs(n.normalized.y) < 0.9f) continue; l.Add(new[]{a,b,c}); } } return l; }
  static bool Dentro(List<Vector3[]> l, float x, float z) { foreach (var t in l) { if (x < Mathf.Min(t[0].x,t[1].x,t[2].x) || x > Mathf.Max(t[0].x,t[1].x,t[2].x) || z < Mathf.Min(t[0].z,t[1].z,t[2].z) || z > Mathf.Max(t[0].z,t[1].z,t[2].z)) continue;
      float d1 = (x - t[1].x) * (t[0].z - t[1].z) - (t[0].x - t[1].x) * (z - t[1].z), d2 = (x - t[2].x) * (t[1].z - t[2].z) - (t[1].x - t[2].x) * (z - t[2].z), d3 = (x - t[0].x) * (t[2].z - t[0].z) - (t[2].x - t[0].x) * (z - t[0].z);
      bool neg = d1 < 0 || d2 < 0 || d3 < 0, pos = d1 > 0 || d2 > 0 || d3 > 0; if (!(neg && pos)) return true; } return false; }
  public static string Run() { var a = "@ARG@".Split(';').Select(s => float.Parse(s, CultureInfo.InvariantCulture)).ToArray(); const string D = "Assets/PipaVerse/Cenario/ReeloCity/Recortes/";
    var O = new List<Vector3[]>(); var N = new List<Vector3[]>(); var sb = new StringBuilder();
    foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None)) { if (!mf.sharedMesh) continue; string p = AssetDatabase.GetAssetPath(mf.sharedMesh);
      foreach (var nome in new[]{"Bairro_Parque_Calcada_beirarua","Bairro_Parque_Calcada_anel_rua","Calcadas_t18"}) { if (!p.StartsWith(D + nome)) continue; sb.Append(mf.name + "=" + System.IO.Path.GetFileName(p) + " ");
        var orig = AssetDatabase.LoadAssetAtPath<Mesh>(D + nome + ".asset"); var W = mf.transform.localToWorldMatrix; if (orig) O.AddRange(Tops(orig, W)); N.AddRange(Tops(mf.sharedMesh, W)); } }
    sb.Append("\n");
    for (float z = a[3]; z >= a[2]; z -= a[4]) { sb.Append(z.ToString("0") + " "); for (float x = a[0]; x <= a[1]; x += a[4]) { bool o = Dentro(O, x, z), n = Dentro(N, x, z); sb.Append(o && n ? 'B' : o ? 'O' : n ? 'N' : '.'); } sb.Append("\n"); }
    return sb.ToString(); } }
