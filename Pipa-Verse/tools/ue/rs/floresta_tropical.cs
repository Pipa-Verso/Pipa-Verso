// [07/10/2026] Floresta tropical da Reelo City (Eduardo: "árvores da floresta invadindo a cidade ... precisam ficar na área
// verde ... floresta mais densa, porque é floresta tropical"; referências de Mata Atlântica). Refaz FlorestaReelo inteira:
//  • SÓ fora da cidade: fora do retângulo da perimetral + avenida + calçada (17 m), fora das rotatórias da borda, fora d'água.
//  • Camadas: emergentes (árvore grande 1,4–2,3x = 18–30 m), dossel denso (árvores médias, várias copas, 1,0–1,9x),
//    palmeiras (1,0–1,7x) e sub-bosque (arbustos 1,6–3,2x, só de perto, sem colisor). Grade com sorteio a cada 5 m, manchas.
//  • Altura pelo chão real (raio no MeshCollider do terreno). LOD longe = malha simplificada por agrupamento de vértices.
// Backup do arquivo de matrizes já existe (arvores_antes_malha_0710.bytes). Só fora do Play.
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    const string F = "Assets/PipaVerse/Cenario/ReeloCity/Floresta/";
    var flo = GameObject.Find("ReeloCityBairros/Floresta"); var comp = flo.GetComponents<MonoBehaviour>().First(m => m.GetType().Name == "FlorestaReelo");
    var raiz = GameObject.Find("ReeloCityBairros");
    // ---- modelos: malha + materiais tirados de instâncias da cena
    MeshRenderer Ex(string mesh) => raiz.GetComponentsInChildren<MeshFilter>(true).Where(f => f.sharedMesh && f.sharedMesh.name == mesh).Select(f => f.GetComponent<MeshRenderer>()).FirstOrDefault();
    var tipos = new (string mesh, string camada, float smin, float smax, float peso)[] {
        ("LIB_Arvore_grande_escuro", "emerg", 1.4f, 2.3f, 1f), ("LIB_Arvore_grande_claro", "emerg", 1.4f, 2.2f, 1f),
        ("LIB_Arvore_media2_escuro", "dossel", 1.0f, 1.9f, 3f), ("LIB_Arvore_media2_claro", "dossel", 1.0f, 1.8f, 2f),
        ("LIB_Arvore_media_escuro", "dossel", 1.0f, 1.9f, 3f), ("LIB_Arvore_media_claro", "dossel", 1.0f, 1.8f, 2f),
        ("LIB_ArvoreGLB_4", "dossel", 1.1f, 1.8f, 2f), ("LIB_ArvoreGLB_3", "dossel", 1.1f, 1.8f, 2f), ("LajeNova_v2_LN_Vegetacao", "dossel", 1.3f, 2.0f, 2f),
        ("LIB_PalmeiraGLB", "palma", 1.0f, 1.7f, 2f),
        // sub-bosque = mudas das árvores do dossel (copa verde fechada, 2,5–5 m); os arbustos LIB saíam esbranquiçados
        ("LIB_Arvore_media_escuro", "sub", 0.28f, 0.5f, 2f), ("LIB_Arvore_media2_escuro", "sub", 0.28f, 0.5f, 2f), ("LIB_Arvore_media_claro", "sub", 0.28f, 0.5f, 1f) };
    var mods = new List<(Mesh perto, Mesh longe, Material[] mats, string camada, float smin, float smax, float peso)>(); var faltou = new List<string>();
    if (!AssetDatabase.IsValidFolder(F + "LOD")) AssetDatabase.CreateFolder(F.TrimEnd('/'), "LOD");
    foreach (var t in tipos) {
        var mr = Ex(t.mesh); if (!mr) { faltou.Add(t.mesh); continue; }
        var perto = mr.GetComponent<MeshFilter>().sharedMesh;
        Mesh longe = null;
        if (t.camada != "sub") {
            longe = Simplificar(perto, Mathf.Max(perto.bounds.size.x, perto.bounds.size.y, perto.bounds.size.z) / 7f);
            var arq = F + "LOD/" + t.mesh + "_longe.asset"; if (AssetDatabase.LoadAssetAtPath<Mesh>(arq)) AssetDatabase.DeleteAsset(arq); AssetDatabase.CreateAsset(longe, arq);
        }
        mods.Add((perto, longe, mr.sharedMaterials, t.camada, t.smin, t.smax, t.peso));
    }
    // ---- área permitida
    const float OESTE = -205, LESTE = 999, SUL = -130, NORTE = 559, FOLGA = 17;
    var rots = new[] { new Vector2(-205, 188), new Vector2(999, 188), new Vector2(180, -130), new Vector2(562, -130), new Vector2(180, 559), new Vector2(562, 559) };
    bool Cidade(float x, float z) => (x > OESTE - FOLGA && x < LESTE + FOLGA && z > SUL - FOLGA && z < NORTE + FOLGA) || rots.Any(r => (r - new Vector2(x, z)).sqrMagnitude < 30f * 30f);
    var chao = GameObject.Find("ReeloCityBairros/Chao_grama_cidade").GetComponent<Collider>(); var b = chao.bounds;
    // 07/10: margem do lago ganha mata (Eduardo: "coloque mais árvores em volta do lago"); só não na água nem a < 4 m dela
    // a água NÃO tem colisor: o raio cai no leito (Chao_lago / Chao_riacho) — leito é proibido, e o chão tem de estar acima d'água
    var proibidos = new[] { "Lago_agua", "Riacho_agua", "Pedras_lago" };
    // leito/margem do lago e riacho: proibido só abaixo da linha d'água (água em −0,2; folga até +0,05)
    bool Molhado(RaycastHit q) => proibidos.Any(nm => q.collider.name.StartsWith(nm)) || ((q.collider.name.StartsWith("Chao_lago") || q.collider.name.StartsWith("Chao_riacho")) && q.point.y < -0.12f);   // o gramado do retângulo do lago fica em −0,02; a água em −0,2
    Physics.SyncTransforms();
    var rnd = new System.Random(77);
    float R(float a, float c) => a + (float)rnd.NextDouble() * (c - a);
    int Sorteia(string camada) { var idx = Enumerable.Range(0, mods.Count).Where(i => mods[i].camada == camada).ToList(); float tot = idx.Sum(i => mods[i].peso), x = R(0, tot); foreach (var i in idx) { x -= mods[i].peso; if (x <= 0) return i; } return idx.Last(); }
    var porModelo = Enumerable.Range(0, mods.Count).Select(_ => new List<Matrix4x4>()).ToList();
    const float PASSO = 5f; int nPontos = 0, nAgua = 0;
    bool Chao(float x, float z, out Vector3 p) {
        p = default;
        var hs = Physics.RaycastAll(new Vector3(x, 400, z), Vector3.down, 900f, ~0, QueryTriggerInteraction.Ignore);
        if (hs.Length == 0) return false; var h = hs.OrderBy(q => q.distance).First();
        if (Molhado(h)) { nAgua++; return false; }
        if (h.normal.y < 0.55f) return false;                                     // paredão muito íngreme
        foreach (var o in new[] { new Vector3(6, 0, 0), new Vector3(-6, 0, 0), new Vector3(0, 0, 6), new Vector3(0, 0, -6), new Vector3(4.3f, 0, 4.3f), new Vector3(-4.3f, 0, 4.3f), new Vector3(4.3f, 0, -4.3f), new Vector3(-4.3f, 0, -4.3f) }) {
            var h2s = Physics.RaycastAll(new Vector3(x, 400, z) + o, Vector3.down, 900f, ~0, QueryTriggerInteraction.Ignore);
            if (h2s.Length > 0 && Molhado(h2s.OrderBy(q => q.distance).First())) { nAgua++; return false; }
        }
        p = h.point; return true;
    }
    // [02/12/2026 item 17] Eduardo: "Tem a porra de árvore dentro desse prédio, tira essa árvore" — o LP_residencial_a_beira-mar
    // (x −226,6) ficou fora do retângulo da cidade e a mata atravessava as paredes. Nenhuma árvore cuja COPA (malha × matriz) entre
    // em prédio/casa: caixa do BoxCollider dos prédios LP_* e caixa dos renderizadores das casas/prédios (CasaNova_, Casa_, Predio_).
    var rxPredio = new System.Text.RegularExpressions.Regex(@"^(LP_|CasaNova_|Casa_G\d|Casa_T\d|Casa_C\d|Predio_|PF_Shop_|Torre_T)");
    var predios = new List<Bounds>();
    foreach (var t in raiz.GetComponentsInChildren<Transform>(true)) {
        if (!rxPredio.IsMatch(t.name) || (t.parent != null && rxPredio.IsMatch(t.parent.name))) continue;
        var bc = t.GetComponent<BoxCollider>(); if (bc) { predios.Add(bc.bounds); continue; }
        var rs = t.GetComponentsInChildren<Renderer>(true); if (rs.Length == 0) continue;
        var bb = rs[0].bounds; foreach (var r in rs) bb.Encapsulate(r.bounds); predios.Add(bb);
    }
    int nPredio = 0;
    bool CopaEmPredio(Mesh malha, Matrix4x4 m) {
        var mb = malha.bounds; var cb = new Bounds(m.MultiplyPoint3x4(mb.center), Vector3.zero);
        for (int k = 0; k < 8; k++) cb.Encapsulate(m.MultiplyPoint3x4(mb.center + Vector3.Scale(mb.extents, new Vector3((k & 1) == 0 ? -1 : 1, (k & 2) == 0 ? -1 : 1, (k & 4) == 0 ? -1 : 1))));
        foreach (var pb in predios) if (cb.Intersects(pb)) return true;
        return false;
    }
    void Poe(int q, Vector3 p) {
        var m = mods[q]; float s = R(m.smin, m.smax); float sy = s * R(0.9f, 1.15f);
        var mt = Matrix4x4.TRS(p + Vector3.down * 0.15f, Quaternion.Euler(R(-3, 3), R(0, 360), R(-3, 3)), new Vector3(s, sy, s));
        if (CopaEmPredio(m.perto, mt)) { nPredio++; return; }               // sorteios na mesma ordem: o resto da mata não muda
        porModelo[q].Add(mt);
    }
    for (float x = b.min.x + 3; x < b.max.x - 3; x += PASSO)
        for (float z = b.min.z + 3; z < b.max.z - 3; z += PASSO) {
            float px = x + R(-2.2f, 2.2f), pz = z + R(-2.2f, 2.2f);
            if (Cidade(px, pz)) continue;
            // manchas: o tipo dominante muda em manchas de ~60 m (ruído), sem clareiras grandes (mata fechada)
            float n1 = Mathf.PerlinNoise(px / 60f + 13.1f, pz / 60f + 7.7f), n2 = Mathf.PerlinNoise(px / 23f + 3f, pz / 23f + 91f);
            if (n2 < 0.12f) continue;                                             // pequenas falhas no dossel
            if (!Chao(px, pz, out var p)) continue;
            nPontos++;
            float u = R(0, 1);
            string camada = u < 0.07f + 0.05f * n1 ? "emerg" : "dossel";   // palmeiras fora: o modelo mostra as hastes como tábuas marrons
            Poe(Sorteia(camada), p);
            if (R(0, 1) < 0.65f && Chao(px + R(-2.5f, 2.5f), pz + R(-2.5f, 2.5f), out var p2)) Poe(Sorteia("sub"), p2);
        }
    // ---- grava matrizes (int n por modelo + 16 floats linha a linha, igual ao FlorestaReelo)
    var arqM = F + "arvores.bytes"; var abs = System.IO.Path.GetFullPath(arqM);
    using (var bw = new System.IO.BinaryWriter(System.IO.File.Create(abs)))
        foreach (var lista in porModelo) { bw.Write(lista.Count); foreach (var m in lista) for (int k = 0; k < 16; k++) bw.Write(m[k / 4, k % 4]); }
    AssetDatabase.ImportAsset(arqM, ImportAssetOptions.ForceUpdate);
    // ---- modelos no componente
    var so = new SerializedObject(comp); var pm = so.FindProperty("Modelos"); pm.arraySize = mods.Count;
    for (int i = 0; i < mods.Count; i++) {
        var e = pm.GetArrayElementAtIndex(i);
        e.FindPropertyRelative("Perto").objectReferenceValue = mods[i].perto; e.FindPropertyRelative("Longe").objectReferenceValue = mods[i].longe;
        var mm = e.FindPropertyRelative("Materiais"); mm.arraySize = mods[i].mats.Length; for (int k = 0; k < mods[i].mats.Length; k++) mm.GetArrayElementAtIndex(k).objectReferenceValue = mods[i].mats[k];
        e.FindPropertyRelative("SoPerto").boolValue = mods[i].camada == "sub"; e.FindPropertyRelative("SemColisor").boolValue = mods[i].camada == "sub";
    }
    so.FindProperty("Matrizes").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TextAsset>(arqM);
    so.FindProperty("DistanciaPerto").floatValue = 140f; so.FindProperty("DistanciaSombra").floatValue = 90f;
    so.ApplyModifiedProperties();
    comp.enabled = false; comp.enabled = true;
    AssetDatabase.SaveAssets(); UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(flo.scene);
    return $"pontos {nPontos} (água {nAgua}; copa em prédio/casa, não postas: {nPredio} de {predios.Count} prédios/casas); por camada: " + string.Join(", ", new[] { "emerg", "dossel", "palma", "sub" }.Select(c => c + "=" + Enumerable.Range(0, mods.Count).Where(i => mods[i].camada == c).Sum(i => porModelo[i].Count)))
         + $"; total {porModelo.Sum(l => l.Count)}; modelos {mods.Count}; faltou: {string.Join(",", faltou)}; tris longe ex: {string.Join(",", mods.Where(m => m.longe).Take(4).Select(m => m.perto.triangles.Length / 3 + ">" + m.longe.triangles.Length / 3))}";
}
// simplificação por agrupamento de vértices (grade de lado c): suficiente para árvore vista de longe
static Mesh Simplificar(Mesh m, float c) {
    var V = m.vertices; var mapa = new Dictionary<Vector3Int, int>(); var nv = new List<Vector3>(); var soma = new List<Vector3>(); var cont = new List<int>(); var idx = new int[V.Length];
    for (int i = 0; i < V.Length; i++) {
        var k = new Vector3Int(Mathf.FloorToInt(V[i].x / c), Mathf.FloorToInt(V[i].y / c), Mathf.FloorToInt(V[i].z / c));
        if (!mapa.TryGetValue(k, out var j)) { j = soma.Count; mapa[k] = j; soma.Add(Vector3.zero); cont.Add(0); }
        soma[j] += V[i]; cont[j]++; idx[i] = j;
    }
    var o = new Mesh { name = m.name + "_longe" }; o.SetVertices(soma.Select((s, i) => s / cont[i]).ToList()); o.subMeshCount = m.subMeshCount;
    for (int s = 0; s < m.subMeshCount; s++) {
        var T = m.GetTriangles(s); var nt = new List<int>(); var vistos = new HashSet<(int, int, int)>();
        for (int k = 0; k < T.Length; k += 3) {
            int a = idx[T[k]], b2 = idx[T[k + 1]], d = idx[T[k + 2]]; if (a == b2 || b2 == d || a == d) continue;
            var key = (Mathf.Min(a, Mathf.Min(b2, d)), a + b2 + d, Mathf.Max(a, Mathf.Max(b2, d))); if (!vistos.Add(key)) continue;
            nt.Add(a); nt.Add(b2); nt.Add(d);
        }
        o.SetTriangles(nt, s);
    }
    o.RecalculateNormals(); o.RecalculateBounds(); return o;
}
}
