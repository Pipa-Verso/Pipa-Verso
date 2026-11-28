using System.Collections;
using System.Collections.Generic;
#if GENIES_SDK
using Cysharp.Threading.Tasks;
#endif
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace PipaVerse
{
    /// <summary>
    /// Multidão da Reelo City (08/10/2026, Eduardo #7: "quero que coloque mais npcs, principalmente no centro … no mínimo uns 5 mil
    /// npcs por toda a cidade"). <see cref="Quantidade"/> pedestres andando nas voltas de quarteirão pela calçada
    /// (Resources/Pedestres/rotas_calcada.json, tools/malha/rotas_pedestres.py), o Centro com <see cref="DensidadeCentro"/>× mais gente.
    ///
    /// Cada pedestre é uma das variantes gravadas dos avatares Genies dos moradores (tools/multidao: caminhada aprovada "andar",
    /// 24 quadros, versões leves L1 ≈ 3500 e L2 ≈ 600 triângulos, Resources/Multidao/&lt;ficha&gt;_l1/_l2.bytes). As cores e texturas
    /// vêm do material do avatar vivo da mesma ficha (os moradores da cena), então o pedestre de longe é a mesma pessoa.
    /// Desenho: Graphics.RenderMeshPrimitives, UM desenho por (variante, faixa de distância) com o shader PipaVerse/MultidaoVAT — as
    /// partes do avatar vão juntas (cada vértice sabe a parte dele) e o material da variante tem as texturas/cores de todas; a posição
    /// de cada instância vai num GraphicsBuffer. Nível pela distância à câmera: até <see cref="DistL1"/> m L1 (com sombra), até
    /// <see cref="DistL2"/> m L2, depois não desenha; fora do campo de visão não desenha.
    /// Simulação: cada um avança na volta dele (alguns no sentido contrário), com afastamento lateral próprio, desvia do jogador e a
    /// fase da caminhada segue a distância andada (o pé não escorrega). A simulação dos 5 mil roda num job Burst em paralelo; só
    /// os perto (&lt; <see cref="DistSombra"/> m) fazem sombra.
    /// </summary>
    public class MultidaoCidade : MonoBehaviour
    {
        /// <summary>08/10/2026 (Eduardo: "quero os avatares genies completo aparecendo o tempo todo"): desligado — a cidade passa a
        /// ter só moradores Genies persistentes (design/gdd/npcs-reelo-city.md §3.1).</summary>
        public static bool Ativo = false;
        public static MultidaoCidade Instancia;
        public int Quantidade = 5000;
        public float DensidadeCentro = 3f;
        public float DistL1 = 70f, DistL2 = 230f, DistSombra = 35f;
        /// <summary>
        /// Desenhar as cópias leves (VAT) longe. 08/10/2026 (Eduardo: "os avatares vai ter que ser só o genies mesmo"): desligado —
        /// os 5 mil continuam andando pela cidade, mas só aparecem como avatar Genies completo (MultidaoGenies, perto da câmera).
        /// </summary>
        public bool DesenharCopias = false;
        /// <summary>Tempo da simulação + montagem dos lotes no último quadro (ms).</summary>
        public float MsCpu;
        /// <summary>Raio em volta da câmera em que não desenha (lá ficam os moradores completos).</summary>
        public float RaioVazio = 0f;

        static readonly Bounds Centro = new Bounds(new Vector3(371f, 0f, 371.5f), new Vector3(320f, 400f, 314f));
        const float PASSO_BLENDER = 1.257f, QUADRIL_BLENDER = 0.869f;

        // ------------------------------------------------------------ dados
        [System.Serializable] class RotaJ { public float[][] p; public float L; }
        class Rota { public Vector3[] p; public Vector3[] t; public float[] s; public float L; }

        class Nivel
        {
            public Mesh malha; public int quadros; public float dur;
            public Texture2D pos, nrm; public int[] matSub;
            public MaterialPropertyBlock props;
        }
        class Variante { public string ficha; public Nivel[] niveis = new Nivel[2]; public Material mat; public float altura, passo; }

        public struct Inst { public float4 posYaw, quadroEscala; }

        public struct Pedestre { public int rota, variante; public float s, dir, v, lado, fase, escala; public float3 pos; public float yaw; public int iniciado; public float desvio; }

        /// <summary>Lote de desenho: (variante, faixa de distância) → um buffer de instâncias.</summary>
        class Lote { public Nivel nivel; public bool sombra; public NativeArray<Inst> dados; public int n; public GraphicsBuffer buf; public MaterialPropertyBlock props; }

        // dados nativos para o job
        NativeArray<float3> nPts, nTan; NativeArray<float> nS, nL; NativeArray<int2> nRota; NativeArray<float2> nVar; NativeArray<float4> nPlanos;
        NativeArray<Pedestre> nGente; NativeArray<int> nLote; NativeArray<Inst> nInst;
        NativeArray<Inst> nTodos; GraphicsBuffer bufTodos;   // instâncias de todos os lotes, em sequência (um envio por quadro)
        Lote[] lotes;   // variante*3 + faixa (0 L1 com sombra, 1 L1, 2 L2)
        NativeParallelMultiHashMap<int, int> grade;
        Vector3[] aPos; float[] aYaw, aFase, aEsc;
        readonly System.Diagnostics.Stopwatch relogio = new System.Diagnostics.Stopwatch();

        const float CELULA = 1f, ESPACO = 0.8f;

        static int3 Celula(float3 p) => new int3((int)math.floor(p.x / CELULA), 0, (int)math.floor(p.z / CELULA));
        static int Chave(int3 c) => (c.x * 73856093) ^ (c.z * 83492791);

        /// <summary>Grade espacial (célula 1 m) das posições do quadro.</summary>
        [BurstCompile]
        struct Grade : IJobParallelFor
        {
            [ReadOnly] public NativeArray<Pedestre> gente; public NativeParallelMultiHashMap<int, int>.ParallelWriter grade;
            public void Execute(int k) => grade.Add(Chave(Celula(gente[k].pos)), k);
        }

        /// <summary>
        /// Afastamento: quem tem alguém a menos de ESPACO m desvia de lado (para o lado oposto ao vizinho, em relação à própria
        /// direção de andar); o desvio entra devagar e volta a zero quando o caminho fica livre.
        /// </summary>
        [BurstCompile]
        struct Separar : IJobParallelFor
        {
            [ReadOnly] public NativeParallelMultiHashMap<int, int> grade; [NativeDisableParallelForRestriction] public NativeArray<Pedestre> gente;
            public float dt;
            public void Execute(int k)
            {
                var g = gente[k]; var c = Celula(g.pos);
                float3 fr = new float3(-math.sin(g.yaw), 0, math.cos(g.yaw)); float3 dir = new float3(fr.z, 0, -fr.x);
                float alvo = 0f;
                for (int dx = -1; dx <= 1; dx++)
                    for (int dz = -1; dz <= 1; dz++)
                    {
                        if (!grade.TryGetFirstValue(Chave(c + new int3(dx, 0, dz)), out int j, out var it)) continue;
                        do
                        {
                            if (j == k) continue;
                            float3 d = gente[j].pos - g.pos; d.y = 0; float dist = math.length(d);
                            if (dist >= ESPACO || dist < 1e-4f) continue;
                            // vizinho à frente ou do lado: desvia para o lado contrário a ele
                            if (math.dot(d, fr) < -0.2f) continue;
                            float lado = math.dot(d, dir); float sinal = lado > 0 ? -1f : 1f;
                            if (math.abs(lado) < 0.05f) sinal = (k & 1) == 0 ? 1f : -1f;
                            alvo += sinal * (ESPACO - dist) * 1.6f;
                        } while (grade.TryGetNextValue(out j, ref it));
                    }
                alvo = math.clamp(alvo, -0.9f, 0.9f);
                g.desvio = math.lerp(g.desvio, alvo, math.saturate(dt * (math.abs(alvo) > math.abs(g.desvio) ? 6f : 1.5f)));
                var gk = gente[k]; gk.desvio = g.desvio; gente[k] = gk;
            }
        }

        [BurstCompile]
        struct Passo : IJobParallelFor
        {
            [ReadOnly] public NativeArray<float3> pts, tan; [ReadOnly] public NativeArray<float> S, L; [ReadOnly] public NativeArray<int2> rota;
            [ReadOnly] public NativeArray<float2> var; [ReadOnly] public NativeArray<float4> planos;
            public NativeArray<Pedestre> gente; [WriteOnly] public NativeArray<int> lote; [WriteOnly] public NativeArray<Inst> inst;
            public float dt, d0, dSombra, d1, d2, quadros; public float3 olho, jog; public float3 choque; public float choqueRaio2;   // GTA4 EXE-01
            public void Execute(int k)
            {
                var g = gente[k];
                int2 r = rota[g.rota]; float Lr = L[g.rota];
                float passo = g.v * dt;
                g.s = g.s + g.dir * passo; g.s -= math.floor(g.s / Lr) * Lr;
                int lo = r.x, hi = r.x + r.y - 1;
                while (hi - lo > 1) { int m = (lo + hi) >> 1; if (S[m] <= g.s) lo = m; else hi = m; }
                float w = (g.s - S[lo]) / math.max(1e-4f, S[hi] - S[lo]);
                float3 p = math.lerp(pts[lo], pts[hi], w);
                float3 t = math.normalizesafe(math.lerp(tan[lo], tan[hi], w), new float3(0, 0, 1));
                float3 fr = g.dir * t; float3 dir = new float3(fr.z, 0, -fr.x);
                if (choqueRaio2 > 0f) { float3 dc = p - choque; dc.y = 0; if (math.lengthsq(dc) < choqueRaio2 && math.dot(fr, dc) < 0f) { g.dir = -g.dir; fr = -fr; dir = -dir; } }  // GTA4 EXE-01 CDummyTask_Flee
                float3 dj = jog - p; dj.y = 0; float lado = g.lado;
                if (math.lengthsq(dj) < 6.25f) lado += math.dot(dj, dir) > 0 ? -0.9f : 0.9f;
                float3 alvo = p + dir * (lado + g.desvio);
                g.pos = g.iniciado == 0 ? alvo : math.lerp(g.pos, alvo, math.saturate(dt * 4f)); g.pos.y = p.y; g.iniciado = 1;
                g.yaw = math.atan2(-fr.x, fr.z);
                float2 va = var[g.variante];
                g.fase = math.frac(g.fase + passo / math.max(0.3f, va.x * g.escala));
                gente[k] = g;
                float3 dd = g.pos - olho; float dist2 = math.lengthsq(dd);
                int faixa = -1;
                if (dist2 <= d2 && dist2 >= d0)
                {
                    float3 c = g.pos + new float3(0, 0.85f, 0); bool dentro = true;
                    for (int i = 0; i < 6; i++) { float4 pl = planos[i]; if (math.dot(pl.xyz, c) + pl.w < -1.2f) { dentro = false; break; } }
                    if (dentro) faixa = dist2 < dSombra ? 0 : dist2 < d1 ? 1 : 2;
                }
                lote[k] = faixa < 0 ? -1 : g.variante * 3 + faixa;
                inst[k] = new Inst { posYaw = new float4(g.pos, g.yaw), quadroEscala = new float4(g.fase * quadros, va.y * g.escala, 0, 0) };
            }
        }

        readonly List<Rota> rotas = new List<Rota>();
        readonly List<Variante> variantes = new List<Variante>();
        Pedestre[] gente;
        Shader shader;
        bool pronto;
        Jogador jogador;
        readonly Plane[] planos = new Plane[6];

        // 04/11/2026: uma vez em CADA carga da ReeloCity (1ª entrada vinda do menu e recarga), sem duplicar — ver CargaCidade
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Iniciar() => CargaCidade.Sempre("MultidaoCidade.Iniciar", IniciarNaCarga);
        static void IniciarNaCarga()
        {
            if (!Ativo || SceneManager.GetActiveScene().name != "ReeloCity") return;
            new GameObject("MultidaoCidade").AddComponent<MultidaoCidade>();
        }

        void Awake() { Instancia = this; }

        IEnumerator Start()
        {
            shader = Resources.Load<Shader>("Multidao/MultidaoVAT");
            if (shader == null) { Debug.LogWarning("[Multidão] sem shader"); yield break; }
            CarregarRotas();
            // espera os avatares Genies dos moradores (é deles que vêm os materiais)
            float t = 0f;
            while ((Avatares.NpcsGenies.Total < 0 || Avatares.NpcsGenies.Prontos < Avatares.NpcsGenies.Total) && t < 120f) { t += Time.unscaledDeltaTime; yield return null; }
            CarregarVariantes();
            if (variantes.Count == 0 || rotas.Count == 0) { Debug.LogWarning($"[Multidão] variantes {variantes.Count}, rotas {rotas.Count}"); yield break; }
            Distribuir();
#if GENIES_SDK
            // perto da câmera: avatares Genies completos (grupo, um por ficha das variantes)
            var fichas = new List<string>(); foreach (var v in variantes) fichas.Add(v.ficha);
            gameObject.AddComponent<MultidaoGenies>().Carregar(fichas, Quantidade).Forget();
            aPos = new Vector3[Quantidade]; aYaw = new float[Quantidade]; aFase = new float[Quantidade]; aEsc = new float[Quantidade];
#endif
            pronto = true;
            Debug.Log($"[Multidão] {gente.Length} pedestres, {variantes.Count} variantes, {rotas.Count} voltas");
        }

        // ------------------------------------------------------------ rotas (altura medida no chão uma vez)
        void CarregarRotas()
        {
            var ta = Resources.Load<TextAsset>("Pedestres/rotas_calcada");
            if (ta == null) return;
            var rs = Newtonsoft.Json.JsonConvert.DeserializeObject<RotaJ[]>(ta.text);
            foreach (var r in rs)
            {
                if (r.p == null || r.p.Length < 4) continue;
                var ro = new Rota { p = new Vector3[r.p.Length + 1], s = new float[r.p.Length + 1], t = new Vector3[r.p.Length + 1] };
                for (int i = 0; i <= r.p.Length; i++)
                {
                    var q = r.p[i % r.p.Length];
                    float y = 0f;
                    if (Physics.Raycast(new Vector3(q[0], 200f, q[1]), Vector3.down, out var h, 400f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) y = h.point.y;
                    ro.p[i] = new Vector3(q[0], y, q[1]);
                    if (i > 0) ro.s[i] = ro.s[i - 1] + Vector3.Distance(new Vector3(ro.p[i - 1].x, 0, ro.p[i - 1].z), new Vector3(ro.p[i].x, 0, ro.p[i].z));
                }
                ro.L = ro.s[ro.s.Length - 1];
                for (int i = 0; i < ro.p.Length; i++)
                {
                    var a = ro.p[Mathf.Max(0, i - 1)]; var b = ro.p[Mathf.Min(ro.p.Length - 1, i + 1)];
                    var d = b - a; d.y = 0f; ro.t[i] = d.sqrMagnitude > 1e-6f ? d.normalized : Vector3.forward;
                }
                if (ro.L > 20f) rotas.Add(ro);
            }
        }

        // ------------------------------------------------------------ variantes (VAT + materiais do avatar vivo)
        void CarregarVariantes()
        {
            // fichas com avatar vivo → materiais da pele dele (SMR principal)
            var vivos = new Dictionary<string, Material[]>();
            foreach (var m in FindObjectsByType<Morador>(FindObjectsSortMode.None))
            {
                var av = m.GetComponent<Avatares.AvatarJogador>();
                if (av == null || av.Raiz == null) continue;
                var slug = Avatares.NpcsGenies.Slug(m.name);
                if (vivos.ContainsKey(slug)) continue;
                SkinnedMeshRenderer melhor = null;
                foreach (var s in av.Raiz.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                    if (s.sharedMesh != null && (melhor == null || s.sharedMesh.vertexCount > melhor.sharedMesh.vertexCount)) melhor = s;
                if (melhor != null) vivos[slug] = melhor.sharedMaterials;
            }
            foreach (var ta in Resources.LoadAll<TextAsset>("Multidao"))
            {
                if (!ta.name.EndsWith("_l1")) continue;
                var ficha = ta.name.Substring(0, ta.name.Length - 3);
                if (!vivos.TryGetValue(ficha, out var mats)) continue;
                var ta2 = Resources.Load<TextAsset>("Multidao/" + ficha + "_l2");
                var v = new Variante { ficha = ficha };
                v.niveis[0] = LerNivel(ta.bytes, out float alt);
                v.niveis[1] = ta2 != null ? LerNivel(ta2.bytes, out _) : v.niveis[0];
                if (v.niveis[0] == null) continue;
                // altura de verdade do morador (a gravação saiu na altura base do Genies)
                float alvo = alt;
                var tv = Resources.Load<TextAsset>("GeniesNpcs/" + ficha + "_visual");
                if (tv != null) { try { var vis = JsonUtility.FromJson<Avatares.NpcsGenies.Visual>(tv.text); if (vis != null && vis.altura > 0.5f) alvo = vis.altura * (vis.escala > 0.3f ? vis.escala : 1f); } catch { } }
                v.altura = alvo / Mathf.Max(0.5f, alt);
                // passo do ciclo: o da caminhada no Blender na escala do quadril (≈ 0,53 da altura)
                v.passo = PASSO_BLENDER * (alvo * 0.53f / QUADRIL_BLENDER);
                v.mat = MaterialDaVariante(mats, v.niveis[0].matSub);
                variantes.Add(v);
            }
        }

        Nivel LerNivel(byte[] b, out float altura)
        {
            altura = 1.5f;
            try
            {
                int o = 0;
                int K = System.BitConverter.ToInt32(b, o); o += 4; int F = System.BitConverter.ToInt32(b, o); o += 4;
                float dur = System.BitConverter.ToSingle(b, o); o += 4; altura = System.BitConverter.ToSingle(b, o); o += 4;
                int ns = System.BitConverter.ToInt32(b, o); o += 4;
                var nv = new Nivel { quadros = F, dur = dur, matSub = new int[ns] };
                var tris = new int[ns][];
                for (int k = 0; k < ns; k++)
                {
                    nv.matSub[k] = System.BitConverter.ToInt32(b, o); o += 4; int c = System.BitConverter.ToInt32(b, o); o += 4;
                    tris[k] = new int[c]; System.Buffer.BlockCopy(b, o, tris[k], 0, c * 4); o += c * 4;
                }
                var uv = new Vector2[K]; var ids = new Vector2[K];
                for (int i = 0; i < K; i++) { uv[i] = new Vector2(System.BitConverter.ToSingle(b, o), System.BitConverter.ToSingle(b, o + 4)); o += 8; ids[i] = new Vector2(i, 0); }
                // parte de cada vértice (a 1ª submalha que o usa)
                var marcado = new bool[K];
                for (int k = 0; k < ns && k < 16; k++) foreach (var x in tris[k]) if (!marcado[x]) { marcado[x] = true; ids[x].y = k; }
                // VAT: K × F, half → RGBAHalf (4 canais: x, y, z, 1)
                nv.pos = TexturaVat(b, ref o, K, F, "pos"); nv.nrm = TexturaVat(b, ref o, K, F, "nrm");
                var verts = new Vector3[K];
                var malha = new Mesh { name = "multidao", indexFormat = K > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                malha.vertices = verts; malha.SetUVs(0, uv); malha.SetUVs(1, ids);
                var todos = new List<int>();
                for (int k = 0; k < ns && k < 16; k++) todos.AddRange(tris[k]);
                malha.SetTriangles(todos, 0, false);
                malha.bounds = new Bounds(Vector3.up, new Vector3(2f, 3f, 2f));
                malha.UploadMeshData(true);
                nv.malha = malha;
                nv.props = new MaterialPropertyBlock();
                nv.props.SetTexture("_VatPos", nv.pos); nv.props.SetTexture("_VatNrm", nv.nrm); nv.props.SetFloat("_Quadros", F);
                return nv;
            }
            catch (System.Exception e) { Debug.LogWarning("[Multidão] nível: " + e.Message); return null; }
        }

        static Texture2D TexturaVat(byte[] b, ref int o, int K, int F, string nome)
        {
            var t = new Texture2D(K, F, TextureFormat.RGBAHalf, false, true) { name = "vat_" + nome, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var px = new ushort[K * F * 4];
            ushort um = Mathf.FloatToHalf(1f);
            for (int f = 0; f < F; f++)
                for (int i = 0; i < K; i++)
                {
                    int d = (f * K + i) * 4;
                    px[d] = System.BitConverter.ToUInt16(b, o); px[d + 1] = System.BitConverter.ToUInt16(b, o + 2); px[d + 2] = System.BitConverter.ToUInt16(b, o + 4); px[d + 3] = um;
                    o += 6;
                }
            t.SetPixelData(px, 0); t.Apply(false, true);
            return t;
        }

        /// <summary>
        /// Materiais do avatar vivo → UM material da multidão para a variante: para cada parte (submalha gravada, até 16) a textura,
        /// a máscara, as cores e o modo pelo shader de origem (tecido URP/Lit, pele/olhos lisos, cabelo/sobrancelha com máscara).
        /// </summary>
        Material MaterialDaVariante(Material[] mats, int[] matSub)
        {
            var r = new Material(shader) { name = "multidao_variante" };
            var cores = new Vector4[16]; var cr = new Vector4[16]; var cg = new Vector4[16]; var cb = new Vector4[16]; var pr = new Vector4[16];
            for (int k = 0; k < 16; k++) { r.SetTexture("_T" + k, Texture2D.whiteTexture); r.SetTexture("_M" + k, Texture2D.blackTexture); cores[k] = Color.gray; pr[k] = new Vector4(1, 0, 0, 0); }
            for (int k = 0; k < matSub.Length && k < 16; k++)
            {
                int mi = matSub[k]; var m = mi >= 0 && mi < mats.Length ? mats[mi] : null;
                if (m == null) continue;
                var sh = m.shader.name;
                if (sh.Contains("MegaSkin")) { pr[k] = new Vector4(1, 0, 0, 0); cores[k] = m.GetColor("_SkinColor"); }
                else if (sh.Contains("MegaEyes")) { pr[k] = new Vector4(1, 0, 0, 0); cores[k] = m.HasProperty("_ScleraColor") ? m.GetColor("_ScleraColor") * 0.8f : Color.white; }
                else if (sh.Contains("MegaHair") || sh.Contains("MegaFlair"))
                {
                    pr[k] = new Vector4(2, 0.45f, 0, 0);
                    var t = m.GetTexture("_AlbedoTransparency"); if (t != null) r.SetTexture("_T" + k, t);
                    var mk = m.GetTexture("_RGBAMask"); if (mk != null) r.SetTexture("_M" + k, mk);
                    cores[k] = m.GetColor("_ColorBase");
                    cr[k] = m.HasProperty("_ColorR") ? m.GetColor("_ColorR") : m.GetColor("_Color_R");
                    cg[k] = m.HasProperty("_ColorG") ? m.GetColor("_ColorG") : m.GetColor("_Color_G");
                    cb[k] = m.HasProperty("_ColorB") ? m.GetColor("_ColorB") : m.GetColor("_Color_B");
                }
                else if (m.HasProperty("_BaseMap"))
                {
                    var t = m.GetTexture("_BaseMap"); if (t != null) r.SetTexture("_T" + k, t);
                    cores[k] = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : Color.white;
                    pr[k] = new Vector4(0, m.HasProperty("_AlphaClip") && m.GetFloat("_AlphaClip") > 0.5f ? m.GetFloat("_Cutoff") : 0f, 0, 0);
                }
                else if (m.HasProperty("baseColorTexture"))
                {
                    var t = m.GetTexture("baseColorTexture"); if (t != null) r.SetTexture("_T" + k, t);
                    cores[k] = m.GetColor("baseColorFactor"); pr[k] = new Vector4(0, 0, 0, 0);
                }
            }
            r.SetVectorArray("_Cores", cores); r.SetVectorArray("_CoresR", cr); r.SetVectorArray("_CoresG", cg); r.SetVectorArray("_CoresB", cb); r.SetVectorArray("_Params", pr);
            return r;
        }

        // ------------------------------------------------------------ gente
        void Distribuir()
        {
            var pesos = new float[rotas.Count]; float total = 0f;
            for (int i = 0; i < rotas.Count; i++)
            {
                var c = rotas[i].p[0];
                pesos[i] = rotas[i].L * (Centro.Contains(new Vector3(c.x, 0f, c.z)) ? DensidadeCentro : 1f);
                total += pesos[i];
            }
            var rnd = new System.Random(5000);
            gente = new Pedestre[Quantidade];
            for (int k = 0; k < Quantidade; k++)
            {
                double x = rnd.NextDouble() * total; int r = 0;
                for (; r < rotas.Count - 1; r++) { if (x < pesos[r]) break; x -= pesos[r]; }
                gente[k] = new Pedestre
                {
                    rota = r, variante = rnd.Next(variantes.Count), s = (float)rnd.NextDouble() * rotas[r].L, dir = rnd.NextDouble() < 0.5 ? 1f : -1f,
                    v = 1.05f + (float)rnd.NextDouble() * 0.45f, lado = (float)(rnd.NextDouble() * 2 - 1) * 0.55f, fase = (float)rnd.NextDouble(),
                    escala = 0.96f + (float)rnd.NextDouble() * 0.08f,
                };
            }
            // dados nativos
            int np = 0; foreach (var ro in rotas) np += ro.p.Length;
            nPts = new NativeArray<float3>(np, Allocator.Persistent); nTan = new NativeArray<float3>(np, Allocator.Persistent);
            nS = new NativeArray<float>(np, Allocator.Persistent); nL = new NativeArray<float>(rotas.Count, Allocator.Persistent);
            nRota = new NativeArray<int2>(rotas.Count, Allocator.Persistent);
            int o = 0;
            for (int i = 0; i < rotas.Count; i++)
            {
                var ro = rotas[i]; nRota[i] = new int2(o, ro.p.Length); nL[i] = ro.L;
                for (int j = 0; j < ro.p.Length; j++) { nPts[o + j] = ro.p[j]; nTan[o + j] = ro.t[j]; nS[o + j] = ro.s[j]; }
                o += ro.p.Length;
            }
            nVar = new NativeArray<float2>(variantes.Count, Allocator.Persistent);
            for (int i = 0; i < variantes.Count; i++) nVar[i] = new float2(variantes[i].passo, variantes[i].altura);
            nPlanos = new NativeArray<float4>(6, Allocator.Persistent);
            nGente = new NativeArray<Pedestre>(gente, Allocator.Persistent);
            grade = new NativeParallelMultiHashMap<int, int>(Quantidade * 2, Allocator.Persistent);
            nLote = new NativeArray<int>(Quantidade, Allocator.Persistent); nInst = new NativeArray<Inst>(Quantidade, Allocator.Persistent);
            lotes = new Lote[variantes.Count * 3];
            nTodos = new NativeArray<Inst>(Quantidade, Allocator.Persistent);
            bufTodos = new GraphicsBuffer(GraphicsBuffer.Target.Structured, Quantidade, 32);
            for (int i = 0; i < variantes.Count; i++)
                for (int f = 0; f < 3; f++)
                {
                    var nv = variantes[i].niveis[f < 2 ? 0 : 1];
                    var lt = new Lote { nivel = nv, sombra = f == 0, dados = new NativeArray<Inst>(Quantidade, Allocator.Persistent), props = new MaterialPropertyBlock() };
                    lt.props.SetTexture("_VatPos", nv.pos); lt.props.SetTexture("_VatNrm", nv.nrm); lt.props.SetFloat("_Quadros", nv.quadros);
                    lt.props.SetBuffer("_Inst", bufTodos); lt.props.SetInt("_Base", 0);
                    lotes[i * 3 + f] = lt;
                    // reserva: câmera que desenhe sem o bloco de propriedades ainda acha um buffer (o Vulkan pulava o desenho com aviso)
                    if (f == 0) { variantes[i].mat.SetBuffer("_Inst", bufTodos); variantes[i].mat.SetTexture("_VatPos", nv.pos); variantes[i].mat.SetTexture("_VatNrm", nv.nrm); variantes[i].mat.SetFloat("_Quadros", nv.quadros); }
                }
        }

        static void Amostrar(Rota r, float s, out Vector3 p, out Vector3 t)
        {
            s = Mathf.Repeat(s, r.L);
            int lo = 0, hi = r.s.Length - 1;
            while (hi - lo > 1) { int m = (lo + hi) >> 1; if (r.s[m] <= s) lo = m; else hi = m; }
            float w = (s - r.s[lo]) / Mathf.Max(1e-4f, r.s[hi] - r.s[lo]);
            p = Vector3.Lerp(r.p[lo], r.p[hi], w);
            t = Vector3.Lerp(r.t[lo], r.t[hi], w).normalized;
        }

        void Update()
        {
            if (!pronto) return;
            var cam = Camera.main;
            if (cam == null) return;
            relogio.Restart();
            var olho = cam.transform.position;
            GeometryUtility.CalculateFrustumPlanes(cam, planos);
            for (int i = 0; i < 6; i++) nPlanos[i] = new float4(planos[i].normal, planos[i].distance);
            if (jogador == null) jogador = Jogador.Atual;
            var jog = jogador != null ? jogador.transform.position : new Vector3(9999f, 0f, 9999f);
            PipaVerse.GTA4.MultidaoChoque.Atual(out var choqueC, out var choqueR2);   // GTA4 EXE-01
            var job = new Passo
            {
                pts = nPts, tan = nTan, S = nS, L = nL, rota = nRota, var = nVar, planos = nPlanos, gente = nGente, lote = nLote, inst = nInst,
                dt = Time.deltaTime, d0 = RaioVazio * RaioVazio, dSombra = DistSombra * DistSombra, d1 = DistL1 * DistL1, d2 = DistL2 * DistL2,
                quadros = variantes[0].niveis[0].quadros, olho = olho, jog = jog,
                choque = choqueC, choqueRaio2 = choqueR2,
            };
            var h = job.Schedule(nGente.Length, 128);
            grade.Clear();
            h = new Grade { gente = nGente, grade = grade.AsParallelWriter() }.Schedule(nGente.Length, 256, h);
            h = new Separar { gente = nGente, grade = grade, dt = Time.deltaTime }.Schedule(nGente.Length, 128, h);
            h.Complete();
            bool[] comGenies = null;
#if GENIES_SDK
            var mg = MultidaoGenies.Instancia;
            if (mg != null && mg.Carregados > 0 && aPos != null)
            {
                for (int k = 0; k < nGente.Length; k++)
                {
                    var g = nGente[k]; aPos[k] = g.pos; aYaw[k] = g.yaw; aFase[k] = g.v;   // aFase leva a velocidade
                }
                mg.Atualizar(nGente.Length, v => variantes[v].ficha, k => nGente[k].variante, aPos, aYaw, aFase, olho);
                comGenies = mg.ComGenies;
            }
#endif
            foreach (var lt in lotes) lt.n = 0;
            for (int k = 0; k < nLote.Length; k++)
            {
                int l = nLote[k]; if (l < 0) continue;
                if (comGenies != null && comGenies[k]) continue;     // este está com o avatar Genies completo
                if ((k * 7919) % 1000 >= Mathf.RoundToInt(1000f * PipaVerse.GTA4.DiretorPopulacao.FatorPedestres)) continue;   // GTA4 POP-02
                var lt = lotes[l]; var d = lt.dados; d[lt.n++] = nInst[k];
            }
            var mundo = new Bounds(olho, Vector3.one * (DistL2 * 2.2f));
            if (!DesenharCopias) { MsCpu = (float)relogio.Elapsed.TotalMilliseconds; return; }
            // junta os lotes num buffer só
            int base0 = 0;
            for (int i = 0; i < lotes.Length; i++)
            {
                var lt = lotes[i]; if (lt.n == 0) continue;
                NativeArray<Inst>.Copy(lt.dados, 0, nTodos, base0, lt.n);
                lt.props.SetInt("_Base", base0); base0 += lt.n;
            }
            if (base0 > 0) bufTodos.SetData(nTodos, 0, 0, base0);
            for (int i = 0; i < lotes.Length; i++)
            {
                var lt = lotes[i]; if (lt.n == 0) continue;
                var v = variantes[i / 3]; var nv = lt.nivel;
                var rp = new RenderParams(v.mat)
                {
                    worldBounds = mundo, matProps = lt.props, layer = gameObject.layer,
                    shadowCastingMode = ShadowCastingMode.Off, receiveShadows = true,   // T04 (26/11): era lt.sombra ? On : Off
                };
                Graphics.RenderMeshPrimitives(rp, nv.malha, 0, lt.n);
            }
            MsCpu = (float)relogio.Elapsed.TotalMilliseconds;
        }

        void OnDestroy()
        {
            if (lotes != null) foreach (var lt in lotes) { if (lt.dados.IsCreated) lt.dados.Dispose(); }
            bufTodos?.Release(); if (nTodos.IsCreated) nTodos.Dispose();
            void L<T>(NativeArray<T> a) where T : struct { if (a.IsCreated) a.Dispose(); }
            L(nPts); L(nTan); L(nS); L(nL); L(nRota); L(nVar); L(nPlanos); L(nGente); L(nLote); L(nInst);
            if (grade.IsCreated) grade.Dispose();
        }

        /// <summary>Pedestres em volta de um ponto (para testes e para a troca por morador completo).</summary>
        public int ContarPerto(Vector3 p, float raio)
        {
            if (!pronto) return 0; int n = 0; float r2 = raio * raio;
            float3 q = p; foreach (var g in nGente) if (math.lengthsq(g.pos - q) < r2) n++;
            return n;
        }
        public bool Pronto => pronto;
        public int Total => gente != null ? gente.Length : 0;
        public int Variantes => variantes.Count;
    }
}
