using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using PipaVerse.UI;

namespace PipaVerse
{
    /// <summary>
    /// Passar das horas e ciclo de dia e noite (09/10/2026, Eduardo: "a cada meia hora o jogo precisa mudar do dia para
    /// noite, com amanhecer e entardecer"). Desde 12/11/2026 (t33): dia 05h→19h em 30 min reais e noite 19h→05h em 5 min reais
    /// (ver <see cref="AjustesCiclo"/>). Amanhecer ~05h–07h30 e entardecer ~16h30–19h (contam como dia).
    /// O que muda com a hora (tudo partindo do visual de dia que a cena já tinha, guardado no início):
    /// sol (altura, direção, cor, força) — à noite a mesma luz vira a lua, fraca e azulada; céu (tinta e exposição do
    /// panorama); luz ambiente; névoa; reflexos; pós-processamento (exposição e balanço de branco).
    /// Postes: à noite cada poste ganha uma lâmpada acesa (brilho) e os mais perto da câmera iluminam de verdade (32 luzes spot,
    /// sem sombra, redistribuídas a cada 0,5 s). Relógio na tela, no visual Pipaverso.
    /// Respeita: dentro de loja (não mexe na luz ambiente, que a loja controla) e embaixo d'água (não mexe na névoa).
    /// </summary>
    public class CicloDiaNoite : MonoBehaviour
    {
        // ------------------------------------------------ ajustes
        /// <summary>
        /// Duração do dia e da noite em tempo real (12/11/2026, t33 — Eduardo: "o dia tem que durar muito mais que a noite, o dia
        /// dura 30 minutos e a noite 5 minutos"). DIA = 05h00→19h00 do jogo (14 h, já com o amanhecer 05h–07h30 e o entardecer
        /// 16h30–19h); NOITE = 19h00→05h00 (10 h). Padrões: 30 min reais de dia e 5 de noite (1 h do jogo = 128,6 s de dia e 30 s
        /// de noite; ciclo inteiro = 35 min). Dados: Resources/ciclo_dia_noite.json (mesmos nomes de campo) sobrescreve os padrões.
        /// Substitui MINUTOS_REAIS_POR_DIA = 20 e FATOR_RELOGIO_NOITE = 3 (10 min de dia e ~3,3 de noite, 03/11).
        /// </summary>
        [System.Serializable]
        public class AjustesCiclo
        {
            public float minutosReaisDia = 30f, minutosReaisNoite = 5f;
            public float horaInicioDia = 5f, horaFimDia = 19f;
        }
        static AjustesCiclo ajustesCiclo;
        /// <summary>Ajustes em uso (lidos uma vez de Resources/ciclo_dia_noite.json, se existir).</summary>
        public static AjustesCiclo Ajustes
        {
            get
            {
                if (ajustesCiclo != null) return ajustesCiclo;
                var a = new AjustesCiclo();
                var ta = Resources.Load<TextAsset>("ciclo_dia_noite");
                if (ta != null) { try { JsonUtility.FromJsonOverwrite(ta.text, a); } catch (System.Exception e) { Debug.LogWarning("ciclo_dia_noite.json: " + e.Message); } }
                a.horaInicioDia = Mathf.Clamp(a.horaInicioDia, 0f, 23f); a.horaFimDia = Mathf.Clamp(a.horaFimDia, a.horaInicioDia + 1f, 24f);
                a.minutosReaisDia = Mathf.Max(0.5f, a.minutosReaisDia); a.minutosReaisNoite = Mathf.Max(0.5f, a.minutosReaisNoite);
                return ajustesCiclo = a;
            }
        }
        /// <summary>Hora h (0–24) está no período de DIA (amanhecer e entardecer incluídos)?</summary>
        public static bool EhPeriodoDia(float h) => h >= Ajustes.horaInicioDia && h < Ajustes.horaFimDia;
        /// <summary>Segundos reais que 1 hora do jogo leva, na hora h (dia ou noite).</summary>
        public static float SegundosReaisPorHora(float h)
        {
            var a = Ajustes; float horasDia = a.horaFimDia - a.horaInicioDia;
            return EhPeriodoDia(h) ? a.minutosReaisDia * 60f / horasDia : a.minutosReaisNoite * 60f / (24f - horasDia);
        }
        const float HORA_INICIAL = 8f;
        // 12/11/2026 (t32, Eduardo: "o sol e a lua precisam ser fixos no céu e só ir sumindo conforme passa o dia e a noite"):
        // o sol fica parado num lugar e a lua noutro (elevação e giro em graus, giro somado ao do sol original da cena). A luz
        // direcional não anda mais: de dia aponta do sol, de noite da lua; só troca às 6h e às 18h, quando as duas estão apagadas.
        const float SOL_ELEVACAO = 50f, SOL_GIRO = -20f, LUA_ELEVACAO = 38f, LUA_GIRO = 28f;
        /// <summary>Quanto o sol/lua aparece (0–1). Sol: nasce 06h–07h30, some 16h30–18h. Lua: nasce 18h–19h30, some 04h30–06h.</summary>
        public static float VisSol(float h) => h >= 6f && h < 18f ? Suave(6f, 7.5f, h) * (1f - Suave(16.5f, 18f, h)) : 0f;
        public static float VisLua(float h) => h >= 18f ? Suave(18f, 19.5f, h) : h < 6f ? 1f - Suave(4.5f, 6f, h) : 0f;
        // 21/10/2026 (T27, Eduardo: "as luzes dos postes não estão iluminando nada, só tem o ponto de luz"): antes eram 32 pontuais
        // com força 3,2 e alcance 15 m. Com a lâmpada a 8,65 m do chão isso dava 3,2/8,65² ≈ 0,04 no asfalto, menos que a lua (≈0,15):
        // invisível. Agora: spot virado para baixo (luminária de rua), força = E_ALVO × altura² → ≈1,1 no chão embaixo do poste
        // (≈7× a lua) caindo até a beira do cone (100° desde 29/10, corte de luminária de rua); alcance = 2,2 × altura (≈19 m num poste de 8,6 m: a luz fica na rua e
        // na calçada, sem lavar telhado e fundo de quintal). Vapor de sódio 20% mais fraco e menos saturado. Forward+: o limite de
        // 4 luzes por objeto não vale. As 32 lâmpadas mais perto (só pela distância, desde 29/10) acendem até 120 m; cada luz
        // acende e apaga aos poucos (0,6 s) e a troca de lâmpada só acontece com a luz já apagada (nada surge nem some de repente).
        // Sombra: as 4 luzes acesas mais perto da câmera fazem sombra (gente, carro, árvore e o telhado sobre a calçada/loja não
        // deixam a luz passar); a sombra entra e sai aos poucos e nunca há mais de 4 ao mesmo tempo.
        // 22/10/2026 (Play do coordenador): com 1,1 a poça embaixo do poste quase não aparecia e a beira do cone ficava igual à lua.
        // E_ALVO 2,2 (o sol do dia dá ~1,46 no chão) e miolo do cone 90° (a luz cai menos antes da borda).
        // 29/10/2026: 32 (era 48 desde 21/10; o original tinha 32 pontuais). Medido no Play à noite na Vila: as 47 spots somavam
        // +57 ms de GPU (+31%) na máquina carregada. 32 spots de cone 100° cobrem a rua num raio de ~35 m em volta do jogador.
        const int LUZES_POSTE = 32, LUZES_RESERVA = 12;    // reserva: luzes que ainda estão apagando enquanto as novas acendem
        // 29/10/2026 (item 8, Eduardo: "noite muito escura, o chão embaixo dos postes tem que ficar claro"): E_ALVO 2,2 → 5,0 (mesmas
        // 32 luzes, sem sombra na rua: custo de GPU igual — só muda a força). A chuva recebe a força antiga (FATOR_CHUVA).
        const float RAIO_LUZES = 120f, E_ALVO = 5.0f, FATOR_SODIO = 0.8f, ANGULO_CONE = 100f, ANGULO_MIOLO = 80f, ALCANCE_POR_ALTURA = 2.2f;
        const float TEMPO_ACENDER = 0.6f, TROCA_LUZES = 0.25f;
        const float FATOR_CHUVA = 2.2f / E_ALVO;   // gota de chuva perto do poste: brilho de antes (não estoura de branco)
        // 29/10/2026: as 4 sombras custavam +52 ms de GPU no Play à noite (a cidade inteira desenhada 4 vezes a mais); as luzes
        // sem sombra, +12 ms. Agora só faz sombra a lâmpada que alcança uma sala de dentro (Interior_*: barbearia, Reelo Pipas,
        // Reelo Wear...), para a luz não atravessar o teto. Na rua não há sombra de poste (como era antes de 21/10).
        const int SOMBRAS_PERTO = 4; const float RAIO_SOMBRA = 45f;
        /// <summary>12/11/2026 (o12d, otimização — auditoria de sombras §5 ganho 1): quantas luzes de poste podem fazer sombra ao
        /// mesmo tempo neste perfil: <see cref="SOMBRAS_PERTO"/> na Média/Alta, 0 na Baixa/Mínimo (posto por Mundo.PerfilGrafico.AplicarUrp).
        /// Sem sombra, a lâmpada que alcança uma sala de dentro não acende enquanto a câmera está numa sala (a luz não vaza pelo teto).</summary>
        public static int SombrasPostesMax { get; set; } = SOMBRAS_PERTO;
        /// <summary>13/11/2026 (o12d, aprovado pelo Eduardo): força máxima da sombra do sol de dia (era 1,0). À noite continua 0,4.</summary>
        public const float SOMBRA_DIA = 0.8f;
        static readonly Color COR_LED = new Color(1f, 0.86f, 0.72f);     // LED ~4000 K (rede elétrica nova, LuzLED)
        static readonly Color COR_SODIO = new Color(1f, 0.75f, 0.48f);   // vapor de sódio (postes antigos): amarelo-alaranjado, sem saturar

        /// <summary>Hora do jogo, 0–24.</summary>
        public static float Hora { get; private set; } = HORA_INICIAL;
        /// <summary>0 = dia pleno, 1 = noite plena (transição no amanhecer/entardecer).</summary>
        public static float Noite { get; private set; }
        public static CicloDiaNoite Instancia { get; private set; }

        struct Estado
        {
            public Color sol; public float forcaSol;
            public Color ceu; public float exposicao;
            public Color amb; public float forcaAmb;
            public Color nevoa; public float reflexo, posExpo, temperatura;
        }

        // visual de dia original da cena
        Light sol; Color solCor0; float solForca0, solYaw0;
        Material ceu; Color ceuTinta0; float ceuExpo0;
        Color ambCeu0, ambMeio0, ambChao0, nevoa0; float reflexo0;
        SphericalHarmonicsL2 sondaAmb0;   // luz ambiente que os materiais Lit (árvores, carros, gente) usam: não acompanha as cores — escurece à parte
        ColorAdjustments ajuste; float posExpo0; WhiteBalance balanco; float temperatura0;
        Jogo interiores;

        // postes
        readonly List<Vector3> lampadas = new List<Vector3>();
        readonly List<float> alturaLampada = new List<float>();   // lâmpada → chão (raio para baixo)
        readonly List<bool> lampadaLed = new List<bool>();
        // 06/11/2026 (agente SS): cena de setor que levou o visual do poste ("" = núcleo). A lâmpada só acende com a cena carregada.
        readonly List<string> setorLampada = new List<string>();
        bool setoresMudaram;
        void AoMudarSetor(string endereco, bool entrou) { setoresMudaram = true; }
        bool Disponivel(int i) => PipaVerse.Mundo.DadosSetoresCidade.Disponivel(setorLampada[i]);
        readonly List<bool> lampadaPertoDeSala = new List<bool>();   // a luz desta lâmpada alcança uma sala de dentro (precisa de sombra)
        readonly List<GameObject> brilhos = new List<GameObject>();
        readonly List<Light> luzes = new List<Light>();
        readonly List<int> luzDaLampada = new List<int>();         // qual lâmpada cada luz está iluminando (-1 = livre)
        readonly List<float> luzAcesa = new List<float>();         // 0..1: acendendo/apagando aos poucos
        readonly List<bool> luzSaindo = new List<bool>();          // a lâmpada saiu da lista: apagando para ficar livre
        readonly List<float> luzSombra = new List<float>();        // 0..1: força da sombra (entra e sai aos poucos)
        readonly Dictionary<Light, int> indiceLuz = new Dictionary<Light, int>();
        float proximaTroca; bool brilhosLigados;

        Text relogio; Image relogioIcone;
        // 18/10/2026 (chuva, etapa 2): ícone do clima no relógio (nuvem, chuva, tempestade) por cima da bolinha
        RawImage relogioClima; Texture2D icNublado, icChuva, icTempestade; int climaMostrado = -1;

        // 04/11/2026: uma vez em CADA carga da ReeloCity (1ª entrada vinda do menu e recarga), sem duplicar — ver CargaCidade
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Criar() => CargaCidade.Sempre("CicloDiaNoite.Criar", CriarNaCarga);
        static void CriarNaCarga()
        {
            if (SceneManager.GetActiveScene().name != "ReeloCity" || Instancia != null) return;
            new GameObject("CicloDiaNoite").AddComponent<CicloDiaNoite>();
        }

        // ------------------------------------------------ escolha do jogador (29/10/2026, item 11)
        // Eduardo: "hoje fica muito tempo escuro" → no menu (Configurações) o jogador escolhe Ciclo automático, Dia ou Noite.
        // Dia/Noite param o relógio numa hora fixa (12h / 22h); a troca é suave: a hora anda até lá em ~6 s (pelo caminho
        // direto, sem passar da meia-noite: o dia da semana não muda). Guardado em PlayerPrefs (o save jogador.json não muda).
        /// <summary>Modo de dia e noite escolhido pelo jogador.</summary>
        public enum ModoDiaNoite { Automatico = 0, Dia = 1, Noite = 2 }
        public const string CHAVE_MODO = "pipaverse.diaNoite";
        const float HORA_DIA = 12f, HORA_NOITE = 22f, TEMPO_TROCA = 6f;
        /// <summary>Modo atual (lido de PlayerPrefs ao carregar a cena).</summary>
        public static ModoDiaNoite Modo { get; private set; } = ModoDiaNoite.Automatico;
        float horaTrocaDe = -1f, tTroca;        // transição em andamento (horaTrocaDe ≥ 0)
        bool horaForcada;                       // DefinirHora (cena/missão/teste) manda até o jogador escolher de novo

        static float HoraDoModo(ModoDiaNoite m) => m == ModoDiaNoite.Noite ? HORA_NOITE : HORA_DIA;

        /// <summary>O jogador escolheu o modo (menu). Dia/Noite: a hora vai até 12h/22h aos poucos; automático: o relógio volta a andar dali.</summary>
        public static void DefinirModo(ModoDiaNoite m)
        {
            Modo = m;
            var ci = Instancia; if (ci == null) return;
            ci.horaForcada = false;
            if (m == ModoDiaNoite.Automatico) { ci.horaTrocaDe = -1f; return; }
            ci.horaTrocaDe = Hora; ci.tTroca = 0f;
        }

        void OnEnable() { PipaVerse.Mundo.StreamingSetores.CenaMudou += AoMudarSetor; }
        void OnDisable() { PipaVerse.Mundo.StreamingSetores.CenaMudou -= AoMudarSetor; }

        void Awake()
        {
            Instancia = this;
            Modo = (ModoDiaNoite)Mathf.Clamp(PlayerPrefs.GetInt(CHAVE_MODO, 0), 0, 2);
            Hora = Modo == ModoDiaNoite.Automatico ? HORA_INICIAL : HoraDoModo(Modo);   // ao abrir o jogo já começa na hora escolhida
        }

        /// <summary>Hora do quadro conforme o modo: automático anda; Dia/Noite fica parada (ou desliza até a hora do modo).</summary>
        void PassarHora(float dt)
        {
            if (Modo == ModoDiaNoite.Automatico || horaForcada)
            {
                // 12/11/2026 (t33): ritmo do período (dia/noite); se o quadro cruza 05h/19h, o resto do quadro anda no ritmo novo
                float h = Hora, resta = dt;
                for (int i = 0; i < 3 && resta > 0f; i++)
                {
                    float limite = EhPeriodoDia(h) ? Ajustes.horaFimDia : Ajustes.horaInicioDia;
                    float ate = Mathf.Repeat(limite - h, 24f); if (ate <= 0f) ate = 24f;
                    float spH = SegundosReaisPorHora(h), passo = resta / spH;
                    if (passo < ate) { h += passo; resta = 0f; }
                    else { h = limite + 1e-4f; resta -= ate * spH; }
                    h = Mathf.Repeat(h, 24f);
                }
                Hora = h;
                return;
            }
            if (horaTrocaDe < 0f) { Hora = HoraDoModo(Modo); return; }
            // tempo real (vale também com o jogo pausado no menu: o jogador vê a troca atrás do véu)
            tTroca += Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(tTroca / TEMPO_TROCA));
            Hora = Mathf.Lerp(horaTrocaDe, HoraDoModo(Modo), k);
            if (k >= 1f) horaTrocaDe = -1f;
        }

        void Start()
        {
            sol = RenderSettings.sun;
            if (sol == null) foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.type == LightType.Directional) { sol = l; break; }
            if (sol != null) { solCor0 = sol.color; solForca0 = sol.intensity; solYaw0 = sol.transform.eulerAngles.y; }
            if (RenderSettings.skybox != null)
            {
                ceu = new Material(RenderSettings.skybox) { name = RenderSettings.skybox.name + "_ciclo" };   // cópia: não altera o asset
                RenderSettings.skybox = ceu;
                ceuTinta0 = ceu.HasProperty("_Tint") ? ceu.GetColor("_Tint") : Color.gray;
                ceuExpo0 = ceu.HasProperty("_Exposure") ? ceu.GetFloat("_Exposure") : 1f;
            }
            ambCeu0 = RenderSettings.ambientSkyColor; ambMeio0 = RenderSettings.ambientEquatorColor; ambChao0 = RenderSettings.ambientGroundColor;
            nevoa0 = RenderSettings.fogColor; reflexo0 = RenderSettings.reflectionIntensity; sondaAmb0 = RenderSettings.ambientProbe;
            foreach (var v in FindObjectsByType<Volume>(FindObjectsSortMode.None))
            {
                if (!v.isGlobal || v.sharedProfile == null) continue;
                var perfil = v.profile;                                      // instância de execução (o asset fica igual)
                if (ajuste == null && perfil.TryGet(out ColorAdjustments ca)) { ajuste = ca; posExpo0 = ca.postExposure.value; }
                if (balanco == null && perfil.TryGet(out WhiteBalance wb)) { balanco = wb; temperatura0 = wb.temperature.value; }
            }
            interiores = FindFirstObjectByType<Jogo>();
            // 05/11/2026 (agente FF, ativação travada): as duas varreduras de todos os Transform da cidade (postes e salas) saíam no
            // quadro da ativação (402 ms no editor). Vão para a FilaCarga: até lá as listas de lâmpadas/luzes ficam vazias (de dia
            // nada acende; de noite os postes acendem um ou dois quadros depois, ainda por baixo da tela de carregamento).
            // 06/11/2026 (agente JJ): eram 263 ms num quadro só (build 05/11g) — agora em fatias (AcharPostesAosPoucos), as listas
            // novas só entram no fim, num passo, como antes
            if (FilaCarga.EntradaComoAntes) FilaCarga.Pedir(this, "CicloDiaNoite.AcharPostes", () => { AcharPostes(); brilhosLigados = false; proximaTroca = 0f; Aplicar(); });
            else FilaCarga.Pedir(this, "CicloDiaNoite.AcharPostes", AcharPostesNaFila());   // reaplica o liga/desliga com as lâmpadas novas
            CriarRelogio();
            Aplicar();
        }

        void Update()
        {
            PassarHora(Time.deltaTime);
            Aplicar();
        }

        /// <summary>Muda a hora na hora (teste, cenas da missão). Vale por cima do modo Dia/Noite do jogador até ele escolher de novo.</summary>
        public static void DefinirHora(float h) { Hora = Mathf.Repeat(h, 24f); if (Instancia != null) { Instancia.horaForcada = true; Instancia.horaTrocaDe = -1f; Instancia.Aplicar(); } }

        // ------------------------------------------------ hora → visual

        static float Suave(float a, float b, float x) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, x));

        Estado Dia() => new Estado { sol = solCor0, forcaSol = solForca0, ceu = ceuTinta0, exposicao = ceuExpo0, amb = Color.white, forcaAmb = 1f, nevoa = nevoa0, reflexo = reflexo0, posExpo = posExpo0, temperatura = temperatura0 };

        Estado Noturno() => new Estado
        {
            // 03/11/2026 (Eduardo: "de noite tá muito escuro, o personagem perde os detalhes — igual o GTA"): o GTA IV (tabela em
            // ClimaHorario) SOBE a exposição à noite e enche de ambiente azul; aqui a noite descia a exposição e o ambiente caía a ~0,1
            sol = new Color(0.62f, 0.72f, 1f), forcaSol = 0.42f,                       // lua (era 0,24)
            ceu = new Color(0.22f, 0.3f, 0.6f), exposicao = ceuExpo0 * 0.14f,   // azul-marinho, não preto (era 0,07); o morro da foto continua silhueta
            amb = new Color(0.72f, 0.8f, 1f), forcaAmb = 0.85f,   // 12/11 (t27, "de noite tá bugado": tudo lilás/roxo lavado): azul menos saturado, luminância 0,72→0,66 (era 0,55/0,65/1 ×1,1)
            nevoa = new Color(0.06f, 0.08f, 0.15f), reflexo = reflexo0 * 0.08f,   // 12/11 (t27): o vidro refletia o céu de DIA a 25% e ficava branco estourado à noite
            posExpo = posExpo0 + 0.2f, temperatura = temperatura0 - 8f   /* 12/11 (t27): era +0,3 e −18 — o azul forte virava lilás no ACES */   // como o GTA IV: exposição sobe à noite (era −0,05)
        };

        Estado Dourado(bool manha) => new Estado
        {
            sol = manha ? new Color(1f, 0.6f, 0.42f) : new Color(1f, 0.5f, 0.24f), forcaSol = solForca0 * (manha ? 0.55f : 0.7f),
            ceu = manha ? new Color(0.62f, 0.45f, 0.42f) : new Color(0.68f, 0.42f, 0.3f), exposicao = ceuExpo0 * 0.75f,
            amb = manha ? new Color(1f, 0.8f, 0.78f) : new Color(1f, 0.72f, 0.55f), forcaAmb = 0.78f,
            nevoa = manha ? new Color(0.85f, 0.66f, 0.62f) : new Color(0.9f, 0.6f, 0.42f), reflexo = reflexo0 * 0.7f,
            posExpo = posExpo0 - 0.1f, temperatura = temperatura0 + (manha ? 4f : 10f)
        };

        static Estado Misturar(Estado a, Estado b, float t)
        {
            return new Estado
            {
                sol = Color.Lerp(a.sol, b.sol, t), forcaSol = Mathf.Lerp(a.forcaSol, b.forcaSol, t),
                ceu = Color.Lerp(a.ceu, b.ceu, t), exposicao = Mathf.Lerp(a.exposicao, b.exposicao, t),
                amb = Color.Lerp(a.amb, b.amb, t), forcaAmb = Mathf.Lerp(a.forcaAmb, b.forcaAmb, t),
                nevoa = Color.Lerp(a.nevoa, b.nevoa, t), reflexo = Mathf.Lerp(a.reflexo, b.reflexo, t),
                posExpo = Mathf.Lerp(a.posExpo, b.posExpo, t), temperatura = Mathf.Lerp(a.temperatura, b.temperatura, t)
            };
        }

        /// <summary>Noite → amanhecer (05h–06h15) → dia (06h15–07h30) … dia → entardecer (16h30–17h45) → noite (17h45–19h).</summary>
        Estado Agora(float h)
        {
            if (h < 5f || h >= 19f) return Noturno();
            if (h < 6.25f) return Misturar(Noturno(), Dourado(true), Suave(5f, 6.25f, h));
            if (h < 7.5f) return Misturar(Dourado(true), Dia(), Suave(6.25f, 7.5f, h));
            if (h < 16.5f) return Dia();
            if (h < 17.75f) return Misturar(Dia(), Dourado(false), Suave(16.5f, 17.75f, h));
            return Misturar(Dourado(false), Noturno(), Suave(17.75f, 19f, h));
        }

        void Aplicar()
        {
            float h = Hora;
            var e = Agora(h);
            Noite = h < 6f ? 1f - Suave(5.4f, 6.3f, h) : Suave(17.6f, 18.5f, h);

            if (sol != null)
            {
                // 12/11/2026 (t32): sol e lua parados; a luz aponta do sol de dia e da lua de noite (troca só com as duas apagadas)
                bool dia = h >= 6f && h < 18f;
                var rotSol = Quaternion.Euler(SOL_ELEVACAO, solYaw0 + SOL_GIRO, 0f);
                var rotLua = Quaternion.Euler(LUA_ELEVACAO, solYaw0 + LUA_GIRO, 0f);
                var alvoSol = dia ? rotSol : rotLua;
                if (Quaternion.Angle(sol.transform.rotation, alvoSol) > 0.3f) sol.transform.rotation = alvoSol;
                float vis = dia ? VisSol(h) : VisLua(h);   // a luz some e volta junto com o astro (sem salto na troca)
                sol.color = e.sol;
                sol.intensity = e.forcaSol * vis;
                // 13/11/2026 (o12d, aprovado pelo Eduardo): teto da força da sombra de dia 1,0 -> 0,8 (sombra menos "carimbada"; a noite fica 0,4)
                sol.shadowStrength = Mathf.Lerp(0.4f, SOMBRA_DIA, 1f - Noite);   // 03/11: lua mais suave
                Shader.SetGlobalVector("_PV_AstroDir", -sol.transform.forward);
                Shader.SetGlobalFloat("_PV_Noite", Noite);
                // o céu (CeuNublado) desenha o sol e a lua cada um no seu lugar, sumindo e aparecendo aos poucos (w = 1: valores postos)
                Shader.SetGlobalVector("_PV_SolDir", (Vector4)(rotSol * Vector3.back) + new Vector4(0f, 0f, 0f, 1f));
                Shader.SetGlobalVector("_PV_LuaDir", (Vector4)(rotLua * Vector3.back) + new Vector4(0f, 0f, 0f, 1f));
                Shader.SetGlobalFloat("_PV_SolVis", VisSol(h));
                Shader.SetGlobalFloat("_PV_LuaVis", VisLua(h));
            }
            if (ceu != null)
            {
                if (ceu.HasProperty("_Tint")) ceu.SetColor("_Tint", e.ceu);
                if (ceu.HasProperty("_Exposure")) ceu.SetFloat("_Exposure", e.exposicao);
            }
            if (interiores == null || !interiores.DentroDeLoja)
            {
                var k = e.amb * e.forcaAmb;
                RenderSettings.ambientSkyColor = ambCeu0 * k;
                RenderSettings.ambientEquatorColor = ambMeio0 * k;
                RenderSettings.ambientGroundColor = ambChao0 * k;
                RenderSettings.reflectionIntensity = e.reflexo;
                var sh = sondaAmb0;
                for (int c = 0; c < 9; c++) { sh[0, c] *= k.r; sh[1, c] *= k.g; sh[2, c] *= k.b; }
                RenderSettings.ambientProbe = sh;
            }
            if (RenderSettings.fogMode == FogMode.Linear) RenderSettings.fogColor = e.nevoa;   // embaixo d'água a névoa é da água
            if (ajuste != null) ajuste.postExposure.value = e.posExpo;
            if (balanco != null) balanco.temperature.value = e.temperatura;

            AtualizarPostes();
            AtualizarRelogio();
            AtualizarIconeClima();
        }

        // ------------------------------------------------ postes

        System.Collections.IEnumerator AcharPostesNaFila()
        {
            var e = AcharPostesAosPoucos();
            while (e.MoveNext()) yield return null;
            brilhosLigados = false; proximaTroca = 0f; Aplicar();   // reaplica o liga/desliga com as lâmpadas novas
        }

        /// <summary>Tudo de uma vez (testes de modo de edição chamam por reflexão).</summary>
        void AcharPostes() { var e = AcharPostesAosPoucos(); while (e.MoveNext()) { } }

        /// <summary>Tempo de varredura por fatia (s); depois a fatia devolve o quadro (yield) e continua do mesmo ponto.</summary>
        const float FATIA_POSTES_S = 0.010f;

        /// <summary>
        /// 06/11/2026 (agente JJ): a mesma varredura de antes (todos os Transform ativos da cidade num retrato só, tirado no 1º passo,
        /// na mesma ordem), em fatias de ~10 ms. As lâmpadas achadas ficam numa lista local e só entram nas listas do ciclo no último
        /// passo — o Update nunca vê lista pela metade. Mesmo resultado, mesma ordem.
        /// </summary>
        System.Collections.IEnumerator AcharPostesAosPoucos()
        {
            var achadas = new List<(Vector3 p, bool led, float altura)>();
            var setorAchada = new List<string>();
            // 06/11/2026 (agente SS): cidade por partes. Os postes que o pipeline das cenas de setor já mediu (o visual pode estar numa
            // cena de setor descarregada) vêm do pacote; a varredura só olha o que ficou fora dele (ver DadosSetoresCidade.Ignorar)
            var pacote = PipaVerse.Mundo.DadosSetoresCidade.Atual;
            if (pacote != null && pacote.lampadas != null)
                foreach (var l in pacote.lampadas) { achadas.Add((l.p, l.led, l.altura)); setorAchada.Add(l.setor ?? ""); }
            var todos = FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            float tf = Time.realtimeSinceStartup;
            for (int it = 0; it < todos.Length; it++)
            {
                if (Time.realtimeSinceStartup - tf > FATIA_POSTES_S) { yield return null; tf = Time.realtimeSinceStartup; }
                var t = todos[it];
                if (t == null) continue;
                if (!t.name.StartsWith("Poste") && !t.name.StartsWith("Praca_redonda_poste")) continue;
                if (PipaVerse.Mundo.DadosSetoresCidade.Ignorar(t)) continue;
                LampadasDe(t, achadas);
                while (setorAchada.Count < achadas.Count) setorAchada.Add("");
            }
            todos = null;
            yield return null;
            var salas = new List<Bounds>();
            var e = SalasAosPoucos(salas);
            while (e.MoveNext()) yield return null;
            // ---- daqui para baixo, num passo só (como antes)
            for (int ia = 0; ia < achadas.Count; ia++) AdicionarLampada(achadas[ia].p, achadas[ia].led, achadas[ia].altura, setorAchada[ia]);
            Material MatBrilho(Color cor, string nome)
            {
                var m = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = nome, enableInstancing = true };
                m.SetColor("_BaseColor", cor * 4.5f);                                            // HDR: o bloom faz o brilho
                return m;
            }
            MarcarLampadasPertoDeSalas(salas);
            // 06/11/2026 (agente WW): sala de dentro que chega com uma cena de setor perto entra na conta (sombra das lâmpadas dela)
            salasMarcadas = salas;
            PipaVerse.Mundo.ObjetosSetor.Observar(this, "Interior_", SalaChegou);
            var matLed = MatBrilho(COR_LED, "lampada_poste_led"); var matSodio = MatBrilho(COR_SODIO, "lampada_poste_sodio");
            var prim = GameObject.CreatePrimitive(PrimitiveType.Sphere); var malha = prim.GetComponent<MeshFilter>().sharedMesh;
            if (Application.isPlaying) Destroy(prim); else DestroyImmediate(prim);                 // (teste em modo de edição)
            var pai = new GameObject("LampadasPostes").transform; pai.SetParent(transform, false);
            for (int i = 0; i < lampadas.Count; i++)
            {
                var go = new GameObject("lampada", typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(pai, false); go.transform.position = lampadas[i]; go.transform.localScale = Vector3.one * 0.32f;
                go.GetComponent<MeshFilter>().sharedMesh = malha;
                var mr = go.GetComponent<MeshRenderer>(); mr.sharedMaterial = lampadaLed[i] ? matLed : matSodio; mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
                go.SetActive(false);
                brilhos.Add(go);
            }
            for (int i = 0; i < LUZES_POSTE + LUZES_RESERVA; i++)
            {
                var l = new GameObject("luz_poste").AddComponent<Light>();
                l.transform.SetParent(pai, false);
                l.type = LightType.Spot; l.shadows = LightShadows.None; l.intensity = 0f; l.enabled = false;
                indiceLuz[l] = luzes.Count; luzes.Add(l); luzDaLampada.Add(-1); luzAcesa.Add(0f); luzSaindo.Add(false); luzSombra.Add(0f);
            }
        }

        /// <summary>
        /// As lâmpadas de um poste (a regra de sempre, separada em 06/11/2026 pelo agente SS para o pipeline das cenas de setor medir
        /// igual, DadosSetoresCidade.Coleta): <paramref name="t"/> com nome Poste*/Praca_redonda_poste* que não é peça de outro poste;
        /// cada filho LuzLED é uma lâmpada LED; sem LuzLED, uma de sódio no topo da caixa das malhas (poste de 2,5 a 16 m).
        /// </summary>
        public static void LampadasDe(Transform t, List<(Vector3 p, bool led, float altura)> achadas)
        {
            var n = t.name;
            if (!n.StartsWith("Poste") && !n.StartsWith("Praca_redonda_poste")) return;
            if (t.parent != null && t.parent.name.StartsWith("Poste")) return;              // peça de um poste já contado
            // 19/10: postes da rede elétrica nova têm o ponto da luminária marcado (LuzLED, um por braço)
            bool temLed = false;
            Bounds b = default; bool tem = false;
            foreach (var r in t.GetComponentsInChildren<MeshRenderer>())
            {
                if (!tem) { b = r.bounds; tem = true; } else b.Encapsulate(r.bounds);
            }
            // altura da lâmpada = até o pé do próprio poste (medido 21/10: 8,5–9 m nos postes de rua, ~4,2 m nos de praça)
            foreach (Transform f in t) if (f.name == "LuzLED") { achadas.Add((f.position, true, tem ? f.position.y - b.min.y : 8.5f)); temLed = true; }
            if (temLed) return;
            if (!tem || b.size.y < 2.5f || b.size.y > 16f) return;
            // lâmpada no alto: no topo, deslocada para o lado do braço (o lado mais comprido do desenho)
            var topo = new Vector3(b.center.x, b.max.y - 0.35f, b.center.z);
            achadas.Add((topo, false, topo.y - b.min.y));
        }

        /// <summary>29/10/2026: marca as lâmpadas cuja luz (alcance da spot) chega à caixa de alguma sala de dentro (Interior_*).
        /// Caixa pela malha (vale também com a sala desligada). Só essas fazem sombra.</summary>
        void MarcarLampadasPertoDeSalas(List<Bounds> salas)
        {
            lampadaPertoDeSala.Clear();
            for (int i = 0; i < lampadas.Count; i++)
            {
                float r = Alcance(alturaLampada[i]); bool perto = false;
                foreach (var b in salas) if (b.SqrDistance(lampadas[i]) < r * r) { perto = true; break; }
                lampadaPertoDeSala.Add(perto);
            }
        }

        /// <summary>Caixas das salas de dentro (Interior_*, ativas ou não), em fatias de ~10 ms (06/11/2026, agente JJ).</summary>
        System.Collections.IEnumerator SalasAosPoucos(List<Bounds> salas)
        {
            var todos = FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            float tf = Time.realtimeSinceStartup;
            for (int it = 0; it < todos.Length; it++)
            {
                if (Time.realtimeSinceStartup - tf > FATIA_POSTES_S) { yield return null; tf = Time.realtimeSinceStartup; }
                var t = todos[it];
                if (t == null || !t.name.StartsWith("Interior_")) continue;
                if (CaixaSala(t, out var b)) salas.Add(b);
            }
        }

        /// <summary>Caixa da sala pela malha (vale com a sala desligada).</summary>
        static bool CaixaSala(Transform t, out Bounds b)
        {
            bool tem = false; b = default;
            foreach (var mf in t.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null) continue;
                var mb = mf.sharedMesh.bounds; var m = mf.transform.localToWorldMatrix;
                for (int c = 0; c < 8; c++)
                {
                    var q = m.MultiplyPoint3x4(new Vector3((c & 1) == 0 ? mb.min.x : mb.max.x, (c & 2) == 0 ? mb.min.y : mb.max.y, (c & 4) == 0 ? mb.min.z : mb.max.z));
                    if (!tem) { b = new Bounds(q, Vector3.zero); tem = true; } else b.Encapsulate(q);
                }
            }
            return tem;
        }

        /// <summary>Caixas das salas já marcadas (as que chegam depois, com a cena de setor, somam aqui).</summary>
        List<Bounds> salasMarcadas;

        /// <summary>06/11/2026 (agente WW): sala Interior_* chegou com uma cena de setor perto — a caixa fica (a sala não muda de lugar).</summary>
        void SalaChegou(Transform t)
        {
            if (salasMarcadas == null || t == null || !CaixaSala(t, out var b)) return;
            foreach (var s in salasMarcadas) if (s.center == b.center && s.size == b.size) return;   // já contada
            salasMarcadas.Add(b);
            MarcarLampadasPertoDeSalas(salasMarcadas);
        }

        void AdicionarLampada(Vector3 p, bool led, float altura, string setor = "")
        {
            lampadas.Add(p); alturaLampada.Add(Mathf.Clamp(altura, 2.5f, 12f)); lampadaLed.Add(led); setorLampada.Add(setor ?? "");
        }

        /// <summary>06/11/2026 (agente SS): lâmpadas que podem acender agora (as do núcleo e as das cenas de setor carregadas) / total.</summary>
        public static string ContagemLampadas
        {
            get
            {
                var ci = Instancia; if (ci == null) return "sem ciclo";
                int disp = 0, acesas = 0, brilho = 0, comSetor = 0;
                for (int i = 0; i < ci.lampadas.Count; i++) { if (ci.Disponivel(i)) disp++; if (ci.setorLampada[i].Length > 0) comSetor++; }
                for (int k = 0; k < ci.luzes.Count; k++) if (ci.luzes[k].enabled && ci.luzes[k].intensity > 0f) acesas++;
                foreach (var g in ci.brilhos) if (g != null && g.activeSelf) brilho++;
                return $"lâmpadas {ci.lampadas.Count} (de cena de setor {comSetor}, disponíveis {disp}), brilhos ligados {brilho}, luzes acesas {acesas}";
            }
        }

        /// <summary>Configura a luz para a lâmpada i: spot para baixo (poste alto) ou pontual (luminária baixa de praça).</summary>
        void ConfigurarLuz(Light l, int i)
        {
            float h = alturaLampada[i];
            l.color = lampadaLed[i] ? COR_LED : COR_SODIO; l.range = Alcance(h);
            if (h >= 6f)
            {
                l.type = LightType.Spot; l.spotAngle = ANGULO_CONE; l.innerSpotAngle = ANGULO_MIOLO;
                l.transform.SetPositionAndRotation(lampadas[i] + Vector3.down * 0.15f, Quaternion.Euler(90f, 0f, 0f));
            }
            else { l.type = LightType.Point; l.transform.position = lampadas[i] + Vector3.down * 0.25f; }
        }

        static float Alcance(float h) => h >= 6f ? Mathf.Max(8f, h * ALCANCE_POR_ALTURA) : Mathf.Max(8f, h * 2.5f);
        float ForcaBase(int i) { float h = alturaLampada[i]; return E_ALVO * h * h * (h >= 6f ? 1f : 0.8f) * (lampadaLed[i] ? 1f : FATOR_SODIO); }

        // 29/10/2026 (T27, reprovação: "luz aparecendo/sumindo ao girar a câmera"): a escolha agora é SÓ pela distância, sem
        // olhar para onde a câmera aponta. Girar a câmera não troca nenhuma lâmpada; só andar troca, e aos poucos (0,6 s).
        static float Nota(Vector3 p, Vector3 c, Vector3 fw) => (p - c).magnitude;

        /// <summary>Para a chuva (ChuvaGotas): se a luz é de um poste, devolve a força equivalente para a gota (a escala da
        /// regra antiga, ≈2,2 no máximo) e, se for spot, troca a esfera da luz por uma que fica só embaixo da luminária
        /// (a chuva acima da lâmpada não acende).</summary>
        public static bool LuzDePosteNaChuva(Light l, ref Vector3 pos, ref float alcance, out float forca)
        {
            forca = 0f; var ci = Instancia;
            if (ci == null || l == null || !ci.indiceLuz.TryGetValue(l, out int k)) return false;
            int i = ci.luzDaLampada[k]; if (i < 0) return true;
            float h = ci.alturaLampada[i];
            forca = l.intensity / (h * h) * 2f * FATOR_CHUVA;
            if (l.type == LightType.Spot) { alcance = h * 0.75f; pos = ci.lampadas[i] + Vector3.down * alcance; }
            return true;
        }

        readonly List<int> ordem = new List<int>();
        readonly List<float> notaLampada = new List<float>();
        readonly HashSet<int> escolhidas = new HashSet<int>();
        readonly List<int> sombraAlvo = new List<int>();
        float corteLuzes = RAIO_LUZES;

        void AtualizarPostes()
        {
            bool ligar = Noite > 0.25f;
            if (ligar != brilhosLigados || setoresMudaram)
            {
                // 06/11/2026 (agente SS): a lâmpada de um poste cujo visual está numa cena de setor descarregada não brilha
                brilhosLigados = ligar;
                for (int i = 0; i < brilhos.Count; i++) brilhos[i].SetActive(ligar && Disponivel(i));
                if (setoresMudaram) { setoresMudaram = false; proximaTroca = 0f; }   // troca as luzes já na próxima rodada
            }
            var cam = Camera.main;
            if (!ligar || cam == null) { ApagarLuzes(); return; }
            PassoPostes(cam.transform.position, cam.transform.forward, Time.unscaledTime, Time.unscaledDeltaTime);
        }

        void ApagarLuzes()
        {
            for (int k = 0; k < luzes.Count; k++)
            {
                if (luzes[k].enabled) luzes[k].enabled = false;
                luzDaLampada[k] = -1; luzAcesa[k] = 0f; luzSaindo[k] = false; luzSombra[k] = 0f;
                if (luzes[k].shadows != LightShadows.None) luzes[k].shadows = LightShadows.None;
            }
        }

        /// <summary>Um quadro das luzes dos postes, com a câmera em c olhando para fw (separado do Update para poder ser medido).</summary>
        void PassoPostes(Vector3 c, Vector3 fw, float agora, float dt)
        {
            if (agora >= proximaTroca || agora < proximaTroca - 1f) { proximaTroca = agora + TROCA_LUZES; EscolherLampadas(c, fw); }
            float noite = Mathf.InverseLerp(0.25f, 1f, Noite);
            float passo = Mathf.Clamp(dt, 0f, 0.1f) / TEMPO_ACENDER;
            int comSombra = 0;
            for (int k = 0; k < luzes.Count; k++) if (luzSombra[k] > 0f) comSombra++;
            for (int k = 0; k < luzes.Count; k++)
            {
                int i = luzDaLampada[k]; if (i < 0) continue;
                var l = luzes[k];
                luzAcesa[k] = Mathf.MoveTowards(luzAcesa[k], luzSaindo[k] ? 0f : 1f, passo);
                // sombra: só as SOMBRAS_PERTO escolhidas; a nova só entra quando uma antiga já saiu (nunca mais de 4 ao mesmo tempo)
                bool querSombra = !luzSaindo[k] && sombraAlvo.Contains(k);
                if (querSombra && luzSombra[k] <= 0f && comSombra >= SombrasPostesMax) querSombra = false;
                float s0 = luzSombra[k];
                luzSombra[k] = Mathf.MoveTowards(s0, querSombra ? 1f : 0f, passo);
                if (s0 <= 0f && luzSombra[k] > 0f) comSombra++; else if (s0 > 0f && luzSombra[k] <= 0f) comSombra--;
                if (luzSombra[k] > 0f) { if (l.shadows != LightShadows.Soft) l.shadows = LightShadows.Soft; l.shadowStrength = Mathf.SmoothStep(0f, 1f, luzSombra[k]); }
                else if (l.shadows != LightShadows.None) l.shadows = LightShadows.None;
                if (luzSaindo[k] && luzAcesa[k] <= 0f && luzSombra[k] <= 0f) { luzDaLampada[k] = -1; luzSaindo[k] = false; l.intensity = 0f; l.enabled = false; continue; }
                // força: sobe com a noite, acende/apaga aos poucos e esmaece perto do corte
                float borda = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(corteLuzes * 0.78f, corteLuzes, Nota(lampadas[i], c, fw)));
                l.intensity = ForcaBase(i) * noite * borda * Mathf.SmoothStep(0f, 1f, luzAcesa[k]);
            }
        }

        /// <summary>Escolhe as LUZES_POSTE lâmpadas da vez (a cada TROCA_LUZES s). Lâmpada que sai da lista apaga aos poucos e só
        /// então a luz fica livre; lâmpada que entra recebe uma luz livre e acende aos poucos.</summary>
        void EscolherLampadas(Vector3 c, Vector3 fw)
        {
            notaLampada.Clear(); ordem.Clear();
            bool semSombraNaSala = SombrasPostesMax <= 0 && CameraNumaSala(c);   // 12/11 (o12d): perfil leve e câmera dentro de uma sala
            for (int i = 0; i < lampadas.Count; i++) { float nt = Nota(lampadas[i], c, fw); notaLampada.Add(nt); if (nt < RAIO_LUZES && Disponivel(i) && !(semSombraNaSala && i < lampadaPertoDeSala.Count && lampadaPertoDeSala[i])) ordem.Add(i); }
            ordem.Sort((a, b) => notaLampada[a].CompareTo(notaLampada[b]));
            if (ordem.Count > LUZES_POSTE) ordem.RemoveRange(LUZES_POSTE, ordem.Count - LUZES_POSTE);
            corteLuzes = ordem.Count == LUZES_POSTE ? Mathf.Max(30f, notaLampada[ordem[ordem.Count - 1]]) : RAIO_LUZES;
            escolhidas.Clear(); foreach (var i in ordem) escolhidas.Add(i);
            // a luz que já está na lâmpada escolhida continua nela (e volta a acender se estava apagando); as outras apagam
            for (int k = 0; k < luzes.Count; k++)
            {
                int i = luzDaLampada[k]; if (i < 0) continue;
                luzSaindo[k] = !escolhidas.Remove(i);
            }
            // lâmpadas novas (da mais perto para a mais longe) pegam uma luz livre; sem livre, a que está apagando e já quase apagou
            foreach (var i in ordem)
            {
                if (!escolhidas.Contains(i)) continue;
                int livre = -1; float menor = 2f;
                for (int k = 0; k < luzes.Count; k++)
                {
                    if (luzDaLampada[k] < 0) { livre = k; menor = 0f; break; }
                    if (luzSaindo[k] && luzSombra[k] <= 0f && luzAcesa[k] < menor) { menor = luzAcesa[k]; livre = k; }
                }
                if (livre < 0 || menor > 0.35f) break;   // sem luz sobrando: espera a próxima troca
                escolhidas.Remove(i);
                luzDaLampada[livre] = i; luzSaindo[livre] = false; luzAcesa[livre] = 0f;
                ConfigurarLuz(luzes[livre], i); luzes[livre].intensity = 0f; luzes[livre].enabled = true;
            }
            // sombra: as SOMBRAS_PERTO luzes spot acesas mais perto da câmera (quem já tem sombra ganha 4 m de vantagem: não fica trocando)
            sombraAlvo.Clear();
            for (int k = 0; k < luzes.Count; k++)
                if (luzDaLampada[k] >= 0 && !luzSaindo[k] && luzes[k].type == LightType.Spot && lampadaPertoDeSala[luzDaLampada[k]] && (lampadas[luzDaLampada[k]] - c).sqrMagnitude < RAIO_SOMBRA * RAIO_SOMBRA)
                    sombraAlvo.Add(k);
            sombraAlvo.Sort((a, b) => DistSombra(a, c).CompareTo(DistSombra(b, c)));
            int maxSombras = Mathf.Clamp(SombrasPostesMax, 0, SOMBRAS_PERTO);
            if (sombraAlvo.Count > maxSombras) sombraAlvo.RemoveRange(maxSombras, sombraAlvo.Count - maxSombras);
        }

        /// <summary>12/11/2026 (o12d): a câmera está dentro da caixa (+0,5 m de cada lado) de alguma sala de dentro (Interior_*).</summary>
        bool CameraNumaSala(Vector3 c)
        {
            if (salasMarcadas == null) return false;
            foreach (var b in salasMarcadas) { var e = b; e.Expand(1f); if (e.Contains(c)) return true; }
            return false;
        }

        float DistSombra(int k, Vector3 c) => Vector3.Distance(lampadas[luzDaLampada[k]], c) - (luzSombra[k] > 0f ? 4f : 0f);

        // ------------------------------------------------ relógio

        void CriarRelogio()
        {
            var go = new GameObject("Relogio", typeof(Canvas), typeof(CanvasScaler));
            go.transform.SetParent(transform, false);
            var cv = go.GetComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = 11;
            var sc = go.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1280, 720); sc.matchWidthOrHeight = 0.5f;
            var cartao = Pv.CartaoEm(go.transform, "relogio", new Vector2(1, 1), new Vector2(-16, -64), new Vector2(112, 34), null, 17f, 4f);
            relogioIcone = Pv.Arredondado(cartao, "icone", Pv.Amarelo, 9f);
            UIUtil.Ancorar(relogioIcone.rectTransform, new Vector2(0, 0.5f), new Vector2(12, 0), new Vector2(18, 18));
            relogio = Pv.Texto(cartao, "hora", "08:00", 18, Pv.Tinta, TextAnchor.MiddleCenter, true);
            UIUtil.Esticar(relogio.rectTransform); relogio.rectTransform.offsetMin = new Vector2(30, 0);
            relogio.raycastTarget = false;
            icNublado = Resources.Load<Texture2D>("Icones/clima_nublado");
            icChuva = Resources.Load<Texture2D>("Icones/clima_chuva");
            icTempestade = Resources.Load<Texture2D>("Icones/clima_tempestade");
            relogioClima = new GameObject("clima", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            relogioClima.transform.SetParent(relogioIcone.transform, false);
            UIUtil.Ancorar(relogioClima.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(16, 16));
            relogioClima.raycastTarget = false; relogioClima.enabled = false;
        }

        /// <summary>0 limpo, 1 nublado, 2 chuva/garoa, 3 tempestade (ClimaHorario). Fora do limpo a bolinha fica cinza/azul/escura
        /// com o desenho branco da nuvem por cima.</summary>
        void AtualizarIconeClima()
        {
            if (relogioClima == null) return;
            float c = GTA4.ClimaHorario.Chuva;
            int e = GTA4.ClimaHorario.Atual == GTA4.TipoClima.Tempestade ? 3 : c > 0.02f ? 2 : GTA4.ClimaHorario.Nublado > 0.5f ? 1 : 0;
            if (e == climaMostrado) return;
            climaMostrado = e;
            if (e == 0) { relogioClima.enabled = false; minutoMostrado = -1; return; }   // volta o sol/lua no próximo quadro
            relogioClima.texture = e == 3 ? icTempestade : e == 2 ? icChuva : icNublado;
            relogioClima.enabled = relogioClima.texture != null;
            relogioIcone.color = e == 3 ? new Color(0.27f, 0.25f, 0.38f) : e == 2 ? new Color(0.29f, 0.48f, 0.72f) : new Color(0.55f, 0.6f, 0.68f);
        }

        int minutoMostrado = -1;
        void AtualizarRelogio()
        {
            if (relogio == null) return;
            int min = Mathf.FloorToInt(Hora * 60f) % (24 * 60);
            min -= min % 10;                                                                     // de 10 em 10 minutos do jogo
            if (min == minutoMostrado) return;
            minutoMostrado = min;
            relogio.text = $"{min / 60:00}:{min % 60:00}";
            // sol amarelo de dia, laranja no amanhecer/entardecer, lua roxa de noite
            if (climaMostrado <= 0) relogioIcone.color = Noite > 0.6f ? Pv.Roxo : (Noite > 0.05f || Hora < 7.5f || Hora > 16.5f ? Pv.Laranja : Pv.Amarelo);
        }
    }
}
