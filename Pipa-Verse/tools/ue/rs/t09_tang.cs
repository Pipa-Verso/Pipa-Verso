// T09 só leitura: tangentes/normais da malha do campão
using UnityEngine; using UnityEditor; using System.Text;
public static class Script { public static string Run() {
  var m = GameObject.Find("ReeloCityBairros/Bairro_Praca/Campao_grama_terra").GetComponent<MeshFilter>().sharedMesh;
  var T = m.tangents; var N = m.normals; var sb = new StringBuilder($"{AssetDatabase.GetAssetPath(m)} readable={m.isReadable}\n");
  int ruins = 0, perpend = 0; for (int i = 0; i < T.Length; i++) { var t = new Vector3(T[i].x, T[i].y, T[i].z); if (t.magnitude < 0.5f) ruins++; if (Mathf.Abs(Vector3.Dot(t.normalized, N[i])) > 0.3f) perpend++; }
  sb.AppendLine($"tangentes curtas={ruins} tangente não perpendicular à normal={perpend} de {T.Length}");
  for (int i = 0; i < T.Length; i += 120) sb.AppendLine($"v{i} n={N[i]} t={T[i]}");
  return sb.ToString(); }}
