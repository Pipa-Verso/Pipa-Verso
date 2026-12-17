#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PipaVerse.Web
{
    /// <summary>
    /// Malhas da versão Web (26–27/10/2026). Só na cópia PipaVerse-Web:
    /// 1. Desempacota PrefabInstances da cena e consolida LODGroups (remove duplicatas LOD1/LOD2 já que o LOD0 é simplificado).
    /// 2. Solda vértices duplicados (independente da escala do modelo), simplifica malhas visuais e reduz nuvens de folhas/detalhes soltos.
    /// 3. Enxuga malhas exclusivas de colisão (mantém 100% dos triângulos exatos, mas solda posições e remove normais/tangentes/UVs).
    /// 4. Desliga m_IsReadable em todas as malhas que scripts não leem na CPU.
    /// </summary>
    public static class WebMalhas
    {
        const string Rel = "D:/Pipa Verse/Pipa-Verse/tools/web/";
        const string Pasta = "Assets/WebGerado/Malhas";
        const string Cena = "Assets/PipaVerse/Cenas/ReeloCity.unity";

        static float Qualidade(int v) => v > 100000 ? 0.16f : v > 40000 ? 0.22f : v > 12000 ? 0.28f : v > 4000 ? 0.38f : 0.50f;
        const int Minimo = 300;

        static IEnumerable<GameObject> Raizes()
        {
            var cena = EditorSceneManager.OpenScene(Cena, OpenSceneMode.Single);
            foreach (var r in cena.GetRootGameObjects()) yield return r;
        }

        /// <summary>Chão onde se pisa (rua, calçada, terreno, margem do lago, colisão de face dupla): a colisão fica exata.</summary>
        // 01/12/2026 (bug 8, Pracinha da Vila): + Patamar/Praca_/Pracinha/_terra/Terraco/Morro_ (com _ para não pegar PlantasPraca/ nem terracota) — o chão dos patamares da Vila (Vila_Patamares_pedra)
        // era simplificado e o colisor ia junto (linha "colisores de prédio trocados"): 4.461 triângulos, paredes sumidas, furos no topo
        static readonly string[] Chao = { "MalhaViaria", "Chao", "Recortes", "Colisao_T14", "Calcada", "Terreno", "Rua_", "/Malhas/Quadra", "Escada", "Laje",
                                          "Patamar", "Praca_", "Pracinha", "_terra", "Terraco", "Morro_" };
        static bool JaWeb(Mesh m) => AssetDatabase.GetAssetPath(m).StartsWith(Pasta);
        static bool EhChao(Mesh m) { var p = AssetDatabase.GetAssetPath(m) + "/" + m.name; return Chao.Any(p.Contains); }
        static readonly Dictionary<Mesh, List<MeshCollider>> usosColisor = new Dictionary<Mesh, List<MeshCollider>>();

        static void Coletar(GameObject raiz, Dictionary<Mesh, List<MeshFilter>> desenho, HashSet<Mesh> colisor)
        {
            foreach (var mf in raiz.GetComponentsInChildren<MeshFilter>(true))
            {
                var m = mf.sharedMesh; if (m == null) continue;
                if (!desenho.TryGetValue(m, out var l)) desenho[m] = l = new List<MeshFilter>();
                l.Add(mf);
            }
            foreach (var mc in raiz.GetComponentsInChildren<MeshCollider>(true))
            {
                if (!mc.sharedMesh) continue;
                colisor.Add(mc.sharedMesh);
                if (!usosColisor.TryGetValue(mc.sharedMesh, out var l)) usosColisor[mc.sharedMesh] = l = new List<MeshCollider>();
                l.Add(mc);
            }
        }

        static long Bytes(Mesh m) => UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(m);

        [MenuItem("Pipa Verse/Web/4a Medir malhas")]
        public static void Medir()
        {
            var desenho = new Dictionary<Mesh, List<MeshFilter>>(); var colisor = new HashSet<Mesh>(); usosColisor.Clear();
            foreach (var r in Raizes()) Coletar(r, desenho, colisor);
            var sb = new StringBuilder(); long tot = 0, totCol = 0, totRed = 0; long vt = 0;
            var linhas = desenho.Keys.Concat(colisor).Distinct().Select(m => (m, b: Bytes(m))).OrderByDescending(x => x.b).ToList();
            foreach (var (m, b) in linhas)
            {
                tot += b; vt += m.vertexCount;
                bool col = colisor.Contains(m);
                if (col && EhChao(m)) totCol += b; else if (m.vertexCount > Minimo) totRed += b;
            }
            sb.AppendLine($"malhas na cena: {linhas.Count}, {vt / 1e6:F1} M vértices, {tot / 1048576f:F0} MB (editor); de chão {totCol / 1048576f:F0} MB; reduzíveis {totRed / 1048576f:F0} MB");
            foreach (var (m, b) in linhas.Take(80))
                sb.AppendLine($"{b / 1048576f:F1} MB  {m.vertexCount} v  usos {(desenho.TryGetValue(m, out var l) ? l.Count : 0)}  {(colisor.Contains(m) ? "COLISOR " : "")}{m.name}  {AssetDatabase.GetAssetPath(m)}");
            File.WriteAllText(Rel + "relatorio_malhas.txt", sb.ToString());
            Debug.Log("[Web] " + sb.ToString().Split('\n')[0]);
        }

        /// <summary>
        /// Desempacota instâncias de prefab (.glb/.fbx) na cena, remove filhos LOD1/LOD2 redundantes e tira MeshCollider de folhas.
        /// </summary>
        static void PrepararCena()
        {
            var cena = EditorSceneManager.OpenScene(Cena, OpenSceneMode.Single);
            int desemp = 0, faltantes = 0, lodsRemovidos = 0, colFolhas = 0;

            foreach (var raiz in cena.GetRootGameObjects())
            {
                var trs = raiz.GetComponentsInChildren<Transform>(true);
                foreach (var t in trs)
                {
                    if (t == null) continue;
                    var go = t.gameObject;
                    if (PrefabUtility.IsPrefabAssetMissing(go))
                    {
                        Object.DestroyImmediate(go);
                        faltantes++;
                        continue;
                    }
                    if (PrefabUtility.IsAnyPrefabInstanceRoot(go))
                    {
                        try
                        {
                            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                            desemp++;
                        }
                        catch { }
                    }
                }
            }

            // Consolida LODGroups: mantém o LOD0 (que será simplificado) até a distância de corte e remove objetos LOD1/LOD2 duplicados
            foreach (var raiz in cena.GetRootGameObjects())
            {
                foreach (var lg in raiz.GetComponentsInChildren<LODGroup>(true))
                {
                    if (lg == null) continue;
                    var lods = lg.GetLODs();
                    if (lods == null || lods.Length <= 1) continue;
                    var r0 = new HashSet<Renderer>((lods[0].renderers ?? new Renderer[0]).Where(r => r != null));
                    if (r0.Count == 0) continue;
                    float corte = Mathf.Clamp(lods[lods.Length - 1].screenRelativeTransitionHeight, 0.005f, 0.04f);
                    for (int k = 1; k < lods.Length; k++)
                    {
                        if (lods[k].renderers == null) continue;
                        foreach (var r in lods[k].renderers)
                        {
                            if (r == null || r0.Contains(r)) continue;
                            var rgo = r.gameObject;
                            if (rgo.GetComponent<MeshCollider>() != null)
                            {
                                var mf = rgo.GetComponent<MeshFilter>();
                                Object.DestroyImmediate(r);
                                if (mf != null) Object.DestroyImmediate(mf);
                            }
                            else if (rgo.transform.childCount == 0 && rgo.GetComponents<Component>().Length <= 3)
                            {
                                Object.DestroyImmediate(rgo);
                            }
                            else
                            {
                                var mf = rgo.GetComponent<MeshFilter>();
                                Object.DestroyImmediate(r);
                                if (mf != null) Object.DestroyImmediate(mf);
                            }
                            lodsRemovidos++;
                        }
                    }
                    var filhoLod1 = lg.transform.Find("LOD1");
                    if (filhoLod1 != null && filhoLod1.GetComponentsInChildren<Renderer>(true).Length == 0 && filhoLod1.GetComponentsInChildren<Collider>(true).Length == 0)
                        Object.DestroyImmediate(filhoLod1.gameObject);
                    lg.SetLODs(new[] { new LOD(corte, r0.ToArray()) });
                    lg.RecalculateBounds();
                }

                // Remove MeshColliders aplicados por engano em copas de folhas/flores
                foreach (var mc in raiz.GetComponentsInChildren<MeshCollider>(true))
                {
                    if (mc == null || mc.sharedMesh == null) continue;
                    string nm = mc.sharedMesh.name + "/" + mc.name;
                    if (nm.Contains("leaves_") || nm.Contains("Leaves.") || nm.Contains("Vinca_"))
                    {
                        Object.DestroyImmediate(mc);
                        colFolhas++;
                    }
                }
            }
            Debug.Log($"[Web] cena preparada: desempacotados {desemp}, faltantes removidos {faltantes}, renderers LOD1/2 removidos {lodsRemovidos}, colisores de folhas removidos {colFolhas}");
        }

        [MenuItem("Pipa Verse/Web/4b Reduzir malhas")]
        public static void Reduzir()
        {
            Directory.CreateDirectory(Pasta);
            PrepararCena();

            var desenho = new Dictionary<Mesh, List<MeshFilter>>(); var colisor = new HashSet<Mesh>(); usosColisor.Clear();
            var cena = EditorSceneManager.GetActiveScene();
            foreach (var r in cena.GetRootGameObjects()) Coletar(r, desenho, colisor);

            int colTrocados = 0, colSoldados = 0;
            long antes = 0, depois = 0; int n = 0, falhas = 0; var sb = new StringBuilder();
            var feitas = new Dictionary<Mesh, Mesh>();

            var aSimplificar = desenho.Keys.Where(m => m.vertexCount > Minimo && !JaWeb(m) && !(colisor.Contains(m) && EhChao(m))).OrderByDescending(m => m.vertexCount).ToList();
            PreCalcular(aSimplificar);

            foreach (var kv in desenho.OrderByDescending(k => k.Key.vertexCount))
            {
                var m = kv.Key;
                if (JaWeb(m)) continue;
                if (colisor.Contains(m) && EhChao(m))
                {
                    // Chão visível com colisão: apenas solda vértices idênticos e desliga m_IsReadable
                    DesligarLeituraAsset(m);
                    continue;
                }
                if (m.vertexCount <= Minimo)
                {
                    DesligarLeituraAsset(m);
                    continue;
                }
                var nova = Simplificar(m, out string erro);
                if (nova == null) { falhas++; sb.AppendLine("falhou " + m.name + " " + erro); continue; }
                antes += Bytes(m); depois += Bytes(nova);
                feitas[m] = nova;
                foreach (var mf in kv.Value) if (mf != null) mf.sharedMesh = nova;
                if (usosColisor.TryGetValue(m, out var cs)) foreach (var mc in cs) if (mc != null) { mc.sharedMesh = nova; colTrocados++; }
                n++;
                if (n % 50 == 0) { AssetDatabase.SaveAssets(); Debug.Log($"[Web] malhas {n}: {antes / 1048576f:F0} -> {depois / 1048576f:F0} MB"); }
            }

            // Malhas usadas APENAS como colisor (Colisao_T14/FaceDupla, *_COL, etc.): solda por posição 3D e remove normais/UVs/tangentes
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var kv in usosColisor)
                {
                    var m = kv.Key;
                    if (m == null || desenho.ContainsKey(m) || feitas.ContainsKey(m) || m.vertexCount < 200) continue;
                    var colNova = SoldarColisor(m);
                    if (colNova != null)
                    {
                        foreach (var mc in kv.Value) if (mc != null) mc.sharedMesh = colNova;
                        colSoldados++;
                    }
                }
            }
            finally { AssetDatabase.StopAssetEditing(); }
            AssetDatabase.SaveAssets();

            // Simplifica SkinnedMeshRenderers gigantes (ex.: digo_novo.glb com 424 mil vértices = 41 MB) preservando 100% dos ossos e bordas
            SimplificarSkinnedCena(cena);

            EditorSceneManager.MarkSceneDirty(cena); EditorSceneManager.SaveScene(cena);
            int pref = ReduzirPrefabs(feitas, colisor);
            DesligarLeituraGeral();
            AssetDatabase.SaveAssets();
            File.WriteAllText(Rel + "relatorio_malhas_reduzidas.txt", $"malhas simplificadas: {n} (falhas {falhas}); colisores de prédio trocados {colTrocados}; colisores puros enxugados {colSoldados}; {antes / 1048576f:F0} MB -> {depois / 1048576f:F0} MB; prefabs de Resources trocados: {pref}\n" + sb);
            Debug.Log($"[Web] malhas simplificadas {n}: {antes / 1048576f:F0} -> {depois / 1048576f:F0} MB, colisores puros {colSoldados}, prefabs {pref}");
        }

        static void SimplificarSkinnedCena(UnityEngine.SceneManagement.Scene cena)
        {
            foreach (var r in cena.GetRootGameObjects())
            {
                foreach (var smr in r.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    var m = smr.sharedMesh;
                    if (m == null || m.vertexCount < 30000 || JaWeb(m)) continue;
                    string arq = Destino(m);
                    var ja = AssetDatabase.LoadAssetAtPath<Mesh>(arq);
                    if (ja == null)
                    {
                        var s = new UnityMeshSimplifier.MeshSimplifier
                        {
                            SimplificationOptions = new UnityMeshSimplifier.SimplificationOptions
                            {
                                PreserveBorderEdges = true, PreserveUVSeamEdges = true, PreserveUVFoldoverEdges = true,
                                PreserveSurfaceCurvature = false, EnableSmartLink = true, VertexLinkDistance = 0.0005,
                                MaxIterationCount = 100, Agressiveness = 7
                            }
                        };
                        s.Initialize(m);
                        s.SimplifyMesh(0.16f);
                        ja = s.ToMesh();
                        ja.name = m.name + "_web";
                        ja.bounds = m.bounds;
                        AssetDatabase.CreateAsset(ja, arq);
                        using (var so = new SerializedObject(ja))
                        {
                            var pr = so.FindProperty("m_IsReadable");
                            if (pr != null) { pr.boolValue = false; so.ApplyModifiedPropertiesWithoutUndo(); }
                        }
                        Debug.Log($"[Web] skinned simplificada {m.name}: {m.vertexCount} -> {ja.vertexCount} v");
                    }
                    smr.sharedMesh = ja;
                }
            }
        }

        static Mesh SoldarColisor(Mesh m)
        {
            string arq = Destino(m);
            var ja = AssetDatabase.LoadAssetAtPath<Mesh>(arq);
            if (ja != null) return ja;
            var v = m.vertices; if (v.Length == 0) return null;
            float diag = Mathf.Max(0.001f, m.bounds.size.magnitude);
            float esc = 5000f / diag;
            var mapa = new Dictionary<Vector3Int, int>(v.Length / 2);
            var novo = new int[v.Length];
            var ordem = new List<Vector3>(v.Length / 3);
            for (int i = 0; i < v.Length; i++)
            {
                var kp = new Vector3Int(Mathf.RoundToInt(v[i].x * esc), Mathf.RoundToInt(v[i].y * esc), Mathf.RoundToInt(v[i].z * esc));
                if (!mapa.TryGetValue(kp, out int j)) { j = ordem.Count; mapa[kp] = j; ordem.Add(v[i]); }
                novo[i] = j;
            }
            var r = new Mesh
            {
                name = m.name + "_col_web",
                indexFormat = ordem.Count > 65535 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16
            };
            r.SetVertices(ordem);
            r.subMeshCount = m.subMeshCount;
            for (int s = 0; s < m.subMeshCount; s++)
            {
                var ind = m.GetIndices(s); var topo = m.GetTopology(s);
                if (topo == MeshTopology.Triangles)
                {
                    var limpos = new List<int>(ind.Length);
                    for (int k = 0; k + 2 < ind.Length; k += 3)
                    {
                        int a = novo[ind[k]], b = novo[ind[k + 1]], d = novo[ind[k + 2]];
                        if (a != b && b != d && d != a) { limpos.Add(a); limpos.Add(b); limpos.Add(d); }
                    }
                    r.SetIndices(limpos, topo, s, false);
                }
                else r.SetIndices(ind.Select(i => novo[i]).ToArray(), topo, s, false);
            }
            r.bounds = m.bounds;
            AssetDatabase.CreateAsset(r, arq);
            using (var so = new SerializedObject(r))
            {
                var pr = so.FindProperty("m_IsReadable");
                if (pr != null) { pr.boolValue = false; so.ApplyModifiedPropertiesWithoutUndo(); }
            }
            return r;
        }

        static void DesligarLeituraAsset(Mesh m)
        {
            if (m == null || Legivel(m)) return;
            var p = AssetDatabase.GetAssetPath(m);
            if (!p.EndsWith(".asset")) return;
            using (var so = new SerializedObject(m))
            {
                var pr = so.FindProperty("m_IsReadable");
                if (pr != null && pr.boolValue)
                {
                    pr.boolValue = false;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(m);
                }
            }
        }

        static void DesligarLeituraGeral()
        {
            foreach (var g in AssetDatabase.FindAssets("t:Mesh", new[] { "Assets/PipaVerse/Cenario" }))
            {
                var p = AssetDatabase.GUIDToAssetPath(g);
                if (!p.EndsWith(".asset")) continue;
                var m = AssetDatabase.LoadAssetAtPath<Mesh>(p);
                DesligarLeituraAsset(m);
            }
        }

        static string Destino(Mesh m)
        {
            string guid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(m));
            string nm = Limpo(m.name);
            return $"{Pasta}/{guid}_{nm}_{m.GetInstanceID() & 0xFFFF:X4}.asset";
        }

        const string Pular = Rel + "malhas_puladas.txt";
        const int Fios = 8, LimiteSeg = 60;

        public static Mesh Soldar(Mesh m)
        {
            if (m == null || (m.bindposes != null && m.bindposes.Length > 0)) return m;
            var v = m.vertices; if (v.Length == 0) return m;
            var n = m.normals; var c = m.colors32;
            var uv0 = new List<Vector4>(); m.GetUVs(0, uv0); bool tuv0 = uv0.Count == v.Length;
            bool tn = n.Length == v.Length, tc = c.Length == v.Length;
            float diag = Mathf.Max(0.001f, m.bounds.size.magnitude);
            float escP = 10000f / diag;
            var mapa = new Dictionary<(Vector3Int, Vector3Int, Vector2Int, Color32), int>(v.Length);
            var novo = new int[v.Length]; var usado = new bool[v.Length];
            for (int s = 0; s < m.subMeshCount; s++) foreach (var i in m.GetIndices(s)) usado[i] = true;
            var ordem = new List<int>(v.Length / 2);
            for (int i = 0; i < v.Length; i++)
            {
                if (!usado[i]) { novo[i] = -1; continue; }
                var vp = new Vector3Int(Mathf.RoundToInt(v[i].x * escP), Mathf.RoundToInt(v[i].y * escP), Mathf.RoundToInt(v[i].z * escP));
                var vn = tn ? new Vector3Int(Mathf.RoundToInt(n[i].x * 6f), Mathf.RoundToInt(n[i].y * 6f), Mathf.RoundToInt(n[i].z * 6f)) : default;
                var vu = tuv0 ? new Vector2Int(Mathf.RoundToInt(uv0[i].x * 2048f), Mathf.RoundToInt(uv0[i].y * 2048f)) : default;
                var chave = (vp, vn, vu, tc ? c[i] : default);
                if (!mapa.TryGetValue(chave, out var j)) { j = ordem.Count; mapa[chave] = j; ordem.Add(i); }
                novo[i] = j;
            }
            var r = new Mesh { name = m.name, indexFormat = ordem.Count > 65535 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            r.SetVertices(ordem.Select(i => v[i]).ToArray());
            if (tn) r.SetNormals(ordem.Select(i => n[i]).ToArray());
            if (tc) r.SetColors(ordem.Select(i => c[i]).ToArray());
            if (tuv0) r.SetUVs(0, ordem.Select(i => uv0[i]).ToList());
            r.subMeshCount = m.subMeshCount;
            for (int s = 0; s < m.subMeshCount; s++)
            {
                var ind = m.GetIndices(s); var topo = m.GetTopology(s);
                if (topo == MeshTopology.Triangles)
                {
                    var limpos = new List<int>(ind.Length);
                    for (int k = 0; k + 2 < ind.Length; k += 3)
                    {
                        int a = novo[ind[k]], b = novo[ind[k + 1]], d = novo[ind[k + 2]];
                        if (a != b && b != d && d != a && a >= 0 && b >= 0 && d >= 0) { limpos.Add(a); limpos.Add(b); limpos.Add(d); }
                    }
                    r.SetIndices(limpos, topo, s, false);
                }
                else r.SetIndices(ind.Select(i => novo[i]).ToArray(), topo, s, false);
            }
            r.bounds = m.bounds;
            return r;
        }

        public static Mesh ReduzirIlhasSoltas(Mesh m, int alvoVertices)
        {
            if (m == null || m.vertexCount <= alvoVertices * 1.25f || (m.bindposes != null && m.bindposes.Length > 0)) return m;
            if (m.name.Contains("Line") || m.name.Contains("Fiacao") || m.name.Contains("Cabo")) return m;
            var v = m.vertices; int nv = v.Length;
            float diag = Mathf.Max(0.001f, m.bounds.size.magnitude);
            float esc = 2000f / diag;
            var posId = new Dictionary<Vector3Int, int>(nv / 2);
            var vParaPos = new int[nv];
            for (int i = 0; i < nv; i++)
            {
                var kp = new Vector3Int(Mathf.RoundToInt(v[i].x * esc), Mathf.RoundToInt(v[i].y * esc), Mathf.RoundToInt(v[i].z * esc));
                if (!posId.TryGetValue(kp, out int pid)) { pid = posId.Count; posId[kp] = pid; }
                vParaPos[i] = pid;
            }
            int np = posId.Count;
            var pai = new int[np]; for (int i = 0; i < np; i++) pai[i] = i;
            int Find(int x) { while (pai[x] != x) { pai[x] = pai[pai[x]]; x = pai[x]; } return x; }
            void Union(int a, int b) { a = Find(a); b = Find(b); if (a != b) pai[b] = a; }

            for (int s = 0; s < m.subMeshCount; s++)
            {
                if (m.GetTopology(s) != MeshTopology.Triangles) return m;
                var ind = m.GetIndices(s);
                for (int k = 0; k + 2 < ind.Length; k += 3)
                {
                    int p0 = vParaPos[ind[k]], p1 = vParaPos[ind[k + 1]], p2 = vParaPos[ind[k + 2]];
                    Union(p0, p1); Union(p1, p2);
                }
            }
            var compMin = new Dictionary<int, Vector3>();
            var compMax = new Dictionary<int, Vector3>();
            var compVerts = new Dictionary<int, int>();
            for (int i = 0; i < nv; i++)
            {
                int c = Find(vParaPos[i]);
                var pt = v[i];
                if (!compVerts.TryGetValue(c, out int cv)) { compVerts[c] = 1; compMin[c] = pt; compMax[c] = pt; }
                else { compVerts[c] = cv + 1; compMin[c] = Vector3.Min(compMin[c], pt); compMax[c] = Vector3.Max(compMax[c], pt); }
            }
            if (compVerts.Count < 40) return m;

            float limGrande = diag * 0.035f;
            int vertsGrandes = 0;
            var miudas = new List<int>();
            foreach (var kv in compVerts)
            {
                float tam = (compMax[kv.Key] - compMin[kv.Key]).magnitude;
                if (tam > limGrande || kv.Value > 96) vertsGrandes += kv.Value;
                else miudas.Add(kv.Key);
            }
            int vertsMiudas = nv - vertsGrandes;
            if (miudas.Count < 30 || vertsMiudas <= 0) return m;
            float frac = Mathf.Clamp((float)(alvoVertices - vertsGrandes) / vertsMiudas, 0.12f, 1f);
            if (frac >= 0.85f) return m;

            var manter = new HashSet<int>();
            foreach (var kv in compVerts) if (!miudas.Contains(kv.Key)) manter.Add(kv.Key);
            float acum = 0f;
            foreach (int c in miudas)
            {
                acum += frac;
                if (acum >= 1f) { manter.Add(c); acum -= 1f; }
            }
            bool ehFolha = new[] { "leaves", "Leaves", "Bodhi", "Vinca", "Folha", "folha", "Material.020", "Material.021" }.Any(m.name.Contains);
            float inflar = ehFolha ? Mathf.Clamp(Mathf.Pow(1f / Mathf.Max(0.15f, frac), 0.32f), 1f, 1.4f) : 1f;
            if (inflar > 1.01f)
            {
                for (int i = 0; i < nv; i++)
                {
                    int c = Find(vParaPos[i]);
                    if (manter.Contains(c) && (compMax[c] - compMin[c]).magnitude <= limGrande)
                    {
                        var centro = (compMin[c] + compMax[c]) * 0.5f;
                        v[i] = centro + (v[i] - centro) * inflar;
                    }
                }
            }
            var r = Object.Instantiate(m);
            r.name = m.name;
            if (inflar > 1.01f) r.SetVertices(v);
            for (int s = 0; s < m.subMeshCount; s++)
            {
                var ind = m.GetIndices(s);
                var novosInd = new List<int>(ind.Length);
                for (int k = 0; k + 2 < ind.Length; k += 3)
                {
                    if (manter.Contains(Find(vParaPos[ind[k]])))
                    {
                        novosInd.Add(ind[k]); novosInd.Add(ind[k + 1]); novosInd.Add(ind[k + 2]);
                    }
                }
                r.SetIndices(novosInd, MeshTopology.Triangles, s, false);
            }
            var final = Soldar(r);
            Object.DestroyImmediate(r);
            return final;
        }

        public static UnityMeshSimplifier.MeshSimplifier NovoSimplificador(Mesh m = null) => Novo(m);
        public static float QualidadeDe(int v) => Qualidade(v);
        static UnityMeshSimplifier.MeshSimplifier Novo(Mesh m = null)
        {
            double link = m != null ? Mathf.Max(0.0001f, m.bounds.size.magnitude * 0.00015f) : 0.001;
            return new UnityMeshSimplifier.MeshSimplifier
            {
                SimplificationOptions = new UnityMeshSimplifier.SimplificationOptions
                {
                    PreserveBorderEdges = true, PreserveUVSeamEdges = true, PreserveUVFoldoverEdges = true, PreserveSurfaceCurvature = false,
                    EnableSmartLink = true, VertexLinkDistance = link, MaxIterationCount = 100, Agressiveness = 7, ManualUVComponentCount = false
                }
            };
        }

        static void PreCalcular(List<Mesh> lista)
        {
            var pular = new HashSet<string>(File.Exists(Pular) ? File.ReadAllLines(Pular) : new string[0]);
            var fazer = new List<Mesh>();
            var vistos = new HashSet<string>();
            foreach (var m in lista)
            {
                string d = Destino(m);
                if (vistos.Add(d) && AssetDatabase.LoadAssetAtPath<Mesh>(d) == null && !pular.Contains(d))
                    fazer.Add(m);
            }
            Debug.Log($"[Web] malhas a simplificar: {fazer.Count} (já prontas ou puladas: {lista.Count - fazer.Count})");
            var relogio = System.Diagnostics.Stopwatch.StartNew(); int feitas = 0;
            for (int i = 0; i < fazer.Count; i += Fios)
            {
                var lote = fazer.Skip(i).Take(Fios).ToList();
                var trab = new List<(Mesh m, Mesh w, UnityMeshSimplifier.MeshSimplifier s, System.Threading.Thread t, System.Exception[] erro, float q)>();
                foreach (var m in lote)
                {
                    var erro = new System.Exception[1];
                    Mesh w = null;
                    UnityMeshSimplifier.MeshSimplifier s = null;
                    float q = Qualidade(m.vertexCount);
                    try
                    {
                        w = Soldar(m);
                        s = Novo(w);
                        s.Initialize(w);
                    }
                    catch (System.Exception e)
                    {
                        if (w != null && w != m) Object.DestroyImmediate(w);
                        File.AppendAllText(Pular, Destino(m) + System.Environment.NewLine);
                        Debug.LogWarning("[Web] pulada (ler) " + m.name + " " + e.Message);
                        continue;
                    }
                    var t = new System.Threading.Thread(() => { try { s.SimplifyMesh(q); } catch (System.Exception e) { erro[0] = e; } }) { IsBackground = true };
                    t.Start(); trab.Add((m, w, s, t, erro, q));
                }
                var inicio = System.Diagnostics.Stopwatch.StartNew();
                AssetDatabase.StartAssetEditing();
                try
                {
                    foreach (var (m, w, s, t, erro, q) in trab)
                    {
                        int resta = Mathf.Max(0, LimiteSeg * 1000 - (int)inicio.ElapsedMilliseconds);
                        if (!t.Join(resta) || erro[0] != null)
                        {
                            if (t.IsAlive) { try { t.Abort(); } catch { } }
                            if (w != null && w != m) Object.DestroyImmediate(w);
                            File.AppendAllText(Pular, Destino(m) + System.Environment.NewLine);
                            Debug.LogWarning($"[Web] pulada {m.name} ({m.vertexCount} v): {(erro[0] != null ? erro[0].Message : "passou de " + LimiteSeg + " s")}");
                            continue;
                        }
                        var bruta = s.ToMesh();
                        if (w != null && w != m) Object.DestroyImmediate(w);
                        var soldada = Soldar(bruta);
                        if (soldada != bruta) Object.DestroyImmediate(bruta);
                        var nova = ReduzirIlhasSoltas(soldada, Mathf.RoundToInt(m.vertexCount * q));
                        if (nova != soldada) Object.DestroyImmediate(soldada);
                        nova.name = m.name + "_web"; nova.bounds = m.bounds;
                        AssetDatabase.CreateAsset(nova, Destino(m));
                        if (!Legivel(m))
                        {
                            using (var so = new SerializedObject(nova))
                            {
                                var pr = so.FindProperty("m_IsReadable");
                                if (pr != null) { pr.boolValue = false; so.ApplyModifiedPropertiesWithoutUndo(); }
                            }
                        }
                        feitas++;
                    }
                }
                finally { AssetDatabase.StopAssetEditing(); }
                AssetDatabase.SaveAssets();
                if ((i / Fios) % 10 == 0) Debug.Log($"[Web] simplificadas {feitas}/{fazer.Count} em {relogio.Elapsed.TotalMinutes:F1} min");
            }
            Debug.Log($"[Web] simplificação pronta: {feitas} em {relogio.Elapsed.TotalMinutes:F1} min");
        }

        static bool Legivel(Mesh m) { var p = AssetDatabase.GetAssetPath(m) + m.name; return new[] { "Vegeta", "Grama", "grama", "Capim", "capim", "Arbusto", "Tufo", "Fratura" }.Any(p.Contains); }

        static Mesh Simplificar(Mesh m, out string erro)
        {
            erro = null;
            string destino = Destino(m);
            var ja0 = AssetDatabase.LoadAssetAtPath<Mesh>(destino);
            if (ja0 != null) return ja0;
            if (File.Exists(Pular) && File.ReadAllLines(Pular).Contains(destino)) { erro = "pulada"; return null; }
            try
            {
                float q = Qualidade(m.vertexCount);
                var w = Soldar(m);
                var s = Novo(w);
                s.Initialize(w);
                s.SimplifyMesh(q);
                var bruta = s.ToMesh();
                if (w != null && w != m) Object.DestroyImmediate(w);
                var soldada = Soldar(bruta);
                if (soldada != bruta) Object.DestroyImmediate(bruta);
                var nova = ReduzirIlhasSoltas(soldada, Mathf.RoundToInt(m.vertexCount * q));
                if (nova != soldada) Object.DestroyImmediate(soldada);
                nova.name = m.name + "_web";
                nova.bounds = m.bounds;
                AssetDatabase.CreateAsset(nova, destino);
                if (!Legivel(m))
                {
                    using (var so = new SerializedObject(nova))
                    {
                        var pr = so.FindProperty("m_IsReadable");
                        if (pr != null) { pr.boolValue = false; so.ApplyModifiedPropertiesWithoutUndo(); }
                    }
                }
                return nova;
            }
            catch (System.Exception e) { erro = e.Message; return null; }
        }

        static string Limpo(string s) { foreach (var c in Path.GetInvalidFileNameChars()) s = s.Replace(c, '_'); return s.Length > 50 ? s.Substring(0, 50) : s; }

        static int ReduzirPrefabs(Dictionary<Mesh, Mesh> feitas, HashSet<Mesh> colisor)
        {
            int n = 0;
            foreach (var p in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" }).Select(AssetDatabase.GUIDToAssetPath).Where(x => x.Contains("/Resources/")))
            {
                var raiz = PrefabUtility.LoadPrefabContents(p); bool mudou = false;
                var cols = raiz.GetComponentsInChildren<MeshCollider>(true).Where(c => c.sharedMesh).ToList();
                foreach (var mf in raiz.GetComponentsInChildren<MeshFilter>(true))
                {
                    var m = mf.sharedMesh; if (m == null || EhChao(m) || JaWeb(m)) continue;
                    if (!feitas.TryGetValue(m, out var nova))
                    {
                        if (m.vertexCount <= Minimo) continue;
                        nova = Simplificar(m, out _); if (nova == null) continue; feitas[m] = nova;
                    }
                    mf.sharedMesh = nova; mudou = true;
                    foreach (var mc in cols) if (mc.sharedMesh == m) mc.sharedMesh = nova;
                }
                if (mudou) { PrefabUtility.SaveAsPrefabAsset(raiz, p); n++; }
                PrefabUtility.UnloadPrefabContents(raiz);
            }
            return n;
        }
    }
}
#endif
