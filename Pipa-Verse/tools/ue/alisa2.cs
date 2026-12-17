// Alisa a encosta do fundo do mapa (z < -105): mede a altura do terreno (ChaoIrregular) de metro em metro, suaviza
// (média gaussiana ~6 m), e aplica nas malhas de terreno (visual + colisão). Entra aos poucos entre z -105 e -114.
const float Z0 = -105f, Z1 = -114f; float X0 = -175f, X1 = 175f, ZA = -240f, ZB = -100f, PASSO = 1f;
var chao = UnityEngine.GameObject.Find("ChaoIrregular");
var cols = new System.Collections.Generic.HashSet<UnityEngine.Collider>(chao.GetComponentsInChildren<UnityEngine.Collider>(true));
int nx = (int)((X1 - X0) / PASSO) + 1, nz = (int)((ZB - ZA) / PASSO) + 1;
var H = new float[nx, nz]; var tem = new bool[nx, nz];
for (int i = 0; i < nx; i++) for (int k = 0; k < nz; k++)
{
    var p = new UnityEngine.Vector3(X0 + i * PASSO, 200f, ZA + k * PASSO); float best = -999f;
    foreach (var h in UnityEngine.Physics.RaycastAll(p, UnityEngine.Vector3.down, 400f)) if (cols.Contains(h.collider) && h.point.y > best) best = h.point.y;
    if (best > -900f) { H[i, k] = best; tem[i, k] = true; }
}
// borda da cidade: onde a praça/plataforma termina acima do terreno, a encosta começa na altura dela (sem paredão)
var borda = new float[nx];
for (int i = 0; i < nx; i++)
{
    borda[i] = -999f;
    for (float z = -109f; z <= -100f; z += 1f)
        foreach (var h in UnityEngine.Physics.RaycastAll(new UnityEngine.Vector3(X0 + i * PASSO, 200f, z), UnityEngine.Vector3.down, 400f))
            if (!cols.Contains(h.collider) && !h.collider.transform.IsChildOf(UnityEngine.GameObject.Find("MataTeste") ? UnityEngine.GameObject.Find("MataTeste").transform : chao.transform) && h.point.y > borda[i] && h.point.y < 30f) borda[i] = h.point.y;
}
for (int i = 0; i < nx; i++) for (int k = 0; k < nz; k++)
{
    float z = ZA + k * PASSO; if (borda[i] < -900f || z > -100f || z < -128f) continue;
    float alvo = borda[i] - 0.05f;
    if (H[i, k] < alvo) H[i, k] = alvo;
}
// preenche buracos e suaviza (caixa 5x5 repetida 6x ~ gaussiana sigma ~6 m)
for (int it = 0; it < 6; it++)
{
    var N = new float[nx, nz];
    for (int i = 0; i < nx; i++) for (int k = 0; k < nz; k++)
    {
        float s = 0; int c = 0;
        for (int a = -2; a <= 2; a++) for (int b = -2; b <= 2; b++) { int ii = i + a, kk = k + b; if (ii < 0 || kk < 0 || ii >= nx || kk >= nz || !tem[ii, kk]) continue; s += H[ii, kk]; c++; }
        N[i, k] = c > 0 ? s / c : H[i, k];
    }
    H = N; for (int i = 0; i < nx; i++) for (int k = 0; k < nz; k++) tem[i, k] = true;
}
float Hs(float x, float z)
{
    float fi = UnityEngine.Mathf.Clamp((x - X0) / PASSO, 0, nx - 1.001f), fk = UnityEngine.Mathf.Clamp((z - ZA) / PASSO, 0, nz - 1.001f);
    int i = (int)fi, k = (int)fk; float u = fi - i, v = fk - k;
    return UnityEngine.Mathf.Lerp(UnityEngine.Mathf.Lerp(H[i, k], H[i + 1, k], u), UnityEngine.Mathf.Lerp(H[i, k + 1], H[i + 1, k + 1], u), v);
}
var pasta = "Assets/PipaVerse/Cenario/SemMorro";
var log = new System.Text.StringBuilder();
foreach (var mf in chao.GetComponentsInChildren<UnityEngine.MeshFilter>(true))
{
    var m = mf.sharedMesh; if (m == null) continue; var vs = m.vertices; int mud = 0;
    for (int i = 0; i < vs.Length; i++)
    {
        var w = mf.transform.TransformPoint(vs[i]); if (w.z > Z0 || w.x < X0 || w.x > X1) continue;
        float peso = UnityEngine.Mathf.SmoothStep(0f, 1f, (Z0 - w.z) / (Z0 - Z1));
        float ny = UnityEngine.Mathf.Lerp(w.y, Hs(w.x, w.z), peso);
        if (UnityEngine.Mathf.Abs(ny - w.y) < 0.001f) continue;
        w.y = ny; vs[i] = mf.transform.InverseTransformPoint(w); mud++;
    }
    if (mud == 0) continue;
    var nova = UnityEngine.Object.Instantiate(m); nova.name = m.name.Replace("_lisa", "") + "_lisa"; nova.vertices = vs; nova.RecalculateNormals(); nova.RecalculateBounds();
    UnityEditor.AssetDatabase.CreateAsset(nova, pasta + "/" + mf.name + "_lisa2.asset");
    mf.sharedMesh = nova; var mc = mf.GetComponent<UnityEngine.MeshCollider>(); if (mc) { mc.sharedMesh = null; mc.sharedMesh = nova; }
    log.Append(mf.name + ":" + mud + " ");
}
UnityEditor.AssetDatabase.SaveAssets();
var cena = UnityEngine.SceneManagement.SceneManager.GetActiveScene(); UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(cena); UnityEditor.SceneManagement.EditorSceneManager.SaveScene(cena);
return "alisado: " + log;
