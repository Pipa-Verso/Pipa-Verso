using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// 12/12/2026 (T1, Sistema de Fatear §3, documento do Eduardo): a parte da linha que fica na mão depois do corte — do carretel até
    /// a ponta arrebentada. É uma corda de verdade (verlet em passo fixo de 1/60 s, o mesmo resultado a 30 ou 60 fps): começa
    /// exatamente onde a linha estava no quadro do corte (nada salta nem é recriado reto), com a velocidade que tinha, cai com a
    /// gravidade, é levada pelo vento, deita no chão e pode ser recolhida (Espaço segurado, <see cref="Recolher"/>) até zerar.
    /// Largada (o jogador andou além do comprimento dela, <see cref="Largar"/>), fica no chão e some só depois de pousada.
    /// Classe simples (não é MonoBehaviour): quem dá o passo é a <see cref="Pipa"/> dona (Pipa.Update), todo quadro.
    /// </summary>
    public class TrechoLinha
    {
        /// <summary>Pontos da corda (0 = mão/carretel, N−1 = ponta arrebentada).</summary>
        public const int N = 24;
        /// <summary>Passo fixo da simulação (s).</summary>
        const float PASSO = 1f / 60f;
        /// <summary>O passo fixo (s), para quem calcula velocidades iniciais.</summary>
        public const float PASSO_PUBLICO = PASSO;
        /// <summary>Iterações das restrições de comprimento por passo (nas duas direções).</summary>
        const int ITER = 8;
        /// <summary>Fração da gravidade (a linha é leve: faz barriga, cai devagar como a sobra da avoada).</summary>
        public float peso = 0.5f;
        /// <summary>Quanto o ar puxa a corda para a velocidade do vento (1/s).</summary>
        public float ar = 3f;
        /// <summary>Atrito no chão (0 = escorrega, 1 = para na hora) por passo.</summary>
        public float atritoChao = 0.8f;
        /// <summary>Largada: some este tempo (s) depois de toda pousada.</summary>
        public float someDepoisDePousar = 20f;

        readonly Vector3[] p = new Vector3[N], ant = new Vector3[N];
        readonly float[] chaoY = new float[N];
        Vento vento;
        // Só trechos encerrados entram na reserva. Nunca reciclar linha em disputa.
        const int MaxReserva = 12;
        static readonly System.Collections.Generic.Stack<TrechoLinha> reserva = new System.Collections.Generic.Stack<TrechoLinha>();

        internal static TrechoLinha Obter(Vento vento, Material material)
        {
            while (reserva.Count > 0)
            {
                var t = reserva.Pop();
                if (t.go == null || t.lr == null) continue;
                t.vento = vento;
                t.peso = 0.5f;
                t.ar = 3f;
                t.atritoChao = 0.8f;
                t.someDepoisDePousar = 20f;
                t.lr.sharedMaterial = material;
                t.lr.widthMultiplier = Pipa.DIAMETRO_LINHA;
                t.pontaChao = null;
                t.go.SetActive(true);
                return t;
            }
            return new TrechoLinha(vento, material);
        }
        readonly GameObject go;
        readonly LineRenderer lr;
        float acumulado, chaoT, pousadaT;
        /// <summary>Onde a ponta pousou (presa pelo atrito do chão enquanto não se recolhe): andar além do comprimento estica e
        /// a linha é largada (<see cref="Esticada"/>).</summary>
        Vector3? pontaChao;

        /// <summary>Comprimento atual da corda (m).</summary>
        public float Comprimento { get; private set; }
        /// <summary>13/12/2026 (T1): comprimento verdadeiro (f×L); nasce do tamanho da linha na tela e encolhe até aqui a
        /// <see cref="ENCOLHER"/> m/s (a barriga se desfaz sem puxão). Valor &lt; 0 = sem alvo.</summary>
        public float ComprimentoAlvo { get => alvo; set => alvo = value > 0f ? Mathf.Min(value, Comprimento) : -1f; }
        float alvo = -1f;
        /// <summary>Velocidade (m/s) com que a corda encolhe até <see cref="ComprimentoAlvo"/>.</summary>
        const float ENCOLHER = 1f;
        /// <summary>Presa na mão (false = largada no chão).</summary>
        public bool Presa { get; private set; } = true;
        /// <summary>Acabou: recolhida até zerar ou largada e já sumida.</summary>
        public bool Acabou { get; private set; }
        /// <summary>A ponta arrebentada.</summary>
        public Vector3 Ponta => p[N - 1];
        /// <summary>Ponto i da corda (0 = mão).</summary>
        public Vector3 Ponto(int i) => p[Mathf.Clamp(i, 0, N - 1)];
        /// <summary>A ponta arrebentada está no chão.</summary>
        public bool PontaNoChao => p[N - 1].y <= chaoY[N - 1] + 0.05f;
        /// <summary>Todos os pontos estão no chão e quase parados.</summary>
        public bool Pousada { get; private set; }

        public TrechoLinha(Vento vento, Material material)
        {
            this.vento = vento;
            go = new GameObject("LinhaNaMao");
            lr = go.AddComponent<LineRenderer>();
            lr.positionCount = N;
            lr.useWorldSpace = true;
            lr.widthMultiplier = Pipa.DIAMETRO_LINHA;
            lr.sharedMaterial = material;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
        }

        /// <summary>
        /// Começa a corda nos pontos <paramref name="pontos"/> (0 = mão … N−1 = ponta, já na linha desenhada no quadro do corte), com
        /// <paramref name="comprimento"/> m, e a velocidade de cada ponto <paramref name="vel"/>(fração 0..1 ao longo dela).
        /// </summary>
        public void Iniciar(System.Func<float, Vector3> pontos, float comprimento, System.Func<float, Vector3> vel, Color cor)
        {
            Comprimento = Mathf.Max(0.05f, comprimento); alvo = -1f;
            pontaChao = null;
            for (int i = 0; i < N; i++)
            {
                float f = i / (float)(N - 1);
                p[i] = pontos(f);
                ant[i] = p[i] - vel(f) * PASSO;
                chaoY[i] = float.NegativeInfinity;
            }
            lr.startColor = lr.endColor = cor;
            chaoT = 0f; acumulado = 0f; pousadaT = 0f; Presa = true; Acabou = false; Pousada = false;
            Desenhar();
        }

        /// <summary>Encurta a corda <paramref name="metros"/> (enrolando no carretel); zerou = acabou.</summary>
        public void Recolher(float metros)
        {
            if (!Presa || Acabou) return;
            Comprimento -= Mathf.Max(0f, metros);
            if (alvo > 0f) alvo = Mathf.Max(0.01f, alvo - Mathf.Max(0f, metros));
            if (Comprimento <= 0.3f) Destruir();
        }

        /// <summary>Solta da mão: a corda fica no chão (some depois de pousada).</summary>
        public void Largar() { Presa = false; }

        /// <summary>A mão está além do comprimento da linha a partir da ponta pousada (+ <paramref name="folga"/> m).</summary>
        public bool Esticada(Vector3 mao, float folga) => Presa && pontaChao.HasValue && Vector3.Distance(mao, pontaChao.Value) > Comprimento + folga;

        /// <summary>Um quadro: passos fixos de 1/60 s; <paramref name="mao"/> = onde o carretel está (só vale presa);
        /// <paramref name="recolhendo"/> = enrolando (a ponta pousada é arrastada).</summary>
        public void Passo(float dt, Vector3 mao, bool recolhendo = false)
        {
            if (!Presa || recolhendo) pontaChao = null;
            else if (!pontaChao.HasValue && PontaNoChao && (p[N - 1] - ant[N - 1]).sqrMagnitude < 0.0001f) pontaChao = p[N - 1];
            if (Acabou) return;
            if (alvo > 0f && Comprimento > alvo) Comprimento = Mathf.MoveTowards(Comprimento, alvo, ENCOLHER * Mathf.Max(0f, dt));
            acumulado = Mathf.Min(acumulado + Mathf.Max(0f, dt), 0.25f);
            chaoT -= dt;
            if (chaoT <= 0f) { chaoT = 0.2f; MedirChao(); }
            while (acumulado >= PASSO) { acumulado -= PASSO; Simular(PASSO, mao); }
            if (!Presa)
            {
                pousadaT = Pousada ? pousadaT + dt : 0f;
                if (pousadaT > someDepoisDePousar) { Destruir(); return; }
            }
            Desenhar();
        }

        void Simular(float h, Vector3 mao)
        {
            var w = vento != null ? vento.Amostra(p[N / 2]) : Vector3.zero;
            float k = Mathf.Clamp01(ar * h);
            float g = 9.81f * peso * h * h;
            int ini = Presa ? 1 : 0;
            if (Presa) { p[0] = mao; ant[0] = mao; }
            bool todas = true;
            for (int i = ini; i < N; i++)
            {
                var v = p[i] - ant[i];
                bool chao = p[i].y <= chaoY[i] + 0.02f;
                if (chao) { v.x *= 1f - atritoChao; v.z *= 1f - atritoChao; }
                else v += (w * h - v) * k;
                v.y -= g;
                ant[i] = p[i];
                p[i] += v;
                if (!chao || v.sqrMagnitude > 0.01f * h * h) todas = false;   // parada = menos de 0,1 m/s
            }
            if (pontaChao.HasValue) { p[N - 1] = pontaChao.Value; ant[N - 1] = p[N - 1]; }
            float seg = Comprimento / (N - 1);
            for (int it = 0; it < ITER; it++)
            {
                for (int i = 1; i < N; i++)
                {
                    var d = p[i] - p[i - 1]; float m = d.magnitude;
                    if (m <= seg || m < 1e-6f) continue;   // corda: só não estica (encolher = fazer barriga)
                    var corr = d * ((m - seg) / m);
                    bool fixo = Presa && i - 1 == 0, pontaFixa = pontaChao.HasValue && i == N - 1;
                    if (fixo) p[i] -= corr; else if (pontaFixa) p[i - 1] += corr; else { p[i - 1] += corr * 0.5f; p[i] -= corr * 0.5f; }
                }
            }
            for (int i = ini; i < N; i++)
                if (p[i].y < chaoY[i] + 0.01f) { p[i].y = chaoY[i] + 0.01f; ant[i].y = p[i].y; }
            Pousada = todas;
        }

        void MedirChao()
        {
            for (int i = 0; i < N; i++)
                chaoY[i] = Physics.Raycast(p[i] + Vector3.up * 2f, Vector3.down, out var hit, 120f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore) ? hit.point.y : float.NegativeInfinity;
        }

        void Desenhar()
        {
            if (lr == null) return;
            lr.SetPositions(p);
            Pipa.LarguraTrecho(lr);
        }

        /// <summary>Some (recolhida ou largada e pousada).</summary>
        public void Destruir()
        {
            if (Acabou) return;
            Acabou = true;
            if (go == null) return;
            if (reserva.Count >= MaxReserva) { Object.Destroy(go); return; }
            go.SetActive(false);
            vento = null;
            reserva.Push(this);
        }
    }
}
