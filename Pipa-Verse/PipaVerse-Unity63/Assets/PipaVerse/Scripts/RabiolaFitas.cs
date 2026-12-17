using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// 26/11/2026 (T05, Eduardo, APROVADO: "Todas as rabiolas do jogo, nas pipas, nas lojas, tudo; o que vai variar nas rabiolas das
    /// lojas são as cores"): a rabiola de FITAS — um fio fino com muitas fitas plásticas finas e compridas penduradas, como franja; em
    /// voo as fitas escorrem para trás formando um rastro franjado. Modelos aprovados (coordenador, Blender) em Resources/Pipa:
    /// <c>Rabiola_Fitas</c> (pedaço de 0,5 m: fio ao longo de +Y de y = 0 a 0,5, ponta presa em y = 0,5; 30 fitas de 1 cm × 22–42 cm
    /// escorrendo para −Y; 364 triângulos) e <c>Rabiola_Fitas_Inteira</c> (rabiola parada de 3,5 m, 212 fitas, 2684 triângulos).
    /// <para><b>Uma malha só</b> por rabiola, sem um objeto por fita e sem física por fita: a física é a da corrente que já existia
    /// (<see cref="Rabiola"/> nas pipas que voam, <see cref="CaudaFisica"/> nas pipas-modelo); aqui só o desenho. O pedaço é repetido a
    /// cada 0,5 m ao longo da corrente; cada fita sai do ponto da corrente onde está amarrada e escorre na direção
    /// <c>D = normalizar(baixo + a·k·|a|)</c>, com <c>a = vento − velocidade do ponto</c> (a velocidade relativa do ar ao contrário).
    /// Conta do <c>k</c> (<see cref="KAR"/>): fita de sacola de 15 µm, 1 cm × 30 cm, densidade 920 → massa 4,1·10⁻⁵ kg, peso
    /// 4,1·10⁻⁴ N; arrasto de atrito nas duas faces 0,5·1,2·Cf·2·0,003·u² com Cf = 0,02 → 7,2·10⁻⁵·u² N; arrasto/peso = 0,18·u².
    /// A 3 m/s a fita fica a 58° da vertical, a 7 m/s (o vento do jogo) a 84°: escorre para trás.</para>
    /// <para><b>LOD pela distância</b> (f = 788 px, a regra de pixels do jogo): as fitas estão a 0,5/30 = 1,67 cm uma da outra no fio;
    /// a distância em que esse vão dá 2 px é 788·0,0167/2 = 6,6 m. Até 6,6 m todas; até 13 m uma em duas; até 26 m uma em quatro; até
    /// 53 m uma em oito (as que ficam engrossam √k para a franja não afinar); além disso uma FAIXA (2 vértices por ponto da corrente,
    /// da largura média das fitas) — a <see cref="Rabiola"/> some a 160 m (110 na máquina fraca). 10% de folga para não piscar.</para>
    /// <para>Sem corrente (rabiola parada de loja/exposição): <see cref="Parada"/> usa a Rabiola_Fitas_Inteira; <see cref="Pendurada"/>
    /// e <see cref="Fixar"/> desenham uma corrente parada (pendurada na gravidade ou num caminho dado), redesenhada só quando o objeto
    /// mexe ou o LOD muda. Cor das fitas por <see cref="MaterialPropertyBlock"/>: um material compartilhado por todas.</para>
    /// <para>Também atende às chamadas que o T04 (pipa do jogador) faz: <see cref="Criar(Transform, Mesh, Material, AjustesPipaJogador, float)"/>,
    /// <see cref="Desenhar(Vector3[], int, Vector3, Vento, float)"/>, <see cref="Cores"/>, <see cref="Visivel"/>, <see cref="Destruir"/>.</para>
    /// A malha precisa de Read/Write no import (o coordenador grava isReadable no .meta); se não der para ler, <c>Criar</c> devolve nulo
    /// (um aviso só) e quem chamou fica com o desenho antigo.
    /// </summary>
    public class RabiolaFitas : MonoBehaviour
    {
        // ------------------------------------------------------------------ números (conta no resumo da classe)
        /// <summary>Distância focal em pixels (regra de pixels do jogo).</summary>
        public const float F_PX = 788f;
        /// <summary>Arrasto/peso da fita por (m/s)² (s²/m²).</summary>
        public const float KAR = 0.18f;
        /// <summary>Limites de LOD (m): todas / 1 em 2 / 1 em 4 / 1 em 8 / faixa.</summary>
        static readonly float[] LIMITE_LOD = { 6.6f, 13f, 26f, 53f };
        const int LOD_FAIXA = 4, MAX_PONTOS = 128;
        /// <summary>A fita deitada no chão fica este tanto (m) acima dele.</summary>
        const float FOLGA_CHAO = 0.003f;
        /// <summary>Chão sob a corrente: um raio por ponto a cada este tanto de segundos (só de perto, LOD 0–3).</summary>
        const float CHAO_CADA = 0.25f;

        /// <summary>Para onde as fitas escorrem nos modos parados.</summary>
        public enum DirecaoFitas { Ar, Tangente }

        // ------------------------------------------------------------------ molde (o pedaço do Blender, analisado uma vez por malha)
        class Molde
        {
            public Mesh fonte;
            /// <summary>Comprimento do fio do pedaço (repetição) e da malha no eixo comprido.</summary>
            public float compPeca, compMalha, larguraFaixa;
            public bool temFio;
            public int nFitas;
            public int[] ini, cnt;
            public float[] tieS, fitaLen;
            /// <summary>Vértices das fitas (juntos, fita a fita): distância da amarração ao longo da fita, lado (u) e espessura (w),
            /// centro da fileira (cu, cw) e a normal (nh = ao longo, nu, nw).</summary>
            public float[] h, u, w, cu, cw, nh, nu, nw;
            public Vector2[] uv;
            public int[][] tris;
            /// <summary>Fio: distância da ponta presa, lado, espessura, normal; triângulos.</summary>
            public float[] fs, fu, fw, fns, fnu, fnw;
            public Vector2[] fuv;
            public int[] ftris;
        }
        static readonly Dictionary<int, Molde> moldes = new Dictionary<int, Molde>();
        static Mesh malhaPadrao, malhaInteira;
        static GameObject prefabInteira;
        static bool tentouPadrao, avisou;
        static Material matFitaPadrao, matFioPadrao;
        static readonly Dictionary<int, Material> semFace = new Dictionary<int, Material>();

        // ------------------------------------------------------------------ estado
        Molde molde;
        Mesh dyn;
        MeshFilter mf;
        MeshRenderer mr;
        MaterialPropertyBlock mpb;
        Color corA = Color.white, corB = Color.white;
        bool tingir = true;
        float pecaLen, tremor = 0.035f, giro = 25f * Mathf.Deg2Rad;
        int maxVerts = 12000, maxPecas = 20;

        enum Modo { Livre, Fixo, Pendurada, Inteira }
        Modo modo = Modo.Livre;
        // topologia atual
        int lod = -1, pecas = -1, pontosFaixa = -1;
        Vector3[] V, N; Vector2[] UV;
        int[] keptPeca, keptFita;
        int nFioVerts;
        // corrente (mundo)
        readonly Vector3[] W = new Vector3[MAX_PONTOS], Wprev = new Vector3[MAX_PONTOS], vel = new Vector3[MAX_PONTOS];
        readonly Vector3[] T = new Vector3[MAX_PONTOS], Ld = new Vector3[MAX_PONTOS], D = new Vector3[MAX_PONTOS];
        readonly float[] arco = new float[MAX_PONTOS], chao = new float[MAX_PONTOS], velAr = new float[MAX_PONTOS];
        int nPrev = -1; float tPrev = -1f, chaoT = -10f;
        // modos parados
        Vector3[] fixoLocal; float penduradaLocal; DirecaoFitas dirFixa = DirecaoFitas.Ar; float achatar = 1f; Vector3 ventoFixo;
        Matrix4x4 ultimoM; bool desenhouParado;
        GameObject inteiraGo; Renderer inteiraR;

        // ------------------------------------------------------------------ API combinada (T05/T04)
        /// <summary>
        /// Cria a rabiola de fitas filha de <paramref name="pai"/>, com as fitas na cor <paramref name="cor"/>, para correntes de até
        /// <paramref name="comprimento"/> m. Nulo se o modelo Resources/Pipa/Rabiola_Fitas não existe ou não pode ser lido.
        /// </summary>
        public static RabiolaFitas Criar(Transform pai, Color cor, float comprimento)
        {
            var m = MalhaPadrao();
            if (m == null) return null;
            var mo = Analisar(m, true, 0.5f);
            if (mo == null) return null;
            var f = Novo(pai, mo, MaterialFita(null), mo.compPeca, comprimento, 12000);
            f.corA = f.corB = cor; f.AplicarCores();
            return f;
        }

        /// <summary>Cor das fitas (as duas metades alternadas ficam iguais).</summary>
        public Color Cor
        {
            get => corA;
            set { corA = corB = value; AplicarCores(); }
        }

        /// <summary>Duas cores alternadas por pedaço de 0,5 m (rabiola de duas cores).</summary>
        public void Cores(Color a, Color b)
        {
            if (!tingir) return;
            corA = a; corB = b; AplicarCores();
        }

        /// <summary>O desenho está na tela (para quem calcula a corrente só quando ela aparece).</summary>
        public bool NaTela => (mr != null && mr.enabled && mr.isVisible) || (inteiraR != null && inteiraR.isVisible);

        /// <summary>
        /// Monta a malha ao longo da corrente <paramref name="pontosMundo"/> (do nó da pipa até a ponta), com o vento do mundo
        /// <paramref name="ventoMundo"/> no lugar. Chamar todo quadro em que a corrente andou.
        /// </summary>
        public void Desenhar(IList<Vector3> pontosMundo, Vector3 ventoMundo)
        {
            if (pontosMundo == null) return;
            int n = Mathf.Min(pontosMundo.Count, MAX_PONTOS);
            if (n < 2) return;
            for (int i = 0; i < n; i++) W[i] = pontosMundo[i];
            modo = Modo.Livre;
            Deformar(n, ventoMundo, null, true, Time.time);
        }

        /// <summary>Rabiola parada de loja/exposição sem corrente: a Rabiola_Fitas_Inteira (3,5 m), presa na origem deste objeto.</summary>
        public void Parada() => Parada(0f);

        /// <summary>A Rabiola_Fitas_Inteira escalada para <paramref name="comprimento"/> m (0 = os 3,5 m do modelo).</summary>
        public void Parada(float comprimento)
        {
            modo = Modo.Inteira;
            if (mr != null) mr.enabled = false;
            if (inteiraGo == null)
            {
                if (prefabInteira == null) prefabInteira = Resources.Load<GameObject>("Pipa/Rabiola_Fitas_Inteira");
                if (prefabInteira == null) { Pendurada(comprimento > 0f ? comprimento : 2f); return; }
                inteiraGo = Instantiate(prefabInteira, transform, false);
                inteiraGo.name = "Rabiola_Fitas_Inteira";
                foreach (var t in inteiraGo.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = gameObject.layer;
                inteiraR = inteiraGo.GetComponentInChildren<Renderer>(true);
                if (inteiraR != null)
                {
                    inteiraR.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    var ms = inteiraR.sharedMaterials;
                    for (int i = 0; i < ms.Length; i++) ms[i] = EhFio(ms[i]) ? MaterialFio(ms[i]) : MaterialFita(ms[i]);
                    inteiraR.sharedMaterials = ms;
                }
            }
            // a ponta presa do modelo é o canto (menor X, maior Y) da caixa — medido no FBX: (1,00; 2,20; 0) — vai para a origem
            float esc = 1f;
            if (inteiraR != null)
            {
                var mfI = inteiraR.GetComponent<MeshFilter>();
                var b = mfI != null && mfI.sharedMesh != null ? mfI.sharedMesh.bounds : new Bounds(new Vector3(2.77f, 1.43f, -0.22f), new Vector3(3.53f, 1.54f, 0.49f));
                float compModelo = Mathf.Max(0.1f, b.size.x);
                esc = comprimento > 0f ? comprimento / compModelo : 1f;
                var rt = inteiraR.transform;
                inteiraGo.transform.localScale = Vector3.one * esc;
                var ancora = rt.TransformPoint(new Vector3(b.min.x, b.max.y, 0f));
                inteiraGo.transform.position += transform.position - ancora;
            }
            AplicarCores();
        }

        /// <summary>
        /// Rabiola parada pendurada na gravidade a partir da origem deste objeto, com <paramref name="comprimentoLocal"/> (na escala
        /// deste objeto: escalar o objeto encurta a rabiola sem afinar as fitas).
        /// </summary>
        public void Pendurada(float comprimentoLocal)
        {
            modo = Modo.Pendurada; penduradaLocal = Mathf.Max(0.02f, comprimentoLocal); dirFixa = DirecaoFitas.Ar; achatar = 1f; ventoFixo = Vector3.zero;
            if (mr != null) mr.enabled = true;
            desenhouParado = false; RedesenharParado();
        }

        /// <summary>
        /// Rabiola parada num caminho fixo (pontos no espaço deste objeto, da ponta presa à solta). <paramref name="dir"/> = Ar: as fitas
        /// caem na gravidade (com <paramref name="ventoMundo"/>, se houver); Tangente: deitadas ao longo do fio (no chão). <paramref name="achatarFitas"/>
        /// &lt; 1 achata a franja na vertical (rabiola deitada no chão).
        /// </summary>
        public void Fixar(IList<Vector3> pontosLocais, DirecaoFitas dir = DirecaoFitas.Ar, float achatarFitas = 1f, Vector3 ventoMundo = default)
        {
            if (pontosLocais == null || pontosLocais.Count < 2) return;
            fixoLocal = new Vector3[Mathf.Min(pontosLocais.Count, MAX_PONTOS)];
            for (int i = 0; i < fixoLocal.Length; i++) fixoLocal[i] = pontosLocais[i];
            modo = Modo.Fixo; dirFixa = dir; achatar = Mathf.Clamp01(achatarFitas); ventoFixo = ventoMundo;
            if (mr != null) mr.enabled = true;
            desenhouParado = false; RedesenharParado();
        }

        /// <summary>Parada (pendurada/fixa): redesenha já, no lugar e na escala atuais do objeto (quem mede a caixa logo depois de mover).</summary>
        public void Atualizar()
        {
            if (modo != Modo.Fixo && modo != Modo.Pendurada) return;
            desenhouParado = false; RedesenharParado();
        }

        public void Visivel(bool v) { if (gameObject.activeSelf != v) gameObject.SetActive(v); }

        public void Destruir() { if (this != null && gameObject != null) Destroy(gameObject); }

        void OnDestroy() { if (dyn != null) Destroy(dyn); }

        // ------------------------------------------------------------------ compatível com o T04 (pipa do jogador)
        /// <summary>Malha usada (a do Blender, inteira ou o pedaço).</summary>
        public Mesh Malha { get; private set; }
        /// <summary>Material pedido (nulo = o do modelo).</summary>
        public Material Material { get; private set; }
        /// <summary>Ajustes do jogador (nulo nas rabiolas dos NPCs, lojas e cenário).</summary>
        public AjustesPipaJogador Ajustes { get; private set; }
        /// <summary>A malha é a rabiola inteira (a corrente fica do tamanho dela); falso = pedaço repetido.</summary>
        public bool Inteira { get; private set; }
        /// <summary>Comprimento da malha (m) no eixo comprido.</summary>
        public float Comprimento => molde != null ? molde.compMalha : 0f;
        /// <summary>A malha já traz o fio (a linha da corrente pode sumir).</summary>
        public bool TemFio => molde != null && molde.temFio;

        /// <summary>
        /// (T04) Rabiola de fitas com a malha <paramref name="malha"/> (precisa ser legível) e o material <paramref name="material"/>.
        /// Nulo se a malha não serve: quem chama fica com os laços.
        /// </summary>
        public static RabiolaFitas Criar(Transform pai, Mesh malha, Material material, AjustesPipaJogador aj, float comprimentoMaxCorrente)
        {
            if (malha == null || pai == null) return null;
            if (!malha.isReadable) { Avisar($"a malha '{malha.name}' não é legível (Read/Write no import): fica o desenho antigo"); return null; }
            var mo = Analisar(malha, aj == null || aj.pontaPresaNoMaximo, aj != null ? Mathf.Max(0.05f, aj.espacamentoFitas) : 0.5f);
            if (mo == null) return null;
            bool inteira = mo.compMalha >= (aj != null ? aj.fracaoFitaInteira : 0.5f) * comprimentoMaxCorrente * 0.7f;
            var f = Novo(pai, mo, MaterialFita(material), inteira ? 1e6f : mo.compPeca, comprimentoMaxCorrente, aj != null ? Mathf.Max(mo.fonte.vertexCount, aj.maxVerticesFitas) : 12000);
            f.Malha = malha; f.Material = material; f.Ajustes = aj; f.Inteira = inteira;
            f.tingir = aj == null || aj.tingirFitas;
            if (aj != null) { f.tremor = aj.tremorFitas; f.giro = aj.giroFitas * Mathf.Deg2Rad; }
            return f;
        }

        /// <summary>(T04) Dobra a malha ao longo dos <paramref name="n"/> pontos (0 = presa na pipa), deslocada de <paramref name="delta"/>.</summary>
        public void Desenhar(Vector3[] pts, int n, Vector3 delta, Vento vento, float tempo)
        {
            if (pts == null || !isActiveAndEnabled) return;
            n = Mathf.Min(Mathf.Min(n, pts.Length), MAX_PONTOS);
            if (n < 2) return;
            for (int i = 0; i < n; i++) W[i] = pts[i] + delta;
            modo = Modo.Livre;
            Deformar(n, vento != null ? vento.Amostra(W[0]) : Vector3.zero, vento, true, tempo);
        }

        // ------------------------------------------------------------------ montagem
        static RabiolaFitas Novo(Transform pai, Molde mo, Material fita, float pecaLen, float compMax, int maxVerts)
        {
            var go = new GameObject("Rabiola");
            go.transform.SetParent(pai, false);
            go.layer = pai.gameObject.layer;
            var f = go.AddComponent<RabiolaFitas>();
            f.molde = mo; f.pecaLen = Mathf.Max(0.05f, pecaLen); f.maxVerts = Mathf.Max(1000, maxVerts);
            int porPeca = Mathf.Max(1, mo.fonte != null ? mo.fonte.vertexCount : 400);
            f.maxPecas = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(0.5f, compMax) / f.pecaLen) + 1, 1, Mathf.Max(1, f.maxVerts / porPeca));
            f.dyn = new Mesh { name = "rabiola_fitas" };
            f.dyn.MarkDynamic();
            f.mf = go.AddComponent<MeshFilter>(); f.mf.sharedMesh = f.dyn;
            f.mr = go.AddComponent<MeshRenderer>();
            f.mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            f.mr.sharedMaterials = new[] { fita, fita, MaterialFio(null) };
            f.mpb = new MaterialPropertyBlock();
            return f;
        }

        void AplicarCores()
        {
            if (mpb == null) mpb = new MaterialPropertyBlock();
            if (mr != null) { Tingir(mr, 0, corA); Tingir(mr, 1, corB); }
            if (inteiraR != null)
            {
                var ms = inteiraR.sharedMaterials;
                for (int i = 0; i < ms.Length; i++) if (!EhFio(ms[i])) Tingir(inteiraR, i, corA);
            }
        }

        void Tingir(Renderer r, int idx, Color c)
        {
            var ms = r.sharedMaterials;
            if (idx >= ms.Length) return;
            r.GetPropertyBlock(mpb, idx);
            mpb.SetColor("_BaseColor", c); mpb.SetColor("_Color", c);
            if (ms[idx] != null && ms[idx].IsKeywordEnabled("_EMISSION")) mpb.SetColor("_EmissionColor", c * 0.12f);   // sacola translúcida (PipaRealista)
            r.SetPropertyBlock(mpb, idx);
        }

        /// <summary>
        /// Renderizador da malha antiga que esta rabiola substitui (desligado, sem desenhar): o streaming dos setores liga e desliga os
        /// anéis por <see cref="Renderer.forceRenderingOff"/> na lista dele; as fitas seguem esse estado (nulo = sempre à mostra).
        /// </summary>
        [System.NonSerialized] public Renderer guia;
        bool temGuia;

        /// <summary>Segue a visibilidade do renderizador antigo <paramref name="r"/> (anel perto/médio do streaming).</summary>
        public void SeguirVisibilidade(Renderer r) { guia = r; temGuia = r != null; }

        void LateUpdate()
        {
            if (temGuia && mr != null)
            {
                bool some = guia != null && guia.forceRenderingOff;
                if (mr.forceRenderingOff != some) mr.forceRenderingOff = some;
                if (some) return;
            }
            if (modo == Modo.Fixo || modo == Modo.Pendurada) RedesenharParado();
        }

        /// <summary>Parado: redesenha só se o objeto mexeu ou o LOD mudou (nada por quadro além de uma conta de distância).</summary>
        void RedesenharParado()
        {
            var M = transform.localToWorldMatrix;
            int novoLod = desenhouParado ? LodPara(DistanciaCamera(transform.position), lod) : -1;
            if (desenhouParado && novoLod == lod && M == ultimoM) return;
            ultimoM = M;
            int n;
            if (modo == Modo.Pendurada)
            {
                float L = penduradaLocal * Mathf.Abs(transform.lossyScale.y);
                n = Mathf.Clamp(Mathf.CeilToInt(L / 0.1f) + 1, 2, MAX_PONTOS);
                var topo = transform.position;
                for (int i = 0; i < n; i++) W[i] = topo + Vector3.down * (L * i / (n - 1));
            }
            else
            {
                n = fixoLocal.Length;
                for (int i = 0; i < n; i++) W[i] = transform.TransformPoint(fixoLocal[i]);
            }
            nPrev = -1;
            Deformar(n, ventoFixo, null, false, 0f);
            desenhouParado = true;
        }

        static float DistanciaCamera(Vector3 p)
        {
            var cam = Camera.main;
            return cam != null ? Vector3.Distance(cam.transform.position, p) : 0f;
        }

        static int LodPara(float d, int atual)
        {
            int n = 0;
            while (n < LIMITE_LOD.Length && d > LIMITE_LOD[n]) n++;
            // folga de 10% em volta do limite para não piscar
            if (atual >= 0 && n != atual)
            {
                int lim = Mathf.Min(n, atual);
                if (lim < LIMITE_LOD.Length && Mathf.Abs(d - LIMITE_LOD[lim]) < LIMITE_LOD[lim] * 0.1f) return atual;
            }
            return n;
        }

        // ------------------------------------------------------------------ desenho
        void Deformar(int n, Vector3 vento, Vento campo, bool animar, float tempo)
        {
            if (molde == null || dyn == null) return;
            // comprimento e referenciais da corrente
            arco[0] = 0f;
            for (int i = 0; i < n; i++)
            {
                var t = i < n - 1 ? W[i + 1] - W[i] : W[i] - W[i - 1];
                T[i] = t.sqrMagnitude > 1e-10f ? t.normalized : (i > 0 ? T[i - 1] : Vector3.down);
                if (i > 0) arco[i] = arco[i - 1] + (W[i] - W[i - 1]).magnitude;
            }
            float L = arco[n - 1];
            // lado: transporte paralelo a partir do lado do objeto (gira com a pipa, sem tranco ao longo da corrente)
            var refL = transform.right;
            var l0 = refL - T[0] * Vector3.Dot(refL, T[0]);
            if (l0.sqrMagnitude < 1e-6f) { refL = transform.forward; l0 = refL - T[0] * Vector3.Dot(refL, T[0]); }
            if (l0.sqrMagnitude < 1e-6f) l0 = Vector3.Cross(T[0], Vector3.forward);
            Ld[0] = l0.normalized;
            for (int i = 1; i < n; i++)
            {
                var l = Ld[i - 1] - T[i] * Vector3.Dot(Ld[i - 1], T[i]);
                Ld[i] = l.sqrMagnitude > 1e-8f ? l.normalized : Ld[i - 1];
            }
            // velocidade de cada ponto (média suave) e direção em que as fitas escorrem
            float agora = Time.time, dt = agora - tPrev;
            bool novo = nPrev != n || tPrev < 0f;
            if (!novo && dt > 1e-4f)
            {
                float k = 1f - Mathf.Exp(-dt / 0.12f);
                for (int i = 0; i < n; i++)
                {
                    var v = (W[i] - Wprev[i]) / dt;
                    if (v.sqrMagnitude > 2500f) v = vel[i];   // teleporte
                    vel[i] = Vector3.Lerp(vel[i], v, k);
                }
            }
            else if (novo) for (int i = 0; i < n; i++) vel[i] = Vector3.zero;
            if (novo || dt > 1e-4f) { for (int i = 0; i < n; i++) Wprev[i] = W[i]; tPrev = agora; nPrev = n; }
            var wv = vento;
            for (int i = 0; i < n; i++)
            {
                if (modo != Modo.Livre && dirFixa == DirecaoFitas.Tangente) { D[i] = T[i]; velAr[i] = 0f; continue; }
                if (campo != null && (i & 3) == 0) { wv = campo.Amostra(W[i]); wv += campo.Turbulencia(W[i], wv); }   // o vento muda devagar ao longo da corrente: 1 amostra a cada 4 pontos (01/12/2026: com o vento miúdo)
                var a = wv - vel[i]; float u = a.magnitude;
                velAr[i] = u;
                var d = Vector3.down + a * (KAR * u);
                D[i] = d.sqrMagnitude > 1e-8f ? d.normalized : Vector3.down;
            }
            // LOD
            float dc = Mathf.Min(DistanciaCamera(W[0]), Mathf.Min(DistanciaCamera(W[n / 2]), DistanciaCamera(W[n - 1])));
            int novoLod = LodPara(dc, lod);
            int pc = novoLod == LOD_FAIXA ? 0 : Mathf.Clamp(Mathf.CeilToInt((L - 1e-4f) / pecaLen), 1, maxPecas);
            if (novoLod != lod || pc != pecas || (novoLod == LOD_FAIXA && n != pontosFaixa)) Montar(novoLod, pc, n);
            // chão sob a corrente (a fita deita nele em vez de atravessar)
            bool olharChao = lod <= 3 && (modo != Modo.Livre || agora - chaoT > CHAO_CADA || novo);
            if (olharChao)
            {
                chaoT = agora;
                int mask = Tri.MascaraCenario;
                for (int i = 0; i < n; i++)
                    chao[i] = Physics.Raycast(W[i] + Vector3.up * 0.3f, Vector3.down, out var hit, 0.3f + molde.larguraFaixa * 1.6f + 0.1f, mask, QueryTriggerInteraction.Ignore)
                        ? hit.point.y + FOLGA_CHAO : float.NegativeInfinity;
            }
            else if (lod > 3) for (int i = 0; i < n; i++) chao[i] = float.NegativeInfinity;
            var M = transform.worldToLocalMatrix;
            if (lod == LOD_FAIXA) DesenharFaixa(n, M, animar, tempo);
            else DesenharFitas(n, L, M, animar, tempo);
            dyn.vertices = V;
            dyn.normals = N;
            dyn.RecalculateBounds();
        }

        /// <summary>Nova topologia (LOD ou número de pedaços mudou): só aqui se aloca.</summary>
        void Montar(int novoLod, int pc, int n)
        {
            lod = novoLod; pecas = pc; pontosFaixa = n;
            var mo = molde;
            var tA = new List<int>(); var tB = new List<int>(); var tF = new List<int>();
            if (lod == LOD_FAIXA)
            {
                V = new Vector3[n * 2]; N = new Vector3[n * 2]; UV = new Vector2[n * 2];
                for (int i = 0; i < n; i++) { UV[2 * i] = new Vector2(0.5f, 1f); UV[2 * i + 1] = new Vector2(0.5f, 0f); }
                for (int i = 0; i < n - 1; i++) { int a = 2 * i; tA.Add(a); tA.Add(a + 2); tA.Add(a + 1); tA.Add(a + 1); tA.Add(a + 2); tA.Add(a + 3); }
                keptPeca = keptFita = new int[0]; nFioVerts = 0;
            }
            else
            {
                int k = 1 << lod;
                var kp = new List<int>(); var kf = new List<int>();
                int nv = 0;
                for (int p = 0; p < pc; p++)
                    for (int f = 0; f < mo.nFitas; f++)
                        if (f % k == 0) { kp.Add(p); kf.Add(f); nv += mo.cnt[f]; }
                nFioVerts = mo.temFio ? mo.fs.Length : 0;
                int total = nv + nFioVerts * pc;
                V = new Vector3[total]; N = new Vector3[total]; UV = new Vector2[total];
                keptPeca = kp.ToArray(); keptFita = kf.ToArray();
                int o = 0;
                for (int q = 0; q < keptFita.Length; q++)
                {
                    int f = keptFita[q]; var alvo = (keptPeca[q] & 1) == 0 ? tA : tB;
                    foreach (int t in mo.tris[f]) alvo.Add(o + t);
                    if (mo.uv != null) System.Array.Copy(mo.uv, mo.ini[f], UV, o, mo.cnt[f]);
                    o += mo.cnt[f];
                }
                for (int p = 0; p < pc && nFioVerts > 0; p++)
                {
                    foreach (int t in mo.ftris) tF.Add(o + t);
                    if (mo.fuv != null) System.Array.Copy(mo.fuv, 0, UV, o, nFioVerts);
                    o += nFioVerts;
                }
            }
            dyn.Clear();
            dyn.indexFormat = V.Length > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            dyn.vertices = V; dyn.normals = N; dyn.uv = UV;
            dyn.subMeshCount = 3;
            dyn.SetTriangles(tA, 0, false); dyn.SetTriangles(tB, 1, false); dyn.SetTriangles(tF, 2, false);
        }

        /// <summary>Ponto, tangente, lado, direção das fitas, vento relativo e chão na distância <paramref name="S"/> da ponta presa.</summary>
        void NaCorrente(float S, int n, ref int j, out Vector3 P, out Vector3 Tt, out Vector3 Lt, out Vector3 Dt, out float ar, out float ch)
        {
            while (j < n - 2 && arco[j + 1] < S) j++;
            while (j > 0 && arco[j] > S) j--;
            float seg = Mathf.Max(1e-5f, arco[j + 1] - arco[j]);
            float x = Mathf.Clamp01((S - arco[j]) / seg);
            P = Vector3.LerpUnclamped(W[j], W[j + 1], x);
            Tt = Vector3.Lerp(T[j], T[j + 1], x);
            Lt = Vector3.Lerp(Ld[j], Ld[j + 1], x);
            Dt = Vector3.Lerp(D[j], D[j + 1], x).normalized;
            ar = Mathf.Lerp(velAr[j], velAr[j + 1], x);
            ch = Mathf.Max(chao[j], chao[j + 1]);
        }

        void DesenharFitas(int n, float L, Matrix4x4 M, bool animar, float tempo)
        {
            var mo = molde;
            int k = 1 << lod;
            // 11/12/2026 (Eduardo, item 19: "as rabiolas do céu parecem uma fita preta grossa; têm que ser finas como a rabiola de fitas
            // nova do Blender"): as fitas que ficam de longe NÃO engrossam mais (antes √k: 2× a 13–26 m e 2,8× a 26–53 m) — têm a
            // largura da fita do Blender em toda distância
            float larg = 1f;
            int o = 0, j = 0;
            var fim = W[n - 1];
            for (int q = 0; q < keptFita.Length; q++)
            {
                int f = keptFita[q], p = keptPeca[q], i0 = mo.ini[f], c = mo.cnt[f];
                float S = p * pecaLen + mo.tieS[f];
                if (S > L)
                {
                    // corrente mais curta que este pedaço: a fita some (triângulos de área zero na ponta)
                    var fl = M.MultiplyPoint3x4(fim);
                    for (int v = 0; v < c; v++) { V[o + v] = fl; N[o + v] = Vector3.up; }
                    o += c; continue;
                }
                NaCorrente(S, n, ref j, out var P, out _, out var Lt, out var Df, out float ar, out float ch);
                if (modo != Modo.Livre && achatar < 1f)
                {
                    // deitada no chão: o lado é horizontal e a franja é achatada na vertical
                    var lh = Vector3.Cross(Vector3.up, Df);
                    if (lh.sqrMagnitude > 1e-6f) Lt = lh;
                }
                var B1 = Lt - Df * Vector3.Dot(Lt, Df);
                B1 = B1.sqrMagnitude > 1e-8f ? B1.normalized : Vector3.Cross(Df, Vector3.forward).normalized;
                var B2 = Vector3.Cross(Df, B1);
                float amp = animar ? 0.15f + 0.85f * Mathf.Clamp01(ar / 6f) : 0f;
                float fase = f * 1.7f + p * 0.9f, lenF = Mathf.Max(0.01f, mo.fitaLen[f]);
                for (int v = 0; v < c; v++)
                {
                    int s = i0 + v;
                    float h = mo.h[s];
                    float uu = mo.cu[s] + (mo.u[s] - mo.cu[s]) * larg, ww = (mo.cw[s] + (mo.w[s] - mo.cw[s]) * larg) * achatar;
                    float nuu = mo.nu[s], nww = mo.nw[s];
                    if (amp > 0f)
                    {
                        // a fita gira e tremula no vento, mais na ponta solta (a amarração não mexe)
                        float r = h / lenF;
                        float a = giro * amp * r * Mathf.Sin(tempo * 7.3f + fase + h * 5f);
                        float ca = Mathf.Cos(a), sa = Mathf.Sin(a);
                        float u2 = uu * ca - ww * sa; ww = uu * sa + ww * ca; uu = u2;
                        float n2 = nuu * ca - nww * sa; nww = nuu * sa + nww * ca; nuu = n2;
                        uu += tremor * amp * r * Mathf.Sin(tempo * 9.1f + fase * 1.3f + h * 7f);
                    }
                    var pos = P + Df * h + B1 * uu + B2 * ww;
                    if (pos.y < ch) pos.y = ch;   // deita no chão
                    V[o + v] = M.MultiplyPoint3x4(pos);
                    N[o + v] = M.MultiplyVector(B1 * nuu - Df * mo.nh[s] + B2 * nww);
                }
                o += c;
            }
            // o fio de cada pedaço segue a corrente
            for (int p = 0; p < pecas && nFioVerts > 0; p++)
            {
                j = 0;
                for (int v = 0; v < nFioVerts; v++)
                {
                    float S = Mathf.Min(p * pecaLen + mo.fs[v], L);
                    NaCorrente(S, n, ref j, out var P, out var Tt, out var Lt, out _, out _, out _);
                    var Nn = Vector3.Cross(Tt, Lt);
                    V[o + v] = M.MultiplyPoint3x4(P + Lt * mo.fu[v] + Nn * mo.fw[v]);
                    N[o + v] = M.MultiplyVector(Lt * mo.fnu[v] - Tt * mo.fns[v] + Nn * mo.fnw[v]);
                }
                o += nFioVerts;
            }
        }

        /// <summary>Muito longe: uma faixa da largura média das fitas, escorrendo como elas.</summary>
        void DesenharFaixa(int n, Matrix4x4 M, bool animar, float tempo)
        {
            float lf = molde.larguraFaixa;
            // 01/12/2026 (bug 12): na corrente livre (pipa no ar) a faixa fica de frente para a câmera e tremula. Antes era o plano
            // da corrente com a franja (de W até W + D·lf): vista de lado, ou com as fitas escorrendo ao longo da corrente (vento
            // forte, D quase igual a T), virava um risco de largura zero — de longe a rabiola parecia uma linha dura. Agora: a franja
            // projetada na tela (a parte de D·lf de lado na tela, perpendicular à corrente e à vista), nunca mais fina que FAIXA_MIN
            // da largura das fitas, e o mesmo tremor das fitas de perto (largura e lado no ritmo do vento relativo). Parada (loja,
            // fio) fica como era: só é redesenhada quando o objeto mexe, e uma faixa virada para a câmera ficaria velha.
            var cam = modo == Modo.Livre ? Camera.main : null;
            if (cam == null)
            {
                for (int i = 0; i < n; i++)
                {
                    var nn = Vector3.Cross(T[i], D[i]);
                    nn = nn.sqrMagnitude > 1e-8f ? nn.normalized : Ld[i];
                    var a = W[i]; var b = W[i] + D[i] * lf;
                    V[2 * i] = M.MultiplyPoint3x4(a); V[2 * i + 1] = M.MultiplyPoint3x4(b);
                    N[2 * i] = N[2 * i + 1] = M.MultiplyVector(nn);
                }
                return;
            }
            var olho = cam.transform.position;
            // 11/12/2026 (item 19): de longe a faixa é FINA — da largura de uma fita (1 cm) ou de 1 px na tela, o que for maior; antes
            // era a franja inteira (até a largura média das fitas, ~0,3 m, nunca menos de 35% dela) e, contra o sol, virava a fita
            // preta grossa. A normal fica do lado do sol (a fita de sacola é fina: o sol passa por ela), senão de costas ela fica preta.
            var sol = RenderSettings.sun != null ? -RenderSettings.sun.transform.forward : Vector3.up;
            float pxM = Vector3.Distance(olho, W[n / 2 < n ? n / 2 : 0]) / F_PX;
            float espalha = 0.5f * Mathf.Max(LARGURA_FITA, pxM);
            for (int i = 0; i < n; i++)
            {
                var vista = olho - W[i];
                var lado = Vector3.Cross(T[i], vista);
                lado = lado.sqrMagnitude > 1e-8f ? lado.normalized : Ld[i];
                float d = 0f;   // 11/12/2026 (item 19): sem a franja de lado (só a fita fina)
                float e = espalha, desvio = 0f;
                if (animar)
                {
                    float amp = 0.15f + 0.85f * Mathf.Clamp01(velAr[i] / 6f), fase = i * 0.9f;
                    e *= 1f + 0.35f * amp * Mathf.Sin(tempo * 7.3f + fase);
                    desvio = (tremor + 0.12f * lf) * amp * Mathf.Sin(tempo * 9.1f + fase * 1.3f);
                }
                float lo = Mathf.Min(0f, d) - e + desvio, hi = Mathf.Max(0f, d) + e + desvio;
                var nn = vista - T[i] * Vector3.Dot(vista, T[i]);
                nn = nn.sqrMagnitude > 1e-8f ? nn.normalized : Vector3.Cross(T[i], lado);
                if (Vector3.Dot(nn, sol) < 0f) nn = -nn;   // 11/12/2026 (item 19): o lado aceso, nunca a sombra preta
                V[2 * i] = M.MultiplyPoint3x4(W[i] + lado * lo); V[2 * i + 1] = M.MultiplyPoint3x4(W[i] + lado * hi);
                N[2 * i] = N[2 * i + 1] = M.MultiplyVector(nn);
            }
        }
        /// <summary>01/12/2026 (bug 12): a faixa de longe nunca fica mais fina que esta fração da largura média das fitas.</summary>
        const float FAIXA_MIN = 0.35f;
        /// <summary>11/12/2026 (item 19): largura (m) de uma fita da rabiola do Blender (1 cm × 30 cm): a faixa de longe nunca é mais larga que isto + 1 px.</summary>
        const float LARGURA_FITA = 0.01f;

        // ------------------------------------------------------------------ recursos
        static void Avisar(string s) { if (avisou) return; avisou = true; Debug.LogWarning("[RabiolaFitas] " + s); }

        /// <summary>A malha do pedaço (Resources/Pipa/Rabiola_Fitas), juntando as peças do modelo no referencial da raiz.</summary>
        static Mesh MalhaPadrao()
        {
            if (tentouPadrao) return malhaPadrao;
            tentouPadrao = true;
            var pf = Resources.Load<GameObject>("Pipa/Rabiola_Fitas");
            if (pf != null)
            {
                var lista = new List<CombineInstance>();
                bool legivel = true;
                var inv = pf.transform.worldToLocalMatrix;
                foreach (var m in pf.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (m.sharedMesh == null) continue;
                    if (!m.sharedMesh.isReadable) { legivel = false; break; }
                    lista.Add(new CombineInstance { mesh = m.sharedMesh, transform = inv * m.transform.localToWorldMatrix });
                    var rd = m.GetComponent<Renderer>();
                    if (rd != null)
                        foreach (var mt in rd.sharedMaterials)
                        {
                            if (mt == null) continue;
                            if (EhFio(mt)) { if (matFioPadrao == null) matFioPadrao = mt; }
                            else if (matFitaPadrao == null) matFitaPadrao = MaterialFita(mt);
                        }
                }
                if (legivel && lista.Count > 0)
                {
                    malhaPadrao = new Mesh { name = "Rabiola_Fitas_peca" };
                    malhaPadrao.CombineMeshes(lista.ToArray(), true, true);
                    malhaPadrao.RecalculateBounds();
                }
                else if (!legivel) Avisar("Rabiola_Fitas sem Read/Write no import: as rabiolas ficam com o desenho antigo");
            }
            if (malhaPadrao == null)
            {
                var m = Resources.Load<Mesh>("Pipa/Rabiola_Fitas");
                if (m != null && m.isReadable) malhaPadrao = m;
                else if (pf == null) Avisar("falta Resources/Pipa/Rabiola_Fitas: as rabiolas ficam com o desenho antigo");
            }
            return malhaPadrao;
        }

        /// <summary>O modelo de fitas pode ser usado (existe e é legível).</summary>
        public static bool Disponivel => MalhaPadrao() != null;

        static bool EhFio(Material m) => m != null && m.name.ToLowerInvariant().Contains("fio");

        /// <summary>Material das fitas: o do modelo (ou o pedido) com as duas faces (a fita é uma folha só); um por material de origem.</summary>
        static Material MaterialFita(Material origem)
        {
            if (origem == null)
            {
                if (matFitaPadrao != null) return matFitaPadrao;
                MalhaPadrao();
                if (matFitaPadrao != null) return matFitaPadrao;
                return matFitaPadrao = PipaRealista.MaterialTira(Color.white);   // tira de sacola aprovada (sem o material do modelo)
            }
            int id = origem.GetInstanceID();
            if (semFace.TryGetValue(id, out var m) && m != null) return m;
            m = new Material(origem) { name = origem.name + "_duas_faces" };
            if (m.HasProperty("_Cull")) m.SetFloat("_Cull", 0f);
            m.doubleSidedGI = true;
            semFace[id] = m;
            return m;
        }

        static Material MaterialFio(Material origem)
        {
            if (origem != null) return origem;
            if (matFioPadrao != null) return matFioPadrao;
            MalhaPadrao();
            return matFioPadrao != null ? matFioPadrao : matFioPadrao = Pipa.MaterialLit(new Color(0.85f, 0.83f, 0.78f), 0.3f);
        }

        /// <summary>
        /// Analisa o pedaço: eixo comprido (o fio), ponta presa (maior coordenada se <paramref name="presaMax"/>), fio = ilhas finas
        /// (&lt; 4 mm de lado) ao longo do pedaço; fitas = as outras ilhas, cada uma com a amarração (o vértice mais perto da ponta
        /// presa) e as fileiras de vértices (para engrossar de longe). Uma vez por malha.
        /// </summary>
        static Molde Analisar(Mesh m, bool presaMax, float espacSemFio)
        {
            if (m == null || !m.isReadable) return null;
            int chave = m.GetInstanceID() * 2 + (presaMax ? 1 : 0);
            if (moldes.TryGetValue(chave, out var pronto)) return pronto;
            var v = m.vertices; var nr = m.normals; var uv = m.uv; var tri = m.triangles;
            int nv = v.Length;
            if (nv < 3 || tri.Length < 3) return null;
            if (nr == null || nr.Length != nv) { var tmp = Instantiate(m); tmp.RecalculateNormals(); nr = tmp.normals; Destroy(tmp); }
            var b = m.bounds; var e = b.extents;
            int a = e.x >= e.y && e.x >= e.z ? 0 : e.y >= e.z ? 1 : 2;
            int a1 = a == 1 ? 0 : a == 0 ? 1 : 0, a2 = 3 - a - a1;
            var R2 = Vector3.zero; R2[a] = presaMax ? 1f : -1f;   // aponta para a ponta presa ("cima" do pedaço)
            var R1 = Vector3.zero; R1[a1] = 1f; var R3 = Vector3.zero; R3[a2] = 1f;
            // a mão do referencial (R1, R2, R3) tem que ser a de (B1, −D, B2): senão os triângulos viram do avesso
            if (Vector3.Dot(Vector3.Cross(R1, R2), R3) < 0f) R1 = -R1;
            float topo = presaMax ? b.max[a] : -b.min[a];
            // ilhas
            var pai = new int[nv]; for (int i = 0; i < nv; i++) pai[i] = i;
            int Raiz(int x) { while (pai[x] != x) { pai[x] = pai[pai[x]]; x = pai[x]; } return x; }
            for (int t = 0; t < tri.Length; t += 3) { int r0 = Raiz(tri[t]); pai[Raiz(tri[t + 1])] = r0; pai[Raiz(tri[t + 2])] = r0; }
            // vértices na mesma posição (costura de UV/normal) contam juntos
            var porPos = new Dictionary<Vector3Int, int>();
            for (int i = 0; i < nv; i++)
            {
                var k = Vector3Int.RoundToInt(v[i] * 2000f);
                if (porPos.TryGetValue(k, out int o)) pai[Raiz(i)] = Raiz(o); else porPos[k] = i;
            }
            var ilhas = new Dictionary<int, List<int>>();
            for (int i = 0; i < nv; i++) { int r = Raiz(i); if (!ilhas.TryGetValue(r, out var l)) ilhas[r] = l = new List<int>(); l.Add(i); }
            float S(int i) => topo - Vector3.Dot(v[i], R2);
            float U(int i) => Vector3.Dot(v[i], R1);
            float Wc(int i) => Vector3.Dot(v[i], R3);
            float compMalha = Mathf.Max(1e-3f, e[a] * 2f);
            var fios = new List<List<int>>(); var fitas = new List<List<int>>();
            foreach (var l in ilhas.Values)
            {
                float smin = float.MaxValue, smax = float.MinValue, umin = float.MaxValue, umax = float.MinValue, wmin = float.MaxValue, wmax = float.MinValue;
                foreach (int i in l) { float s = S(i), uu = U(i), ww = Wc(i); smin = Mathf.Min(smin, s); smax = Mathf.Max(smax, s); umin = Mathf.Min(umin, uu); umax = Mathf.Max(umax, uu); wmin = Mathf.Min(wmin, ww); wmax = Mathf.Max(wmax, ww); }
                bool fino = umax - umin < 0.008f && wmax - wmin < 0.008f && smax - smin > 0.3f * compMalha;
                (fino ? fios : fitas).Add(l);
            }
            var mo = new Molde { fonte = m, compMalha = compMalha };
            // eixo do fio (centro do lado) e comprimento do pedaço
            float u0 = 0f, w0 = 0f; int cnt0 = 0; float compFio = 0f;
            foreach (var l in fios) { float smin = float.MaxValue, smax = float.MinValue; foreach (int i in l) { u0 += U(i); w0 += Wc(i); cnt0++; smin = Mathf.Min(smin, S(i)); smax = Mathf.Max(smax, S(i)); } compFio = Mathf.Max(compFio, smax); }
            if (cnt0 == 0)
                for (int i = 0; i < nv; i++) if (S(i) < compMalha * 0.02f) { u0 += U(i); w0 += Wc(i); cnt0++; }
            if (cnt0 > 0) { u0 /= cnt0; w0 /= cnt0; }
            mo.temFio = fios.Count > 0;
            mo.compPeca = mo.temFio && compFio > 0.05f ? compFio : Mathf.Max(0.05f, espacSemFio);
            // fitas, da mais perto da ponta presa para a mais longe
            var lista = new List<(float tie, List<int> vs)>();
            foreach (var l in fitas) { float smin = float.MaxValue; foreach (int i in l) smin = Mathf.Min(smin, S(i)); lista.Add((smin, l)); }
            lista.Sort((x, y) => x.tie.CompareTo(y.tie));
            int total = 0; foreach (var x in lista) total += x.vs.Count;
            mo.nFitas = lista.Count;
            mo.ini = new int[mo.nFitas]; mo.cnt = new int[mo.nFitas]; mo.tieS = new float[mo.nFitas]; mo.fitaLen = new float[mo.nFitas]; mo.tris = new int[mo.nFitas][];
            mo.h = new float[total]; mo.u = new float[total]; mo.w = new float[total]; mo.cu = new float[total]; mo.cw = new float[total];
            mo.nh = new float[total]; mo.nu = new float[total]; mo.nw = new float[total];
            mo.uv = uv != null && uv.Length == nv ? new Vector2[total] : null;
            var novoIdx = new int[nv]; for (int i = 0; i < nv; i++) novoIdx[i] = -1;
            int o2 = 0; float somaLen = 0f;
            for (int f = 0; f < lista.Count; f++)
            {
                var vs = lista[f].vs; float tie = lista[f].tie;
                vs.Sort((x, y) => S(x).CompareTo(S(y)));
                mo.ini[f] = o2; mo.cnt[f] = vs.Count; mo.tieS[f] = tie;
                // fileiras: vértices a menos de 4 mm um do outro ao longo da fita
                int r0 = 0;
                for (int q = 0; q <= vs.Count; q++)
                {
                    if (q < vs.Count && (q == r0 || S(vs[q]) - S(vs[q - 1]) < 0.004f)) continue;
                    float cu = 0f, cw = 0f; for (int z = r0; z < q; z++) { cu += U(vs[z]) - u0; cw += Wc(vs[z]) - w0; }
                    cu /= Mathf.Max(1, q - r0); cw /= Mathf.Max(1, q - r0);
                    for (int z = r0; z < q; z++) { mo.cu[o2 + z] = cu; mo.cw[o2 + z] = cw; }
                    r0 = q;
                }
                float len = 0f;
                for (int q = 0; q < vs.Count; q++)
                {
                    int i = vs[q], d = o2 + q;
                    novoIdx[i] = q;
                    mo.h[d] = S(i) - tie; mo.u[d] = U(i) - u0; mo.w[d] = Wc(i) - w0;
                    mo.nh[d] = Vector3.Dot(nr[i], R2); mo.nu[d] = Vector3.Dot(nr[i], R1); mo.nw[d] = Vector3.Dot(nr[i], R3);
                    if (mo.uv != null) mo.uv[d] = uv[i];
                    len = Mathf.Max(len, mo.h[d]);
                }
                mo.fitaLen[f] = len; somaLen += len;
                var tl = new List<int>();
                var dentro = new HashSet<int>(vs);
                for (int t = 0; t < tri.Length; t += 3)
                    if (dentro.Contains(tri[t])) { tl.Add(novoIdx[tri[t]]); tl.Add(novoIdx[tri[t + 1]]); tl.Add(novoIdx[tri[t + 2]]); }
                mo.tris[f] = tl.ToArray();
                o2 += vs.Count;
            }
            mo.larguraFaixa = lista.Count > 0 ? somaLen / lista.Count : 0.3f;
            // fio (todas as ilhas finas juntas)
            var fv = new List<int>(); foreach (var l in fios) fv.AddRange(l);
            mo.fs = new float[fv.Count]; mo.fu = new float[fv.Count]; mo.fw = new float[fv.Count];
            mo.fns = new float[fv.Count]; mo.fnu = new float[fv.Count]; mo.fnw = new float[fv.Count];
            mo.fuv = uv != null && uv.Length == nv ? new Vector2[fv.Count] : null;
            var idxF = new Dictionary<int, int>();
            for (int q = 0; q < fv.Count; q++)
            {
                int i = fv[q]; idxF[i] = q;
                mo.fs[q] = S(i); mo.fu[q] = U(i) - u0; mo.fw[q] = Wc(i) - w0;
                mo.fns[q] = Vector3.Dot(nr[i], R2); mo.fnu[q] = Vector3.Dot(nr[i], R1); mo.fnw[q] = Vector3.Dot(nr[i], R3);
                if (mo.fuv != null) mo.fuv[q] = uv[i];
            }
            var ft = new List<int>();
            for (int t = 0; t < tri.Length; t += 3)
                if (idxF.TryGetValue(tri[t], out int x0) && idxF.TryGetValue(tri[t + 1], out int x1) && idxF.TryGetValue(tri[t + 2], out int x2)) { ft.Add(x0); ft.Add(x1); ft.Add(x2); }
            mo.ftris = ft.ToArray();
            moldes[chave] = mo;
            return mo;
        }
    }
}
