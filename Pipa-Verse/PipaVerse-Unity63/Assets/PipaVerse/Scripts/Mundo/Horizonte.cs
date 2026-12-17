using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace PipaVerse.Mundo
{
    /// <summary>
    /// Horizonte por perfil (05/11/2026, agente DD; Eduardo: "o jogo tá carregando a cidade toda ainda no horizonte ... nenhum jogo
    /// atual faz isso"). Antes: corte distante da câmera 1 200 m (a cidade inteira) com a névoa acabando em 650 m — tudo entre 650 e
    /// 1 200 m era desenhado já 100% coberto pela névoa (custo sem nada na tela), e o que ficava entre 200 e 650 m ia com o detalhe
    /// que o LOD deixasse. Agora, como nos jogos de mundo aberto:
    /// <list type="bullet">
    /// <item>corte distante por perfil (<see cref="Corte"/>: 300 / 420 / 550 m na rua; o VisaoPorAltura ainda abre até
    ///   <see cref="MultAltura"/>× quando a câmera sobe);</item>
    /// <item>névoa casada com o corte: termina em <see cref="FRACAO_FIM"/> do corte (o que some no corte já está todo na cor da névoa,
    ///   e o céu tem a mesma cor no horizonte — ClimaHorario põe _CorHorizonte = cor da névoa), começa no máximo em
    ///   <see cref="FRACAO_INICIO"/> do fim;</item>
    /// <item>corte por tamanho da GPU (GPU Resident Drawer, <see cref="TelaMinima"/> % da tela): o GRD não respeita
    ///   Camera.layerCullDistances nos MeshRenderer que ele desenha, então o "objeto pequeno some cedo" do cenário é este;</item>
    /// <item>oclusão da GPU (GRD, sem assar nada): chave por perfil em <see cref="OCLUSAO_GPU"/>, hoje desligada (ver a medição ali);
    ///   o occlusion culling assado da Unity não existe na cena (m_OcclusionCullingData vazio);</item>
    /// <item>distância por camada (<see cref="DistanciaCamada"/>, aplicada pelo DistanciaDeCorte) para os SkinnedMeshRenderer, que o GRD
    ///   não desenha: moradores/animais (camada Moradores) e os miúdos das camadas 14/15.</item>
    /// </list>
    /// Luzes dos postes já são um pool das 32 mais perto até 120 m (CicloDiaNoite) e as sombras seguem o PerfilGrafico (35/50/70 m).
    /// Nível 0 Baixa, 1 Média, 2 Alta (o mesmo do PerfilGrafico). Chamado por <see cref="PerfilGrafico.AplicarUrp"/>.
    /// </summary>
    public static class Horizonte
    {
        /// <summary>Desligado = volta ao comportamento antigo (para medir A/B). Padrão ligado.</summary>
        public static bool Ligado { get; set; } = true;
        /// <summary>Nível atual (0 Baixa, 1 Média, 2 Alta).</summary>
        public static int Nivel { get; private set; } = 1;

        // 06/11/2026 (agente QQ, streaming em anéis; coordenador: "no PC fraco, raios e névoa menores"): Baixa 300 → 220 m (a névoa
        // termina em 207 m): o anel longe (versão distante por célula, 150 m até o fim da névoa) fica pequeno na máquina fraca
        // 06/11/2026 (agente QQ; ordem do Eduardo "carregar 50 m ... no campo de visão"): na Baixa não há anel longe — o médio (LOD mais
        // simples do próprio modelo) vai até 110 m no campo de visão, então a névoa termina antes dele (115 × 0,94 = 108 m) e não sobe com a altura
        // (13/11: na Baixa o corte e o médio sobem juntos com a altura da câmera — ver NaAltura; MULT_ALTURA[0] continua 1,0)
        static readonly float[] CORTE = { 115f, 420f, 550f };
        static readonly float[] MULT_ALTURA = { 1.0f, 1.5f, 1.6f };   // antes 2× em todos: do alto de uma torre (103 m) a Alta voltava a 1 071 m
        static readonly float[] TELA_MINIMA = { 1.0f, 0.6f, 0.4f };
        static readonly float[] MORADORES = { 70f, 100f, 140f };
        static readonly float[] MIUDOS = { 45f, 55f, 60f };        // camada 14 (DistanciaDeCorte.Camada)
        static readonly float[] MIUDOS_WEB = { 40f, 45f, 50f };    // camada 15 (só build otimizada)
        // Oclusão da GPU: medida em 05/11 no editor (4 vistas, Baixa e Alta) — tira 60–85% dos triângulos mas SOBE os batches (+50–70%) e o
        // tempo de render da CPU (+5–60%); ficou DESLIGADA. Ligar só para teste A/B na build (placa fraca limitada por triângulos).
        static readonly bool[] OCLUSAO_GPU = { false, false, false };

        /// <summary>Fim da névoa = esta fração do corte distante.</summary>
        public const float FRACAO_FIM = 0.94f;
        /// <summary>Início da névoa no máximo esta fração do fim.</summary>
        public const float FRACAO_INICIO = 0.4f;

        // 06/11/2026 (agente QQ): na máquina fraca e no perfil mínimo o horizonte fica no da Baixa mesmo quando o Automático sobe a
        // qualidade (b5: subiu para Média, a névoa foi a 420 m e o anel longe — que a Baixa não tem — voltou a carregar)
        static int N => PipaVerse.Demo.MenuInicial.MaquinaFraca || OrcamentoVideo.Minimo ? 0 : Mathf.Clamp(Nivel, 0, 2);
        /// <summary>Corte distante da câmera do jogo (m): o do perfil na rua; na Baixa sobe com a altura da câmera (<see cref="NaAltura"/>).</summary>
        public static float Corte => NaAltura(CORTE[N], YCamera);
        /// <summary>Corte distante do perfil na altura da rua (m), sem a correção de altura.</summary>
        public static float CorteRua => CORTE[N];

        // 13/11/2026 (agente nevoa_altura; Eduardo: "pode fazer esse negocio da nevoa sim"): na Baixa/mínimo, de um telhado de 100 m todo o
        // chão estava a mais de 115 m da câmera — além do corte — e só se via a cor da névoa. Agora, só na Baixa (a Média/Alta já sobem
        // por MULT_ALTURA), o corte e o anel médio do streaming crescem com a altura da câmera acima da rua (rodada6: para o chão a
        // ANGULO_CHAO° abaixo do horizonte ficar dentro do corte): d(h) = d + (h − ALTURA_LIVRE) / sen(ANGULO_CHAO), teto d × TETO_ALTURA. Até ALTURA_LIVRE fica IDÊNTICO.
        /// <summary>Liga a correção de altura da Baixa (desligado = como até 12/11, para medir A/B).</summary>
        public static bool AlturaLigada { get; set; } = true;
        /// <summary>Y da rua (m): o mesmo chão de referência do VisaoPorAltura (yReferencia 0; ruas a 0–0,2 m).</summary>
        public const float Y_RUA = 0f;
        /// <summary>Câmera até esta altura acima da rua (m) não muda nada: patamares 0–13 m, laje 15, circuito de telhados 18 + câmera.</summary>
        public const float ALTURA_LIVRE = 25f;
        /// <summary>
        /// Teto da correção (× a distância da rua) = corte da Média na rua ÷ corte da Baixa (420/115 ≈ 3,65): do telhado mais alto a
        /// Baixa vê no máximo o que a Média já vê na rua (corte 420 m, névoa até 395 m; o anel médio vai a ~400 m só no campo de visão).
        /// </summary>
        public const float TETO_ALTURA = 420f / 115f;
        /// <summary>
        /// 13/11/2026 rodada6 (avaliador da Fase F): ângulo abaixo do horizonte (graus) até onde o chão fica dentro do corte quando a
        /// câmera sobe. De um telhado o próprio telhado/parapeito tapa o chão mais perto (câmera do jogo 8–10 m acima do telhado:
        /// tudo abaixo de ~44° fica escondido); a cidade aparece entre ~15° e ~44°. A conta antiga (mesmo alcance horizontal da rua,
        /// ~110 m) só abria o chão abaixo de ~45° — exatamente o que o telhado tapa — e a prova da Fase F deu "SÓ NÉVOA" de novo.
        /// </summary>
        public const float ANGULO_CHAO = 16f;
        static float YCamera { get { var c = Camera.main; return c != null ? c.transform.position.y : Y_RUA; } }

        /// <summary>
        /// Distância <paramref name="metros"/> (medida na rua) corrigida para a câmera em <paramref name="yCamera"/>: na Baixa, acima de
        /// <see cref="ALTURA_LIVRE"/>, cresce 1/sen(<see cref="ANGULO_CHAO"/>) m por metro de altura (no máximo × <see cref="TETO_ALTURA"/>);
        /// na Média/Alta, abaixo de <see cref="ALTURA_LIVRE"/> ou com <see cref="AlturaLigada"/> desligado devolve <paramref name="metros"/>.
        /// Usada no corte (<see cref="Corte"/>, logo também no fim da névoa) e no anel médio do StreamingSetores.
        /// </summary>
        public static float NaAltura(float metros, float yCamera)
        {
            float h = yCamera - Y_RUA;
            if (!Ligado || !AlturaLigada || N != 0 || h <= ALTURA_LIVRE) return metros;
            // 13/11 rodada6: cada metro de altura acima de ALTURA_LIVRE abre 1/sen(ANGULO_CHAO) ≈ 3,6 m de corte — o chão visto a
            // ANGULO_CHAO° abaixo do horizonte continua dentro do corte (contínuo em ALTURA_LIVRE: lá o extra é 0, nada pula)
            float extra = (h - ALTURA_LIVRE) / Mathf.Sin(ANGULO_CHAO * Mathf.Deg2Rad);
            return Mathf.Min(metros + extra, metros * TETO_ALTURA);
        }
        /// <summary>Máximo do multiplicador do corte quando a câmera sobe (VisaoPorAltura).</summary>
        public static float MultAltura => MULT_ALTURA[N];
        /// <summary>Tamanho mínimo na tela (%) para a GPU desenhar um objeto do cenário.</summary>
        public static float TelaMinima => TELA_MINIMA[N];

        /// <summary>Distância de desenho da camada <paramref name="camada"/> no perfil atual; <paramref name="padrao"/> se não houver regra.</summary>
        public static float DistanciaCamada(int camada, float padrao)
        {
            if (!Ligado) return padrao;
            if (camada == Tri.CamadaMoradores) return OrcamentoVideo.AndroidLeve ? 35f : MORADORES[N];
            if (camada == DistanciaDeCorte.Camada) return OrcamentoVideo.AndroidLeve ? 22.5f : MIUDOS[N];
            if (camada == DistanciaDeCorte.CamadaWeb) return OrcamentoVideo.AndroidLeve ? 20f : MIUDOS_WEB[N];
            return padrao;
        }

        /// <summary>Fim da névoa limitado ao corte atual (corte × fator de altura × <see cref="FRACAO_FIM"/>).</summary>
        public static float LimitarFim(float fim)
            => Ligado ? Mathf.Min(fim, Corte * PipaVerse.GTA4.VisaoPorAltura.FatorCorte * FRACAO_FIM) : fim;

        /// <summary>Início da névoa no máximo <see cref="FRACAO_INICIO"/> do fim.</summary>
        public static float LimitarInicio(float ini, float fim) => Ligado ? Mathf.Min(ini, fim * FRACAO_INICIO) : ini;

        /// <summary>Aplica o perfil <paramref name="q"/>: GPU (oclusão, tamanho mínimo) e as distâncias por camada da câmera do jogo.</summary>
        public static void Aplicar(int q)
        {
            Nivel = Mathf.Clamp(q, 0, 2);
            if (!Ligado) return;
            if (UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)
            {
                urp.gpuResidentDrawerEnableOcclusionCullingInCameras = OCLUSAO_GPU[N];
                urp.smallMeshScreenPercentage = TELA_MINIMA[N];
            }
            var cam = Camera.main;
            if (cam != null && cam.TryGetComponent<DistanciaDeCorte>(out var dc)) dc.Aplicar();
        }
    }
}
