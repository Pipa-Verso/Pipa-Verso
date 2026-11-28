#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityMeshSimplifier;

namespace PipaVerse.Web
{
    /// <summary>
    /// Cidade por setores (04/11/2026, plano de otimização, etapa 3). Na cena da cópia, depois do WebLod: o cenário parado de
    /// ReeloCityBairros/ModelosCenario é dividido em células de <see cref="CELULA"/> m. Cada célula ganha uma VERSÃO DISTANTE com
    /// textura (HLOD): o LOD mais simples de cada objeto (menores que <see cref="MIN_PROXY"/> m ficam fora) juntado numa malha só e
    /// simplificado a ~<see cref="ALVO_TRIS"/> triângulos (UnityMeshSimplifier, vértices soldados, peças soltas < 1 m fora, normais interpoladas), pintado por
    /// UM atlas de textura da cidade inteira: cada material vira um ladrilho (a textura de cor × a cor do material, com borda que
    /// continua a repetição), e cada vértice guarda a UV original (que repete) e o ladrilho dele — o shader PipaVerse/SetorDistante
    /// repete a textura dentro do ladrilho e, quando o ladrilho fica menor que um pixel, usa a cor média dele (sem cintilar).
    /// 1 desenho por célula, 1 material e 1 textura para todas. Em jogo (Mundo.StreamingSetores) longe aparece só ela; perto, o
    /// detalhe. Fica de fora (sempre com detalhe): objeto com script (portas, lojas, objetos de rua…), não estático, animado,
    /// água e panorama. Colisores não mudam. Relatório: tools/web/relatorio_setores.txt.
    /// Substitui a primeira versão (cor média por vértice, sem textura e sem simplificar: 16,8 M triângulos e torres viravam
    /// blocos claros lisos — reprovada pela lei do "nada com cara de lego").
    /// </summary>
    public static partial class WebSetores
    {
        const string Rel = "D:/Pipa Verse/Pipa-Verse/tools/web/";
        public const string Pasta = "Assets/WebGerado/Setores";
        const string Cena = "Assets/PipaVerse/Cenas/ReeloCity.unity";
        public const float MIN_PROXY = 3f, GRANDE = 160f;
        /// <summary>
        /// Lado da célula (m). 06/11/2026 (agente QQ, ordem do Eduardo: "carregar 50 metros da cidade apenas no campo de visão"): 50 m na
        /// build — cada célula vira uma cena de setor própria (WebSetoresCenas), com a versão distante dela no núcleo.
        /// </summary>
        public static float CELULA = 100f;
        /// <summary>
        /// 06/11/2026 (agente QQ): ponto que decide a célula de um renderizador (null = centro da caixa dele). O WebSetoresCenas põe aqui
        /// o centro da subárvore que vai junto para a cena, para a versão distante da célula ter exatamente o que a cena dela tem.
        /// </summary>
        public static System.Func<Renderer, Vector3> CentroDe;
        public const int ALVO_TRIS = 12000, ATLAS = 4096, FIOS = 8, LIMITE_SEG = 600;
        static readonly string[] Raizes = { "ReeloCityBairros", "ModelosCenario" };
        static readonly string[] Texs = { "baseColorTexture", "_BaseMap", "_MainTex", "_BaseColorMap" };
        static readonly string[] Cores = { "baseColorFactor", "_BaseColor", "_Color" };
        static readonly string[] SoPerto = { "Fios_", "Fio_", "Ramal", "Fiacao", "Isolador", "isolador", "Bandeirola" };

        /// <summary>Uma célula durante a geração.</summary>
        public class Celula
        {
            public Vector2Int chave;
            public readonly List<Renderer> detalhe = new List<Renderer>();
            public readonly List<(Mesh m, Matrix4x4 mt, Material[] mats)> proxy = new List<(Mesh, Matrix4x4, Material[])>();
            /// <summary>v6 (WebSetoresV6.cs): objetos da versão distante com o ponto de referência e a distância de corte do original.</summary>
            public readonly List<Item> itens = new List<Item>();
            public Bounds caixa; public bool temCaixa;
            public Vector3 Centro => new Vector3((chave.x + 0.5f) * CELULA, 0f, (chave.y + 0.5f) * CELULA);
        }

        [MenuItem("Pipa Verse/Web/4d Setores (versao distante com textura)")]
        public static void Aplicar() => Gerar(true);

        /// <summary>
        /// Gera células, atlas e versões distantes. <paramref name="salvarCena"/> = false: usa a ReeloCity já aberta (se estiver) e não
        /// grava a cena (para fotos/medidas no editor); os assets gerados (atlas, malhas) ficam em <see cref="Pasta"/>.
        /// </summary>
        public static string Gerar(bool salvarCena)
        {
            var relogio = System.Diagnostics.Stopwatch.StartNew();
            var sb = new StringBuilder();
            var cena = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (salvarCena || cena.path != Cena) cena = EditorSceneManager.OpenScene(Cena, OpenSceneMode.Single);
            foreach (var velho in cena.GetRootGameObjects().Where(g => g.name == "SetoresCidade").ToList()) Object.DestroyImmediate(velho);
            if (AssetDatabase.IsValidFolder(Pasta)) AssetDatabase.DeleteAsset(Pasta);
            Directory.CreateDirectory(Pasta); AssetDatabase.Refresh();

            // 1) células: detalhe (o que troca por distância) e itens da versão distante
            var celulas = Coletar(cena, out int fora, out int foraScript, out int foraEstatico);

            // 2) atlas: um ladrilho por (textura, cor, recorte) usado nas versões distantes
            var tiles = new List<(Texture2D tex, Color cor, bool recorte)>();
            var tileDe = new Dictionary<Material, int>();
            var chaveTile = new Dictionary<(Texture2D, Color32, bool), int>();
            foreach (var c in celulas.Values) foreach (var it in c.proxy) foreach (var m in it.mats) Tile(m, tiles, tileDe, chaveTile);
            int T = tiles.Count <= 1024 ? 128 : tiles.Count <= 4096 ? 64 : 32, P = T / 16, grade = ATLAS / T;
            if (tiles.Count > grade * grade) { sb.AppendLine($"ERRO: {tiles.Count} ladrilhos não cabem no atlas"); return sb.ToString(); }
            var media = AssarAtlas(tiles, T, P, out var atlas);
            var mat = new Material(Shader.Find("PipaVerse/SetorDistante")) { name = "SetorDistante", enableInstancing = false };
            mat.SetTexture("_Atlas", atlas); mat.SetFloat("_MaxLod", Mathf.Log(P, 2)); mat.SetFloat("_AtlasTam", ATLAS);
            AssetDatabase.CreateAsset(mat, Pasta + "/SetorDistante.mat");
            Vector4 Ret(int i) => new Vector4(((i % grade) * T + P) / (float)ATLAS, ((i / grade) * T + P) / (float)ATLAS, (T - 2 * P) / (float)ATLAS, tiles[i].recorte ? 1f : 0f);

            // 3) versão distante de cada célula: juntar, simplificar (em fios), montar com o ladrilho por vértice
            var pai = new GameObject("SetoresCidade");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(pai, cena);
            var ordem = celulas.Values.OrderBy(c => c.chave.x).ThenBy(c => c.chave.y).ToList();
            long trisEntrada = 0, trisSaida = 0, detalhes = 0; int puladas = 0, maxSaida = 0;
            var porCelula = new List<string>();
            for (int i = 0; i < ordem.Count; i += FIOS)
            {
                var trab = new List<(Celula c, MeshSimplifier[] s, int[] tileSub, int tris, System.Threading.Thread t, System.Exception[] e, Dados d)>();
                foreach (var c in ordem.Skip(i).Take(FIOS))
                {
                    var s = Montar(c, tileDe, out int[] tileSub, out int tris, out var dados);
                    trisEntrada += tris;
                    if (s == null) { trab.Add((c, null, null, 0, null, null, null)); continue; }
                    var e = new System.Exception[1];
                    float q = tris <= ALVO_TRIS ? 1f : ALVO_TRIS / (float)tris;
                    if (dados != null)
                    {
                        int principal = tris - dados.trisIntactos, orc = Mathf.Max(ALVO_TRIS - dados.trisIntactos, (int)(principal * 0.15f));
                        q = principal <= orc ? 1f : orc / (float)principal;
                    }
                    var caixa = new MeshSimplifier[] { s };
                    var t = new System.Threading.Thread(() => { try { caixa[0] = Simplificar(s, q); } catch (System.Exception x) { e[0] = x; } }) { IsBackground = true };
                    t.Start(); trab.Add((c, caixa, tileSub, tris, t, e, dados));
                }
                var ini = System.Diagnostics.Stopwatch.StartNew();
                foreach (var (c, s, tileSub, tris, t, e, dd) in trab)
                {
                    Mesh malha = null;
                    if (s != null)
                    {
                        if (!t.Join(Mathf.Max(0, LIMITE_SEG * 1000 - (int)ini.ElapsedMilliseconds)) || e[0] != null) { puladas++; Debug.LogWarning($"[Web] setor {c.chave}: simplificação falhou {e[0]?.Message}"); }
                        else malha = dd != null ? FinalTransferido(s[0], dd, tileSub, Ret, media, c.chave) : Final(s[0], tileSub, Ret, media, c.chave);
                    }
                    var go = new GameObject($"Setor_{c.chave.x}_{c.chave.y}");
                    go.transform.SetParent(pai.transform, false); go.transform.position = c.Centro; go.isStatic = true;
                    int saida = 0;
                    if (malha != null)
                    {
                        AssetDatabase.CreateAsset(malha, $"{Pasta}/setor_{c.chave.x}_{c.chave.y}.asset");
                        var so = new SerializedObject(malha); var pr = so.FindProperty("m_IsReadable");
                        if (pr != null) { pr.boolValue = false; so.ApplyModifiedPropertiesWithoutUndo(); }   // sem cópia na RAM da CPU
                        go.AddComponent<MeshFilter>().sharedMesh = malha;
                        var mr = go.AddComponent<MeshRenderer>();
                        mr.sharedMaterial = mat; mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
                        mr.lightProbeUsage = LightProbeUsage.Off; mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
                        mr.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
                        mr.enabled = false;   // começa com o detalhe (SetorCidade.Awake acerta)
                        saida = (int)(malha.GetIndexCount(0) / 3);
                    }
                    var sc = go.AddComponent<PipaVerse.Mundo.SetorCidade>();
                    sc.detalhe = c.detalhe.ToArray(); sc.caixa = c.caixa; sc.bairro = Bairro(c.caixa.center); sc.chave = c.chave;
                    detalhes += c.detalhe.Count; trisSaida += saida; maxSaida = Mathf.Max(maxSaida, saida);
                    porCelula.Add($"  célula {c.chave}: {c.detalhe.Count} renderizadores, versão distante {tris} → {saida} triângulos, {sc.bairro}");
                }
                Debug.Log($"[Web] setores: {Mathf.Min(i + FIOS, ordem.Count)}/{ordem.Count} células em {relogio.Elapsed.TotalMinutes:F1} min");
            }
            AssetDatabase.SaveAssets();
            if (salvarCena) { EditorSceneManager.MarkSceneDirty(cena); EditorSceneManager.SaveScene(cena); }
            sb.AppendLine($"Setores: {celulas.Count} células de {CELULA} m; {detalhes} renderizadores de cenário trocados por distância; " +
                          $"versão distante {trisEntrada / 1000} mil → {trisSaida / 1000} mil triângulos (alvo {ALVO_TRIS}/célula, maior {maxSaida}); " +
                          $"atlas {ATLAS}² com {tiles.Count} ladrilhos de {T} px (borda {P}); {puladas} células sem versão distante (falha); {relogio.Elapsed.TotalMinutes:F1} min");
            sb.AppendLine($"fora (sempre com detalhe): {fora} — com script {foraScript}, não estático/água/panorama {foraEstatico}, maiores que {GRANDE} m {foraGrande}");
            sb.AppendLine(string.Join("\n", porCelula));
            File.WriteAllText(Rel + "relatorio_setores.txt", sb.ToString());
            Debug.Log("[Web] " + sb.ToString().Split('\n')[0]);
            return sb.ToString().Split('\n')[0] + " | " + sb.ToString().Split('\n')[1];
        }

        public static int foraGrande;

        /// <summary>Divide o cenário parado em células (usado também pelo WebSetoresCenas).</summary>
        public static Dictionary<Vector2Int, Celula> Coletar(UnityEngine.SceneManagement.Scene cena, out int fora, out int foraScript, out int foraEstatico)
        {
            fora = foraScript = foraEstatico = foraGrande = 0;
            var celulas = new Dictionary<Vector2Int, Celula>();
            var lodsVistos = new HashSet<LODGroup>();
            foreach (var raiz in cena.GetRootGameObjects().Where(g => Raizes.Contains(g.name)))
            foreach (var r in raiz.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
                if (!Parado(r, out bool porScript)) { fora++; if (porScript) foraScript++; else foraEstatico++; continue; }
                var b = r.bounds; var c = b.center;
                // maior que uma célula e meia (o chão da cidade inteira, 2 km): não pertence a célula nenhuma — fica sempre com o detalhe
                // (antes ele virava versão distante de UMA célula e o chão todo mudava de cor quando ela ficava longe)
                if (Mathf.Max(b.size.x, b.size.z) > GRANDE) { fora++; foraGrande++; continue; }
                var g = r.GetComponentInParent<LODGroup>(true);
                var chave = new Vector2Int(Mathf.FloorToInt(c.x / CELULA), Mathf.FloorToInt(c.z / CELULA));
                if (!celulas.TryGetValue(chave, out var cel)) celulas[chave] = cel = new Celula { chave = chave };
                cel.detalhe.Add(r);
                if (cel.temCaixa) cel.caixa.Encapsulate(b); else { cel.caixa = b; cel.temCaixa = true; }
                // versão distante: o LOD mais simples do grupo (uma vez por grupo) ou o próprio objeto sem LOD
                if (g != null)
                {
                    if (!lodsVistos.Add(g)) continue;
                    var lods = g.GetLODs(); if (lods.Length == 0) continue;
                    foreach (var lr in lods[lods.Length - 1].renderers) Adicionar(cel.proxy, lr);
                }
                else Adicionar(cel.proxy, r);
            }
            return celulas;
        }

        /// <summary>Cenário parado: estático, sem script no objeto nem nos 4 pais acima, fora da água e do panorama.</summary>
        public static bool Parado(Renderer r, out bool porScript)
        {
            porScript = false;
            if (!r.gameObject.isStatic) return false;
            if (r.gameObject.layer == PipaVerse.Tri.CamadaPanorama) return false;
            foreach (var m in r.sharedMaterials) if (m != null && m.shader != null && m.shader.name.Contains("Agua")) return false;
            var t = r.transform;
            for (int i = 0; i < 5 && t != null; i++, t = t.parent)
                if (t.GetComponents<MonoBehaviour>().Any(b => b != null)) { porScript = true; return false; }
            return true;
        }

        static void Adicionar(List<(Mesh, Matrix4x4, Material[])> lista, Renderer r)
        {
            if (r == null || r.bounds.size.magnitude < MIN_PROXY) return;
            // camada CorteWeb (fios, grades, miúdos): a câmera já corta a 50 m, então de longe não existe — na versão distante viravam
            // pontinhos escuros espalhados (fotos de 04/11)
            if (r.gameObject.layer == PipaVerse.DistanciaDeCorte.CamadaWeb) return;
            foreach (var n in SoPerto) if (r.name.Contains(n)) return;
            var f = r.GetComponent<MeshFilter>(); if (f == null || f.sharedMesh == null) return;
            lista.Add((f.sharedMesh, r.transform.localToWorldMatrix, r.sharedMaterials));
        }

        // ---------------- atlas ----------------

        static Texture2D TexDe(Material m, out Vector2 esc, out Vector2 desl)
        {
            esc = Vector2.one; desl = Vector2.zero;
            if (m == null) return null;
            foreach (var n in Texs)
                if (m.HasProperty(n) && m.GetTexture(n) is Texture2D t) { esc = m.GetTextureScale(n); desl = m.GetTextureOffset(n); return t; }
            return null;
        }

        static Color CorDe(Material m)
        {
            if (m == null) return Color.gray;
            foreach (var n in Cores) if (m.HasProperty(n)) return m.GetColor(n);
            return Color.white;
        }

        static bool Recorte(Material m) =>
            m != null && ((m.renderQueue >= 2450 && m.renderQueue < 3000) || m.IsKeywordEnabled("_ALPHATEST_ON") || (m.HasProperty("_AlphaClip") && m.GetFloat("_AlphaClip") > 0.5f));

        static int Tile(Material m, List<(Texture2D, Color, bool)> tiles, Dictionary<Material, int> tileDe, Dictionary<(Texture2D, Color32, bool), int> chave)
        {
            if (m == null) return -1;
            if (tileDe.TryGetValue(m, out int i)) return i;
            var t = TexDe(m, out _, out _); var c = CorDe(m); bool rc = Recorte(m);
            var k = (t, (Color32)c, rc);
            if (!chave.TryGetValue(k, out i)) { i = tiles.Count; tiles.Add((t, c, rc)); chave[k] = i; }
            tileDe[m] = i;
            return i;
        }

        /// <summary>Assa os ladrilhos no atlas (PNG importado com mipmaps). Devolve a cor média (linear) de cada ladrilho.</summary>
        static Color[] AssarAtlas(List<(Texture2D tex, Color cor, bool recorte)> tiles, int T, int P, out Texture2D atlas)
        {
            int grade = ATLAS / T;
            var px = new Color32[ATLAS * ATLAS];
            var media = new Color[tiles.Count];
            var rt = RenderTexture.GetTemporary(T, T, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var leit = new Texture2D(T, T, TextureFormat.RGBA32, false);
            var branco = Enumerable.Repeat(new Color32(255, 255, 255, 255), T * T).ToArray();
            float s = T / (float)(T - 2 * P), o = -P / (float)(T - 2 * P);
            for (int i = 0; i < tiles.Count; i++)
            {
                var (tex, cor, rc) = tiles[i];
                Color32[] tp = branco;
                if (tex != null)
                {
                    var wm = tex.wrapMode; tex.wrapMode = TextureWrapMode.Repeat;
                    Graphics.Blit(tex, rt, new Vector2(s, s), new Vector2(o, o));
                    tex.wrapMode = wm;
                    var ant = RenderTexture.active; RenderTexture.active = rt;
                    leit.ReadPixels(new Rect(0, 0, T, T), 0, 0); leit.Apply(false);
                    RenderTexture.active = ant;
                    tp = leit.GetPixels32();
                }
                double r = 0, g = 0, b = 0, a = 0; int n = 0;
                int ox = (i % grade) * T, oy = (i / grade) * T;
                for (int y = 0; y < T; y++)
                for (int x = 0; x < T; x++)
                {
                    var p = tp[y * T + x];
                    var q = new Color32((byte)(p.r * cor.r), (byte)(p.g * cor.g), (byte)(p.b * cor.b), rc ? (byte)(p.a * cor.a) : (byte)255);
                    px[(oy + y) * ATLAS + ox + x] = q;
                    if (x < P || y < P || x >= T - P || y >= T - P) continue;
                    a += q.a / 255.0;
                    if (rc && q.a < 128) continue;
                    r += q.r; g += q.g; b += q.b; n++;
                }
                var m = n > 0 ? new Color((float)(r / n / 255), (float)(g / n / 255), (float)(b / n / 255)) : cor;
                m.a = rc ? (float)(a / ((T - 2 * P) * (T - 2 * P))) : 1f;
                var lin = m.linear; lin.a = m.a; media[i] = lin;
            }
            RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(leit);
            var big = new Texture2D(ATLAS, ATLAS, TextureFormat.RGBA32, false);
            big.SetPixels32(px); big.Apply(false);
            string caminho = Pasta + "/atlas_setores.png";
            File.WriteAllBytes(caminho, big.EncodeToPNG());
            Object.DestroyImmediate(big);
            AssetDatabase.ImportAsset(caminho);
            var imp = (TextureImporter)AssetImporter.GetAtPath(caminho);
            imp.textureType = TextureImporterType.Default; imp.sRGBTexture = true; imp.mipmapEnabled = true;
            imp.alphaSource = TextureImporterAlphaSource.FromInput; imp.alphaIsTransparency = false;
            imp.wrapMode = TextureWrapMode.Clamp; imp.filterMode = FilterMode.Trilinear; imp.anisoLevel = 1;
            imp.maxTextureSize = ATLAS; imp.textureCompression = TextureImporterCompression.Compressed; imp.crunchedCompression = false;
            imp.isReadable = false; imp.streamingMipmaps = false;
            imp.SaveAndReimport();
            atlas = AssetDatabase.LoadAssetAtPath<Texture2D>(caminho);
            return media;
        }

        // ---------------- malha ----------------

        /// <summary>
        /// Opções do simplificador da versão distante (medidas em 04/11 nas células (-1,-1) e (4,2), ver relatório): com smart link as
        /// costuras das malhas .glb (cada triângulo solto) travavam o simplificador (148 mil → 91 mil); sem ele, 43 mil. Curvatura
        /// protegida não mudou o resultado e custava 10× o tempo. Costura de UV livre: a UV repete dentro do ladrilho e de longe o
        /// shader usa a cor média. Os vértices iguais são soldados antes (<see cref="SOLDAR"/>), então as peças continuam inteiras.
        /// </summary>
        public static SimplificationOptions Opcoes = new SimplificationOptions
        {
            PreserveBorderEdges = false, PreserveUVSeamEdges = false, PreserveUVFoldoverEdges = false, PreserveSurfaceCurvature = false,
            EnableSmartLink = false, VertexLinkDistance = 0.001, MaxIterationCount = 100, Agressiveness = 7, ManualUVComponentCount = true, UVComponentCount = 2
        };

        /// <summary>Teste de opções numa célula: devolve triângulos de entrada → saída e o tempo de cada variante (rodam em paralelo).</summary>
        public static string Testar(Vector2Int chave, SimplificationOptions[] variantes, string[] nomes, float[] pecas = null, bool[] soldaNormal = null)
        {
            var cena = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var cel = Coletar(cena, out _, out _, out _);
            if (!cel.TryGetValue(chave, out var c)) return "sem célula " + chave;
            var tiles = new List<(Texture2D, Color, bool)>(); var tileDe = new Dictionary<Material, int>(); var ch = new Dictionary<(Texture2D, Color32, bool), int>();
            foreach (var it in c.proxy) foreach (var m in it.mats) Tile(m, tiles, tileDe, ch);
            var sb = new StringBuilder(); var ts = new List<(string, MeshSimplifier, System.Diagnostics.Stopwatch, System.Threading.Thread, int)>();
            var guarda = Opcoes; float guardaPeca = MIN_PECA;
            for (int v = 0; v < variantes.Length; v++)
            {
                Opcoes = variantes[v]; if (pecas != null) MIN_PECA = pecas[v]; if (soldaNormal != null) SOLDA_NORMAL = soldaNormal[v];
                var s = Montar(c, tileDe, out _, out int tris, out _);
                float q = Mathf.Min(1f, ALVO_TRIS / (float)tris); var rel = System.Diagnostics.Stopwatch.StartNew();
                var t = new System.Threading.Thread(() => { s.SimplifyMesh(q); rel.Stop(); }) { IsBackground = true }; t.Start();
                ts.Add((nomes[v], s, rel, t, tris));
            }
            Opcoes = guarda; MIN_PECA = guardaPeca; SOLDA_NORMAL = true;
            foreach (var (n, s, rel, t, tris) in ts)
            {
                bool ok = t.Join(600000);
                int saida = 0; for (int k = 0; k < s.SubMeshCount; k++) saida += s.GetSubMeshTriangles(k).Length / 3;
                sb.AppendLine($"{chave} {n}: {tris} → {(ok ? saida.ToString() : "não terminou")} tri em {rel.Elapsed.TotalSeconds:F0} s; {c.proxy.Count} objetos");
            }
            return sb.ToString();
        }

        /// <summary>Simplifica para a fração <paramref name="q"/>; se parar acima de 1,5× o alvo, faz mais uma rodada sobre o resultado (as bordas são recalculadas).</summary>
        static MeshSimplifier Simplificar(MeshSimplifier s, float q)
        {
            if (q >= 1f) return s;
            int alvo = 0; for (int k = 0; k < s.SubMeshCount; k++) alvo += s.GetSubMeshTriangles(k).Length / 3;
            alvo = Mathf.RoundToInt(alvo * q);
            s.SimplifyMesh(q);
            for (int volta = 0; volta < 2; volta++)
            {
                int agora = 0; for (int k = 0; k < s.SubMeshCount; k++) agora += s.GetSubMeshTriangles(k).Length / 3;
                if (agora <= alvo * 1.5f) break;
                var n = new MeshSimplifier { SimplificationOptions = s.SimplificationOptions };
                n.Vertices = s.Vertices; if (s.Normals != null && s.Normals.Length > 0) n.Normals = s.Normals; var uvs = s.GetUVs2D(0); if (uvs != null && uvs.Length > 0) n.SetUVs(0, uvs);
                n.AddSubMeshTriangles(s.GetAllSubMeshTriangles());
                n.SimplifyMesh(alvo / (float)agora);
                s = n;
            }
            return s;
        }

        /// <summary>Junta os itens da célula (posições relativas ao centro, UV que repete com o _ST do material) num simplificador, uma submalha por ladrilho.</summary>
        static MeshSimplifier Montar(Celula c, Dictionary<Material, int> tileDe, out int[] tileSub, out int tris, out Dados dados)
        {
            tileSub = null; tris = 0; dados = null;
            var pos = new List<Vector3>(); var nor = new List<Vector3>(); var uv = new List<Vector2>();
            var subs = new Dictionary<int, List<int>>();
            var vb = new List<Vector3>(); var nb = new List<Vector3>(); var ub = new List<Vector2>(); var ib = new List<int>();
            var centro = c.Centro;
            var solda = new Dictionary<(int, int, int, int, int, int, int, int, int), int>();
            var ipos = new List<Vector3>(); var inor = new List<Vector3>(); var iuv = new List<Vector2>(); var isubs = new Dictionary<int, List<int>>();
            var mPos = pos; var mNor = nor; var mUv = uv; var mSubs = subs;
            foreach (var (m, mt, mats) in c.proxy)
            {
                if (m == null) continue;
                long itTris = 0; for (int s = 0; s < m.subMeshCount; s++) itTris += m.GetIndexCount(s) / 3;
                // objeto leve (já no LOD mais simples) entra inteiro, sem simplificar: painéis planos soltos (muros, murais,
                // fachadas) sumiam no simplificador por terem erro zero; o orçamento fica para os pesados
                bool intacto = TOPOLOGIA && itTris <= INTACTO;
                pos = intacto ? ipos : mPos; nor = intacto ? inor : mNor; uv = intacto ? iuv : mUv; subs = intacto ? isubs : mSubs;
                vb.Clear(); nb.Clear(); ub.Clear(); m.GetVertices(vb); m.GetNormals(nb); m.GetUVs(0, ub);
                var nm = mt.inverse.transpose; bool espelho = mt.determinant < 0f;
                for (int s = 0; s < m.subMeshCount; s++)
                {
                    if (m.GetTopology(s) != MeshTopology.Triangles) continue;
                    var mat = mats.Length == 0 ? null : s < mats.Length ? mats[s] : mats[mats.Length - 1];
                    if (mat == null || !tileDe.TryGetValue(mat, out int tile)) continue;
                    TexDe(mat, out var esc, out var desl);
                    ib.Clear(); m.GetTriangles(ib, s);
                    if (!subs.TryGetValue(tile, out var lista)) subs[tile] = lista = new List<int>();
                    var mapa = new Dictionary<int, int>();
                    for (int k = 0; k < ib.Count; k += 3)
                        for (int j = 0; j < 3; j++)
                        {
                            int vi = ib[k + (espelho ? 2 - j : j)];
                            if (!mapa.TryGetValue(vi, out int ni))
                            {
                                var pv = mt.MultiplyPoint3x4(vb[vi]) - centro;
                                var nv = vi < nb.Count ? nm.MultiplyVector(nb[vi]).normalized : Vector3.up;
                                var uvv = vi < ub.Count ? Vector2.Scale(ub[vi], esc) + desl : new Vector2(0.5f, 0.5f);
                                // solda: o mesmo ponto com a mesma UV e normal parecida (no mesmo ladrilho) vira um vértice só — as malhas
                                // .glb vêm com cada triângulo solto (normais duras) e assim o simplificador não conseguia juntar nada
                                var chave = (tile, Mathf.RoundToInt(pv.x * 500f), Mathf.RoundToInt(pv.y * 500f), Mathf.RoundToInt(pv.z * 500f),
                                    Mathf.RoundToInt(uvv.x * 1000f), Mathf.RoundToInt(uvv.y * 1000f), SOLDA_NORMAL ? Mathf.RoundToInt(nv.x * 8f) : 0, SOLDA_NORMAL ? Mathf.RoundToInt(nv.y * 8f) : 0, SOLDA_NORMAL ? Mathf.RoundToInt(nv.z * 8f) : 0);
                                if (intacto || !SOLDAR || !solda.TryGetValue(chave, out ni))
                                {
                                    ni = pos.Count; pos.Add(pv); nor.Add(nv); uv.Add(uvv);
                                    if (SOLDAR && !intacto) solda[chave] = ni;
                                }
                                mapa[vi] = ni;
                            }
                            lista.Add(ni);
                        }
                }
            }
            pos = mPos; nor = mNor; uv = mUv; subs = mSubs;
            if (MIN_PECA > 0f) { TirarPecas(pos, subs); TirarPecas(ipos, isubs); }
            if (subs.Count == 0 && isubs.Count == 0) return null;
            var ordem = subs.Keys.OrderBy(k => k).ToArray();
            tileSub = ordem;
            int trisIntactos = isubs.Values.Sum(l => l.Count) / 3;
            tris = subs.Values.Sum(l => l.Count) / 3 + trisIntactos;
            var orig = ordem.Select(k => subs[k].ToArray()).ToArray();
            if (TOPOLOGIA)
            {
                var sm = SoldarTopologia(pos, uv, orig, out dados);
                dados.ipos = ipos; dados.inor = inor; dados.iuv = iuv; dados.isubs = isubs; dados.trisIntactos = trisIntactos;
                return sm;
            }
            var sim = new MeshSimplifier { SimplificationOptions = Opcoes };
            sim.Vertices = pos.ToArray(); sim.Normals = nor.ToArray(); sim.SetUVs(0, uv);
            sim.AddSubMeshTriangles(orig);
            return sim;
        }

        /// <summary>Peças soltas (componentes ligados, soldando vértices a 1 cm) menores que este tamanho (m) não entram na versão distante.</summary>
        public static float MIN_PECA = 1f;
        /// <summary>Soldar vértices iguais (posição 2 mm, UV, normal ~7°) antes de simplificar.</summary>
        public static bool SOLDAR = true;
        /// <summary>A solda também exige normal parecida (false = junta quinas com a mesma UV; a normal fica a média).</summary>
        public static bool SOLDA_NORMAL = true;

        /// <summary>Tira das submalhas os triângulos das peças soltas com diagonal menor que <see cref="MIN_PECA"/> (somem de longe de qualquer jeito).</summary>
        static void TirarPecas(List<Vector3> pos, Dictionary<int, List<int>> subs)
        {
            int nv = pos.Count; var pai = new int[nv]; for (int i = 0; i < nv; i++) pai[i] = i;
            int Achar(int x) { while (pai[x] != x) { pai[x] = pai[pai[x]]; x = pai[x]; } return x; }
            void Unir(int a, int b) { a = Achar(a); b = Achar(b); if (a != b) pai[a] = b; }
            var porPos = new Dictionary<Vector3Int, int>(nv);
            for (int i = 0; i < nv; i++)
            {
                var p = pos[i]; var k = new Vector3Int(Mathf.RoundToInt(p.x * 100f), Mathf.RoundToInt(p.y * 100f), Mathf.RoundToInt(p.z * 100f));
                if (porPos.TryGetValue(k, out int j)) Unir(i, j); else porPos[k] = i;
            }
            foreach (var l in subs.Values) for (int t = 0; t + 2 < l.Count; t += 3) { Unir(l[t], l[t + 1]); Unir(l[t], l[t + 2]); }
            var mn = new Vector3[nv]; var mx = new Vector3[nv]; var tem = new bool[nv];
            for (int i = 0; i < nv; i++)
            {
                int r = Achar(i);
                if (!tem[r]) { mn[r] = mx[r] = pos[i]; tem[r] = true; } else { mn[r] = Vector3.Min(mn[r], pos[i]); mx[r] = Vector3.Max(mx[r], pos[i]); }
            }
            float lim2 = MIN_PECA * MIN_PECA;
            foreach (var k in subs.Keys.ToList())
            {
                var l = subs[k]; var nova = new List<int>(l.Count);
                for (int t = 0; t + 2 < l.Count; t += 3) { int r = Achar(l[t]); if ((mx[r] - mn[r]).sqrMagnitude >= lim2) { nova.Add(l[t]); nova.Add(l[t + 1]); nova.Add(l[t + 2]); } }
                if (nova.Count == 0) subs.Remove(k); else subs[k] = nova;
            }
        }

        /// <summary>Malha final: cada submalha (ladrilho) vira vértices com o retângulo do ladrilho (UV1) e a cor média (cor do vértice).</summary>
        static Mesh Final(MeshSimplifier s, int[] tileSub, System.Func<int, Vector4> ret, Color[] media, Vector2Int chave)
        {
            var v = s.Vertices; var n = s.Normals; var u = s.GetUVs2D(0);
            var pos = new List<Vector3>(); var nor = new List<Vector3>(); var uv0 = new List<Vector2>(); var uv1 = new List<Vector4>(); var cor = new List<Color>();
            var idx = new List<int>();
            for (int k = 0; k < s.SubMeshCount && k < tileSub.Length; k++)
            {
                var tri = s.GetSubMeshTriangles(k); if (tri == null || tri.Length == 0) continue;
                var r = ret(tileSub[k]); var c = media[tileSub[k]];
                var mapa = new Dictionary<int, int>();
                foreach (int i in tri)
                {
                    if (!mapa.TryGetValue(i, out int ni))
                    {
                        ni = pos.Count; mapa[i] = ni;
                        pos.Add(v[i]); nor.Add(n != null && i < n.Length ? n[i].normalized : Vector3.up);
                        uv0.Add(u != null && i < u.Length ? u[i] : Vector2.zero); uv1.Add(r); cor.Add(c);
                    }
                    idx.Add(ni);
                }
            }
            if (idx.Count == 0) return null;
            var malha = new Mesh { name = $"setor_{chave.x}_{chave.y}", indexFormat = pos.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            malha.SetVertices(pos); malha.SetNormals(nor); malha.SetUVs(0, uv0); malha.SetUVs(1, uv1); malha.SetColors(cor);
            malha.SetTriangles(idx, 0); malha.RecalculateBounds();
            return malha;
        }

        /// <summary>Bairro (caixas de PovoarCidade) do ponto, para o relatório.</summary>
        public static string Bairro(Vector3 p)
        {
            (string n, Vector3 c, Vector2 h)[] b = { ("Vila", new Vector3(0, 0, -50), new Vector2(150, 180)), ("LajeNova", new Vector3(-10, 0, 323), new Vector2(165, 125)),
                ("Arena", new Vector3(371, 0, 49), new Vector2(168, 150)), ("Centro", new Vector3(371, 0, 371.5f), new Vector2(160, 157)),
                ("Parque", new Vector3(778, 0, 354), new Vector2(190, 142)), ("Praca", new Vector3(771, 0, 40), new Vector2(184, 124)) };
            foreach (var x in b) if (Mathf.Abs(p.x - x.c.x) <= x.h.x && Mathf.Abs(p.z - x.c.z) <= x.h.y) return x.n;
            return "entre bairros";
        }
    }
}
#endif
