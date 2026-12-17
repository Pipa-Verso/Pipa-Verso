#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace PipaVerse.Web
{
    /// <summary>
    /// Versão distante v6 (agente C2, 04/11/2026 à noite). A v5 (atlas + simplificador) foi reprovada do alto ("cara de lego": prédios
    /// do Centro lisos e claros, assentos do estádio sumidos, piso da praça claro, coberturas com outra cor, pontinhos ao longe) e as
    /// malhas dela somavam 1,4 GB em disco. Causas medidas e o que muda:
    /// <list type="bullet">
    /// <item>Os objetos pesados (LOD mais simples com mais de <see cref="INTACTO"/> triângulos: os prédios .glb do Centro, o estádio)
    /// eram simplificados e perdiam forma e textura. Agora NÃO entram na versão distante nem nas células: ficam sempre com o
    /// detalhe original e o LODGroup deles (o mesmo visual de sempre; nada é duplicado na memória).</item>
    /// <item>Os leves entram INTEIROS (sem simplificar), com a solda só de vértices idênticos.</item>
    /// <item>O material Triplanar (chão, calçadas, muros) usa <c>_MapaCor</c>/<c>_Cor</c> e projeção pelo mundo: a v5 lia
    /// <c>_BaseMap</c>/<c>_BaseColor</c>, não achava e pintava de BRANCO (piso da praça claro). Agora o ladrilho usa a textura certa
    /// e a UV é refeita pela posição no mundo, como o shader original.</item>
    /// <item>Cada ladrilho tem o tamanho que a textura precisa a 110 m (16 a 512 px, pela densidade metros-por-UV de cada uso);
    /// fachadas inteiras de .glb não ficam mais borradas em 112 px.</item>
    /// <item>Calibração: cada ladrilho é desenhado num quadrado com o material ORIGINAL e com o SetorDistante (câmera própria, fora
    /// do Play, sem névoa) em 5 orientações; a razão das cores médias corrige o ladrilho (metálico, oclusão, desgaste, brilho do Lit).</item>
    /// <item>Corte por objeto no shader (UV2): cada objeto some na mesma distância do original (LODGroup ou CortePorTamanho); a v5
    /// desenhava tudo até o horizonte (pontinhos) e tirava objetos &lt; 3 m e peças &lt; 1 m que o original ainda mostra a 110 m.</item>
    /// <item>Malha compacta: 48 B por vértice (normal, UV1 e UV2 em meia precisão), sem cópia na CPU.</item>
    /// </list>
    /// </summary>
    public static partial class WebSetores
    {
        /// <summary>Objeto (LOD mais simples) pesado: fica fora das células, sempre com o detalhe original.</summary>
        public static int PESADO = INTACTO;
        /// <summary>Tamanho mínimo (m, diagonal) para entrar na versão distante: abaixo disso o original corta antes de 110 m mesmo com lodBias 2.</summary>
        public const float MIN_V6 = 0.35f;
        /// <summary>Distância e resolução de referência para o tamanho dos ladrilhos: 1 px da tela a 110 m em 1080p (FOV 60).</summary>
        const float REF_DIST = 110f, REF_PX = 1080f;
        const float CORTE_PADRAO = 0.006f;   // CortePorTamanho (máquina normal) e WebLod

        /// <summary>Um objeto da versão distante.</summary>
        public struct Item { public Mesh m; public Matrix4x4 mt; public Material[] mats; public Vector3 refW; public float dCorte; }

        [StructLayout(LayoutKind.Sequential)]
        struct V6
        {
            public Vector3 p; public ushort nx, ny, nz, nw; public ushort c0, c1, c2, c3; public Vector2 uv; public ushort r0, r1, r2, r3; public ushort o0, o1, o2, o3;
        }

        static readonly VertexAttributeDescriptor[] Layout6 =
        {
            new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
            new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.Float16, 4),
            new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.Float16, 4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.Float16, 4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord2, VertexAttributeFormat.Float16, 4),
        };

        /// <summary>Ladrilho v6: a cor que o material desenha (textura × cor), e como.</summary>
        class Tile6
        {
            public Texture2D tex; public Color cor; public bool recorte, duas, triplanar; public float corte = 0.5f;
            public float metros = 3f, troca; public Vector2 desloc; public Material exemplo;
            public float precisaPx = 16f; public int T, x, y; public Color calib = Color.white; public Color media = Color.gray;
            /// <summary>Rugosidade percebida do material (agente X 05/11): o reflexo do céu do Lit que a v6 não tinha (de longe as casas
            /// ficavam mais escuras e menos azuladas que o original: medido azul 41 × 57 a 120 m).</summary>
            public float rug = 0.5f;
        }

        [MenuItem("Pipa Verse/Web/4d Setores v6 (versao distante fiel)")]
        public static void AplicarV6() => GerarV6(true);

        public static string GerarV6(bool salvarCena)
        {
            var relogio = System.Diagnostics.Stopwatch.StartNew();
            var sb = new StringBuilder();
            var cena = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (salvarCena || cena.path != Cena) cena = EditorSceneManager.OpenScene(Cena, OpenSceneMode.Single);
            foreach (var velho in cena.GetRootGameObjects().Where(g => g.name == "SetoresCidade").ToList()) Object.DestroyImmediate(velho);
            if (AssetDatabase.IsValidFolder(Pasta)) AssetDatabase.DeleteAsset(Pasta);
            Directory.CreateDirectory(Pasta); AssetDatabase.Refresh();

            var celulas = Coletar6(cena, out var cont);
            // 1) ladrilhos e a densidade que cada um precisa
            var tiles = new List<Tile6>(); var tileDe = new Dictionary<Material, int>(); var chave = new Dictionary<string, int>();
            float pe = REF_DIST * 2f * Mathf.Tan(30f * Mathf.Deg2Rad) / REF_PX;   // metros por pixel a 110 m
            foreach (var c in celulas.Values) foreach (var it in c.itens) Densidade(it, tiles, tileDe, chave, pe);
            // 2) empacotar (potências de 2, alinhadas: o mip do ladrilho inteiro é 1 texel)
            int reducoes = Empacotar(tiles);
            if (reducoes < 0) return "ERRO: ladrilhos não cabem no atlas";
            var px = new Color32[ATLAS * ATLAS];
            AssarAtlas6(tiles, px);
            var atlas = SalvarAtlas(px);
            var shader = Shader.Find("PipaVerse/SetorDistante");
            var matFrente = new Material(shader) { name = "SetorDistante", enableInstancing = false };
            matFrente.SetTexture("_Atlas", atlas); matFrente.SetFloat("_MaxLod", 3f); matFrente.SetFloat("_AtlasTam", ATLAS); matFrente.SetFloat("_Cull", (float)CullMode.Back);
            AssetDatabase.CreateAsset(matFrente, Pasta + "/SetorDistante.mat");
            var matDuas = new Material(matFrente) { name = "SetorDistante_duas_faces" }; matDuas.SetFloat("_Cull", (float)CullMode.Off);
            AssetDatabase.CreateAsset(matDuas, Pasta + "/SetorDistante_duas_faces.mat");
            // 3) calibrar contra o material original e assar de novo
            string calib = Calibrar(tiles, matFrente);
            AssarAtlas6(tiles, px);
            atlas = SalvarAtlas(px);
            matFrente.SetTexture("_Atlas", atlas); matDuas.SetTexture("_Atlas", atlas);
            File.WriteAllLines(Rel + "prints/setores/v6_ladrilhos.txt", tiles.Select((t, i) => $"{i}	{t.exemplo?.name}	{t.exemplo?.shader.name}	tex={t.tex?.name}	T={t.T}	x={t.x}	y={t.y}	precisa={t.precisaPx:F0}	calib={t.calib.r:F2},{t.calib.g:F2},{t.calib.b:F2}	cor={t.cor}	duas={t.duas}"));

            // 4) malha de cada célula
            var pai = new GameObject("SetoresCidade");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(pai, cena);
            var tris = new List<int>(); long vtx = 0, bytes = 0, detalhes = 0; var porCelula = new List<string>();
            foreach (var c in celulas.Values.OrderBy(c => c.chave.x).ThenBy(c => c.chave.y))
            {
                var malha = Malha6(c, tiles, tileDe);
                var go = new GameObject($"Setor_{c.chave.x}_{c.chave.y}");
                go.transform.SetParent(pai.transform, false); go.transform.position = c.Centro; go.isStatic = true;
                int t = 0;
                if (malha != null)
                {
                    AssetDatabase.CreateAsset(malha, $"{Pasta}/setor_{c.chave.x}_{c.chave.y}.asset");
                    var so = new SerializedObject(malha); var pr = so.FindProperty("m_IsReadable");
                    if (pr != null) { pr.boolValue = false; so.ApplyModifiedPropertiesWithoutUndo(); }
                    go.AddComponent<MeshFilter>().sharedMesh = malha;
                    var mr = go.AddComponent<MeshRenderer>();
                    mr.sharedMaterials = malha.subMeshCount > 1 ? new[] { matFrente, matDuas } : new[] { matFrente };
                    mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
                    mr.lightProbeUsage = LightProbeUsage.Off; mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
                    mr.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
                    mr.enabled = false;
                    for (int s = 0; s < malha.subMeshCount; s++) t += (int)(malha.GetIndexCount(s) / 3);
                    vtx += malha.vertexCount; bytes += malha.vertexCount * 52L + t * 3L * (malha.indexFormat == IndexFormat.UInt32 ? 4 : 2);
                }
                tris.Add(t);
                var sc = go.AddComponent<PipaVerse.Mundo.SetorCidade>();
                sc.detalhe = c.detalhe.ToArray(); sc.caixa = c.caixa; sc.bairro = Bairro(c.caixa.center); sc.chave = c.chave;
                detalhes += c.detalhe.Count;
                porCelula.Add($"  célula {c.chave}: {c.detalhe.Count} renderizadores, {c.itens.Count} objetos na versão distante, {t} triângulos, {sc.bairro}");
            }
            AssetDatabase.SaveAssets();
            if (salvarCena) { EditorSceneManager.MarkSceneDirty(cena); EditorSceneManager.SaveScene(cena); }
            tris.Sort();
            int Pct(float q) => tris.Count == 0 ? 0 : tris[Mathf.Clamp(Mathf.FloorToInt(q * tris.Count), 0, tris.Count - 1)];
            int ate15 = tris.Count(x => x <= 15000);
            var porT = tiles.GroupBy(x => x.T).OrderBy(g => g.Key).Select(g => $"{g.Key}px×{g.Count()}");
            sb.AppendLine($"Setores v6: {celulas.Count} células; {detalhes} renderizadores trocados por distância; versão distante {tris.Sum() / 1000} mil triângulos " +
                          $"(por célula mediana {Pct(0.5f)}, p90 {Pct(0.9f)}, máx {Pct(0.999f)}; {ate15}/{tris.Count} até 15 mil); {vtx / 1000} mil vértices, malhas ≈ {bytes / 1048576} MB (só GPU); " +
                          $"atlas {ATLAS}² {tiles.Count} ladrilhos ({string.Join(", ", porT)}; reduções {reducoes}); {relogio.Elapsed.TotalMinutes:F1} min");
            sb.AppendLine($"fora das células (sempre com o detalhe original): {cont.fora} — com script {cont.script}, não estático/água/panorama {cont.estatico}, maiores que {GRANDE} m {cont.grande}, " +
                          $"PESADOS (LOD mais simples > {PESADO} tri) {cont.pesados} renderizadores / {cont.trisPesados / 1000} mil tri no LOD mais simples");
            sb.AppendLine("calibração: " + calib);
            sb.AppendLine(string.Join("\n", porCelula));
            File.WriteAllText(Rel + "relatorio_setores.txt", sb.ToString());
            Debug.Log("[Web] " + sb.ToString().Split('\n')[0]);
            return sb.ToString().Split('\n')[0] + " | " + sb.ToString().Split('\n')[1] + " | " + sb.ToString().Split('\n')[2];
        }

        public class Contagem { public int fora, script, estatico, grande, pesados; public long trisPesados; }

        static long TrisDe(Mesh m) { long t = 0; for (int s = 0; s < m.subMeshCount; s++) t += m.GetIndexCount(s) / 3; return t; }

        /// <summary>Células v6: pesados e o que tem script ficam fora; cada objeto leve leva o ponto de referência e a distância de corte do original.</summary>
        public static Dictionary<Vector2Int, Celula> Coletar6(UnityEngine.SceneManagement.Scene cena, out Contagem n)
        {
            n = new Contagem();
            var celulas = new Dictionary<Vector2Int, Celula>();
            var pesadoDe = new Dictionary<LODGroup, bool>(); var lodsVistos = new HashSet<LODGroup>();
            foreach (var raiz in cena.GetRootGameObjects().Where(g => Raizes.Contains(g.name)))
            foreach (var r in raiz.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
                if (!Parado(r, out bool porScript)) { n.fora++; if (porScript) n.script++; else n.estatico++; continue; }
                var b = r.bounds;
                if (Mathf.Max(b.size.x, b.size.z) > GRANDE) { n.fora++; n.grande++; continue; }
                var g = r.GetComponentInParent<LODGroup>(true);
                bool pesado;
                if (g != null)
                {
                    if (!pesadoDe.TryGetValue(g, out pesado))
                    {
                        var l = g.GetLODs(); long t = 0;
                        if (l.Length > 0) foreach (var lr in l[l.Length - 1].renderers) { var f = lr != null ? lr.GetComponent<MeshFilter>() : null; if (f != null && f.sharedMesh != null) t += TrisDe(f.sharedMesh); }
                        pesado = t > PESADO; pesadoDe[g] = pesado;
                        if (pesado) n.trisPesados += t;
                    }
                }
                else
                {
                    var f = r.GetComponent<MeshFilter>(); long t = f != null && f.sharedMesh != null ? TrisDe(f.sharedMesh) : 0;
                    pesado = t > PESADO; if (pesado) n.trisPesados += t;
                }
                if (pesado) { n.fora++; n.pesados++; continue; }
                var c = b.center;
                var chave = new Vector2Int(Mathf.FloorToInt(c.x / CELULA), Mathf.FloorToInt(c.z / CELULA));
                if (!celulas.TryGetValue(chave, out var cel)) celulas[chave] = cel = new Celula { chave = chave };
                cel.detalhe.Add(r);
                if (cel.temCaixa) cel.caixa.Encapsulate(b); else { cel.caixa = b; cel.temCaixa = true; }
                if (g != null)
                {
                    if (!lodsVistos.Add(g)) continue;
                    var lods = g.GetLODs(); if (lods.Length == 0) continue;
                    var s = g.transform.lossyScale;
                    float tam = g.size * Mathf.Max(Mathf.Abs(s.x), Mathf.Max(Mathf.Abs(s.y), Mathf.Abs(s.z)));
                    float h = Mathf.Max(1e-4f, lods[lods.Length - 1].screenRelativeTransitionHeight);
                    var refW = g.transform.TransformPoint(g.localReferencePoint);
                    foreach (var lr in lods[lods.Length - 1].renderers) Adicionar6(cel, lr, refW, tam / (2f * h));
                }
                else
                {
                    // sem LODGroup: o CortePorTamanho dá um de 1 nível (RecalculateBounds: tamanho = maior lado, referência = centro)
                    float tam = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
                    Adicionar6(cel, r, b.center, tam / (2f * CORTE_PADRAO));
                }
            }
            return celulas;
        }

        static void Adicionar6(Celula cel, Renderer r, Vector3 refW, float dCorte)
        {
            if (r == null || r.bounds.size.magnitude < MIN_V6) return;
            if (r.gameObject.layer == PipaVerse.DistanciaDeCorte.CamadaWeb) return;
            foreach (var n in SoPerto) if (r.name.Contains(n)) return;
            var f = r.GetComponent<MeshFilter>(); if (f == null || f.sharedMesh == null) return;
            // nunca visível além de 110 m mesmo com lodBias 2 (FOV 60): fica só no detalhe
            if (dCorte * 2f / Mathf.Tan(30f * Mathf.Deg2Rad) < REF_DIST) return;
            cel.itens.Add(new Item { m = f.sharedMesh, mt = r.transform.localToWorldMatrix, mats = r.sharedMaterials, refW = refW, dCorte = dCorte });
        }

        // ---------------- ladrilhos ----------------

        static readonly string[] Texs6 = { "baseColorTexture", "_BaseMap", "_MainTex", "_BaseColorMap", "_MapaCor" };
        static readonly string[] Cores6 = { "baseColorFactor", "_BaseColor", "_Color", "_Cor" };

        static Texture2D TexDe6(Material m, out Vector2 esc, out Vector2 desl)
        {
            esc = Vector2.one; desl = Vector2.zero;
            if (m == null) return null;
            foreach (var n in Texs6)
                if (m.HasProperty(n) && m.GetTexture(n) is Texture2D t) { esc = m.GetTextureScale(n); desl = m.GetTextureOffset(n); return t; }
            return null;
        }

        static Color CorDe6(Material m)
        {
            if (m == null) return Color.gray;
            foreach (var n in Cores6) if (m.HasProperty(n)) return m.GetColor(n);
            return Color.white;
        }

        static bool DuasFaces(Material m)
        {
            if (m.shader.name.Contains("Triplanar")) return true;
            foreach (var n in new[] { "_Cull", "_CullMode", "_CullModeForward" }) if (m.HasProperty(n) && m.GetFloat(n) < 0.5f) return true;
            return m.IsKeywordEnabled("_DOUBLESIDED_ON");
        }

        static float CorteAlfa(Material m)
        {
            foreach (var n in new[] { "_Cutoff", "alphaCutoff", "_AlphaCutoff" }) if (m.HasProperty(n)) return m.GetFloat(n);
            return 0.5f;
        }

        static int TileDe(Material m, List<Tile6> tiles, Dictionary<Material, int> tileDe, Dictionary<string, int> chave)
        {
            if (m == null) return -1;
            if (tileDe.TryGetValue(m, out int i)) return i;
            var t = TexDe6(m, out _, out _); var c = CorDe6(m); bool rc = Recorte(m), tri = m.shader.name.Contains("Triplanar");
            float met = m.HasProperty("metallicFactor") ? m.GetFloat("metallicFactor") : m.HasProperty("_Metallic") ? m.GetFloat("_Metallic") : 0f;
            float lis = m.HasProperty("roughnessFactor") ? 1f - m.GetFloat("roughnessFactor") : m.HasProperty("_Smoothness") ? m.GetFloat("_Smoothness") : m.HasProperty("_Rugosidade") ? 1f - m.GetFloat("_Rugosidade") : 0.5f;
            float desg = m.HasProperty("_Desgaste") ? m.GetFloat("_Desgaste") : 0f;
            string k = $"{m.shader.name}|{(t != null ? t.GetInstanceID() : 0)}|{(Color32)c}|{rc}|{Mathf.RoundToInt(met * 20)}|{Mathf.RoundToInt(lis * 20)}|{Mathf.RoundToInt(desg * 20)}|{DuasFaces(m)}";
            if (!chave.TryGetValue(k, out i))
            {
                i = tiles.Count;
                var tl = new Tile6 { tex = t, cor = c, recorte = rc, duas = DuasFaces(m), triplanar = tri, corte = CorteAlfa(m), exemplo = m, rug = Mathf.Clamp01(1f - lis) };
                if (tri)
                {
                    tl.metros = m.HasProperty("_Metros") ? Mathf.Max(0.01f, m.GetFloat("_Metros")) : 3f;
                    tl.troca = m.HasProperty("_TrocaPiso") ? m.GetFloat("_TrocaPiso") : 0f;
                    tl.desloc = m.HasProperty("_DeslocaPiso") ? (Vector2)m.GetVector("_DeslocaPiso") : Vector2.zero;
                }
                tiles.Add(tl); chave[k] = i;
            }
            tileDe[m] = i;
            return i;
        }

        /// <summary>Quantos px o ladrilho precisa para não borrar a 110 m: metros por repetição da UV ÷ metros por pixel (média por área de cada uso; vale o maior uso).</summary>
        static void Densidade(Item it, List<Tile6> tiles, Dictionary<Material, int> tileDe, Dictionary<string, int> chave, float pe)
        {
            var m = it.m; var vb = new List<Vector3>(); var ub = new List<Vector2>(); var ib = new List<int>();
            m.GetVertices(vb); m.GetUVs(0, ub);
            for (int s = 0; s < m.subMeshCount; s++)
            {
                if (m.GetTopology(s) != MeshTopology.Triangles) continue;
                var mat = it.mats.Length == 0 ? null : s < it.mats.Length ? it.mats[s] : it.mats[it.mats.Length - 1];
                int ti = TileDe(mat, tiles, tileDe, chave); if (ti < 0) continue;
                var tl = tiles[ti];
                float mpu;
                if (tl.triplanar) mpu = tl.metros;
                else
                {
                    TexDe6(mat, out var esc, out _);
                    ib.Clear(); m.GetTriangles(ib, s);
                    double aw = 0, soma = 0;
                    for (int k = 0; k + 2 < ib.Count; k += 3)
                    {
                        Vector3 a = it.mt.MultiplyPoint3x4(vb[ib[k]]), b = it.mt.MultiplyPoint3x4(vb[ib[k + 1]]), c = it.mt.MultiplyPoint3x4(vb[ib[k + 2]]);
                        float area = Vector3.Cross(b - a, c - a).magnitude * 0.5f; if (area < 1e-6f || ub.Count <= ib[k + 2]) continue;
                        Vector2 ua = Vector2.Scale(ub[ib[k]], esc), ubb = Vector2.Scale(ub[ib[k + 1]], esc), uc = Vector2.Scale(ub[ib[k + 2]], esc);
                        float auv = Mathf.Abs((ubb.x - ua.x) * (uc.y - ua.y) - (uc.x - ua.x) * (ubb.y - ua.y)) * 0.5f; if (auv < 1e-9f) continue;
                        aw += area; soma += area * Mathf.Sqrt(area / auv);
                    }
                    if (aw <= 0) continue;
                    mpu = (float)(soma / aw);
                }
                float precisa = mpu / pe;
                if (tl.tex != null) precisa = Mathf.Min(precisa, Mathf.Max(tl.tex.width, tl.tex.height));
                if (tl.tex == null) precisa = 8f;   // cor lisa
                tl.precisaPx = Mathf.Max(tl.precisaPx, precisa);
            }
        }

        /// <summary>Potências de 2 (32 a 512 px, útil = 14/16), alinhadas, maiores primeiro. Se não cabe, reduz os maiores. Devolve quantas reduções.</summary>
        static int Empacotar(List<Tile6> tiles)
        {
            foreach (var t in tiles) { int T = 32; while (T < 512 && T * 14 / 16 < t.precisaPx) T *= 2; t.T = T; }
            for (int red = 0; red < 8; red++)
            {
                long area = tiles.Sum(t => (long)t.T * t.T);
                if (area <= (long)ATLAS * ATLAS && Posicionar(tiles)) return red;
                int maior = tiles.Max(t => t.T); if (maior <= 32) return -1;
                foreach (var t in tiles) if (t.T == maior) t.T /= 2;
            }
            return -1;
        }

        static bool Posicionar(List<Tile6> tiles)
        {
            // quadtree simples: lista de quadrados livres por tamanho
            var livres = new Dictionary<int, Stack<(int x, int y)>>();
            for (int T = 32; T <= ATLAS; T *= 2) livres[T] = new Stack<(int, int)>();
            livres[ATLAS].Push((0, 0));
            foreach (var t in tiles.OrderByDescending(t => t.T))
            {
                int T = t.T; int s = T;
                while (s <= ATLAS && livres[s].Count == 0) s *= 2;
                if (s > ATLAS) return false;
                var (x, y) = livres[s].Pop();
                while (s > T) { s /= 2; livres[s].Push((x + s, y + s)); livres[s].Push((x, y + s)); livres[s].Push((x + s, y)); }
                t.x = x; t.y = y;
            }
            return true;
        }

        static Vector4 Ret6(Tile6 t, out float flags)
        {
            int P = t.T / 16;
            flags = t.recorte ? 1f + t.corte : 0f;
            return new Vector4((t.x + P) / (float)ATLAS, (t.y + P) / (float)ATLAS, (t.T - 2 * P) / (float)ATLAS, flags);
        }

        static void AssarAtlas6(List<Tile6> tiles, Color32[] px)
        {
            var cache = new Dictionary<(int, int), Color32[]>();
            var leit = new Dictionary<int, Texture2D>();
            for (int i = 0; i < tiles.Count; i++)
            {
                var t = tiles[i]; int T = t.T, P = T / 16;
                Color32[] tp = null;
                if (t.tex != null && !cache.TryGetValue((t.tex.GetInstanceID(), T), out tp))
                {
                    var rt = RenderTexture.GetTemporary(T, T, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                    float s = T / (float)(T - 2 * P), o = -P / (float)(T - 2 * P);
                    var wm = t.tex.wrapMode; t.tex.wrapMode = TextureWrapMode.Repeat;
                    Graphics.Blit(t.tex, rt, new Vector2(s, s), new Vector2(o, o));
                    t.tex.wrapMode = wm;
                    if (!leit.TryGetValue(T, out var l)) leit[T] = l = new Texture2D(T, T, TextureFormat.RGBA32, false);
                    var ant = RenderTexture.active; RenderTexture.active = rt;
                    l.ReadPixels(new Rect(0, 0, T, T), 0, 0); l.Apply(false); RenderTexture.active = ant;
                    RenderTexture.ReleaseTemporary(rt);
                    tp = l.GetPixels32(); cache[(t.tex.GetInstanceID(), T)] = tp;
                }
                // cor do material × calibração (em espaço gama: (a·b)^(1/2.2) = a^(1/2.2)·b^(1/2.2))
                var cg = t.cor; var k = t.calib.gamma;
                float fr = cg.r * k.r, fg = cg.g * k.g, fb = cg.b * k.b;
                double sr = 0, sg = 0, sb = 0, sa = 0; int n = 0, nt = 0;
                for (int y = 0; y < T; y++)
                for (int x = 0; x < T; x++)
                {
                    var p = tp != null ? tp[y * T + x] : new Color32(255, 255, 255, 255);
                    var q = new Color32((byte)Mathf.Min(255, p.r * fr), (byte)Mathf.Min(255, p.g * fg), (byte)Mathf.Min(255, p.b * fb), t.recorte ? (byte)(p.a * cg.a) : (byte)255);
                    px[(t.y + y) * ATLAS + t.x + x] = q;
                    if (x < P || y < P || x >= T - P || y >= T - P) continue;
                    nt++; sa += q.a / 255.0;
                    if (t.recorte && q.a < 128) continue;
                    var l = ((Color)q).linear; sr += l.r; sg += l.g; sb += l.b; n++;
                }
                // cor média EXATA (linear) do ladrilho, vai no vértice: o mip comprimido do atlas mistura ladrilhos vizinhos (bloco BC 4×4)
                t.media = n > 0 ? new Color((float)(sr / n), (float)(sg / n), (float)(sb / n), t.recorte ? (float)(sa / nt) : 1f) : new Color(cg.r, cg.g, cg.b, 1f).linear;
            }
            foreach (var l in leit.Values) Object.DestroyImmediate(l);
        }

        static Texture2D SalvarAtlas(Color32[] px)
        {
            var big = new Texture2D(ATLAS, ATLAS, TextureFormat.RGBA32, false);
            big.SetPixels32(px); big.Apply(false);
            string caminho = Pasta + "/atlas_setores.png";
            File.WriteAllBytes(caminho, big.EncodeToPNG());
            Object.DestroyImmediate(big);
            AssetDatabase.ImportAsset(caminho);
            var imp = (TextureImporter)AssetImporter.GetAtPath(caminho);
            imp.textureType = TextureImporterType.Default; imp.sRGBTexture = true; imp.mipmapEnabled = true; imp.mipmapFilter = TextureImporterMipFilter.BoxFilter;
            imp.alphaSource = TextureImporterAlphaSource.FromInput; imp.alphaIsTransparency = false;
            imp.wrapMode = TextureWrapMode.Clamp; imp.filterMode = FilterMode.Trilinear; imp.anisoLevel = 1;
            imp.maxTextureSize = ATLAS; imp.textureCompression = TextureImporterCompression.Compressed; imp.crunchedCompression = false;
            imp.isReadable = false; imp.streamingMipmaps = false;
            // agente X 05/11: o PcFraco corta o mip do cenário (globalTextureMipmapLimit 1). O shader escolhe o mip pelo tamanho
            // CHEIO do atlas (_AtlasTam) e a borda de cada ladrilho só cobre até log2(T/16): com o atlas pela metade o último mip
            // pegaria o ladrilho vizinho (cor errada de longe). O atlas fica sempre inteiro (4096² DXT5 ≈ 21 MB com mips).
            imp.ignoreMipmapLimit = true;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(caminho);
        }

        // ---------------- calibração ----------------

        /// <summary>
        /// Desenha um quadrado de 1 m com o material original e com o SetorDistante (ladrilho dele) em 5 orientações (chão e 4 paredes),
        /// câmera própria ortográfica, sem névoa, longe da cidade; a razão das cores médias (linear) vira o fator do ladrilho (0,4 a 1,6).
        /// </summary>
        static string Calibrar(List<Tile6> tiles, Material distante)
        {
            const int R = 16; var lugar = new Vector3(0f, 3000f, 0f);
            bool nevoa = RenderSettings.fog; RenderSettings.fog = false;
            var go = new GameObject("_calib") { hideFlags = HideFlags.DontSave };
            var mf = go.AddComponent<MeshFilter>(); var mr = go.AddComponent<MeshRenderer>();
            mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
            var camGo = new GameObject("_calibCam") { hideFlags = HideFlags.DontSave };
            var cam = camGo.AddComponent<Camera>(); cam.enabled = false; cam.orthographic = true; cam.orthographicSize = 0.45f;
            cam.nearClipPlane = 0.05f; cam.farClipPlane = 5f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black;
            var rt = new RenderTexture(R, R, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var tx = new Texture2D(R, R, TextureFormat.RGBA32, false);
            var q = new Mesh { name = "_calibQuad" };
            q.vertices = new[] { new Vector3(-0.5f, -0.5f, 0), new Vector3(0.5f, -0.5f, 0), new Vector3(-0.5f, 0.5f, 0), new Vector3(0.5f, 0.5f, 0) };
            q.normals = Enumerable.Repeat(Vector3.back, 4).ToArray();
            q.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
            q.colors32 = Enumerable.Repeat(new Color32(255, 255, 255, 255), 4).ToArray();
            q.triangles = new[] { 0, 2, 1, 2, 3, 1 };
            q.tangents = Enumerable.Repeat(new Vector4(1, 0, 0, -1), 4).ToArray();
            var orient = new[] { Quaternion.Euler(90, 0, 0), Quaternion.Euler(0, 0, 0), Quaternion.Euler(0, 90, 0), Quaternion.Euler(0, 180, 0), Quaternion.Euler(0, 270, 0) };
            float[] peso = { 0.4f, 0.15f, 0.15f, 0.15f, 0.15f };
            var bloco = new MaterialPropertyBlock();
            int feitos = 0; var fatores = new List<float>();
            Color Media()
            {
                cam.targetTexture = rt; cam.Render();
                RenderTexture.active = rt; tx.ReadPixels(new Rect(0, 0, R, R), 0, 0); tx.Apply(false); RenderTexture.active = null;
                var p = tx.GetPixels32(); double r = 0, g = 0, b = 0; int n = 0;
                foreach (var c in p) { if (c.r + c.g + c.b == 0) continue; var l = ((Color)c).linear; r += l.r; g += l.g; b += l.b; n++; }
                return n == 0 ? Color.black : new Color((float)(r / n), (float)(g / n), (float)(b / n));
            }
            try
            {
                foreach (var t in tiles)
                {
                    t.calib = Color.white;
                    if (t.exemplo == null || t.recorte) continue;   // recorte: a média inclui o fundo; fica sem calibrar
                    Color so = Color.black, sd = Color.black;
                    var ret = Ret6(t, out _);
                    for (int o = 0; o < orient.Length; o++)
                    {
                        go.transform.SetPositionAndRotation(lugar, orient[o]);
                        camGo.transform.SetPositionAndRotation(lugar + orient[o] * Vector3.back * 1.5f, orient[o]);
                        // original (UV 0..1 da textura com o _ST do material, como no jogo)
                        mf.sharedMesh = q; mr.sharedMaterial = t.exemplo; mr.SetPropertyBlock(null);
                        var a = Media();
                        // distante: a mesma UV com o _ST, no ladrilho
                        var qd = Object.Instantiate(q); TexDe6(t.exemplo, out var esc, out var desl);
                        qd.SetUVs(0, q.uv.Select(u => Vector2.Scale(u, esc) + desl).ToList());
                        qd.SetUVs(1, Enumerable.Repeat(ret, 4).ToList());
                        qd.colors = Enumerable.Repeat(CorVertice(t), 4).ToArray();
                        qd.SetUVs(2, Enumerable.Repeat(new Vector4(0, 0, 0, 60000f), 4).ToList());
                        if (t.triplanar)
                        {
                            // a projeção do Triplanar no ponto do quadrado (coordenadas do Three.js: x invertido)
                            var uvs = new List<Vector2>();
                            foreach (var v in q.vertices) { var w = go.transform.TransformPoint(v); uvs.Add(Triplanar(t, w, orient[o] * Vector3.back)); }
                            qd.SetUVs(0, uvs);
                        }
                        mf.sharedMesh = qd; mr.sharedMaterial = distante;
                        var d = Media();
                        Object.DestroyImmediate(qd);
                        so += a * peso[o]; sd += d * peso[o];
                    }
                    if (sd.r + sd.g + sd.b < 1e-4f || so.r + so.g + so.b < 1e-4f) continue;
                    t.calib = new Color(Mathf.Clamp(so.r / Mathf.Max(sd.r, 1e-4f), 0.4f, 1.6f), Mathf.Clamp(so.g / Mathf.Max(sd.g, 1e-4f), 0.4f, 1.6f), Mathf.Clamp(so.b / Mathf.Max(sd.b, 1e-4f), 0.4f, 1.6f));
                    fatores.Add((t.calib.r + t.calib.g + t.calib.b) / 3f); feitos++;
                }
            }
            finally
            {
                RenderSettings.fog = nevoa; cam.targetTexture = null;
                Object.DestroyImmediate(go); Object.DestroyImmediate(camGo); Object.DestroyImmediate(q); rt.Release(); Object.DestroyImmediate(tx);
            }
            fatores.Sort();
            return fatores.Count == 0 ? "nenhum ladrilho" : $"{feitos}/{tiles.Count} ladrilhos; fator médio p10 {fatores[fatores.Count / 10]:F2}, mediana {fatores[fatores.Count / 2]:F2}, p90 {fatores[fatores.Count * 9 / 10]:F2}";
        }

        /// <summary>Cor do vértice: rgb = cor média (linear); a = cobertura no recorte ou, no opaco, a rugosidade (reflexo do céu no shader).</summary>
        static Color CorVertice(Tile6 t) { var c = t.media; if (!t.recorte) c.a = t.rug; return c; }

        /// <summary>UV do Triplanar (PipaVerse/Triplanar.shader, TriSetup) na projeção dominante da normal.</summary>
        static Vector2 Triplanar(Tile6 t, Vector3 w, Vector3 n)
        {
            var p = new Vector3(-w.x, w.y, w.z); var a = new Vector3(Mathf.Abs(n.x), Mathf.Abs(n.y), Mathf.Abs(n.z));
            float s = 1f / t.metros;
            if (a.y >= a.x && a.y >= a.z) return (t.troca > 0.5f ? new Vector2(p.z, p.x) : new Vector2(p.x, p.z)) * s + t.desloc;
            if (a.x >= a.z) return new Vector2(p.z, p.y) * s;
            return new Vector2(p.x, p.y) * s;
        }

        // ---------------- malha ----------------

        static Mesh Malha6(Celula c, List<Tile6> tiles, Dictionary<Material, int> tileDe)
        {
            var V = new List<V6>(); var idx = new[] { new List<int>(), new List<int>() };
            var solda = new Dictionary<(Vector3, Vector3, Vector2, int, Vector3), int>();
            var vb = new List<Vector3>(); var nb = new List<Vector3>(); var ub = new List<Vector2>(); var cb = new List<Color32>(); var ib = new List<int>();
            var centro = c.Centro;
            foreach (var it in c.itens)
            {
                var m = it.m; if (m == null) continue;
                vb.Clear(); nb.Clear(); ub.Clear(); cb.Clear(); m.GetVertices(vb); m.GetNormals(nb); m.GetUVs(0, ub); m.GetColors(cb);
                var nm = it.mt.inverse.transpose; bool espelho = it.mt.determinant < 0f;
                var refL = it.refW - centro;
                ushort o0 = Mathf.FloatToHalf(refL.x), o1 = Mathf.FloatToHalf(refL.y), o2 = Mathf.FloatToHalf(refL.z), o3 = Mathf.FloatToHalf(Mathf.Min(it.dCorte, 60000f));
                for (int s = 0; s < m.subMeshCount; s++)
                {
                    if (m.GetTopology(s) != MeshTopology.Triangles) continue;
                    var mat = it.mats.Length == 0 ? null : s < it.mats.Length ? it.mats[s] : it.mats[it.mats.Length - 1];
                    if (mat == null || !tileDe.TryGetValue(mat, out int ti)) continue;
                    var tl = tiles[ti]; var ret = Ret6(tl, out _);
                    ushort r0 = Mathf.FloatToHalf(ret.x), r1 = Mathf.FloatToHalf(ret.y), r2 = Mathf.FloatToHalf(ret.z), r3 = Mathf.FloatToHalf(ret.w);
                    // a cor do vértice do glTF (glTFast multiplica) fica de fora: 80 mil de 14 M triângulos (medido 04/11)
                    TexDe6(mat, out var esc, out var desl);
                    var lista = idx[tl.duas ? 1 : 0];
                    ib.Clear(); m.GetTriangles(ib, s);
                    for (int k = 0; k + 2 < ib.Count; k += 3)
                    {
                        Vector3 fn = Vector3.zero;
                        if (tl.triplanar)
                        {
                            var a = it.mt.MultiplyPoint3x4(vb[ib[k]]); var b = it.mt.MultiplyPoint3x4(vb[ib[k + 1]]); var cc = it.mt.MultiplyPoint3x4(vb[ib[k + 2]]);
                            fn = Vector3.Cross(b - a, cc - a); fn = fn.sqrMagnitude > 0 ? fn.normalized : Vector3.up;
                            // eixo dominante (só para a solda separar os vértices de projeções diferentes)
                            fn = Mathf.Abs(fn.y) >= Mathf.Abs(fn.x) && Mathf.Abs(fn.y) >= Mathf.Abs(fn.z) ? Vector3.up : Mathf.Abs(fn.x) >= Mathf.Abs(fn.z) ? Vector3.right : Vector3.forward;
                        }
                        for (int j = 0; j < 3; j++)
                        {
                            int vi = ib[k + (espelho ? 2 - j : j)];
                            var w = it.mt.MultiplyPoint3x4(vb[vi]);
                            var pv = w - centro;
                            var nv = vi < nb.Count ? nm.MultiplyVector(nb[vi]).normalized : Vector3.up;
                            Vector2 uvv = tl.triplanar ? Triplanar(tl, w, fn) : vi < ub.Count ? Vector2.Scale(ub[vi], esc) + desl : new Vector2(0.5f, 0.5f);
                            var cor = CorVertice(tl);
                            var key = (pv, nv, uvv, ti * 2 + (tl.duas ? 1 : 0), it.refW + new Vector3(0, 0, it.dCorte));
                            if (!solda.TryGetValue(key, out int ni))
                            {
                                ni = V.Count;
                                V.Add(new V6 { p = pv, nx = Mathf.FloatToHalf(nv.x), ny = Mathf.FloatToHalf(nv.y), nz = Mathf.FloatToHalf(nv.z), nw = 0,
                                    c0 = Mathf.FloatToHalf(cor.r), c1 = Mathf.FloatToHalf(cor.g), c2 = Mathf.FloatToHalf(cor.b), c3 = Mathf.FloatToHalf(cor.a), uv = uvv,
                                    r0 = r0, r1 = r1, r2 = r2, r3 = r3, o0 = o0, o1 = o1, o2 = o2, o3 = o3 });
                                solda[key] = ni;
                            }
                            lista.Add(ni);
                        }
                    }
                }
            }
            if (idx[0].Count + idx[1].Count == 0) return null;
            var malha = new Mesh { name = $"setor_{c.chave.x}_{c.chave.y}" };
            malha.SetVertexBufferParams(V.Count, Layout6);
            malha.SetVertexBufferData(V, 0, 0, V.Count, 0, MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices);
            bool grande = V.Count > 65000; int total = idx[0].Count + idx[1].Count;
            malha.SetIndexBufferParams(total, grande ? IndexFormat.UInt32 : IndexFormat.UInt16);
            int subs = idx[1].Count > 0 ? 2 : 1;
            if (grande) { var all = new List<int>(total); all.AddRange(idx[0]); all.AddRange(idx[1]); malha.SetIndexBufferData(all, 0, 0, total, MeshUpdateFlags.DontRecalculateBounds); }
            else { var all = new List<ushort>(total); foreach (var i in idx[0]) all.Add((ushort)i); foreach (var i in idx[1]) all.Add((ushort)i); malha.SetIndexBufferData(all, 0, 0, total, MeshUpdateFlags.DontRecalculateBounds); }
            malha.subMeshCount = subs;
            malha.SetSubMesh(0, new SubMeshDescriptor(0, idx[0].Count), MeshUpdateFlags.DontRecalculateBounds);
            if (subs == 2) malha.SetSubMesh(1, new SubMeshDescriptor(idx[0].Count, idx[1].Count), MeshUpdateFlags.DontRecalculateBounds);
            malha.RecalculateBounds();
            return malha;
        }
    }
}
#endif
