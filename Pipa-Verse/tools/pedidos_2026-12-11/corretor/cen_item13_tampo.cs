// Pedido 11/12 item 13 (img11, CORRETOR): a calçada do Parque junto da cerca (Rua da Brisa Leve) tinha a face da guia, mas nenhum TAMPO:
// a borda do piso some no ângulo da img11. Regra (todas as calçadas do Parque: anel_rua, beirarua, saída oeste): em toda aresta de borda do
// piso (aresta de um só triângulo de topo) põe o tampo da guia — faixa de 0,15 m para dentro, 1,5 cm acima do piso, em concreto claro
// (Meio_fio.002, o da guia da cidade) — e a face de 1,5 cm na borda. Inclui a calçada nova da rua da img10 (item 12, Calcadas_Parque_saida_img10). Objeto próprio Guias_tampo_Parque (sem colisor). ARG = ANALISAR | APLICAR
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  var nomes = new[]{ "ReeloCityBairros/Bairro_Parque/Calcadas_Parque_anel_rua", "ReeloCityBairros/Bairro_Parque/Calcadas_Parque_beirarua", "ReeloCityBairros/Bairro_Parque/Calcadas_Parque_saida_oeste", "ReeloCityBairros/Bairro_Parque/Calcadas_Parque_saida_img10" };
  var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>(); int arestas = 0, pulos = 0; string r = ""; Physics.SyncTransforms();
  foreach (var nome in nomes) { var g = GameObject.Find(nome); if (!g) { r += "falta " + nome + "; "; continue; } var m = g.GetComponent<MeshFilter>().sharedMesh; var W = g.transform.localToWorldMatrix; var w = m.vertices.Select(p => W.MultiplyPoint3x4(p)).ToArray();
    var tri = m.GetTriangles(0); var cont = new Dictionary<(long, long), (Vector3 a, Vector3 b, Vector3 c, int n)>();
    long K(Vector3 p) => ((long)Mathf.RoundToInt(p.x * 200) << 32) ^ (uint)Mathf.RoundToInt(p.z * 200);
    for (int i = 0; i < tri.Length; i += 3) { var P = new[]{ w[tri[i]], w[tri[i+1]], w[tri[i+2]] }; if (Vector3.Cross(P[1] - P[0], P[2] - P[0]).normalized.y < 0.9f) continue; var cen = (P[0] + P[1] + P[2]) / 3f;
      for (int e = 0; e < 3; e++) { var a = P[e]; var b = P[(e + 1) % 3]; long ka = K(a), kb = K(b); var key = ka < kb ? (ka, kb) : (kb, ka); if (cont.TryGetValue(key, out var x)) cont[key] = (x.a, x.b, x.c, x.n + 1); else cont[key] = (a, b, cen, 1); } }
    foreach (var e in cont.Values.Where(e => e.n == 1)) { var a = e.a; var b = e.b; var dir = b - a; dir.y = 0; float L = dir.magnitude; if (L < 0.02f) continue; dir /= L;
      var inn = new Vector3(-dir.z, 0, dir.x); var mid = (a + b) / 2f; if (Vector3.Dot(e.c - mid, inn) < 0) inn = -inn;
      // só borda com degrau: logo fora (0,12 m) a 1ª superfície está 5 cm ou mais abaixo do piso
      var fora = mid - inn * 0.12f; if (Physics.Raycast(new Vector3(fora.x, mid.y + 3f, fora.z), Vector3.down, out var hf, 10f, ~0, QueryTriggerInteraction.Ignore) && hf.point.y > mid.y - 0.05f) { pulos++; continue; } arestas++;
      const float LARG = 0.15f, H = 0.015f; var a1 = a + Vector3.up * H; var b1 = b + Vector3.up * H; var a2 = a1 + inn * LARG; var b2 = b1 + inn * LARG; float s0 = (a.x + a.z) * 2f, s1 = s0 + L * 2f;
      int n = v.Count; v.AddRange(new[]{ a1, b1, b2, a2 }); uv.AddRange(new[]{ new Vector2(s0, 0), new Vector2(s1, 0), new Vector2(s1, 0.3f), new Vector2(s0, 0.3f) });
      // topo virado para cima
      if (Vector3.Cross(b1 - a1, b2 - a1).y > 0) t.AddRange(new[]{ n, n+1, n+2, n, n+2, n+3 }); else t.AddRange(new[]{ n, n+2, n+1, n, n+3, n+2 });
      // face de 1,5 cm virada para fora
      int f = v.Count; v.AddRange(new[]{ a, b, b1, a1 }); uv.AddRange(new[]{ new Vector2(s0, 0), new Vector2(s1, 0), new Vector2(s1, 0.03f), new Vector2(s0, 0.03f) });
      if (Vector3.Dot(Vector3.Cross(b - a, b1 - a), -inn) > 0) t.AddRange(new[]{ f, f+1, f+2, f, f+2, f+3 }); else t.AddRange(new[]{ f, f+2, f+1, f, f+3, f+2 }); } }
  r += $"arestas com degrau {arestas} (juntas sem degrau puladas {pulos}), vértices {v.Count}";
  if ("@ARG@" != "APLICAR") return r;
  var mm = new Mesh { name = "Guias_tampo_Parque_2026-12-11", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; mm.SetVertices(v); mm.SetUVs(0, uv); mm.SetTriangles(t, 0); mm.RecalculateNormals(); mm.RecalculateTangents(); mm.RecalculateBounds();
  const string A = "Assets/PipaVerse/Cenario/ReeloCity/Recortes/Guias_tampo_Parque_2026-12-11.asset"; AssetDatabase.CreateAsset(mm, A); AssetDatabase.SaveAssets();
  var bei = GameObject.Find(nomes[1]); var go = new GameObject("Guias_tampo_Parque"); go.transform.SetParent(bei.transform.parent, false); go.transform.position = Vector3.zero; go.transform.rotation = Quaternion.identity;
  go.layer = bei.layer; GameObjectUtility.SetStaticEditorFlags(go, GameObjectUtility.GetStaticEditorFlags(bei)); go.AddComponent<MeshFilter>().sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(A);
  go.AddComponent<MeshRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/PipaVerse/Cenario/ReeloCity/Materiais/Meio_fio.002.mat");
  UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(bei.scene); return "criado Guias_tampo_Parque; " + r; } }
