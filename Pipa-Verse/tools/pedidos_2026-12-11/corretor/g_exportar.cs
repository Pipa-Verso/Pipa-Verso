// Pedido 11/12 item 9 — GUIA NOVA da esquina da img07 (12/12, plano aprovado pelo coordenador). Passo 1 de 3 (só leitura):
// grava em ARG (arquivo) as malhas de chão e de guia da esquina com os triângulos que encostam na janela x 255–300, z 455–500:
// M|caminho|asset|nVerts|nTris_por_sub|usos_da_malha|tem_uv2|tem_cores|tem_tangentes|mats   e   T|sub|idx|3×(x,y,z, nx,ny,nz, u,v) em MUNDO.
// O gerador (g_gerar.py) lê isto, calcula a guia nova e os recortes, e o aplicador (g_aplicar.cs) grava.
using UnityEngine; using UnityEditor; using System.Linq; using System.Globalization; using System.Text;
public static class Script { public static string Run() { var ci = CultureInfo.InvariantCulture; var sb = new StringBuilder(); int nt = 0;
  string[] nomes = { "ReeloCityBairros/MalhaViaria/Calcadas", "ReeloCityBairros/MalhaViaria/Asfalto", "ReeloCityBairros/Bairro_Centro/Calcada_quadra_20", "ReeloCityBairros/Bairro_Centro/Calcada_quadra_21", "ReeloCityBairros/Bairro_Centro/Calcada_quadra_25", "ReeloCityBairros/Bairro_Centro/Calcada_q21_preenche" };
  var todosMF = Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None);
  foreach (var nome in nomes) { var go = GameObject.Find(nome); if (!go) return "não achei " + nome; var mf = go.GetComponent<MeshFilter>(); var mr = go.GetComponent<MeshRenderer>(); var m = mf.sharedMesh; var W = go.transform.localToWorldMatrix;
    int usos = todosMF.Count(f => f.sharedMesh == m);
    sb.Append("M|").Append(nome).Append('|').Append(AssetDatabase.GetAssetPath(m)).Append('|').Append(m.vertexCount).Append('|').Append(string.Join(",", Enumerable.Range(0, m.subMeshCount).Select(s => (m.GetIndexCount(s) / 3).ToString()))).Append('|').Append(usos)
      .Append('|').Append(m.uv2.Length > 0).Append('|').Append(m.colors.Length > 0).Append('|').Append(m.tangents.Length > 0).Append('|').Append(string.Join(",", mr.sharedMaterials.Select(z => z ? z.name : "?"))).Append('\n');
    var v = m.vertices; var n = m.normals; var uv = m.uv; var w = v.Select(p => W.MultiplyPoint3x4(p)).ToArray();
    for (int s = 0; s < m.subMeshCount; s++) { var t = m.GetTriangles(s);
      for (int i = 0; i < t.Length; i += 3) { var P = new[]{ w[t[i]], w[t[i+1]], w[t[i+2]] }; if (P.Max(q => q.x) < 255 || P.Min(q => q.x) > 300 || P.Max(q => q.z) < 455 || P.Min(q => q.z) > 500) continue;
        sb.Append("T|").Append(s).Append('|').Append(i / 3);
        for (int k = 0; k < 3; k++) { int j = t[i + k]; var nn = n.Length > 0 ? W.MultiplyVector(n[j]).normalized : Vector3.zero; var u = uv.Length > 0 ? uv[j] : Vector2.zero;
          sb.Append('|').Append(string.Join(",", new[]{ w[j].x, w[j].y, w[j].z, nn.x, nn.y, nn.z, u.x, u.y }.Select(f => f.ToString("R", ci)))); }
        sb.Append('\n'); nt++; } } }
  System.IO.File.WriteAllText("@ARG@", sb.ToString()); return $"{nt} triângulos exportados"; } }
