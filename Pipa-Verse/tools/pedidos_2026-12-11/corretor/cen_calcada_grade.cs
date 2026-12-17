// Pedido 11/12 (CORRETOR), gerador único de calçada do Parque sobre a grama (itens 12 e 16): ARG = "MODO|nome|x0;x1;z0;z1|x0;x1;z0;z1|..."
// (MODO = ANALISAR | APLICAR). Em cada faixa, grade de 0,25 m: a célula cujo topo (raio de cima, malha de colisão = visual) é GRAMA vira
// calçada no padrão das calçadas do Parque (piso Rua_Calcada a 0,15, UV mundo/2; sub 1 = guia Meio_fio.001). Em toda borda da calçada nova
// cujo vizinho é mais baixo (grama −0,08, asfalto 0,02) sobe a face da guia do topo do vizinho − 0,02 até 0,15; vizinho calçada (0,15–0,16) =
// sem face. Só toca onde é grama: nada fica em cima de asfalto nem de calçada existente (sem sobreposição, sem z-fighting).
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using System.Globalization;
public static class Script {
  const float C = 0.25f, Y = 0.15f;
  static int Tipo(float x, float z, out float y) { y = 0; var hs = Physics.RaycastAll(new Vector3(x, 60f, z), Vector3.down, 80f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance).ToList();
    foreach (var h in hs) { if (h.collider.attachedRigidbody) continue; string n = h.collider.name.ToLowerInvariant(); y = h.point.y;
      if (n.Contains("grama")) return 1; if (n.Contains("asfalto") || n.Contains("rua_")) return 2; if (n.Contains("calcada") || n.Contains("guia") || n.Contains("meio_fio")) return 3; return 4; } return 0; }
  public static string Run() { Physics.SyncTransforms(); var ci = CultureInfo.InvariantCulture; var a = "@ARG@".Split('|'); bool ap = a[0] == "APLICAR"; string nome = a[1];
    var v = new List<Vector3>(); var uv = new List<Vector2>(); var t0 = new List<int>(); var t1 = new List<int>(); int cel = 0, faces = 0; var tipos = new Dictionary<int, int>();
    for (int f = 2; f < a.Length; f++) { var q = a[f].Split(';').Select(s => float.Parse(s, ci)).ToArray(); float x0 = q[0], x1 = q[1], z0 = q[2], z1 = q[3];
      int nx = Mathf.RoundToInt((x1 - x0) / C), nz = Mathf.RoundToInt((z1 - z0) / C); var sim = new bool[nx, nz];
      for (int i = 0; i < nx; i++) for (int k = 0; k < nz; k++) { int tp = Tipo(x0 + (i + 0.5f) * C, z0 + (k + 0.5f) * C, out _); tipos[tp] = tipos.TryGetValue(tp, out var c0) ? c0 + 1 : 1; sim[i, k] = tp == 1; }
      for (int i = 0; i < nx; i++) for (int k = 0; k < nz; k++) { if (!sim[i, k]) continue; cel++; float xa = x0 + i * C, za = z0 + k * C, xb = xa + C, zb = za + C; int n = v.Count;
        foreach (var p in new[]{ new Vector3(xa,Y,za), new Vector3(xa,Y,zb), new Vector3(xb,Y,zb), new Vector3(xb,Y,za) }) { v.Add(p); uv.Add(new Vector2(p.x / 2f, p.z / 2f)); }
        t0.AddRange(new[]{ n, n+1, n+2, n, n+2, n+3 });
        // 4 bordas: (dx,dz) para o vizinho; a face fica na borda, virada para o vizinho
        foreach (var (dx, dz) in new[]{ (-1,0), (1,0), (0,-1), (0,1) }) { int ii = i + dx, kk = k + dz; if (ii >= 0 && ii < nx && kk >= 0 && kk < nz && sim[ii, kk]) continue;
          float cx = (xa + xb) / 2f + dx * (C / 2f + 0.05f), cz = (za + zb) / 2f + dz * (C / 2f + 0.05f); int tv = Tipo(cx, cz, out float yv); if (tv == 3 && yv > Y - 0.03f) continue; if (tv == 0) yv = -0.10f;
          float yb = Mathf.Min(yv - 0.02f, Y - 0.05f); Vector3 p0, p1;
          if (dx != 0) { float xe = dx < 0 ? xa : xb; p0 = new Vector3(xe, 0, za); p1 = new Vector3(xe, 0, zb); } else { float ze = dz < 0 ? za : zb; p0 = new Vector3(xa, 0, ze); p1 = new Vector3(xb, 0, ze); }
          int m = v.Count; v.Add(new Vector3(p0.x, yb, p0.z)); v.Add(new Vector3(p0.x, Y, p0.z)); v.Add(new Vector3(p1.x, Y, p1.z)); v.Add(new Vector3(p1.x, yb, p1.z));
          float u0 = p0.x + p0.z, u1 = p1.x + p1.z; uv.Add(new Vector2(u0, yb)); uv.Add(new Vector2(u0, Y)); uv.Add(new Vector2(u1, Y)); uv.Add(new Vector2(u1, yb));
          var nrm = Vector3.Cross(v[m+1] - v[m], v[m+2] - v[m]); bool fora = Vector3.Dot(nrm, new Vector3(dx, 0, dz)) > 0;
          if (fora) t1.AddRange(new[]{ m, m+1, m+2, m, m+2, m+3 }); else t1.AddRange(new[]{ m, m+2, m+1, m, m+3, m+2 }); faces++; } } }
    string r = $"células de calçada {cel}, faces de guia {faces}, tipos {string.Join(",", tipos.Select(kv => kv.Key + ":" + kv.Value))}";
    if (!ap || cel == 0) return r;
    var mesh = new Mesh { name = nome + "_2026-12-11", subMeshCount = 2, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(t0, 0); mesh.SetTriangles(t1, 1);
    mesh.RecalculateNormals(); mesh.RecalculateBounds(); mesh.RecalculateTangents();
    string A = "Assets/PipaVerse/Cenario/ReeloCity/Recortes/" + nome + "_2026-12-11.asset"; AssetDatabase.CreateAsset(mesh, A); AssetDatabase.SaveAssets(); var mm = AssetDatabase.LoadAssetAtPath<Mesh>(A);
    var bei = GameObject.Find("ReeloCityBairros/Bairro_Parque/Calcadas_Parque_beirarua");
    var g = new GameObject(nome); g.transform.SetParent(bei.transform.parent, false); g.transform.position = Vector3.zero; g.transform.rotation = Quaternion.identity;
    g.layer = bei.layer; GameObjectUtility.SetStaticEditorFlags(g, GameObjectUtility.GetStaticEditorFlags(bei));
    g.AddComponent<MeshFilter>().sharedMesh = mm; g.AddComponent<MeshRenderer>().sharedMaterials = bei.GetComponent<Renderer>().sharedMaterials; g.AddComponent<MeshCollider>().sharedMesh = mm;
    UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(bei.scene); UnityEditor.SceneManagement.EditorSceneManager.SaveScene(bei.scene);
    return "criado " + nome + " e cena salva; " + r; } }
