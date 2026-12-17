using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic;
// 21/10 T03 (pedido do coordenador): tira da Vila_Patamares_pedra só as faces do obj5 (calçada da rua) e cobre esses buracos estendendo a
// PRÓPRIA calçada vizinha (MalhaViaria/Preenchimento_frestas, submalha Rua_Calcada = Concrete026, UV de mundo u=0,5x v=0,5z igual à dela),
// altura de cada vértice = a da calçada logo abaixo (ou do vizinho mais próximo), colisor junto (malha do colisor do mesmo objeto).
public static class Script { public static string Run() {
  var o = new System.Text.StringBuilder();
  var cena = EditorSceneManager.GetActiveScene(); if (!cena.path.EndsWith("ReeloCity.unity")) return "cena errada";
  if (EditorApplication.isPlayingOrWillChangePlaymode) return "em Play - abortado";
  // ---------- 1) pedra: remove o bloco obj5 ----------
  var pedraGo = GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_Patamares_pedra/inst24_1_tri_pedra_fff4e0_1_1_n");
  var pmf = pedraGo.GetComponent<MeshFilter>(); var pmc = pedraGo.GetComponent<MeshCollider>(); var pm = pmf.sharedMesh;
  if (pm.vertexCount != 6716) return "pedra com v=" + pm.vertexCount + " (esperado 6716) - abortado";
  var V = new List<Vector3>(); pm.GetVertices(V); var N = new List<Vector3>(); pm.GetNormals(N); var T = new List<Vector4>(); pm.GetTangents(T); var U = new List<Vector2>(); pm.GetUVs(0, U); var I = pm.GetTriangles(0);
  int ini = -1; for (int k = 3620; k < V.Count; k++) if (V[k].x > 30) { ini = k; break; }
  if (ini < 0) return "bloco obj5 não achado";
  for (int k = ini; k < V.Count; k++) if (V[k].x < 50) return "bloco obj5 não é contíguo - abortado (k=" + k + ")";
  var I2 = new List<int>(); int tirados = 0; for (int t = 0; t < I.Length; t += 3) { if (I[t] >= ini || I[t+1] >= ini || I[t+2] >= ini) { tirados++; continue; } I2.Add(I[t]); I2.Add(I[t+1]); I2.Add(I[t+2]); }
  int nv = V.Count; V.RemoveRange(ini, nv - ini); N.RemoveRange(ini, nv - ini); T.RemoveRange(ini, nv - ini); U.RemoveRange(ini, nv - ini);
  pm.Clear(); pm.SetVertices(V); pm.SetNormals(N); pm.SetTangents(T); pm.SetUVs(0, U); pm.SetTriangles(I2, 0); pm.RecalculateBounds(); EditorUtility.SetDirty(pm);
  pmc.sharedMesh = null; pmc.sharedMesh = pm; pmf.sharedMesh = pm;
  o.AppendLine("1) pedra: " + nv + " -> " + pm.vertexCount + " vértices; " + tirados + " triângulos do obj5 tirados; bounds " + pm.bounds.min.ToString("F2") + "-" + pm.bounds.max.ToString("F2"));
  Physics.SyncTransforms();
  // ---------- 2) máscara dos buracos (grade 1 cm): primeiro chão que o raio pega é a grama ----------
  var pf = GameObject.Find("ReeloCityBairros/MalhaViaria/Preenchimento_frestas"); var rmf = pf.GetComponent<MeshFilter>(); var rmc = pf.GetComponent<MeshCollider>(); var rm = rmf.sharedMesh; var cm = rmc.sharedMesh;
  var calc = GameObject.Find("ReeloCityBairros/MalhaViaria/Calcadas").GetComponent<Collider>();
  var mats = pf.GetComponent<MeshRenderer>().sharedMaterials; int sub = System.Array.FindIndex(mats, m => m && m.name == "Rua_Calcada"); if (sub < 0) return "sem submalha Rua_Calcada";
  const float X0 = 57.50f, Z0 = 73.00f, D = 0.01f; const int NX = 1300, NZ = 110; // x 57,5..70,5  z 73,0..74,1
  bool Grama(float x, float z) { foreach (var h in Physics.RaycastAll(new Vector3(x, 3, z), Vector3.down, 5, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance)) { if (h.collider == rmc || h.collider == calc) return false; if (h.collider.name == "Chao_grama_cidade") return true; } return false; }
  bool Calc(float x, float z, out float y) { y = 0; float best = 99; bool ok = false; var r = new Ray(new Vector3(x, 3, z), Vector3.down);
    if (rmc.Raycast(r, out var h1, 5) && h1.distance < best) { best = h1.distance; y = h1.point.y; ok = true; } if (calc.Raycast(r, out var h2, 5) && h2.distance < best) { best = h2.distance; y = h2.point.y; ok = true; } return ok; }
  var buraco = new bool[NX, NZ]; int nb = 0;
  for (int i = 0; i < NX; i++) for (int j = 0; j < NZ; j++) if (Grama(X0 + (i + .5f) * D, Z0 + (j + .5f) * D)) { buraco[i, j] = true; nb++; }
  var cel = new bool[NX, NZ]; int nc = 0;
  for (int i = 0; i < NX; i++) for (int j = 0; j < NZ; j++) { bool b = false; for (int di = -2; di <= 2 && !b; di++) for (int dj = -2; dj <= 2 && !b; dj++) { int a = i + di, c = j + dj; if (a >= 0 && a < NX && c >= 0 && c < NZ && buraco[a, c]) b = true; } if (b) { cel[i, j] = true; nc++; } }
  o.AppendLine("2) buracos (centros de 1 cm na grama) = " + nb + " ; células do remendo (com 2 cm de sobreposição sob a calçada vizinha) = " + nc);
  if (nb == 0) return o.ToString() + " nada a fazer - abortado sem salvar";
  // ---------- 3) vértices: altura da calçada logo abaixo, senão a do vizinho mais próximo ----------
  var idx = new Dictionary<(int,int), int>(); var nV = new List<Vector3>(); var nU = new List<Vector2>();
  int Vert(int i, int j) { if (idx.TryGetValue((i,j), out var k)) return k; float x = X0 + i * D, z = Z0 + j * D; float y;
    if (!Calc(x, z, out y) || y < 0.1f) { y = 0.156f; for (int r = 1; r <= 40; r++) { float best = 99; bool achou = false; for (int a = -r; a <= r; a++) foreach (var (dx, dz) in new[] { (a, -r), (a, r), (-r, a), (r, a) }) { if (Calc(x + dx * D, z + dz * D, out var yy) && yy > 0.1f) { float dd = dx * dx + dz * dz; if (dd < best) { best = dd; y = yy; achou = true; } } } if (achou) break; } }
    k = nV.Count; nV.Add(new Vector3(x, y, z)); nU.Add(new Vector2(0.5f * x, 0.5f * z)); idx[(i,j)] = k; return k; }
  var nI = new List<int>();
  for (int i = 0; i < NX; i++) for (int j = 0; j < NZ; j++) if (cel[i, j]) { int a = Vert(i, j), b = Vert(i, j + 1), c = Vert(i + 1, j + 1), d = Vert(i + 1, j); nI.AddRange(new[] { a, b, c, a, c, d }); }
  var nN = new Vector3[nV.Count]; for (int t = 0; t < nI.Count; t += 3) { var n = Vector3.Cross(nV[nI[t+1]] - nV[nI[t]], nV[nI[t+2]] - nV[nI[t]]); nN[nI[t]] += n; nN[nI[t+1]] += n; nN[nI[t+2]] += n; }
  for (int k = 0; k < nN.Length; k++) nN[k] = nN[k].normalized;
  o.AppendLine("3) remendo: " + nV.Count + " vértices, " + nI.Count / 3 + " triângulos, y " + nV.Min(v => v.y).ToString("F4") + ".." + nV.Max(v => v.y).ToString("F4") + " normal y mín " + nN.Min(n => n.y).ToString("F3"));
  // ---------- 4) malha de render (submalha Rua_Calcada) ----------
  { if (rm.uv2 != null && rm.uv2.Length > 0) return o + "malha tem uv2 - abortado"; if (rm.colors != null && rm.colors.Length > 0) return o + "malha tem cores - abortado";
    var rv = new List<Vector3>(); rm.GetVertices(rv); var rn = new List<Vector3>(); rm.GetNormals(rn); var rt = new List<Vector4>(); rm.GetTangents(rt); var ru = new List<Vector2>(); rm.GetUVs(0, ru);
    float w = 1; for (int k = 0; k < rn.Count; k++) if (rn[k].y > 0.99f && rt.Count > k) { w = rt[k].w; break; }
    var subs = new List<int[]>(); var topo = new List<MeshTopology>(); for (int s = 0; s < rm.subMeshCount; s++) { subs.Add(rm.GetIndices(s)); topo.Add(rm.GetTopology(s)); }
    int b0 = rv.Count;
    rv.AddRange(nV); rn.AddRange(nN); ru.AddRange(nU); foreach (var n in nN) { var tg = Vector3.Cross(n, Vector3.forward).normalized; if (Vector3.Dot(tg, Vector3.right) < 0) tg = -tg; rt.Add(new Vector4(tg.x, tg.y, tg.z, w)); }
    var s2 = subs[sub].ToList(); foreach (var k in nI) s2.Add(b0 + k); subs[sub] = s2.ToArray();
    int sc = rm.subMeshCount; rm.Clear(); rm.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; rm.SetVertices(rv); rm.SetNormals(rn); rm.SetTangents(rt); rm.SetUVs(0, ru); rm.subMeshCount = sc;
    for (int s = 0; s < sc; s++) rm.SetIndices(subs[s], topo[s], s, false); rm.RecalculateBounds(); EditorUtility.SetDirty(rm);
    rmf.sharedMesh = rm; o.AppendLine("4) render " + AssetDatabase.GetAssetPath(rm) + ": " + b0 + " -> " + rm.vertexCount + " vértices; submalha " + sub + " (" + mats[sub].name + ") tangente w=" + w); }
  // ---------- 5) colisor do mesmo objeto ----------
  { var cv = new List<Vector3>(); cm.GetVertices(cv); int b0 = cv.Count; var cs = new List<int[]>(); var ct = new List<MeshTopology>(); for (int s = 0; s < cm.subMeshCount; s++) { cs.Add(cm.GetIndices(s)); ct.Add(cm.GetTopology(s)); }
    var cn = new List<Vector3>(); cm.GetNormals(cn); var cuv = new List<Vector2>(); cm.GetUVs(0, cuv); var ctg = new List<Vector4>(); cm.GetTangents(ctg);
    cv.AddRange(nV); if (cn.Count == b0) cn.AddRange(nN); if (cuv.Count == b0) cuv.AddRange(nU); if (ctg.Count == b0) foreach (var n in nN) ctg.Add(new Vector4(1, 0, 0, 1));
    var l = cs[0].ToList(); foreach (var k in nI) l.Add(b0 + k); cs[0] = l.ToArray(); int sc = cm.subMeshCount;
    cm.Clear(); cm.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; cm.SetVertices(cv); if (cn.Count == cv.Count) cm.SetNormals(cn); if (cuv.Count == cv.Count) cm.SetUVs(0, cuv); if (ctg.Count == cv.Count) cm.SetTangents(ctg); cm.subMeshCount = sc;
    for (int s = 0; s < sc; s++) cm.SetIndices(cs[s], ct[s], s, false); cm.RecalculateBounds(); EditorUtility.SetDirty(cm);
    rmc.sharedMesh = null; rmc.sharedMesh = cm; o.AppendLine("5) colisor " + AssetDatabase.GetAssetPath(cm) + ": " + b0 + " -> " + cm.vertexCount + " vértices (" + sc + " submalhas)"); }
  AssetDatabase.SaveAssets(); Physics.SyncTransforms();
  EditorSceneManager.MarkSceneDirty(cena); o.AppendLine("cena salva=" + EditorSceneManager.SaveScene(cena));
  return o.ToString(); }}
