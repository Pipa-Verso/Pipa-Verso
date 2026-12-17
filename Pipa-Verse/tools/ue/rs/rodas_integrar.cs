using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.IO; using System.Text; using System.Linq; using System.Collections.Generic; using Newtonsoft.Json.Linq;
// 17/10/2026 (lojas_rodas, aprovado pelo Eduardo: "pode colocar no melhor lugar que você achar, tanto as pistas quanto as lojas,
// marcadas no mapa"): monta na ReeloCity as 6 lojas (Reelo Bikes e Reelo Skate na Vila Reelo, Laje Nova e Centro) e as 3 pistas.
// Por loja: modelo importado (rodas_importar.cs), pivô na linha da fachada (no chão da calçada) com a frente para a rua; APAGA as
// peças antigas da fachada (lei 17/10: o que é substituído é apagado); corta das malhas do prédio o que fica dentro da loja
// (malhas do static batching viram objeto próprio cortado); retornos laterais pintados até a parede da casa; colisores (piso,
// paredes, vidros com a porta livre, móveis, placa); luzes; porta de correr (PortaAutomatica); LODGroup; marcador em Pontos.
// Tira das AberturasInstanciadas janelas/vasos que caem nas frentes e nas pistas. Pista: colisores de malha (rampas andáveis),
// LODGroup e os eixos de grind (Grind_*, gatilhos finos) para o sistema de grind. Backup da cena antes. Idempotente.
public static class Script {
    const string ORIG = "D:/Pipa Verse/Pipa-Verse/tools/lojas_rodas/unity_export/";
    static StringBuilder sb = new StringBuilder();

    class Loja { public string id, alvo, raizHost; public string[] hosts, apagar; public Vector3 pos; public float yaw, retEsq, retDir, dyCalcada, alt; }
    static readonly Loja[] LOJAS = {
        new Loja { id = "loja_bikes_vila", alvo = "ReeloBikes", pos = new Vector3(-56.0f, 0.16f, 55.27f), yaw = 0f, alt = 5.6f, retEsq = 0.37f, retDir = 1.03f, dyCalcada = 0f,
            raizHost = "ReeloCityBairros/Bairro_Vila/Vila_Casas", hosts = new[] { "Casa_G126_" },
            apagar = new[] { "Casa_G126_Porta_10", "Casa_G126_Porta_09", "Casa_G126_Vidros", "Casa_G126_Liso_ffe9a8", "Casa_G126_Metal_2a2d31", "Casa_G126_Madeira_f3ead7",
                             "Toldo_Casa_G126_lona.001", "Toldo_Casa_G126_estrutura.001", "Toldo_Casa_G126_lona.002", "Toldo_Casa_G126_estrutura.002" } },
        new Loja { id = "loja_skate_vila", alvo = "ReeloSkate", pos = new Vector3(72.55f, 0.16f, 54.49f), yaw = 0f, alt = 5.6f, retEsq = 0.37f, retDir = 0.48f, dyCalcada = 0f,
            raizHost = "ReeloCityBairros/Bairro_Vila/Vila_Casas", hosts = new[] { "Casa_G123_" },
            apagar = new[] { "Casa_G123_Porta_07", "Casa_G123_Porta_08", "Casa_G123_Vidros", "Casa_G123_Liso_ffe9a8", "Casa_G123_Liso_9a9c98", "Casa_G123_Metal_2a2d31",
                             "Casa_G123_Metal_d5d6d2", "Toldo_Casa_G123_lona", "Toldo_Casa_G123_estrutura", "Toldo_Casa_G123_lona.001", "Toldo_Casa_G123_estrutura.001" } },
        new Loja { id = "loja_bikes_laje", alvo = "ReeloBikes", pos = new Vector3(-91.45f, 0.25f, 271.04f), yaw = 180f, alt = 5.6f, retEsq = 1.04f, retDir = 1.04f, dyCalcada = 0.13f,
            raizHost = "ReeloCityBairros/CasasNovas/LajeNova/CasaNova_LajeNova_0653_Vila_Casa3_c3", hosts = new[] { "" }, apagar = new[] { "*portao*" } },
        new Loja { id = "loja_skate_laje", alvo = "ReeloSkate", pos = new Vector3(-73.50f, 0.25f, 270.95f), yaw = 180f, alt = 5.6f, retEsq = 1.04f, retDir = 1.04f, dyCalcada = 0.13f,
            raizHost = "ReeloCityBairros/CasasNovas/LajeNova/CasaNova_LajeNova_0655_Vila_Casa3_c5", hosts = new[] { "" }, apagar = new[] { "*portao*" } },
        new Loja { id = "loja_bikes_centro", alvo = "ReeloBikes_Centro", pos = new Vector3(356.98f, 0.15f, 343.3f), yaw = 90f, alt = 4.35f, retEsq = 0f, retDir = 0f, dyCalcada = 0f,
            raizHost = "ReeloCityBairros/Bairro_Centro/Predio_Q15_044", hosts = new[] { "" }, apagar = new[] { "Toldos.021" } },
        new Loja { id = "loja_skate_centro", alvo = "ReeloSkate_Centro", pos = new Vector3(356.98f, 0.15f, 358.1f), yaw = 90f, alt = 4.35f, retEsq = 0f, retDir = 0f, dyCalcada = 0f,
            raizHost = "ReeloCityBairros/Bairro_Centro/Predio_Q15_044", hosts = new[] { "" }, apagar = new string[0] },
    };
    class Pista { public string id; public Vector3 pos; public float yaw; public string[] apagar; }
    static readonly Pista[] PISTAS = {
        new Pista { id = "pista_skate_vila", pos = new Vector3(72f, -0.02f, -92f), yaw = 0f, apagar = new string[0] },
        new Pista { id = "pista_skate_laje", pos = new Vector3(-74f, 0.31f, 231f), yaw = 90f, apagar = new string[0] },
        new Pista { id = "pista_skate_centro", pos = new Vector3(419f, 0.21f, 377f), yaw = 0f,
            apagar = new[] { "Predio_Q16_091", "Palmeira_280", "Palmeira_281", "Palmeira_282", "Palmeira_283", "Palmeira_451", "Palmeira_455", "Arvore_380", "Arvore_454" } },
    };

    static string Dir(string alvo) => (alvo.StartsWith("PISTA_") ? "Assets/PipaVerse/Environment/SkateParks/" : "Assets/PipaVerse/Environment/Shops/") + alvo;
    static bool Casa(string nome, string padrao) => padrao.StartsWith("*") ? nome.ToLower().Contains(padrao.Trim('*')) : nome == padrao;

    /// <summary>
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

    static GameObject Caixa(Transform pai, string n, Vector3 centro, Vector3 tam) {
        var g = new GameObject(n); g.transform.SetParent(pai, false); var bc = g.AddComponent<BoxCollider>(); bc.center = centro; bc.size = tam; return g;
    }

    static GameObject Modelo(string alvo, Transform pai) {
        var J = JObject.Parse(File.ReadAllText(ORIG + alvo + ".json"));
        var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(Dir(alvo) + "/Models/" + (string)J["fbx"]);
        var mod = (GameObject)PrefabUtility.InstantiatePrefab(fbx); mod.name = Path.GetFileNameWithoutExtension((string)J["fbx"]);
        mod.transform.SetParent(pai, false); mod.transform.localPosition = Vector3.zero; mod.transform.localRotation = Quaternion.identity;
        return mod;
    }

    static void LODs(GameObject pf, Renderer[] l0, Renderer[] l1, Renderer[] l2) {
        var lg = pf.GetComponent<LODGroup>(); if (!lg) lg = pf.AddComponent<LODGroup>();   // ?? não serve para objeto Unity
        lg.SetLODs(new[] { new LOD(0.22f, l0.Where(r => r).ToArray()), new LOD(0.07f, l1.Where(r => r).ToArray()), new LOD(0.012f, l2.Where(r => r).ToArray()) }); lg.RecalculateBounds();
    }

    static Transform Achar(string nome) {
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (t.name == nome && t.gameObject.scene.IsValid()) return t;
        return null;
    }

    public static string Run() {
        if (EditorApplication.isPlaying) return "ABORTADO: Unity em Play";
        sb.Clear();
        var cena = EditorSceneManager.GetActiveScene();
        string bk = "D:/Pipa Verse/Pipa-Verse/Backups/cena_antes_lojas_rodas_1710";
        Directory.CreateDirectory(bk);
        if (!File.Exists(bk + "/ReeloCity.unity")) File.Copy(Path.GetFullPath(cena.path), bk + "/ReeloCity.unity");
        var raiz = GameObject.Find("Lojas_Rodas"); if (raiz) Object.DestroyImmediate(raiz);
        raiz = new GameObject("Lojas_Rodas");
        var pontos = GameObject.Find("Pontos").transform;
        foreach (var n in LOJAS.Select(l => l.id).Concat(PISTAS.Select(p => p.id))) { var t = pontos.Find(n); if (t) Object.DestroyImmediate(t.gameObject); }
        var zonas = new List<(Matrix4x4 paraLocal, Bounds caixa)>();

        // ================================================================ lojas
        foreach (var L in LOJAS) {
            sb.AppendLine($"{L.id} ({L.alvo}) em {L.pos}, giro {L.yaw}°");
            var J = JObject.Parse(File.ReadAllText(ORIG + L.alvo + ".json"));
            var pf = new GameObject("PF_" + L.id); pf.transform.SetParent(raiz.transform, false);
            pf.transform.SetPositionAndRotation(L.pos, Quaternion.Euler(0f, L.yaw, 0f));
            var paraLocal = pf.transform.worldToLocalMatrix;
            // ---- fachada antiga: apaga o que a loja substitui
            var host = GameObject.Find(L.raizHost);
            if (!host) { sb.AppendLine("  NÃO ACHEI " + L.raizHost); continue; }
            foreach (var t in host.GetComponentsInChildren<Transform>(true).ToArray()) {
                if (!t || t == host.transform) continue;
                if (L.apagar.Any(a => Casa(t.name, a)) && (L.hosts[0] == "" || L.hosts.Any(h => t.name.StartsWith(h) || t.name.StartsWith("Toldo_" + h)))) { sb.AppendLine("    apagado " + t.name); Object.DestroyImmediate(t.gameObject); }
            }
            // ---- o que fica dentro da loja (e atrás do vidro) sai das malhas do prédio
            var dentro = new Bounds(new Vector3(0f, 1.5f, -1.88f), new Vector3(10.1f, 3.1f, 3.9f));
            foreach (var r in host.GetComponentsInChildren<MeshRenderer>(true).ToArray()) {
                if (!r) continue;
                if (L.hosts[0] != "" && !L.hosts.Any(h => r.name.StartsWith(h))) continue;
                if (r.name.Contains("Telhado") || r.name.Contains("CaixaDagua") || r.name.Contains("EscadaMao")) continue;
                CortarCaixa(r, paraLocal, dentro);
            }
            zonas.Add((paraLocal, new Bounds(new Vector3(0f, 2.9f, -0.2f), new Vector3(10.6f, 6.2f, 8.0f))));
            // ---- modelo, porta, colisores, luzes, retornos
            var mod = Modelo(L.alvo, pf.transform);
            var rs = mod.GetComponentsInChildren<MeshRenderer>();
            MeshRenderer R(string n) => rs.FirstOrDefault(x => x.name == n);
            var calc = R("SM_Calcada_" + L.alvo); if (calc && L.dyCalcada != 0f) calc.transform.localPosition += Vector3.up * L.dyCalcada;
            var porta = pf.AddComponent<PipaVerse.PortaAutomatica>();
            porta.folhaEsq = R("SM_Porta0_" + L.alvo)?.transform; porta.folhaDir = R("SM_Porta1_" + L.alvo)?.transform;
            var col = new GameObject("Colisores").transform; col.SetParent(pf.transform, false);
            Caixa(col, "Piso", new Vector3(0f, -0.05f, -1.85f), new Vector3(9.6f, 0.1f, 3.9f));
            Caixa(col, "Parede_Fundo", new Vector3(0f, 1.5f, -3.83f), new Vector3(9.7f, 3.0f, 0.06f));
            foreach (var s in new[] { -1f, 1f }) {
                Caixa(col, "Parede_Lado_" + s, new Vector3(s * 4.83f, 1.5f, -1.9f), new Vector3(0.06f, 3.0f, 3.9f));
                Caixa(col, "Vidro_" + s, new Vector3(s * 2.325f, 1.15f, 0.07f), new Vector3(2.95f, 2.3f, 0.12f));
                Caixa(col, "Fachada_Lado_" + s, new Vector3(s * 4.4f, L.alt / 2f, 0.01f), new Vector3(1.2f, L.alt, 0.12f));
            }
            foreach (var c in J["colisores"]) {
                var a = c["min"]; var b = c["max"]; string n = (string)c["nome"];
                float dy = n.StartsWith("Collider_Calcada") ? L.dyCalcada : 0f;
                var mn = new Vector3((float)a[0], (float)a[1] + dy, (float)a[2]); var mx = new Vector3((float)b[0], (float)b[1] + dy, (float)b[2]);
                Caixa(col, n, (mn + mx) / 2f, mx - mn);
            }
            var matParede = AssetDatabase.LoadAssetAtPath<Material>(Dir(L.alvo) + "/Materials/" + (L.alvo.StartsWith("ReeloBikes") ? "MAT_ReeloBikes_ParedeVerde_reboco" : "MAT_ReeloSkate_ParedeRoxa_reboco") + ".mat");
            foreach (var (s, d) in new[] { (-1f, L.retEsq), (1f, L.retDir) }) {
                if (d < 0.02f) continue;
                var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = "Retorno_" + (s < 0 ? "Esq" : "Dir");
                g.transform.SetParent(pf.transform, false); g.transform.localPosition = new Vector3(s * 5.06f, L.alt / 2f, -d / 2f); g.transform.localScale = new Vector3(0.12f, L.alt, d);
                if (matParede) g.GetComponent<MeshRenderer>().sharedMaterial = matParede;
            }
            var gl = new GameObject("Luzes_Interior").transform; gl.SetParent(pf.transform, false);
            foreach (var l in J["luzes"]) {
                var p = l["pos"]; var cor = l["cor"];
                var g = new GameObject((string)l["nome"]); g.transform.SetParent(gl, false); g.transform.localPosition = new Vector3((float)p[0], (float)p[1] - 0.25f, (float)p[2]);
                var lt = g.AddComponent<Light>(); lt.type = LightType.Point; lt.color = new Color((float)cor[0], (float)cor[1], (float)cor[2]);
                lt.intensity = 1.6f; lt.range = 5.5f; lt.shadows = LightShadows.None; lt.lightmapBakeType = LightmapBakeType.Realtime;
            }
            LODs(pf, new Renderer[] { R("SM_Sign_" + L.alvo), R("SM_Facade_" + L.alvo), R("SM_Interior_Estrutura_" + L.alvo), R("SM_Interior_Detalhes_" + L.alvo), R("SM_Calcada_" + L.alvo), R("SM_Porta0_" + L.alvo), R("SM_Porta1_" + L.alvo) },
                     new Renderer[] { R("SM_Sign_" + L.alvo + "_LOD1"), R("SM_Facade_" + L.alvo), R("SM_Interior_Estrutura_" + L.alvo), R("SM_Calcada_" + L.alvo), R("SM_Porta0_" + L.alvo), R("SM_Porta1_" + L.alvo) },
                     new Renderer[] { R("SM_Sign_" + L.alvo + "_LOD2"), R("SM_Facade_" + L.alvo), R("SM_Porta0_" + L.alvo), R("SM_Porta1_" + L.alvo) });
            foreach (var t in pf.GetComponentsInChildren<Transform>(true))
                if (!t.name.StartsWith("SM_Porta")) GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.ContributeGI | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic);
            GameObjectUtility.SetStaticEditorFlags(pf, 0);
            // ---- marcador (porta, frente para a rua): mapa/GPS, balcão do caixa e retirada da bike/skate
            var mk = new GameObject(L.id); mk.transform.SetParent(pontos, false); mk.transform.SetPositionAndRotation(L.pos, Quaternion.Euler(0f, L.yaw, 0f));
        }

        // ================================================================ pistas
        foreach (var P in PISTAS) {
            sb.AppendLine($"{P.id} em {P.pos}, giro {P.yaw}°");
            foreach (var n in P.apagar) { var t = Achar(n); if (t) { sb.AppendLine("    apagado " + n); Object.DestroyImmediate(t.gameObject); } else sb.AppendLine("    (não achei " + n + ")"); }
            var pf = new GameObject("PF_" + P.id); pf.transform.SetParent(raiz.transform, false); pf.transform.SetPositionAndRotation(P.pos, Quaternion.Euler(0f, P.yaw, 0f));
            zonas.Add((pf.transform.worldToLocalMatrix, new Bounds(new Vector3(0f, 3f, 0f), new Vector3(34f, 8f, 24f))));
            var mod = Modelo("PISTA_SkateReelo", pf.transform);
            var rs = mod.GetComponentsInChildren<MeshRenderer>();
            MeshRenderer R(string n) => rs.FirstOrDefault(x => x.name == n);
            foreach (var n in new[] { "SM_Concreto_PISTA_SkateReelo", "SM_Metal_PISTA_SkateReelo", "SM_Postes_PISTA_SkateReelo" }) { var r = R(n); if (r) r.gameObject.AddComponent<MeshCollider>().sharedMesh = r.GetComponent<MeshFilter>().sharedMesh; }
            LODs(pf, new Renderer[] { R("SM_Concreto_PISTA_SkateReelo"), R("SM_Metal_PISTA_SkateReelo"), R("SM_Pix_PISTA_SkateReelo"), R("SM_Postes_PISTA_SkateReelo") },
                     new Renderer[] { R("SM_Concreto_PISTA_SkateReelo_LOD1"), R("SM_Metal_PISTA_SkateReelo"), R("SM_Postes_PISTA_SkateReelo") },
                     new Renderer[] { R("SM_Concreto_PISTA_SkateReelo_LOD2"), R("SM_Postes_PISTA_SkateReelo") });
            var J = JObject.Parse(File.ReadAllText(ORIG + "PISTA_SkateReelo.json"));
            var gg = new GameObject("Grind").transform; gg.SetParent(pf.transform, false);
            foreach (var g in J["grinds"]) {
                var a = g["a"]; var b = g["b"]; var va = new Vector3((float)a[0], (float)a[1], (float)a[2]); var vb = new Vector3((float)b[0], (float)b[1], (float)b[2]);
                var o = new GameObject((string)g["nome"]); o.transform.SetParent(gg, false); o.transform.localPosition = (va + vb) / 2f; o.transform.localRotation = Quaternion.LookRotation(vb - va, Vector3.up);
                var bc = o.AddComponent<BoxCollider>(); bc.isTrigger = true; bc.size = new Vector3(0.05f, 0.05f, (vb - va).magnitude);
            }
            foreach (var t in pf.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.ContributeGI | StaticEditorFlags.OccludeeStatic);
            var mk = new GameObject(P.id); mk.transform.SetParent(pontos, false); mk.transform.SetPositionAndRotation(P.pos, Quaternion.Euler(0f, P.yaw, 0f));
        }

        // ================================================================ janelas/vasos instanciados que caem nas frentes e nas pistas
        foreach (var ab in Object.FindObjectsByType<PipaVerse.AberturasInstanciadas>(FindObjectsSortMode.None)) {
            string cam = AssetDatabase.GetAssetPath(ab.Dados); var b = ab.Dados.bytes; int p = 0; int tirados = 0;
            var saida = new MemoryStream(); var w = new BinaryWriter(saida);
            for (int q = 0; q < ab.Pecas.Length && p < b.Length; q++) {
                int n = System.BitConverter.ToInt32(b, p); p += 4; var fica = new List<byte[]>();
                for (int i = 0; i < n; i++) {
                    var bloco = new byte[64]; System.Array.Copy(b, p, bloco, 0, 64);
                    var pos = new Vector3(System.BitConverter.ToSingle(b, p + 12), System.BitConverter.ToSingle(b, p + 28), System.BitConverter.ToSingle(b, p + 44)); p += 64;
                    if (zonas.Any(z => z.caixa.Contains(z.paraLocal.MultiplyPoint3x4(pos)))) tirados++; else fica.Add(bloco);
                }
                w.Write(fica.Count); foreach (var f in fica) w.Write(f);
            }
            if (p < b.Length) w.Write(b, p, b.Length - p);
            if (tirados > 0) {
                var full = Path.GetFullPath(cam); if (!File.Exists(full + ".bak_rodas")) File.Copy(full, full + ".bak_rodas");
                File.WriteAllBytes(full, saida.ToArray()); AssetDatabase.ImportAsset(cam); ab.Carregar();
            }
            sb.AppendLine($"{ab.name}: {tirados} janelas/vasos instanciados tirados");
        }
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(cena); EditorSceneManager.SaveScene(cena);
        sb.AppendLine("cena salva; backup em " + bk);
        return sb.ToString();
    }
}
