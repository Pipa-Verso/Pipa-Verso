#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityMeshSimplifier;

namespace PipaVerse.Web
{
    /// <summary>
    /// Polígonos da cidade (28/10/2026, ordem do Eduardo: a otimização é reduzir os polígonos das malhas). Na cena da cópia:
    /// 1) malhas médias (2 mil a 15 mil triângulos) simplificadas a 60% no próprio objeto;
    /// 2) TODO objeto com malha de 500+ triângulos que ainda não tem LOD ganha um LODGroup: de perto a malha de sempre,
    ///    LOD1 com 50% dos triângulos, LOD2 com 20%, some abaixo de 0,6% da tela (o mesmo corte dos prédios de 20/10).
    /// O simplificador roda SEMPRE com bordas, costuras de UV, dobras de UV e curvatura protegidas (nada deforma, nada rasga).
    /// Chão onde se pisa e personagens (pele) ficam de fora. Mede os triângulos antes e depois em relatorio_lod.txt.
    /// </summary>
    public static class WebLod
    {
        const string Rel = "D:/Pipa Verse/Pipa-Verse/tools/web/";
        const string Pasta = "Assets/WebGerado/Lod";
        const string Cena = "Assets/PipaVerse/Cenas/ReeloCity.unity";
        const int MinLod = 500, MedioMin = 2000, MedioMax = 15000, Fios = 8, LimiteSeg = 120;
        static readonly float[] Corte = { 0.15f, 0.05f, 0.006f };   // altura relativa na tela: LOD0→LOD1, LOD1→LOD2, LOD2→some
        // 01/12/2026 (bug 8, Pracinha da Vila): + Patamar/Praca_/Pracinha/_terra/Terraco/Morro_ (com _ para não pegar PlantasPraca/ nem terracota) — Vila_Patamares_pedra (o chão dos patamares da Vila)
        // não estava na lista, foi a 60 % (Lod/…_q60) e os furos do topo cresceram de 2 m² para ~10 m²
        static readonly string[] Chao = { "MalhaViaria", "Chao", "Recortes", "Colisao_T14", "Lago", "Calcada", "Terreno", "Rua_", "/Malhas/Quadra", "Escada", "Laje",
                                          "Patamar", "Praca_", "Pracinha", "_terra", "Terraco", "Morro_" };

        static int Tris(Mesh m) { long t = 0; for (int s = 0; s < m.subMeshCount; s++) t += m.GetIndexCount(s) / 3; return (int)t; }
        static bool EhChao(Mesh m) { var p = AssetDatabase.GetAssetPath(m) + "/" + m.name; return Chao.Any(p.Contains); }
        /// <summary>01/12/2026 (bug 6): cabo elétrico/de fachada (material Cabo_*/CF_Fio*). Tubo fino não simplifica (o q20 saía com os
        /// mesmos 528 triângulos) e o LODGroup novo brigava com a FiosLod (os filhos _LOD1/_LOD2 ficavam fora dos níveis = sempre desenhados).</summary>
        static bool EhFio(Renderer r) => r.sharedMaterials.Any(m => m != null && (m.name.StartsWith("Cabo_") || m.name.StartsWith("CF_Fio")));
        static string Limpo(string s) { foreach (var c in Path.GetInvalidFileNameChars()) s = s.Replace(c, '_'); return s.Length > 40 ? s.Substring(0, 40) : s; }
        static string Destino(Mesh m, float q) => $"{Pasta}/{AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(m))}_{Limpo(m.name)}_{Tris(m)}_q{Mathf.RoundToInt(q * 100)}.asset";

        static MeshSimplifier Novo() => new MeshSimplifier
        {
            SimplificationOptions = new SimplificationOptions
            {
                PreserveBorderEdges = true, PreserveUVSeamEdges = true, PreserveUVFoldoverEdges = true, PreserveSurfaceCurvature = true,
                EnableSmartLink = true, VertexLinkDistance = 0.0001, MaxIterationCount = 100, Agressiveness = 7, ManualUVComponentCount = false
            }
        };

        /// <summary>Simplifica (malha, qualidade) em lotes de 8 threads, até 120 s cada; devolve o que ficou pronto (o resto fica original).</summary>
        static Dictionary<string, Mesh> Simplificar(List<(Mesh m, float q)> pedidos, StringBuilder sb)
        {
            Directory.CreateDirectory(Pasta);
            var prontos = new Dictionary<string, Mesh>();
            var fazer = new List<(Mesh m, float q)>();
            foreach (var p in pedidos.Distinct())
            {
                if (p.m == null) continue;
                var ja = AssetDatabase.LoadAssetAtPath<Mesh>(Destino(p.m, p.q));
                if (ja != null) prontos[Destino(p.m, p.q)] = ja; else fazer.Add(p);
            }
            var relogio = System.Diagnostics.Stopwatch.StartNew(); int puladas = 0;
            for (int i = 0; i < fazer.Count; i += Fios)
            {
                var trab = new List<(Mesh m, string dest, float q, MeshSimplifier s, System.Threading.Thread t, System.Exception[] e)>();
                foreach (var (m, q) in fazer.Skip(i).Take(Fios))
                {
                    if (m == null) continue;
                    var s = Novo(); var e = new System.Exception[1];
                    try { s.Initialize(m); } catch { puladas++; continue; }
                    var t = new System.Threading.Thread(() => { try { s.SimplifyMesh(q); } catch (System.Exception x) { e[0] = x; } }) { IsBackground = true };
                    t.Start(); trab.Add((m, Destino(m, q), q, s, t, e));
                }
                var ini = System.Diagnostics.Stopwatch.StartNew();
                AssetDatabase.StartAssetEditing();
                try
                {
                    foreach (var (m, dest, q, s, t, e) in trab)
                    {
                        if (!t.Join(Mathf.Max(0, LimiteSeg * 1000 - (int)ini.ElapsedMilliseconds)) || e[0] != null) { puladas++; continue; }
                        if (m == null) { puladas++; continue; }
                        var n = s.ToMesh(); n.name = m.name; n.bounds = m.bounds;
                        AssetDatabase.CreateAsset(n, dest);
                        if (!m.isReadable) { var so = new SerializedObject(n); var pr = so.FindProperty("m_IsReadable"); if (pr != null) { pr.boolValue = false; so.ApplyModifiedPropertiesWithoutUndo(); } }
                        prontos[dest] = n;
                    }
                }
                finally { AssetDatabase.StopAssetEditing(); }
                AssetDatabase.SaveAssets();
                if ((i / Fios) % 25 == 0) Debug.Log($"[Web] lod: malhas {Mathf.Min(i + Fios, fazer.Count)}/{fazer.Count} em {relogio.Elapsed.TotalMinutes:F1} min");
            }
            sb.AppendLine($"simplificações: {prontos.Count} prontas, {puladas} ficaram originais (tempo/erro)");
            return prontos;
        }

        [MenuItem("Pipa Verse/Web/4c LOD em toda a cidade")]
        public static void Aplicar()
        {
            var sb = new StringBuilder();
            var cena = EditorSceneManager.OpenScene(Cena, OpenSceneMode.Single);
            var rends = cena.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<MeshRenderer>(true)).ToList();
            bool NoLod(Component c) => c.GetComponentInParent<LODGroup>(true) != null;
            var alvos = new List<(MeshRenderer r, MeshFilter f)>();
            long triAntes = 0;
            foreach (var r in rends)
            {
                var f = r.GetComponent<MeshFilter>(); if (f == null || f.sharedMesh == null) continue;
                triAntes += Tris(f.sharedMesh);
                if (NoLod(r) || EhChao(f.sharedMesh) || EhFio(r) || Tris(f.sharedMesh) < MinLod) continue;
                alvos.Add((r, f));
            }
            // 1) malhas médias: 60% no próprio objeto (LOD0)
            var medias = alvos.Where(a => a.f != null && a.f.sharedMesh != null).Select(a => a.f.sharedMesh).Distinct().Where(m => Tris(m) >= MedioMin && Tris(m) <= MedioMax).Select(m => (m, 0.6f)).ToList();
            var feitasMedias = Simplificar(medias, sb);
            int trocadasMedias = 0;
            foreach (var a in alvos)
                if (a.f != null && a.f.sharedMesh != null && feitasMedias.TryGetValue(Destino(a.f.sharedMesh, 0.6f), out var n))
                {
                    // 01/12/2026 (bug 8): o MeshCollider NÃO acompanha mais a malha de 60 % — a simplificação é só do desenho; colisor
                    // decimado abria furos e virava triângulos de chão (o CharacterController atravessa face de costas)
                    a.f.sharedMesh = n; trocadasMedias++;
                }
            // 2) LOD1 (50%) e LOD2 (20%) da malha que ficou no objeto
            var pedidos = alvos.Where(a => a.f != null && a.f.sharedMesh != null).Select(a => a.f.sharedMesh).Distinct().SelectMany(m => new[] { (m, 0.5f), (m, 0.2f) }).ToList();
            var lods = Simplificar(pedidos, sb);
            int grupos = 0;
            foreach (var (r, f) in alvos)
            {
                if (r == null || f == null || f.sharedMesh == null) continue;
                var m = f.sharedMesh;
                if (!lods.TryGetValue(Destino(m, 0.5f), out var m1) || !lods.TryGetValue(Destino(m, 0.2f), out var m2) || m1 == null || m2 == null) continue;
                var go = r.gameObject;
                var flags = GameObjectUtility.GetStaticEditorFlags(go);
                Renderer Filho(string nome, Mesh malha)
                {
                    var c = new GameObject(nome); c.layer = go.layer; c.transform.SetParent(go.transform, false);
                    c.AddComponent<MeshFilter>().sharedMesh = malha;
                    var cr = c.AddComponent<MeshRenderer>();
                    cr.sharedMaterials = r.sharedMaterials; cr.shadowCastingMode = r.shadowCastingMode; cr.receiveShadows = r.receiveShadows;
                    cr.lightProbeUsage = r.lightProbeUsage; cr.reflectionProbeUsage = r.reflectionProbeUsage; cr.enabled = r.enabled;
                    GameObjectUtility.SetStaticEditorFlags(c, flags);
                    return cr;
                }
                var g = go.AddComponent<LODGroup>();
                g.SetLODs(new[]
                {
                    new LOD(Corte[0], new Renderer[] { r }),
                    new LOD(Corte[1], new[] { Filho(go.name + "_LOD1", m1) }),
                    new LOD(Corte[2], new[] { Filho(go.name + "_LOD2", m2) }),
                });
                g.RecalculateBounds();
                grupos++;
            }
            EditorSceneManager.MarkSceneDirty(cena); EditorSceneManager.SaveScene(cena);
            long triMedio = 0, triLod1 = 0, triLod2 = 0;
            foreach (var (r, f) in alvos)
            {
                if (f == null || f.sharedMesh == null) continue;
                var m = f.sharedMesh; triMedio += Tris(m);
                if (lods.TryGetValue(Destino(m, 0.5f), out var a) && a != null) triLod1 += Tris(a); else triLod1 += Tris(m);
                if (lods.TryGetValue(Destino(m, 0.2f), out var b) && b != null) triLod2 += Tris(b); else triLod2 += Tris(m);
            }
            sb.Insert(0, $"cena: {triAntes / 1e6:F2} M triângulos em {rends.Count} renderizadores; {alvos.Count} objetos sem LOD com 500+ tri; " +
                $"malhas médias a 60%: {trocadasMedias} objetos; LODGroups novos: {grupos}; desses objetos: LOD0 {triMedio / 1e6:F2} M, LOD1 {triLod1 / 1e6:F2} M, LOD2 {triLod2 / 1e6:F2} M\n");
            File.WriteAllText(Rel + "relatorio_lod.txt", sb.ToString());
            Debug.Log("[Web] " + sb.ToString().Split('\n')[0]);
        }
    }
}
#endif
