// 02/12/2026 (lote 01/12, ITEM 03 — buracos no chão): a colisão de CHÃO volta a ser a malha do visual ATUAL.
// O12A (13/11) simplificou e o O12J (15/11) reconstruiu por planos a colisão de pisos; o simplificador abriu 6,25 m² no patamar da
// Vila (Pracinha) e o jogador caiu 6 m. Regra nova (lei): chão nunca é simplificado para colisão.
// MODO (tools/pedidos_2026-12-01/03_buracos_chao/modo.txt):
//   "listar"  = só lê: todo MeshCollider da ReeloCity cuja malha está em Otimizado/ColisaoO12A|ColisaoO12J, com o visual, a malha
//               de origem (nome do .asset = guid_localId da colisão de antes), a área de face para cima do visual e se é chão.
//   "origem"  = (02/12, 2ª passada) só os colisores de chão SEM MeshFilter no mesmo objeto (ruas LN_R1): sharedMesh = malha de
//               colisão de origem (_COL), a exata de antes de 13/11. Os já trocados na 1ª passada não são tocados.
//   "aplicar" = para cada um que é CHÃO: se a colisão de origem era a própria malha do visual -> sharedMesh = malha do MeshFilter
//               (exata, como era antes de 13/11); senão (origem _T14dupla/_COL/outra) -> a malha O12 é REGERADA no lugar (mesmo
//               guid) com os triângulos do visual ATUAL (+ o verso se a origem era dupla). Grava a cena. Malhas O12 que ficarem sem
//               nenhum uso na cena são listadas em sem_uso.txt (apagar só depois de conferir que nenhum outro arquivo as usa).
// Recusa rodar em Play/compilando e sobre cena com mudança não gravada.
using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Text;
using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.SceneManagement;

public static class Script
{
    const string D = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-01/03_buracos_chao/";
    static readonly string[] PASTAS = { "Assets/PipaVerse/Otimizado/ColisaoO12A/", "Assets/PipaVerse/Otimizado/ColisaoO12J/" };
    // chão por onde se anda (nome/caminho). Mais estreita que a PISA do O12A (lá "vidro", "porta", "crate" contavam como chão).
    static readonly string[] CHAO = { "chao", "chão", "piso", "patamar", "malhaviaria", "asfalt", "calcad", "calçad", "preenchimento",
        "frestas", "quadras_novas", "lotes", "ln_r1", "grama", "lago", "margem", "riacho", "terreno", "nivel_baixo", "nivel_alto",
        "viela", "beco", "rua", "rampa", "escada", "degrau", "laje", "praca", "praça", "plataforma", "passarela", "ponte" };
    const float AREA_MIN = 2f;   // m² de face deitada no visual: grade, vitrine e pedra solta não são chão
    static string Caminho(Transform t) { var sb = new StringBuilder(t.name); for (var p = t.parent; p != null; p = p.parent) sb.Insert(0, p.name + "/"); return sb.ToString(); }
    static string Chave(UnityEngine.Object o) => o != null && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(o, out string g, out long l) && !string.IsNullOrEmpty(g) ? g + "_" + l : null;
    static int Tri(Mesh m) { int t = 0; if (m == null) return 0; for (int s = 0; s < m.subMeshCount; s++) t += (int)m.GetIndexCount(s) / 3; return t; }
    static Mesh Origem(string chave)
    {
        int i = chave.IndexOf('_'); if (i < 0) return null;
        var path = AssetDatabase.GUIDToAssetPath(chave.Substring(0, i)); if (string.IsNullOrEmpty(path)) return null;
        foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path)) if (o is Mesh m && Chave(m) == chave) return m;
        return null;
    }
    // área (m², mundo) das faces do visual com normal para cima (ny > 0,9)
    static float AreaCima(Mesh m, Matrix4x4 M)
    {
        try
        {
            using (var arr = Mesh.AcquireReadOnlyMeshData(m))
            {
                var d = arr[0]; var v = new Unity.Collections.NativeArray<Vector3>(d.vertexCount, Unity.Collections.Allocator.Temp); d.GetVertices(v);
                double a = 0;
                for (int s = 0; s < d.subMeshCount; s++)
                {
                    var sm = d.GetSubMesh(s); if (sm.topology != MeshTopology.Triangles) continue;
                    var idx = new Unity.Collections.NativeArray<int>(sm.indexCount, Unity.Collections.Allocator.Temp); d.GetIndices(idx, s);
                    for (int k = 0; k + 2 < idx.Length; k += 3)
                    {
                        var p0 = M.MultiplyPoint3x4(v[idx[k]]); var p1 = M.MultiplyPoint3x4(v[idx[k + 1]]); var p2 = M.MultiplyPoint3x4(v[idx[k + 2]]);
                        var n = Vector3.Cross(p1 - p0, p2 - p0); float ln = n.magnitude; if (ln < 1e-9f) continue;
                        if (Mathf.Abs(n.y) / ln > 0.9f) a += ln * 0.5;   // deitada (normal para cima ou invertida)
                    }
                    idx.Dispose();
                }
                v.Dispose(); return (float)a;
            }
        }
        catch { return -1; }
    }
    // malha só de colisão com os triângulos do visual (todas as submalhas numa só); dupla = cada face também ao contrário
    static void Regerar(Mesh destino, Mesh visual, bool dupla)
    {
        using (var arr = Mesh.AcquireReadOnlyMeshData(visual))
        {
            var d = arr[0]; var v = new Unity.Collections.NativeArray<Vector3>(d.vertexCount, Unity.Collections.Allocator.Temp); d.GetVertices(v);
            var V = v.ToArray(); v.Dispose(); var T = new List<int>();
            for (int s = 0; s < d.subMeshCount; s++)
            {
                var sm = d.GetSubMesh(s); if (sm.topology != MeshTopology.Triangles) continue;
                var idx = new Unity.Collections.NativeArray<int>(sm.indexCount, Unity.Collections.Allocator.Temp); d.GetIndices(idx, s);
                T.AddRange(idx); idx.Dispose();
            }
            if (dupla) { int n = T.Count; for (int k = 0; k + 2 < n; k += 3) { T.Add(T[k]); T.Add(T[k + 2]); T.Add(T[k + 1]); } }
            var m = new Mesh { name = destino.name, indexFormat = V.Length > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            m.SetVertices(V); m.SetTriangles(T, 0); m.RecalculateBounds();
            EditorUtility.CopySerialized(m, destino); UnityEngine.Object.DestroyImmediate(m);
            var so = new SerializedObject(destino); var pr = so.FindProperty("m_IsReadable");
            if (pr != null) { pr.boolValue = false; so.ApplyModifiedPropertiesWithoutUndo(); }
            EditorUtility.SetDirty(destino);
        }
    }

    public static string Run()
    {
        if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "ERRO: em Play/compilando";
        string modo = File.Exists(D + "modo.txt") ? File.ReadAllText(D + "modo.txt").Trim() : "listar";
        Scene cena = default; string voltar = null;
        for (int i = 0; i < SceneManager.sceneCount; i++) { var s = SceneManager.GetSceneAt(i); if (s.name == "ReeloCity" && s.isLoaded) cena = s; }
        if (!cena.IsValid())
        {
            var ativa = SceneManager.GetActiveScene();
            if (ativa.isDirty) return "ERRO: cena aberta (" + ativa.name + ") com mudança não gravada";
            voltar = ativa.path;
            cena = EditorSceneManager.OpenScene("Assets/PipaVerse/Cenas/ReeloCity.unity", OpenSceneMode.Single);
        }
        if ((modo == "aplicar" || modo == "origem") && cena.isDirty) return "ERRO: ReeloCity com mudança não gravada (de outro agente?) — não aplico por cima";

        var lin = new StringBuilder("chao\tacao\tcaminho\tcolisao_o12\ttriCol\tvisual\ttriVis\torigem\ttriOrig\tareaCima_m2\n");
        int nChao = 0, nExata = 0, nRegerada = 0, nFica = 0; long triAntes = 0, triDepois = 0;
        var usoO12 = new Dictionary<string, int>(); var regeradas = new HashSet<string>();
        var todos = cena.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<MeshCollider>(true)).ToList();
        foreach (var mc in todos)
        {
            var cm = mc.sharedMesh; if (cm == null) continue;
            var cp = AssetDatabase.GetAssetPath(cm); if (!PASTAS.Any(p => cp.StartsWith(p))) continue;
            var ck = Path.GetFileNameWithoutExtension(cp);
            var mf = mc.GetComponent<MeshFilter>(); var vis = mf != null ? mf.sharedMesh : null;
            var cam = Caminho(mc.transform); var cl = (cam + "|" + (vis != null ? vis.name : "")).ToLowerInvariant().Replace("lajenova", "").Replace("laje_nova", "").Replace("fundo_lago", "");
            var orig = Origem(ck);
            float area = vis != null ? AreaCima(vis, mc.transform.localToWorldMatrix) : (orig != null ? AreaCima(orig, mc.transform.localToWorldMatrix) : 0);
            bool chao = (vis != null || orig != null) && area >= AREA_MIN && CHAO.Any(k => cl.Contains(k));
            string acao = "fica";
            // colisor sem MeshFilter no mesmo objeto (ruas LN_R1: o colisor fica no pai, o desenho no filho _LOD0): volta à malha de
            // colisão de ORIGEM (a _COL / _COL_T14dupla de antes de 13/11), que é a colisão exata feita para aquele desenho
            if (chao && vis == null)
            {
                nChao++; acao = "origem";
                if (modo == "aplicar" || modo == "origem") { triAntes += Tri(cm); Undo.RecordObject(mc, "i03 chão origem"); mc.sharedMesh = orig; nExata++; triDepois += Tri(orig); }
            }
            else if (chao && modo == "origem") { acao = "ja_feito"; }
            else if (chao)
            {
                nChao++;
                bool exata = orig != null && orig == vis;
                bool dupla = orig != null && (orig.name.Contains("T14dupla") || AssetDatabase.GetAssetPath(orig).Contains("/FaceDupla/"));
                acao = exata ? "exata" : (dupla ? "regerar_dupla" : "regerar");
                if (modo == "aplicar")
                {
                    triAntes += Tri(cm);
                    if (exata) { Undo.RecordObject(mc, "i03 chão exato"); mc.sharedMesh = vis; nExata++; triDepois += Tri(vis); }
                    else
                    {
                        if (regeradas.Add(cp)) { Regerar(cm, vis, dupla); nRegerada++; }
                        mc.sharedMesh = null; mc.sharedMesh = cm;   // força o PhysX a refazer
                        triDepois += Tri(cm);
                    }
                }
            }
            else nFica++;
            var depois = mc.sharedMesh; var dp = AssetDatabase.GetAssetPath(depois);
            if (PASTAS.Any(p => dp.StartsWith(p))) { usoO12.TryGetValue(dp, out var q); usoO12[dp] = q + 1; }
            lin.Append(chao ? "CHAO" : "-").Append('\t').Append(acao).Append('\t').Append(cam).Append('\t').Append(cp).Append('\t').Append(Tri(cm)).Append('\t')
               .Append(vis != null ? AssetDatabase.GetAssetPath(vis) + "#" + vis.name : "-").Append('\t').Append(Tri(vis)).Append('\t')
               .Append(orig != null ? AssetDatabase.GetAssetPath(orig) + "#" + orig.name : "(origem não achada)").Append('\t').Append(Tri(orig)).Append('\t').Append(area.ToString("F1")).Append('\n');
        }
        // malhas O12 sem nenhum uso na cena depois (candidatas a apagar)
        var semUso = new StringBuilder();
        foreach (var p in PASTAS)
            foreach (var f in Directory.GetFiles(Path.Combine(Application.dataPath, "..", p), "*.asset"))
            {
                var rel = p + Path.GetFileName(f);
                if (!usoO12.ContainsKey(rel)) semUso.Append(rel).Append('\n');
            }
        File.WriteAllText(D + "chao_" + modo + ".tsv", lin.ToString(), new UTF8Encoding(false));
        File.WriteAllText(D + "sem_uso_" + modo + ".txt", semUso.ToString(), new UTF8Encoding(false));
        var r = $"modo={modo} MeshColliders O12 na ReeloCity: chão={nChao} fica={nFica}; exata={nExata} regeradas={nRegerada} malhas; tri por uso {triAntes:N0} -> {triDepois:N0}; sem uso={semUso.ToString().Split('\n').Length - 1}";
        if (modo == "aplicar" || modo == "origem")
        {
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(cena); r += "; gravou=" + EditorSceneManager.SaveScene(cena);
        }
        if ((modo == "aplicar" || modo == "origem") && voltar == null) voltar = "Assets/PipaVerse/Cenas/Abertura.unity";   // listar deixa a ReeloCity aberta para o aplicar
        if ((modo == "aplicar" || modo == "origem") && voltar != null && !cena.isDirty) { EditorSceneManager.OpenScene(voltar, OpenSceneMode.Single); r += " | reaberta " + voltar; }
        File.WriteAllText(D + "resumo_" + modo + ".txt", r, new UTF8Encoding(false));
        return r;
    }
}
