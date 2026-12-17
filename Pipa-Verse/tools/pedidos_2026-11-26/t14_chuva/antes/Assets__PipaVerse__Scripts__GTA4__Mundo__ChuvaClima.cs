using UnityEngine;
using UnityEngine.InputSystem;
using PipaVerse.Historia;

namespace PipaVerse.GTA4
{
    /// <summary>Fase da chuva (o que o céu está fazendo agora).</summary>
    public enum EstadoChuva { Limpo, Fechando, Chovendo, Afinando, Nublado, Abrindo }

    /// <summary>
    /// Chuva — ETAPA 1 de 5 (18/10/2026, plano aprovado pelo Eduardo): sorteio e céu. Sem gotas, som, chão molhado, NPC e pipa
    /// (próximas etapas). Sorteia uma vez por dia do jogo (20 %): hora de início, duração (2–5 h do jogo = 5–12 min reais) e
    /// intensidade (garoa, chuva ou tempestade). Antes, ~1 min de céu fechando; depois, chuva afinando, nublado e céu abrindo.
    /// Nunca chove em missão nem em cena (MotorHistoria.EmMissao, Prólogo, cutscene, missão da demo): se uma começar com chuva,
    /// a chuva para em ~20 s, o céu abre em ~40 s e o resto daquela chuva é cancelado; uma chuva que cairia durante a missão
    /// fica adiada até ela acabar (se ainda sobrar ≥ 1 h do jogo dela).
    /// Manda no ClimaHorario (modo contínuo) e alimenta os ganchos que já existiam: AmbienteNpc/RitmoAmbiente.Chovendo e
    /// ClimaVeiculos.Chuva. O estado único para os outros sistemas é ClimaHorario.Chuva (0–1) e ChuvaClima.Estado.
    /// Teste no Editor (só em Play): F1 limpo, F2 nublado, F3 garoa, F4 chuva, F5 tempestade, F10 sequência completa agora,
    /// F12 volta ao sorteio. Também no menu PipaVerse/Clima.
    /// </summary>
    [DefaultExecutionOrder(840)]
    public class ChuvaClima : MonoBehaviour
    {
        public static ChuvaClima Instancia { get; private set; }
        public static ConfigChuva Config { get; private set; }
        public static EstadoChuva Estado { get; private set; }
        /// <summary>Clima preso pelo atalho de teste (Editor).</summary>
        public static bool Forcado { get; private set; }
        /// <summary>Intensidade da chuva atual ou agendada (0–1).</summary>
        public static float IntensidadeSorteada => Instancia != null ? Instancia.intensidade : 0f;

        public enum Teste { Limpo, Nublado, Garoa, Chuva, Tempestade }

        ConfigChuva cfg;
        float nublado, chuva;               // o que vai para o ClimaHorario
        float intensidade;                  // alvo da chuva sorteada
        int dia; float horaAnterior, relogioProprio = 8f;
        bool agendada; float inicioAbs, fimAbs;
        float tEstado, duracaoNubladoDepois; bool porMissao;
        float alvoTesteN, alvoTesteC;
        float fase;                         // da variação lenta
        Jogo jogo; float proximaBuscaJogo;
        System.Random rnd;
        string aviso; float avisoAte;

        const float TRANSICAO_TESTE = 8f;   // atalho de teste: troca suave, mas rápida

        float Rnd() => (float)rnd.NextDouble();
        static float SegundosPorHora => CicloDiaNoite.SegundosReaisPorHora(CicloDiaNoite.Hora);   // 12/11 (t33): 128,6 s de dia, 30 s de noite
        float Hora => CicloDiaNoite.Instancia != null ? CicloDiaNoite.Hora : relogioProprio;
        float HoraAbs => dia * 24f + Hora;

        void Awake()
        {
            Instancia = this;
            cfg = Config = ConfigChuva.Carregar();
            rnd = new System.Random(System.Environment.TickCount);
            fase = Rnd() * 100f;
            Estado = EstadoChuva.Limpo; Forcado = false;
        }

        void OnDestroy()
        {
            if (Instancia != this) return;
            Instancia = null; Estado = EstadoChuva.Limpo; Forcado = false;
            AmbienteNpc.Chovendo = false; RitmoAmbiente.Chovendo = false; ClimaVeiculos.Chuva = 0f;
        }

        void Start()
        {
            horaAnterior = Hora;
            SortearDia(true);
            if (GetComponent<ChuvaGotas>() == null) gameObject.AddComponent<ChuvaGotas>();          // etapa 2
            if (GetComponent<RelampagoClima>() == null) gameObject.AddComponent<RelampagoClima>();
            if (GetComponent<ChuvaChao>() == null) gameObject.AddComponent<ChuvaChao>();               // etapa 3
            if (GetComponent<ChuvaPocas>() == null) gameObject.AddComponent<ChuvaPocas>();
        }

        // ------------------------------------------------------------ cobertura (etapa 2: som no telhado, sem gota em cima)

        /// <summary>Tem teto/marquise em cima da câmera (até 30 m).</summary>
        public static bool Coberto { get; private set; }
        /// <summary>…e o teto é de metal (telha de zinco/galvanizada, grade, toldo metálico).</summary>
        public static bool CobertoMetal { get; private set; }
        /// <summary>…e é toldo de lona (som de chuva no telhado mais abafado).</summary>
        public static bool CobertoLona { get; private set; }
        /// <summary>Altura do teto acima da câmera (m), quando coberto.</summary>
        public static float AlturaTeto { get; private set; }
        float proximaCobertura; Jogador jogador;
        static readonly string[] Metais = { "metal", "zinco", "galvan", "telha_met", "chapa", "aco", "aço", "ferro", "toldo_met", "lata" };

        void AtualizarCobertura()
        {
            if (Time.unscaledTime < proximaCobertura) return;
            proximaCobertura = Time.unscaledTime + 0.25f;
            var cam = Camera.main;
            if (cam == null) { Coberto = CobertoMetal = false; return; }
            var p = cam.transform.position + Vector3.up * 0.2f;
            CobertoLona = false;
            // marquises de loja (caixas que só a chuva vê): vale a cabeça do jogador OU a câmera
            if (jogador == null) jogador = Jogador.Atual;
            Vector3 cabeca = jogador != null ? jogador.Posicao + Vector3.up * 1.6f : p;
            if (ChuvaGotas.SobMarquise(cabeca, out bool mt, out float alt) || ChuvaGotas.SobMarquise(p, out mt, out alt))
            {
                Coberto = true; AlturaTeto = alt; CobertoMetal = mt; CobertoLona = !mt;
                return;
            }
            // raio para cima OU de cima para baixo: colisor de malha só é visto pela face da frente — o de baixo para cima
            // atravessava o toldo (foto 06 de 19/10); de 15 m acima descendo até a câmera ele acerta a face de cima
            RaycastHit h;
            bool acima = Physics.Raycast(p, Vector3.up, out h, 30f, ~0, QueryTriggerInteraction.Ignore);
            if (!acima && Physics.Raycast(p + Vector3.up * 15f, Vector3.down, out var hb, 14.7f, ~0, QueryTriggerInteraction.Ignore))
            { h = hb; h.distance = (p.y + 15f - hb.point.y) > 0f ? hb.point.y - p.y : 0f; acima = true; }
            if (acima)
            {
                Coberto = true; AlturaTeto = h.distance;
                var nome = h.collider.name.ToLowerInvariant();
                var mat = PipaVerse.Mundo.ColisorSetor.NomeMaterial(h.collider);   // 06/11 (SS): também do colisor separado do visual
                if (mat != null) nome += " " + mat.ToLowerInvariant();
                bool metal = false; foreach (var m in Metais) if (nome.Contains(m)) { metal = true; break; }
                // toldos/marquises que já têm colisor na cena (~120): marquise = metal; toldo/lona = lona (som abafado)
                bool marquise = nome.Contains("marquise");
                bool toldo = !marquise && (nome.Contains("toldo") || nome.Contains("lona") || nome.Contains("cobertura"));
                CobertoMetal = (metal || marquise) && h.distance < 8f;
                CobertoLona = toldo && !CobertoMetal && h.distance < 8f;
            }
            else { Coberto = false; CobertoMetal = false; AlturaTeto = 0f; }
        }

        // ------------------------------------------------------------ sorteio

        void SortearDia(bool inicioSessao)
        {
            agendada = false;
            if (Rnd() >= cfg.chanceDia) { Debug.Log($"[Chuva] dia {dia}: sem chuva"); return; }
            float cedo = inicioSessao ? Hora + cfg.folgaInicioSessaoHoras + cfg.fecharCeu / SegundosPorHora : 0f;
            if (cedo >= 23.5f) { Debug.Log($"[Chuva] dia {dia}: sorteou chuva, mas o dia já acabou"); return; }
            float ini = Mathf.Lerp(cedo, 24f, Rnd());
            float dur = Mathf.Lerp(cfg.duracaoHoras.x, cfg.duracaoHoras.y, Rnd());
            Agendar(dia * 24f + ini, dur, cfg.SortearIntensidade(Rnd));
        }

        void Agendar(float inicioAbsoluto, float duracaoHoras, float intens)
        {
            agendada = true; inicioAbs = inicioAbsoluto; fimAbs = inicioAbsoluto + duracaoHoras; intensidade = intens;
            float h = Mathf.Repeat(inicioAbs, 24f);
            Debug.Log($"[Chuva] dia {dia}: {Tipo(intens)} ({intens:0.00}) às {(int)h:00}:{(int)(h % 1f * 60f):00} por {duracaoHoras:0.0} h do jogo ({duracaoHoras * SegundosPorHora / 60f:0.0} min reais)");
        }

        string Tipo(float c) => c >= cfg.limiarTempestade ? "tempestade" : c < 0.4f ? "garoa" : "chuva";

        void AvancarRelogio()
        {
            if (CicloDiaNoite.Instancia == null) relogioProprio = Mathf.Repeat(relogioProprio + Time.deltaTime / SegundosPorHora, 24f);
            float h = Hora;
            if (h < horaAnterior - 12f)                     // virou o dia
            {
                dia++;
                bool ocupado = Estado != EstadoChuva.Limpo || (agendada && fimAbs > HoraAbs);
                if (!ocupado) SortearDia(false);
            }
            horaAnterior = h;
        }

        // ------------------------------------------------------------ missão / cena

        bool Bloqueado()
        {
            if (MotorHistoria.EmMissao) return true;
            if (jogo == null && Time.unscaledTime >= proximaBuscaJogo) { proximaBuscaJogo = Time.unscaledTime + 2f; jogo = FindFirstObjectByType<Jogo>(); }
            return jogo != null && jogo.BloqueiaChuva;
        }

        // ------------------------------------------------------------ quadro

        void Update()
        {
            float dt = Time.deltaTime;
            AvancarRelogio();
#if UNITY_EDITOR
            AtalhosTeste();
#endif
            if (Forcado)
            {
                nublado = Mathf.MoveTowards(nublado, alvoTesteN, dt / TRANSICAO_TESTE);
                chuva = Mathf.MoveTowards(chuva, alvoTesteC, dt / TRANSICAO_TESTE);
                Estado = chuva > 0.001f ? EstadoChuva.Chovendo : nublado > 0.001f ? EstadoChuva.Nublado : EstadoChuva.Limpo;
            }
            else Automatico(dt);
            ClimaHorario.DefinirContinuo(nublado, chuva);
            AtualizarCobertura();
        }

        void Automatico(float dt)
        {
            float agora = HoraAbs;
            bool bloq = Bloqueado();
            tEstado += dt;
            switch (Estado)
            {
                case EstadoChuva.Limpo:
                    nublado = Mathf.MoveTowards(nublado, 0f, dt / Mathf.Max(1f, cfg.abrirCeu));
                    chuva = 0f;
                    if (!agendada) break;
                    if (fimAbs - agora < cfg.minimoHorasRestantes) { agendada = false; Debug.Log("[Chuva] chuva agendada cancelada (passou da hora / missão)"); break; }
                    if (agora >= inicioAbs - cfg.fecharCeu / SegundosPorHora && !bloq) Mudar(EstadoChuva.Fechando);
                    break;

                case EstadoChuva.Fechando:
                    if (bloq) { porMissao = true; Mudar(EstadoChuva.Abrindo); break; }     // a chuva fica adiada (agendada)
                    nublado = Mathf.MoveTowards(nublado, 1f, dt / Mathf.Max(1f, cfg.fecharCeu));
                    if (nublado >= 1f) Mudar(EstadoChuva.Chovendo);
                    break;

                case EstadoChuva.Chovendo:
                {
                    nublado = 1f;
                    fase += dt / Mathf.Max(1f, cfg.periodoVariacao);
                    float alvo = Mathf.Clamp01(intensidade + cfg.variacao * (Mathf.PerlinNoise(fase, 0.37f) * 2f - 1f));
                    chuva = Mathf.MoveTowards(chuva, alvo, dt * Mathf.Max(0.3f, intensidade) / Mathf.Max(1f, cfg.engrossar));
                    if (bloq) { agendada = false; porMissao = true; Mudar(EstadoChuva.Afinando); Debug.Log("[Chuva] missão/cena começou: a chuva para e é cancelada"); }
                    else if (agora >= fimAbs) { agendada = false; porMissao = false; Mudar(EstadoChuva.Afinando); }
                    break;
                }

                case EstadoChuva.Afinando:
                    nublado = 1f;
                    chuva = Mathf.MoveTowards(chuva, 0f, dt * Mathf.Max(0.3f, intensidade) / Mathf.Max(1f, porMissao ? cfg.pararPorMissao : cfg.afinar));
                    if (bloq && !porMissao) porMissao = true;
                    if (chuva <= 0f)
                    {
                        if (porMissao) Mudar(EstadoChuva.Abrindo);
                        else { duracaoNubladoDepois = Mathf.Lerp(cfg.nubladoDepois.x, cfg.nubladoDepois.y, Rnd()); Mudar(EstadoChuva.Nublado); }
                    }
                    break;

                case EstadoChuva.Nublado:
                    chuva = 0f; nublado = 1f;
                    if (bloq) { porMissao = true; Mudar(EstadoChuva.Abrindo); }
                    else if (tEstado >= duracaoNubladoDepois) { porMissao = false; Mudar(EstadoChuva.Abrindo); }
                    break;

                case EstadoChuva.Abrindo:
                    chuva = 0f;
                    nublado = Mathf.MoveTowards(nublado, 0f, dt / Mathf.Max(1f, porMissao ? cfg.abrirPorMissao : cfg.abrirCeu));
                    if (nublado <= 0f) { porMissao = false; Mudar(EstadoChuva.Limpo); }
                    break;
            }
        }

        void Mudar(EstadoChuva e)
        {
            if (Estado == e) return;
            Estado = e; tEstado = 0f;
            float h = Hora;
            Debug.Log($"[Chuva] {e} às {(int)h:00}:{(int)(h % 1f * 60f):00} (céu {nublado:0.00}, chuva {chuva:0.00})");
        }

        void LateUpdate()
        {
            // ganchos que já existiam (o comportamento deles é das próximas etapas; aqui só o valor)
            float c = ClimaHorario.Chuva;
            if (cfg.alimentarNpcs) { bool ch = c > cfg.limiarChovendoNpc; AmbienteNpc.Chovendo = ch; RitmoAmbiente.Chovendo = ch; }
            if (cfg.alimentarVeiculos) ClimaVeiculos.Chuva = c;
        }

        // ------------------------------------------------------------ teste (Editor)

        /// <summary>Prende o clima (atalho de teste). Ignora missão: é só para o Eduardo conferir o visual.</summary>
        public static void Forcar(Teste t)
        {
            var c = Instancia; if (c == null) return;
            Forcado = true;
            c.alvoTesteN = t == Teste.Limpo ? 0f : 1f;
            c.alvoTesteC = t == Teste.Garoa ? 0.22f : t == Teste.Chuva ? 0.58f : t == Teste.Tempestade ? 1f : 0f;
            c.Avisar($"Clima (teste): {t}");
        }

        /// <summary>Sequência completa já: céu fecha ~1 min, chove (intensidade sorteada), para, nublado, abre. Volta ao automático.</summary>
        public static void ChuvaAgora(float intens = -1f)
        {
            var c = Instancia; if (c == null) return;
            Forcado = false;
            c.Mudar(c.chuva > 0f ? EstadoChuva.Chovendo : c.nublado > 0f ? EstadoChuva.Fechando : EstadoChuva.Limpo);
            float dur = Mathf.Lerp(c.cfg.duracaoHoras.x, c.cfg.duracaoHoras.y, c.Rnd());
            c.Agendar(c.HoraAbs + c.cfg.fecharCeu / SegundosPorHora, dur, intens >= 0f ? intens : c.cfg.SortearIntensidade(c.Rnd));
            c.Avisar($"Clima (teste): sequência completa — {c.Tipo(c.intensidade)} {c.intensidade:0.00}, {dur:0.0} h do jogo");
        }

        /// <summary>Solta o atalho de teste: volta ao sorteio (o céu volta sozinho ao que o sorteio manda).</summary>
        public static void VoltarAoSorteio()
        {
            var c = Instancia; if (c == null) return;
            Forcado = false;
            c.porMissao = false;
            c.Mudar(c.chuva > 0f ? EstadoChuva.Afinando : c.nublado > 0f ? EstadoChuva.Abrindo : EstadoChuva.Limpo);
            c.Avisar("Clima: sorteio automático");
        }

        void Avisar(string s) { aviso = s; avisoAte = Time.unscaledTime + 4f; Debug.Log("[Chuva] " + s); }

#if UNITY_EDITOR
        void AtalhosTeste()
        {
            var kb = Keyboard.current; if (kb == null) return;
            if (kb.f1Key.wasPressedThisFrame) Forcar(Teste.Limpo);
            else if (kb.f2Key.wasPressedThisFrame) Forcar(Teste.Nublado);
            else if (kb.f3Key.wasPressedThisFrame) Forcar(Teste.Garoa);
            else if (kb.f4Key.wasPressedThisFrame) Forcar(Teste.Chuva);
            else if (kb.f5Key.wasPressedThisFrame) Forcar(Teste.Tempestade);
            else if (kb.f10Key.wasPressedThisFrame) ChuvaAgora();
            else if (kb.f12Key.wasPressedThisFrame) VoltarAoSorteio();
        }

        void OnGUI()
        {
            if (Time.unscaledTime > avisoAte || string.IsNullOrEmpty(aviso)) return;
            var r = new Rect(16, 120, 520, 44);
            GUI.color = new Color(0, 0, 0, 0.6f); GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = Color.white;
            GUI.Label(new Rect(r.x + 10, r.y + 4, r.width - 20, r.height - 8),
                $"{aviso}\nestado {Estado} · céu {nublado:0.00} · chuva {ClimaHorario.Chuva:0.00}");
        }
#endif
    }
}
