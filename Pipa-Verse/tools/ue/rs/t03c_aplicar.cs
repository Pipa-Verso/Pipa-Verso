using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic;
// 21/10 T03 (3a rodada) — DECISÃO DO COORDENADOR: os retângulos ficam apagados; onde ficou buraco/grama/degrau,
// estende o PRÓPRIO chão de pedra da Vila (malha Vila_Patamares_pedra: mesmo material tri_pedra_fff4e0_1_1_n, mesmo UV planar
// uv=(x,z), mesma malha/colisor) para cobrir:
//  A) área do antigo calcada_obj9 (x -0,04..8,00 z 42,9..48,04) com topo em y=0,000 (= base da Escada_1461 e dos Casa_C14xx_Pedras),
//     borda arredondada que desce suave até 1 cm abaixo da grama (-0,09) em 0,30 m: sem degrau, sem fresta, sem quina viva;
//  B) buracos do antigo calcada_obj5 na calçada da rua (x 57,9..65,9 z 73,1..74,0): mesma geometria do Preenchimento_frestas_obj5
//     (topo 0,155 rente à calçada vizinha 0,156..0,160), agora em pedra; o Preenchimento_frestas_obj5 (Rua_Calcada) é APAGADO.
public static class Script { public static string Run() {
  var o = new System.Text.StringBuilder();
  var cena = EditorSceneManager.GetActiveScene(); if (!cena.path.EndsWith("ReeloCity.unity")) return "cena errada: " + cena.path;
  if (EditorApplication.isPlayingOrWillChangePlaymode) return "em Play — abortado";
  var pedraGo = GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_Patamares_pedra/inst24_1_tri_pedra_fff4e0_1_1_n");
  var mf = pedraGo.GetComponent<MeshFilter>(); var mc = pedraGo.GetComponent<MeshCollider>(); var m = mf.sharedMesh;
  const string CAM = "Assets/PipaVerse/Cenario/ReeloCity/Malhas/Vila_Patamares_pedra.asset";
  if (AssetDatabase.GetAssetPath(m) != CAM || mc.sharedMesh != m) return "malha inesperada: " + AssetDatabase.GetAssetPath(m);
  if (m.vertexCount != 3620) return "a malha da pedra já foi alterada (v=" + m.vertexCount + ") — abortado para não duplicar";
  var f5 = GameObject.Find("ReeloCityBairros/MalhaViaria/Preenchimento_frestas_obj5"); if (!f5) return "sem Preenchimento_frestas_obj5";
  var m5 = f5.GetComponent<MeshFilter>().sharedMesh; var tr5 = f5.transform;
  var V = new List<Vector3>(); m.GetVertices(V); var N = new List<Vector3>(); m.GetNormals(N); var T = new List<Vector4>(); m.GetTangents(T); var U = new List<Vector2>(); m.GetUVs(0, U);
  var I = new List<int>(m.GetTriangles(0)); int v0 = V.Count, t0 = I.Count / 3;
  // tangente de um vértice da pedra virado para cima (para o sinal w ficar igual)
  float w = 1; for (int i = 0; i < N.Count; i++) if (N[i].y > 0.99f) { w = T[i].w; o.AppendLine("tangente de referência " + T[i].ToString("F3")); break; }
  // ---------- A) obj9 ----------
  const float X0 = -0.04f, X1 = 8.00f, Z0 = 42.90f, Z1 = 48.04f, W = 0.30f, D = 0.09f;
  System.Func<float, float, float> H = (x, z) => { float dx = Mathf.Max(X0 - x, 0, x - X1), dz = Mathf.Max(Z0 - z, 0, z - Z1); float d = Mathf.Sqrt(dx * dx + dz * dz) / W; if (d >= 1) return -D; return -D * (1 - Mathf.Cos(Mathf.PI * d)) * 0.5f; };
  var xs = new List<float>(); var zs = new List<float>();
  void Eixo(List<float> l, float a, float b) { for (int k = 0; k <= 10; k++) l.Add(a - W + W * k / 10f); int n = Mathf.CeilToInt((b - a) / 0.5f); for (int k = 1; k <= n; k++) l.Add(a + (b - a) * k / n); for (int k = 1; k <= 10; k++) l.Add(b + W * k / 10f); }
  Eixo(xs, X0, X1); Eixo(zs, Z0, Z1); int nx = xs.Count, nz = zs.Count; int baseA = V.Count;
  for (int j = 0; j < nz; j++) for (int i = 0; i < nx; i++) { float x = xs[i], z = zs[j], y = H(x, z); const float e = 0.005f;
    var n = new Vector3(-(H(x + e, z) - H(x - e, z)) / (2 * e), 1, -(H(x, z + e) - H(x, z - e)) / (2 * e)).normalized;
    V.Add(new Vector3(x, y, z)); N.Add(n); U.Add(new Vector2(x, z)); var tg = Vector3.Cross(n, Vector3.forward).normalized; if (Vector3.Dot(tg, Vector3.right) < 0) tg = -tg; T.Add(new Vector4(tg.x, tg.y, tg.z, w)); }
  for (int j = 0; j < nz - 1; j++) for (int i = 0; i < nx - 1; i++) { int a = baseA + j * nx + i, b = a + nx, c = b + 1, d2 = a + 1; I.AddRange(new[] { a, b, c, a, c, d2 }); }
  int nA = V.Count - baseA; o.AppendLine("A) obj9: grade " + nx + "x" + nz + " = " + nA + " vértices, topo y=0,000 em x[" + X0 + "," + X1 + "] z[" + Z0 + "," + Z1 + "], borda suave até y=-0,09 em " + W + " m");
  // ---------- B) obj5 ----------
  var v5 = m5.vertices; var t5 = m5.GetTriangles(0); var n5 = m5.normals; int baseB = V.Count;
  for (int k = 0; k < v5.Length; k++) { var p = tr5.TransformPoint(v5[k]); if (p.y < 0.08f) p.y = -0.09f; /* lados descem até 1 cm abaixo da grama: nada no ar */ var nn = tr5.TransformDirection(n5[k]).normalized; V.Add(p); N.Add(nn);
    Vector2 uv; Vector4 tg; if (Mathf.Abs(nn.y) > 0.5f) { uv = new Vector2(p.x, p.z); tg = new Vector4(1, 0, 0, w); } else if (Mathf.Abs(nn.x) > 0.5f) { uv = new Vector2(p.z, p.y); tg = new Vector4(0, 0, 1, w); } else { uv = new Vector2(p.x, p.y); tg = new Vector4(1, 0, 0, w); }
    U.Add(uv); T.Add(tg); }
  foreach (var k in t5) I.Add(baseB + k);
  o.AppendLine("B) obj5: " + v5.Length + " vértices / " + t5.Length / 3 + " triângulos (mesma geometria do Preenchimento_frestas_obj5, topo 0,155) agora em pedra");
  // ---------- grava na própria malha da pedra ----------
  m.Clear(); m.indexFormat = V.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
  m.SetVertices(V); m.SetNormals(N); m.SetTangents(T); m.SetUVs(0, U); m.SetTriangles(I, 0); m.RecalculateBounds();
  EditorUtility.SetDirty(m); AssetDatabase.SaveAssets();
  mc.sharedMesh = null; mc.sharedMesh = m; mf.sharedMesh = m;
  var lod = pedraGo.GetComponent<LODGroup>(); if (lod) lod.RecalculateBounds();
  o.AppendLine("Vila_Patamares_pedra: " + v0 + " -> " + m.vertexCount + " vértices, " + t0 + " -> " + I.Count / 3 + " triângulos, bounds " + m.bounds.min.ToString("F3") + "-" + m.bounds.max.ToString("F3"));
  // ---------- apaga o Preenchimento_frestas_obj5 (Rua_Calcada) e a malha dele ----------
  Object.DestroyImmediate(f5); var c5 = "Assets/PipaVerse/Cenario/ReeloCity/MalhaViaria/Preenchimento_frestas_obj5.asset";
  o.AppendLine("Preenchimento_frestas_obj5 apagado da cena; malha apagada=" + AssetDatabase.DeleteAsset(c5));
  Physics.SyncTransforms();
  EditorSceneManager.MarkSceneDirty(cena); o.AppendLine("cena salva=" + EditorSceneManager.SaveScene(cena));
  return o.ToString(); }}
