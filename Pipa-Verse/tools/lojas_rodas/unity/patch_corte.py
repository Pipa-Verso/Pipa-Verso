# 17/10/2026: troca o CortarCaixa do rodas_integrar.cs pela versão que subdivide os triângulos que cruzam a caixa da loja.
import io, os
p = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "ue", "rs", "rodas_integrar.cs")
s = io.open(p, encoding="utf-8").read()
i = s.index("    /// <summary>Tira os triângulos com centro dentro da caixa"); j = s.index("    static GameObject Caixa(Transform pai")
novo = r'''    /// <summary>
    /// Tira da malha tudo o que fica dentro da caixa (espaço local do pivô da loja). Triângulos que cruzam a borda da caixa são
    /// subdivididos (até ~6 cm) e só os pedaços de dentro saem: paredes grandes de 2 triângulos são abertas só no vão da loja.
    /// Malha do static batching vira objeto próprio cortado (o original é apagado).
    /// </summary>
    static void CortarCaixa(Renderer r, Matrix4x4 paraLocal, Bounds caixa) {
        var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) return;
        var malha = mf.sharedMesh; bool combinada = malha.name.StartsWith("Combined Mesh");
        int s0 = 0, ns = malha.subMeshCount;
        if (combinada) { var so = new SerializedObject(r); s0 = so.FindProperty("m_StaticBatchInfo.firstSubMesh").intValue; ns = so.FindProperty("m_StaticBatchInfo.subMeshCount").intValue; }
        var M = combinada ? Matrix4x4.identity : r.transform.localToWorldMatrix;   // malha combinada já está no mundo
        var v = malha.vertices; var vn = malha.normals; var vuv = malha.uv; var vt = malha.tangents;
        bool temN = vn.Length == v.Length, temUV = vuv.Length == v.Length, temT = vt.Length == v.Length;
        var P = new List<Vector3>(); var N = new List<Vector3>(); var UV = new List<Vector2>(); var T = new List<Vector4>();
        var mapa = new Dictionary<int, int>(); var subs = new List<List<int>>(); int tirados = 0, cortados = 0;
        int Orig(int i) { if (!mapa.TryGetValue(i, out int k)) { k = P.Count; mapa[i] = k; P.Add(v[i]); if (temN) N.Add(vn[i]); if (temUV) UV.Add(vuv[i]); if (temT) T.Add(vt[i]); } return k; }
        int Novo(Vector3 p, Vector3 n, Vector2 uv, Vector4 t) { P.Add(p); if (temN) N.Add(n); if (temUV) UV.Add(uv); if (temT) T.Add(t); return P.Count - 1; }
        Vector3 Lc(Vector3 p) => paraLocal.MultiplyPoint3x4(M.MultiplyPoint3x4(p));
        bool Corta(Vector3 a, Vector3 b, Vector3 c) { var bb = new Bounds(Lc(a), Vector3.zero); bb.Encapsulate(Lc(b)); bb.Encapsulate(Lc(c)); return bb.Intersects(caixa); }
        for (int s = s0; s < s0 + ns; s++) {
            var tri = malha.GetTriangles(s); var fica = new List<int>();
            void Sub(Vector3 pa, Vector3 pb, Vector3 pc, Vector3 na, Vector3 nb, Vector3 nc, Vector2 ua, Vector2 ub, Vector2 uc, Vector4 ta, Vector4 tb, Vector4 tc, int prof) {
                var la = Lc(pa); var lb = Lc(pb); var lc = Lc(pc);
                if (caixa.Contains(la) && caixa.Contains(lb) && caixa.Contains(lc)) { tirados++; return; }
                float maior = Mathf.Max((pa - pb).sqrMagnitude, Mathf.Max((pb - pc).sqrMagnitude, (pc - pa).sqrMagnitude));
                if (!Corta(pa, pb, pc) || prof >= 9 || maior < 0.0036f) {
                    if (caixa.Contains((la + lb + lc) / 3f)) { tirados++; return; }
                    fica.Add(Novo(pa, na, ua, ta)); fica.Add(Novo(pb, nb, ub, tb)); fica.Add(Novo(pc, nc, uc, tc)); return;
                }
                Vector3 pab = (pa + pb) / 2, pbc = (pb + pc) / 2, pca = (pc + pa) / 2; Vector3 nab = (na + nb).normalized, nbc = (nb + nc).normalized, nca = (nc + na).normalized;
                Vector2 uab = (ua + ub) / 2, ubc = (ub + uc) / 2, uca = (uc + ua) / 2; Vector4 tab = (ta + tb) / 2, tbc = (tb + tc) / 2, tca = (tc + ta) / 2;
                Sub(pa, pab, pca, na, nab, nca, ua, uab, uca, ta, tab, tca, prof + 1);
                Sub(pab, pb, pbc, nab, nb, nbc, uab, ub, ubc, tab, tb, tbc, prof + 1);
                Sub(pca, pbc, pc, nca, nbc, nc, uca, ubc, uc, tca, tbc, tc, prof + 1);
                Sub(pab, pbc, pca, nab, nbc, nca, uab, ubc, uca, tab, tbc, tca, prof + 1);
            }
            for (int i = 0; i < tri.Length; i += 3) {
                int ia = tri[i], ib = tri[i + 1], ic = tri[i + 2];
                if (!Corta(v[ia], v[ib], v[ic])) { fica.Add(Orig(ia)); fica.Add(Orig(ib)); fica.Add(Orig(ic)); continue; }
                cortados++;
                Sub(v[ia], v[ib], v[ic], temN ? vn[ia] : Vector3.up, temN ? vn[ib] : Vector3.up, temN ? vn[ic] : Vector3.up,
                    temUV ? vuv[ia] : Vector2.zero, temUV ? vuv[ib] : Vector2.zero, temUV ? vuv[ic] : Vector2.zero,
                    temT ? vt[ia] : Vector4.zero, temT ? vt[ib] : Vector4.zero, temT ? vt[ic] : Vector4.zero, 0);
            }
            subs.Add(fica);
        }
        if (cortados == 0) return;
        var m = new Mesh { name = r.name + "_cortada", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        m.SetVertices(P); if (temN) m.SetNormals(N); if (temUV) m.SetUVs(0, UV); if (temT) m.SetTangents(T);
        m.subMeshCount = subs.Count; for (int i = 0; i < subs.Count; i++) m.SetTriangles(subs[i], i); m.RecalculateBounds();
        Directory.CreateDirectory("Assets/PipaVerse/Environment/Shops/Shared/MalhasCortadas");
        string cam = "Assets/PipaVerse/Environment/Shops/Shared/MalhasCortadas/" + (r.transform.parent ? r.transform.parent.name + "_" : "") + r.name + "_rodas.asset";
        AssetDatabase.DeleteAsset(cam); AssetDatabase.CreateAsset(m, cam);
        if (combinada) {
            var g = new GameObject(r.name);                       // nasce na raiz, identidade no mundo, e entra no pai mantendo o mundo
            g.transform.SetParent(r.transform.parent, true);
            g.AddComponent<MeshFilter>().sharedMesh = m; var nr = g.AddComponent<MeshRenderer>(); nr.sharedMaterials = r.sharedMaterials; nr.shadowCastingMode = r.shadowCastingMode;
            if (r.GetComponent<Collider>()) g.AddComponent<MeshCollider>().sharedMesh = m;
            GameObjectUtility.SetStaticEditorFlags(g, StaticEditorFlags.ContributeGI | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic);
            g.transform.SetSiblingIndex(r.transform.GetSiblingIndex());
            Object.DestroyImmediate(r.gameObject);
        } else {
            mf.sharedMesh = m; var mc = r.GetComponent<MeshCollider>(); if (mc) mc.sharedMesh = m;
        }
        sb.AppendLine($"    cortado {r.name}: {cortados} triângulos cruzavam a loja, {tirados} pedaços tirados{(combinada ? " (static batching → objeto próprio)" : "")}");
    }

'''
s = s[:i] + novo + s[j:]
io.open(p, "w", encoding="utf-8").write(s)
print("ok")
