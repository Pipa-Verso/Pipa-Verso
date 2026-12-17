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
    /// Redução cirúrgica de polígonos da versão Web (27/10/2026, plano do Eduardo, pilar 2). Só os "vilões": as malhas com mais de
    /// 15 mil triângulos e os alvos que ele listou (pipas, Digo, estátua, ferro forjado, varal, lanche, pedras do lago, interiores
    /// das lojas). O simplificador roda SEMPRE com bordas, costuras de UV, dobras de UV e curvatura protegidas — nada de rasgar
    /// textura nem deformar. LODGroups e LOD1 ficam como estão (a malha nova entra no lugar da antiga no mesmo renderizador).
    /// Chão onde se pisa (rua, calçada, terreno, colisão de face dupla) fica exato. Peças do avatar (AvatarProprio) não entram:
    /// os índices de vértice delas são usados para esconder o corpo debaixo da roupa.
    /// </summary>
    public static class WebCirurgia
    {
        const string Rel = "D:/Pipa Verse/Pipa-Verse/tools/web/";
        const string Pasta = "Assets/WebGerado/Cirurgia";
        const string Cena = "Assets/PipaVerse/Cenas/ReeloCity.unity";
        const int Vilao = 15000;           // triângulos
        const int Fios = 8, LimiteSeg = 300;

        /// <summary>Alvos do Eduardo: (pedaço do caminho do arquivo ou do nome da malha, triângulos no total desse modelo, por malha?).</summary>
        static readonly (string chave, int tris, bool porMalha)[] Alvos =
        {
            // 03/11/2026: digo_novo.glb saiu — a 25 mil triângulos a cabeça ficava facetada e os olhos furados (Protegidos)
            ("EstatuaDigo.glb", 20000, false),
            ("Varal_Vento.glb", 15000, false),
            ("Resenha_Lanche.glb", 3000, false),
            ("Fer_forg", 4000, true),
            ("Pedras_lago_v3", 35000, true),
            ("SM_Interior_Detalhes_ReeloBikes", 10000, true),   // 4 interiores (Bikes, Bikes Centro, Skate, Skate Centro) = 40 mil
            ("SM_Interior_Detalhes_ReeloSkate", 10000, true),
        };
        /// <summary>Pipas: de perto (Montagem e LOD0) ~800 triângulos, LOD1 ~400, LOD2 (longe, no céu) ~150.</summary>
        static int AlvoPipa(string arquivo) => arquivo.Contains("_LOD2") ? 150 : arquivo.Contains("_LOD1") ? 400 : 800;
        /// <summary>03/11/2026: nunca simplificados (nem pela regra do vilão genérico) — personagens e acessórios do jogador.</summary>
        static readonly string[] Protegidos = { "digo_novo", "Personagens/digo", "Mochila", "mochila_" };
        // 01/12/2026 (bug 8, Pracinha da Vila): + Patamar/Praca_/Pracinha/_terra/Terraco/Morro_ (com _ para não pegar PlantasPraca/ nem terracota) (chão onde se pisa que não estava na lista)
        static readonly string[] Chao ={ "MalhaViaria", "Chao", "Recortes", "Colisao", "Lago", "Calcada", "Terreno", "Rua_", "/Malhas/Quadra", "Escada", "Laje",
                                         "Patamar", "Praca_", "Pracinha", "_terra", "Terraco", "Morro_" };

        static readonly Dictionary<Mesh, int> TrisCache = new Dictionary<Mesh, int>();
        static string Caminho(Mesh m) => m != null ? AssetDatabase.GetAssetPath(m) : "";
        static int Tris(Mesh m)
        {
            if (m == null) return 0;
            if (TrisCache.TryGetValue(m, out int cached)) return cached;
            try
            {
                long t = 0;
                for (int s = 0; s < m.subMeshCount; s++) t += m.GetIndexCount(s) / 3;
                TrisCache[m] = (int)t;
                return (int)t;
            }
            catch { return 0; }
        }
        static (string chave, int tris, bool porMalha)? Alvo(Mesh m) { var p = Caminho(m) + "/" + m.name; foreach (var a in Alvos) if (p.Contains(a.chave)) return a; return null; }
        static bool EhChao(Mesh m) { var p = Caminho(m) + "/" + m.name; return Chao.Any(p.Contains); }

        static MeshSimplifier Novo() => new MeshSimplifier
        {
            SimplificationOptions = new SimplificationOptions
            {
                PreserveBorderEdges = true, PreserveUVSeamEdges = true, PreserveUVFoldoverEdges = true, PreserveSurfaceCurvature = true,
                EnableSmartLink = true, VertexLinkDistance = 0.0001, MaxIterationCount = 100, Agressiveness = 7, ManualUVComponentCount = false
            }
        };

        class Usos { public List<MeshFilter> mf = new List<MeshFilter>(); public List<SkinnedMeshRenderer> sk = new List<SkinnedMeshRenderer>(); public List<MeshCollider> mc = new List<MeshCollider>(); }

        static void Coletar(GameObject raiz, Dictionary<Mesh, Usos> u)
        {
            Usos U(Mesh m) { if (!u.TryGetValue(m, out var x)) u[m] = x = new Usos(); return x; }
            foreach (var f in raiz.GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh) U(f.sharedMesh).mf.Add(f);
            foreach (var s in raiz.GetComponentsInChildren<SkinnedMeshRenderer>(true)) if (s.sharedMesh) U(s.sharedMesh).sk.Add(s);
            foreach (var c in raiz.GetComponentsInChildren<MeshCollider>(true)) if (c.sharedMesh) U(c.sharedMesh).mc.Add(c);
        }

        /// <summary>28/11/2026 (bug1d, b18: jogador caía pelo chão na calçada da G131): só malhas que alguém DESENHA (MeshFilter/pele).
        /// Malha só de colisão (Otimizado/ColisaoO12A/J, Colisao_T14/FaceDupla) nunca é simplificada — a b18 decimou 9 delas a 25 %
        /// (Chao_grama_cidade 196.820 -> 49.202 tri) e abriu buracos no chão.</summary>
        static IEnumerable<Mesh> SoDesenho(Dictionary<Mesh, Usos> u) => u.Where(kv => kv.Value.mf.Count > 0 || kv.Value.sk.Count > 0).Select(kv => kv.Key);

        /// <summary>Qualidade (fração de triângulos) de cada malha a simplificar; malhas fora da lista ficam como estão.</summary>
        static Dictionary<Mesh, float> Planejar(IEnumerable<Mesh> malhas)
        {
            var q = new Dictionary<Mesh, float>();
            var lista = malhas.Where(m => m != null && !Caminho(m).Contains("AvatarProprio") && !Caminho(m).Contains("PipasModelos") && !Caminho(m).StartsWith("Assets/WebGerado") && !Protegidos.Any((Caminho(m) + "/" + m.name).Contains)).Distinct().ToList();
            // alvos por modelo inteiro: o total do arquivo é dividido entre as malhas na proporção dos triângulos de cada uma
            foreach (var g in lista.Where(m => Alvo(m) is var a && a.HasValue && !a.Value.porMalha).GroupBy(m => Alvo(m).Value.chave))
            {
                int total = g.Sum(Tris), alvo = Alvo(g.First()).Value.tris;
                foreach (var m in g) q[m] = Mathf.Clamp((float)alvo / Mathf.Max(1, total), 0.005f, 1f);
            }
            foreach (var m in lista)
            {
                if (q.ContainsKey(m)) continue;
                var a = Alvo(m);
                if (a.HasValue) { q[m] = Mathf.Clamp((float)a.Value.tris / Mathf.Max(1, Tris(m)), 0.005f, 1f); continue; }
                if (EhChao(m)) continue;
                int t = Tris(m);
                if (t > Vilao) q[m] = Mathf.Max((float)Vilao / t, 0.25f);   // vilão genérico: até 15 mil triângulos, nunca abaixo de 25%
            }
            return q.Where(kv => kv.Value < 0.98f).ToDictionary(kv => kv.Key, kv => kv.Value);
        }

        static string Destino(Mesh m) => $"{Pasta}/{AssetDatabase.AssetPathToGUID(Caminho(m))}_{Limpo(m.name)}_{Tris(m)}.asset";
        static string Limpo(string s) { foreach (var c in Path.GetInvalidFileNameChars()) s = s.Replace(c, '_'); return s.Length > 50 ? s.Substring(0, 50) : s; }

        /// <summary>Simplifica em lotes de 8 (threads), até 300 s cada. A que passar do limite fica com a malha original.</summary>
        static Dictionary<Mesh, Mesh> Simplificar(Dictionary<Mesh, float> plano, StringBuilder sb)
        {
            Directory.CreateDirectory(Pasta);
            var feitas = new Dictionary<Mesh, Mesh>();
            var fazer = new List<Mesh>();
            foreach (var m in plano.Keys.OrderByDescending(Tris))
            {
                var ja = AssetDatabase.LoadAssetAtPath<Mesh>(Destino(m));
                if (ja != null) feitas[m] = ja; else fazer.Add(m);
            }
            var relogio = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < fazer.Count; i += Fios)
            {
                var trab = new List<(Mesh m, MeshSimplifier s, System.Threading.Thread t, System.Exception[] e)>();
                foreach (var m in fazer.Skip(i).Take(Fios))
                {
                    var s = Novo(); var e = new System.Exception[1];
                    try { s.Initialize(m); } catch (System.Exception x) { sb.AppendLine($"não leu {m.name}: {x.Message}"); continue; }
                    float q = plano[m];
                    var t = new System.Threading.Thread(() => { try { s.SimplifyMesh(q); } catch (System.Exception x) { e[0] = x; } }) { IsBackground = true };
                    t.Start(); trab.Add((m, s, t, e));
                }
                var ini = System.Diagnostics.Stopwatch.StartNew();
                AssetDatabase.StartAssetEditing();
                try
                {
                    foreach (var (m, s, t, e) in trab)
                    {
                        if (!t.Join(Mathf.Max(0, LimiteSeg * 1000 - (int)ini.ElapsedMilliseconds)) || e[0] != null)
                        {
                            sb.AppendLine($"ficou a original {m.name} ({Tris(m)} tri): {(e[0] != null ? e[0].Message : "passou de " + LimiteSeg + " s")}");
                            continue;
                        }
                        var n = s.ToMesh(); n.name = m.name; n.bounds = m.bounds;
                        AssetDatabase.CreateAsset(n, Destino(m));
                        if (!m.isReadable) { var so = new SerializedObject(n); var pr = so.FindProperty("m_IsReadable"); if (pr != null) { pr.boolValue = false; so.ApplyModifiedPropertiesWithoutUndo(); } }
                        feitas[m] = n;
                    }
                }
                finally { AssetDatabase.StopAssetEditing(); }
                AssetDatabase.SaveAssets();
                Debug.Log($"[Web] cirurgia {Mathf.Min(i + Fios, fazer.Count)}/{fazer.Count} em {relogio.Elapsed.TotalMinutes:F1} min");
            }
            return feitas;
        }

        static void Trocar(Dictionary<Mesh, Usos> usos, Dictionary<Mesh, Mesh> feitas, bool colisorTambem)
        {
            foreach (var kv in feitas)
            {
                if (!usos.TryGetValue(kv.Key, out var u)) continue;
                foreach (var f in u.mf) f.sharedMesh = kv.Value;
                foreach (var s in u.sk) s.sharedMesh = kv.Value;
                if (colisorTambem && (!EhChao(kv.Key) || Alvo(kv.Key).HasValue)) foreach (var c in u.mc) c.sharedMesh = kv.Value;   // prédio: colisão leve junto; chão fica exato
            }
        }

        [MenuItem("Pipa Verse/Web/4 Cirurgia de polígonos")]
        /// <summary>18/11/2026: só os prefabs das pipas (PipaRealistaFonte/*.glb -> Resources/PipaRealista/*.prefab). Roda em toda
        /// build do Windows: a pipa quadrada (fina/grossa/rasgada) entrou depois da última cirurgia (10/11) e ficava sem prefab.</summary>
        public static int SoPipas()
        {
            var sb = new StringBuilder(); int n = Pipas(sb); AssetDatabase.SaveAssets();
            Debug.Log($"[Web] prefabs de pipa: {n} | " + sb.ToString().Replace('\n', ' ')); return n;
        }

        public static void Aplicar()
        {
            var sb = new StringBuilder();
            long triAntes = 0, triDepois = 0;
            // 1) cena
            var cena = EditorSceneManager.OpenScene(Cena, OpenSceneMode.Single);
            var usos = new Dictionary<Mesh, Usos>();
            foreach (var r in cena.GetRootGameObjects()) Coletar(r, usos);
            var plano = Planejar(SoDesenho(usos));
            var feitas = Simplificar(plano, sb);
            Trocar(usos, feitas, true);
            EditorSceneManager.MarkSceneDirty(cena); EditorSceneManager.SaveScene(cena);
            foreach (var kv in feitas) { if (kv.Key != null) triAntes += Tris(kv.Key); if (kv.Value != null) triDepois += Tris(kv.Value); }
            sb.Insert(0, $"cena: {feitas.Count} de {plano.Count} vilões simplificados, {triAntes / 1e6:F2} M -> {triDepois / 1e6:F2} M triângulos\n");
            // 2) prefabs de Resources
            int pref = 0;
            foreach (var p in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" }).Select(AssetDatabase.GUIDToAssetPath).Where(x => x.Contains("/Resources/") && !x.Contains("AvatarProprio") && !x.Contains("PipasModelos")))   // 28/10: pipas-modelo já vêm com LOD e pele (pipa-verse-3c)
            {
                var raiz = PrefabUtility.LoadPrefabContents(p);
                var u = new Dictionary<Mesh, Usos>(); Coletar(raiz, u);
                var pl = Planejar(SoDesenho(u));
                if (pl.Count > 0)
                {
                    var f = Simplificar(pl, sb);
                    if (f.Count > 0) { Trocar(u, f, true); PrefabUtility.SaveAsPrefabAsset(raiz, p); pref++; sb.AppendLine($"prefab {p}: {f.Count} malhas"); }
                }
                PrefabUtility.UnloadPrefabContents(raiz);
            }
            // 3) pipas (.glb carregados por Resources.Load): vira prefab com o mesmo nome, o .glb sai de Resources
            int pipas = Pipas(sb);
            AssetDatabase.SaveAssets();
            File.WriteAllText(Rel + "relatorio_cirurgia.txt", sb.ToString() + $"prefabs de Resources: {pref}; pipas: {pipas}\n");
            Debug.Log("[Web] " + sb.ToString().Split('\n')[0] + $"; prefabs {pref}; pipas {pipas}");
        }

        static int Pipas(StringBuilder sb)
        {
            // tools/web/sincronizar.py já põe os .glb das pipas em PipaRealistaFonte (fora de Resources): Resources.Load acha só o prefab
            const string Fonte = "Assets/PipaVerse/PipaRealistaFonte";
            if (!AssetDatabase.IsValidFolder(Fonte)) return 0;
            int n = 0;
            foreach (var glb in Directory.GetFiles(Fonte, "*.glb").Select(x => x.Replace('\\', '/')))
            {
                var pf = AssetDatabase.LoadAssetAtPath<GameObject>(glb); if (pf == null) continue;
                var inst = (GameObject)Object.Instantiate(pf); inst.name = pf.name;
                var u = new Dictionary<Mesh, Usos>(); Coletar(inst, u);
                int total = u.Keys.Sum(Tris), alvo = AlvoPipa(glb);
                // 03/11/2026: a malha da pipa NÃO é mais simplificada — a 800 triângulos a UV da estampa colapsava (manchas pretas).
                // Só vira prefab (o .glb saiu de Resources); o LOD1/LOD2 dos prefabs _LOD já cuida da distância.
                var f = new Dictionary<Mesh, Mesh>();
                int depois = u.Keys.Sum(m => f.TryGetValue(m, out var x) ? Tris(x) : Tris(m));
                var destinoPf = "Assets/PipaVerse/Resources/PipaRealista/" + Path.GetFileNameWithoutExtension(glb) + ".prefab";
                PrefabUtility.SaveAsPrefabAsset(inst, destinoPf);
                Object.DestroyImmediate(inst);
                sb.AppendLine($"pipa {Path.GetFileName(glb)}: {total} -> {depois} triângulos (alvo {alvo})");
                n++;
            }
            return n;
        }
    }
}
#endif
