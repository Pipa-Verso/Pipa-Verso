// Tapa os buracos do terreno no fundo do mapa (onde só havia casas do morro, sem terreno por baixo)
float X0 = -180f, X1 = 180f, ZA = -245f, ZB = -100f, P = 1f;
var chao = UnityEngine.GameObject.Find("ChaoIrregular");
var cols = new System.Collections.Generic.HashSet<UnityEngine.Collider>(chao.GetComponentsInChildren<UnityEngine.Collider>(true));
int nx = (int)((X1 - X0) / P) + 1, nz = (int)((ZB - ZA) / P) + 1;
var H = new float[nx, nz]; var ok = new bool[nx, nz]; int furos = 0;
for (int i = 0; i < nx; i++) for (int k = 0; k < nz; k++)
{
    var p = new UnityEngine.Vector3(X0 + i * P, 300f, ZA + k * P); float best = -999f;
    foreach (var h in UnityEngine.Physics.RaycastAll(p, UnityEngine.Vector3.down, 600f)) if (cols.Contains(h.collider) && h.point.y > best) best = h.point.y;
    if (best > -900f) { H[i, k] = best; ok[i, k] = true; } else furos++;
}
// difusão: os furos pegam a altura dos vizinhos até fechar
var fixo = (bool[,])ok.Clone();
for (int it = 0; it < 400; it++)
{
    bool mudou = false;
    for (int i = 0; i < nx; i++) for (int k = 0; k < nz; k++)
    {
        if (fixo[i, k]) continue; float s = 0; int c = 0;
        for (int a = -1; a <= 1; a++) for (int b = -1; b <= 1; b++) { int ii = i + a, kk = k + b; if (ii < 0 || kk < 0 || ii >= nx || kk >= nz || !ok[ii, kk] || (a == 0 && b == 0)) continue; s += H[ii, kk]; c++; }
        if (c > 0) { float nv = s / c; if (!ok[i, k] || UnityEngine.Mathf.Abs(nv - H[i, k]) > 0.001f) mudou = true; H[i, k] = nv; ok[i, k] = true; }
    }
    if (!mudou && it > 50) break;
}
// malha só nas células furadas (com 1 célula de margem por baixo da borda, 3 cm abaixo para não brigar com o terreno)
var vs = new System.Collections.Generic.List<UnityEngine.Vector3>(); var tr = new System.Collections.Generic.List<int>(); var idx = new System.Collections.Generic.Dictionary<long, int>();
int V(int i, int k) { long key = (long)i * 100000 + k; if (idx.TryGetValue(key, out var v)) return v; v = vs.Count; vs.Add(new UnityEngine.Vector3(X0 + i * P, H[i, k] - (fixo[i, k] ? 0.03f : 0f), ZA + k * P)); idx[key] = v; return v; }
int quads = 0;
for (int i = 0; i < nx - 1; i++) for (int k = 0; k < nz - 1; k++)
{
    bool perto = false;
    for (int a = -1; a <= 2 && !perto; a++) for (int b = -1; b <= 2 && !perto; b++) { int ii = i + a, kk = k + b; if (ii >= 0 && kk >= 0 && ii < nx && kk < nz && !fixo[ii, kk]) perto = true; }
    if (!perto) continue;
    int v00 = V(i, k), v10 = V(i + 1, k), v01 = V(i, k + 1), v11 = V(i + 1, k + 1);
    tr.AddRange(new[] { v00, v01, v10, v10, v01, v11 }); quads++;
}
if (quads == 0) return "sem furos";
var m = new UnityEngine.Mesh(); m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; m.SetVertices(vs); m.SetTriangles(tr, 0);
var uv = new UnityEngine.Vector2[vs.Count]; for (int i = 0; i < vs.Count; i++) uv[i] = new UnityEngine.Vector2(vs[i].x / 4f, vs[i].z / 4f); m.uv = uv;
m.RecalculateNormals(); m.RecalculateBounds(); m.name = "encosta_tapada";
UnityEditor.AssetDatabase.CreateAsset(m, "Assets/PipaVerse/Cenario/SemMorro/encosta_tapada.asset");
var velho = chao.transform.Find("encosta_tapada"); if (velho) UnityEngine.Object.DestroyImmediate(velho.gameObject);
UnityEngine.MeshRenderer refR = null; foreach (var r in chao.GetComponentsInChildren<UnityEngine.MeshRenderer>(true)) if (r.name.StartsWith("grama_obj2")) { refR = r; break; }
var go = new UnityEngine.GameObject("encosta_tapada"); go.transform.SetParent(chao.transform, false); go.layer = refR.gameObject.layer;
go.AddComponent<UnityEngine.MeshFilter>().sharedMesh = m;
go.AddComponent<UnityEngine.MeshRenderer>().sharedMaterial = refR.sharedMaterial;
go.AddComponent<UnityEngine.MeshCollider>().sharedMesh = m;
UnityEditor.AssetDatabase.SaveAssets();
var cena = UnityEngine.SceneManagement.SceneManager.GetActiveScene(); UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(cena); UnityEditor.SceneManagement.EditorSceneManager.SaveScene(cena);
return "furos=" + furos + " quads=" + quads;
