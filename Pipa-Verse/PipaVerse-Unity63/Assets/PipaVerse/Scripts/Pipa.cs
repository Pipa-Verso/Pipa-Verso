using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// guardada: na mochila · voando · caida: presa no cenário, ainda na linha ·
    /// recolhendo · cortada: sem linha, indo com o vento · perdida: pousou.
    /// </summary>
    public enum EstadoPipa { Guardada, Voando, Caida, Recolhendo, Cortada, Perdida }

    public class ControlesPipa
    {
        public bool pull, release;
        /// <summary>Puxada do jogador (clique esquerdo, 13/10/2026): baixa a pipa para onde o bico aponta e estica a linha para cortar,
        /// sem recolher linha (recolher é o pull, no Z).</summary>
        public bool baixar;
        public float steer;
        /// <summary>10/12/2026 (Eduardo, áudio 12.48.31): mouse para cima (+1) / para baixo (−1) durante a puxada do Espaço — a pipa
        /// sobe ou desce por ele (<see cref="Pipa.PuxadaEspaco"/>).</summary>
        public float subir;
        /// <summary>07/12/2026 (combate de pipa, item 3.2): puxões da puxada de combate ainda não aplicados (Espaço tocado rápido; o
        /// <see cref="Pipa"/> zera ao aplicar). Cada um traz <see cref="AjustesCorteLinha.puxaoMetros"/> de linha com a mão e dá um tranco
        /// para onde o bico aponta.</summary>
        public int puxoes;
        /// <summary>07/12/2026: carretel no chão, as duas mãos na linha (puxada de combate).</summary>
        public bool maosNaLinha;
    }

    /// <summary>
    /// Pipa de uma linha só (Kite.ts): modelo arcade inspirado no comportamento
    /// real — linha inextensível, vento aparente, força no bico, "dibicar" com
    /// a linha frouxa, rabiola, corte de linha.
    /// </summary>
    public partial class Pipa
    {
        const float DENSIDADE_AR = 1.225f;
        const float GRAVIDADE = 9.81f;
        const int SUBPASSOS = 4;
        /// <summary>Maior passo da física da pipa cortada/embolada (s): acima disso o arrasto quadrático diverge.</summary>
        const float PASSO_CORTADA = 1f / 240f;
        /// <summary>Aceleração (m/s²) da puxada de braço na direção do bico.</summary>
        const float BAIXAR_ACEL = 12f;
        const int PONTOS_RABIOLA = 22;
        // 17/10/2026 (Eduardo): pipa realista no tamanho da pipa do planador (1,3 m de altura); era 1,8
        const float ESCALA = 1.3f;
        // 16/10/2026 (Eduardo): dando linha a pipa roda; puxando ela desce deitando para o lado do vento;
        // o vento entra na curva; no corte ela vai para o lado em que o cursor vira
        /// <summary>Giro (rad/s) com a linha sendo solta: ~0,8 volta por segundo.</summary>
        const float GIRO_SOLTAR = 5f;
        /// <summary>Quanto o bico deita para o lado do vento na puxada (rad a partir de "bico para baixo"): 25° com vento de frente, 50° com vento de lado.</summary>
        const float DEITA_MIN = 0.45f, DEITA_MAX = 0.9f;
        /// <summary>Vento de lado na curva: acelera a curva a favor do vento, segura a curva contra e puxa o bico para o lado do vento.</summary>
        const float VENTO_CURVA = 0.6f, VENTO_BICO = 0.9f, VENTO_DERIVA = 0.35f;
        /// <summary>Velocidade lateral (m/s) para o lado do cursor na puxada; no contato com outra linha, mais forte.</summary>
        const float CURSOR_PUXADA = 7f, CURSOR_CORTE = 11f;
        /// <summary>10/12/2026 (Eduardo, áudio 12.48.31: "a hora que eu começo a apertar a barra de espaço ela joga um pouquinho só em
        /// diagonal pra baixo de leve pro direito ou esquerda e daí a gente controla o resto pelo mouse"): na puxada do Espaço a pipa
        /// corre para o lado a PUX_LADO_BASE × CURSOR_PUXADA m/s (mais com o mouse de lado), PUX_DESCIDA rad abaixo da horizontal sem
        /// mouse; o mouse vertical soma ±PUX_SUBIR m/s; abaixo de PUX_ALTURA_MIN m acima da mão ela não desce mais (nunca ao chão).</summary>
        const float PUX_LADO_BASE = 0.6f, PUX_DESCIDA = 0.26f, PUX_SUBIR = 8f, PUX_ALTURA_MIN = 10f;
        /// <summary>10/12/2026 (vídeo 09.55.06 de 08/12: "quanto mais rápido apertar, mais rápido ela acelera"): rapidez da puxada do Espaço
        /// = pedido × clamp(toques por segundo / PUX_RITMO_REF, 1, PUX_RITMO_MAX).</summary>
        const float PUX_RITMO_REF = 2f, PUX_RITMO_MAX = 2.5f;

        // parâmetros
        public float mass = 0.25f, area = 0.5f, drag = 0.45f, lift = 1.3f, stability = 3f, slackSpin = 1.2f, slackLength = 0.8f;
        public float pullSpeed = 5f, releaseSpeed = 8f, releaseSlack = 1.2f, steerSpeed = 2.4f, maxLine = 50f;
        public bool autoSpin = true, tail = true;
        public float lineStrength = 1f;
        /// <summary>03/11/2026 (Rélo sem nó eterno): força do cerol (1 = cerol comum, 0 = linha pura). No contato, quem tem mais
        /// cerol (e está serrando) desgasta a linha do outro; ver <see cref="CombateLinha"/>.</summary>
        public float cerol = 1f;
        /// <summary>17/10/2026 (missão 2.2): vareta/rabiola escolhidas na construção mudam um pouco a resposta da curva.</summary>
        public float multResposta = 1f;
        /// <summary>Massa usada pela física da pipa (26/11/2026, T14: saiu a água do papel na chuva — é a própria massa).</summary>
        float MassaTotal => mass;
        /// <summary>Whether this kite is allowed to wear down an opponent's line.</summary>
        public bool canCutLines = true;
        /// <summary>Whether this kite's line can be worn down by an opponent.</summary>
        public bool canBeCut = true;
        /// <summary>Requires a tight, actively pulled line before this kite can cut another.</summary>
        public bool requiresActivePull;

        public EstadoPipa state = EstadoPipa.Guardada;
        public Vector3 position, velocity;
        public float lineLength, heading, tension, taut, lineRate, lineWear;
        /// <summary>07/12/2026 (combate de pipa, item 10): linha (m) puxada com a mão que ficou solta no chão perto do empinador (não
        /// está no carretel nem esticada). Conta fechada: carretel + <see cref="lineLength"/> + linhaSolta = linha que ele tem
        /// (<see cref="maxLine"/>). O recolher enrola primeiro esta; dar linha também gasta primeiro esta.</summary>
        public float linhaSolta;
        /// <summary>07/12/2026 (Play): m/s de linha solta do chão indo para o carretel agora (o carretel gira: som e pose de girar).</summary>
        public float RitmoEnrolarSolta { get; private set; }
        /// <summary>07/12/2026 (item 6): nível (1–10) da linha instalada — entra na conta do corte (<see cref="CorteLinhaCalculo"/>).</summary>
        public int nivelLinha = 1;
        /// <summary>07/12/2026 (item 5): puxões feitos desde o último passo do combate (o <see cref="CombateLinha"/> lê e zera).</summary>
        public int puxoesCombate;
        /// <summary>07/12/2026: puxões por segundo agora (jogador: medido no Espaço; crianças: o ritmo delas na disputa).</summary>
        public float frequenciaPuxoes;
        /// <summary>07/12/2026: de quem veio o último desgaste desta linha (quem cortou, para a perda e o registro).</summary>
        [System.NonSerialized] public Pipa desgasteRecebidoDe;
        /// <summary>07/12/2026: NPC — na disputa puxa sozinho no ritmo <see cref="frequenciaPuxoes"/> (o jogador puxa no Espaço).</summary>
        public bool ritmoAutomatico;
        /// <summary>08/12/2026: toques/s medidos pelo intervalo entre os dois últimos puxões do jogador.</summary>
        float ritmoInst;
        /// <summary>08/12/2026: pipa que esta (criança) está caçando agora (o <see cref="Rival"/> põe; null = não caça ninguém).
        /// Só quem caça corta a rabiola da outra (<see cref="CombateLinha"/>, rabiola só corta quem tenta).</summary>
        [System.NonSerialized] public Pipa cacando;
        /// <summary>07/12/2026 (item 6): nível e ritmo fixos de um NPC pelo nome (mesmo nome = mesmos números, nada sorteado na hora).</summary>
        public void NivelERitmoDoNome(string nome, int nMin, int nMax, float fMin, float fMax)
        {
            uint h = 2166136261u; if (nome != null) foreach (char ch in nome) h = (h ^ ch) * 16777619u;
            nivelLinha = Mathf.Clamp(nMin + (int)(h % (uint)Mathf.Max(1, nMax - nMin + 1)), 1, 10);
            frequenciaPuxoes = Mathf.Lerp(fMin, fMax, ((h >> 8) & 1023u) / 1023f);
            ritmoAutomatico = true;
        }
        float puxaoRestante, puxaoT = 99f;
        /// <summary>07/12/2026: está no meio de um puxão (a linha correndo pela mão).</summary>
        /// <summary>10/12/2026: a puxada do Espaço do jogador está acontecendo (puxão ou toques seguidos): o mouse dirige a pipa nos
        /// dois eixos (<see cref="ControlesPipa.subir"/>).</summary>
        public bool PuxadaEspaco { get; private set; }
        /// <summary>10/12/2026: lado (±1) em que a puxada do Espaço corre (fica o último pedido pelo mouse; começa pelo vento/bico).</summary>
        float ladoPuxada;
        public bool Puxando => puxaoT < Mathf.Max(0.02f, AjC.puxaoDuracao) && state == EstadoPipa.Voando;
        public bool slack = true;
        public string owner = "Você";
        public bool assistActive;
        public Vector3 assistTarget;
        public float assistSpeed = 11f, assistStrength = 25f;
        /// <summary>Linha encostada na de outro jogador: o CombateLinha renova a cada passo e some 0,15 s depois do contato; o cursor leva a pipa.</summary>
        public float emCorteT;
        public bool emCorte => emCorteT > 0f;
        /// <summary>0..1: quanto a pipa está rodando por estar recebendo linha.</summary>
        public float giroSoltar;

        // 29/10/2026 (Eduardo, item 5 — PILOTO AUTOMATICO): "deixar a pipa rodando no automático; quando clicar ela vai para o
        // lado que ele quer". Sem comando, a pipa segura sozinha o lado em que está (o vento de lado e as rajadas não a levam):
        // o bico se inclina o necessário para voltar ao ponto e a velocidade lateral é amortecida. Qualquer comando (puxada,
        // dar/recolher linha, controle/toque, contato com outra linha) solta o piloto e, ao terminar, ele segura o novo lado.
        /// <summary>Piloto automático ligado (só a pipa do jogador; o Jogo liga fora das manobras).</summary>
        public bool automatico;
        /// <summary>O piloto está segurando a pipa agora (nenhum comando neste passo).</summary>
        public bool segurandoAuto { get; private set; }
        /// <summary>Lado que o piloto segura: rumo horizontal da linha (mão → pipa, graus em volta do eixo Y) quando o último comando
        /// terminou. Só o lado: a altura fica a do vento (bico para cima = no alto da janela).</summary>
        float alvoAuto = float.NaN;
        /// <summary>Erro lateral acumulado (m·s): tira o erro fixo do arrasto, que sempre puxa a pipa para o meio da janela do vento.</summary>
        float integAuto;
        const float AUTO_INT = 0.5f, AUTO_INT_MAX = 12f, AUTO_VOLTA = 2.5f;
        /// <summary>rad de bico por metro fora do ponto · amortecimento (rad por m/s lateral) · bico máximo do piloto (40°) ·
        /// resposta do bico (1/s) · velocidade lateral máxima para voltar (m/s) · quanto a velocidade lateral segue a de volta (1/s).</summary>
        const float AUTO_BICO = 0.09f, AUTO_AMORT = 0.14f, AUTO_BICO_MAX = 0.7f, AUTO_RESPOSTA = 4f, AUTO_VEL = 8f, AUTO_SEGURA = 3.5f;

        float spinDir = 1f, tumble;
        Vector3 anchor, prev, d, upPerp, side, nose;
        readonly Vector3[] linePts = new Vector3[33];

        // visuais
        readonly GameObject raiz;
        Transform kiteMesh;
        readonly LineRenderer lineObj;
        /// <summary>Linha desenhada (o trecho carretel → mão copia o material dela).</summary>
        public LineRenderer Linha => lineObj;
        /// <summary>11/11/2026 (item 5, Eduardo: "parece corda de rapel"): diâmetro real da linha de pipa (m) — 0,8 mm. Era 2 cm nas
        /// crianças (largura fixa no mundo: a 0,5 m da câmera virava uma faixa de ~40 px) e 1,2 cm no trecho carretel → mão.</summary>
        public const float DIAMETRO_LINHA = 0.0008f;
        /// <summary>11/11/2026 (item 5): mínimo na tela (px) para a linha não sumir longe — era 1,2 px.
        /// 18/11/2026 (T2, Eduardo: "minha linha está muito grossa", "as do céu pretas e grossas"): 1 px do render INTERNO, no máximo.
        /// Com 1,2 px e sem antisserrilhado a linha virava 2 px em metade dos pontos; e a 1600x900 esticada no monitor, 3 px.</summary>
        public const float LINHA_PX = 1f;
        /// <summary>18/11/2026 (T2): até esta distância (m) da câmera a linha tem a cor inteira; mais longe ela vai ficando transparente
        /// (alfa ∝ FIO_CHEIO_M / distância) — o fio de 0,8 mm de verdade quase some no céu. Nunca abaixo de <see cref="AlfaMinLinha"/>.</summary>
        /// <remarks>06/12/2026 (item 4, "linhas invisíveis"): 8 → 20 m (padrão; o valor em uso é
        /// <see cref="AjustesCorteLinha.fioCheioM"/>). A grossura não muda (1 px).</remarks>
        public const float FIO_CHEIO_M = 20f;
        /// <summary>18/11/2026 (T2): fração mínima da cor da linha longe (o jogador põe a dele mais forte, para não se perder).
        /// 06/12/2026 (item 4): &lt; 0 = a das crianças da config (<see cref="AjustesCorteLinha.alfaMinLinhaNpc"/>, 0,3 → 0,55).</summary>
        public float AlfaMinLinha = -1f;
        /// <summary>06/12/2026: ajustes do corte/queda/recolher (lidos na primeira vez que a pipa precisa, nunca no construtor).</summary>
        static AjustesCorteLinha AjC => AjustesCorteLinha.Atual;
        Color corLinha = new Color(0.18f, 0.18f, 0.18f, 0.75f); float alfaLinha = -1f;
        /// <summary>29/10/2026 (item 6): largura mínima da linha NA TELA, em pixels (0 = desligado, só o diâmetro físico).
        /// 11/11/2026 (item 5): vale para TODAS as pipas (jogador e crianças): largura = max(<see cref="DIAMETRO_LINHA"/>, LinhaPx px) —
        /// fio de 0,8 mm perto da câmera, nunca menos de 1,2 px longe, nunca mais grossa perto.</summary>
        public float LinhaPx = LINHA_PX;
        static readonly int[] PONTOS_LARGURA = { 0, 1, 2, 3, 4, 6, 8, 12, 16, 24, 32 };   // mais denso perto da mão (onde a distância muda rápido)
        readonly Keyframe[] chavesLinha = new Keyframe[11];
        readonly AnimationCurve curvaLinha = new AnimationCurve();
        readonly Rabiola rabiola;
        readonly Vento windField;

        /// <summary>Cor da vela agora (a pipa do planador usa a mesma).</summary>
        public Color CorVela { get; private set; } = Color.white;

        public Pipa(Vento windField, Color sailColor) : this(windField, sailColor, true) { }

        /// <summary><paramref name="comMalha"/> = false: sem o corpo da pipa (a pipa enroscada recebe a cópia do corpo de quem enroscou).</summary>
        Pipa(Vento windField, Color sailColor, bool comMalha)
        {
            CorVela = sailColor;
            this.windField = windField;
            raiz = new GameObject("Pipa");
            raiz.layer = Tri.CamadaPipa;
            kiteMesh = comMalha ? ConstruirMalha(sailColor).transform : new GameObject("PipaVazia").transform;
            kiteMesh.SetParent(raiz.transform, false);
            var lo = new GameObject("Linha");
            lo.transform.SetParent(raiz.transform, false);
            lineObj = lo.AddComponent<LineRenderer>();
            lineObj.positionCount = 33;
            lineObj.widthMultiplier = DIAMETRO_LINHA;   // 11/11/2026 (item 5): era 0,02 (2 cm)
            lineObj.material = MaterialLinha(new Color(0.18f, 0.18f, 0.18f, 0.75f));
            lineObj.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lineObj.useWorldSpace = true;
            rabiola = new Rabiola(raiz.transform, windField);
            SetVisible(false);
            ComLinha.Add(this); LigarLarguraNoDesenho();
        }

        /// <summary>Cor da linha desta pipa; <paramref name="width"/> = diâmetro físico (m). 11/11/2026 (item 5): o mínimo era 5 mm.</summary>
        public void SetCorLinha(Color color, float width)
        {
            lineObj.startColor = color;
            lineObj.endColor = color;
            corLinha = color; alfaLinha = -1f;   // 18/11/2026 (T2): a transparência pela distância parte desta cor
            lineObj.widthMultiplier = Mathf.Max(0.0005f, width);
            lineObj.material.SetColor("_BaseColor", color);
            lineObj.material.SetColor("_Color", color);
        }

        /// <summary>Cor da vela (pipa equipada).</summary>
        public void SetCor(Color c)
        {
            CorVela = c; CorBaixo = c;
            PipaRealista.Tingir(kiteMesh.gameObject, c, c, MaterialAtual, ModeloAtual);   // 17/10/2026: pipa realista (as duas folhas)
        }

        /// <summary>18/10/2026: material da vela (papel de seda, plástico liso ou tecido de guarda-chuva) da pipa equipada.</summary>
        public MaterialPipa MaterialAtual { get; private set; } = MaterialPipa.Papel;
        /// <summary>Cor da folha de baixo.</summary>
        public Color CorBaixo { get; private set; } = Color.white;

        /// <summary>Troca o material da vela (mesma malha); mantém as cores.</summary>
        public void SetMaterial(MaterialPipa m)
        {
            if (m == MaterialAtual) return;
            MaterialAtual = m;
            PipaRealista.Tingir(kiteMesh.gameObject, CorVela, CorBaixo, MaterialAtual, ModeloAtual);
        }

        /// <summary>Cores das duas folhas de seda (pipa feita na missão 2.2: em cima e embaixo).</summary>
        public void SetCores(Color cima, Color baixo)
        {
            CorVela = cima; CorBaixo = baixo;
            PipaRealista.Tingir(kiteMesh.gameObject, cima, baixo, MaterialAtual, ModeloAtual);
        }

        /// <summary>Modelo atual ("&lt;formato&gt;_&lt;vareta&gt;").</summary>
        public string ModeloAtual { get; private set; } = PipaRealista.PADRAO;   // 11/11/2026: raia de 3 varetas (a de 2 foi apagada)

        /// <summary>
        /// 17/10/2026 (missão 2.2): troca o modelo da pipa (formato e vareta escolhidos na construção) com as imperfeições da
        /// pipa feita à mão. Mesma posição/escala; o resto da pipa (voo, linha, rabiola) segue igual.
        /// </summary>
        public void TrocarModelo(string modelo, ImperfeicoesPipa imp, Color cima, Color baixo, string simbolo = null)
        {
            modelo = PipaRealista.Normalizar(modelo);
            bool visivel = kiteMesh.gameObject.activeSelf;
            var pos = kiteMesh.position; var rot = kiteMesh.rotation;
            Object.Destroy(kiteMesh.gameObject);
            kiteMesh = ConstruirMalha(cima, modelo, imp, baixo, simbolo, MaterialAtual).transform;
            kiteMesh.SetParent(raiz.transform, false);
            kiteMesh.SetPositionAndRotation(pos, rot);
            kiteMesh.gameObject.SetActive(visivel);
            ModeloAtual = modelo;
            CorVela = cima; CorBaixo = baixo;
            AplicarAcabamentoPecas();
        }

        /// <summary>
        /// 28/10/2026: troca a pipa por uma das 49 pipas-modelo aprovadas (<see cref="PipasModelos"/>). A cauda do modelo (fitas, rabo,
        /// biruta, rabiola) fica, com física própria (<see cref="CaudaFisica"/>, no vento desta pipa). O material da vela
        /// (papel, plástico, nylon = tecido) vale para a chuva. Mesma posição/escala; o voo segue igual. ModeloAtual = "ref:&lt;modelo&gt;".
        /// </summary>
        public void TrocarModeloRef(string modeloRef)
        {
            var info = PipasModelos.De(modeloRef);
            if (info == null) { Debug.LogError("[Pipa] pipa-modelo desconhecida: " + modeloRef); return; }
            if (sobDemanda)
            {
                // b10: sem corpo agora (longe/guardada) — só troca a receita; o corpo novo monta quando precisar aparecer
                bool tinha = !vazia; Desmaterializar();
                ModeloAtual = "ref:" + modeloRef; MaterialAtual = info.Material; CorVela = info.CorA; CorBaixo = info.CorB; tail = !info.cauda;   // 07/12: lote 2 sem cauda própria = rabiola de fitas
                if (tinha) ConferirMalha(true);
                return;
            }
            bool visivel = kiteMesh.gameObject.activeSelf;
            var pos = kiteMesh.position; var rot = kiteMesh.rotation;
            Object.Destroy(kiteMesh.gameObject);
            kiteMesh = ConstruirMalha(Color.white, modeloRef: modeloRef).transform;
            var fis = PipasModelos.Fisica(kiteMesh.gameObject);
            if (fis != null) { fis.vento = windField; fis.FatorComprimento = fatorCauda; }   // a cauda do modelo segue o vento do mundo; 11/12 (item 3): tamanho
            kiteMesh.SetParent(raiz.transform, false);
            kiteMesh.SetPositionAndRotation(pos, rot);
            kiteMesh.gameObject.SetActive(visivel);
            ModeloAtual = "ref:" + modeloRef;
            MaterialAtual = info.Material;
            CorVela = info.CorA; CorBaixo = info.CorB;
            tail = !info.cauda;   // a cauda é a do próprio modelo (CaudaFisica); 07/12/2026: o lote 2 não tem, e ganha a rabiola de fitas do jogo
            AplicarAcabamentoPecas();
        }

        /// <summary>A pipa é uma das pipas-modelo (textura própria: <see cref="SetCor"/>/<see cref="SetCores"/> não tingem).</summary>
        public bool EhModeloRef => ModeloAtual.StartsWith("ref:");

        /// <summary>11/11/2026 (agente 1A): cor da vela da pipa-modelo de vela lisa (NPC, <see cref="PipasModelos.AplicarNpc"/>); nulo = a do modelo.</summary>
        public Color? CorVelaRef;

        int nivelArmacao, nivelCabresto;
        /// <summary>
        /// 19/10/2026: o nível das peças aparece na pipa empinada como na loja (nível 1 = de fábrica, 2 = grafite, 3 = cromado,
        /// 4 = dourado): a armação nas varetas e o cabresto na linha. A vela fica com a cor da skin; a rabiola já muda de cor pelo nível.
        /// </summary>
        public void AcabamentoPecas(int armacao, int cabresto)
        {
            nivelArmacao = armacao; nivelCabresto = cabresto;
            AplicarAcabamentoPecas();
        }

        void AplicarAcabamentoPecas()
        {
            if (kiteMesh == null) return;
            if (CorVelaRef.HasValue && EhModeloRef) PipasModelos.TingirVela(kiteMesh.gameObject, ModeloAtual.Substring(4), CorVelaRef.Value);   // 11/11 (1A)
            var bloco = new MaterialPropertyBlock();
            foreach (var r in kiteMesh.GetComponentsInChildren<Renderer>(true))
            {
                int nivel = r.name.StartsWith("Varetas") ? nivelArmacao : r.name.StartsWith("Linha") ? nivelCabresto : 0;
                if (!r.name.StartsWith("Varetas") && !r.name.StartsWith("Linha")) continue;
                // 06/11/2026 (agente LL): limpar com null, não com um bloco vazio — um MaterialPropertyBlock vazio continua "posto" e
                // tira o renderizador do GPU Resident Drawer (eram 315 peças de pipa fora dele, quase todas no nível 1, sem acabamento)
                r.SetPropertyBlock(null);
                for (int i = 0; i < r.sharedMaterials.Length; i++)
                {
                    r.SetPropertyBlock(null, i);   // nível pode ter baixado (troca de pipa)
                    Jogo.Acabar(r, i, nivel - 1, bloco);
                }
            }
        }

        /// <summary>Comprimento da rabiola em laços (curta 14, média 22, longa 30).</summary>
        public void ComprimentoRabiola(int lacos)
        {
            rabiola.Comprimento(lacos); lacosInteiros = rabiola.Lacos;
            // 11/12/2026 (pedido 11/12, item 3; CQ: "o Aumentar não muda a cauda da pipa-modelo"): o mesmo tamanho na cauda com física
            fatorCauda = Mathf.Clamp(lacos / 21f, 0.3f, CaudaFisica.FATOR_MAX);
            var fis = kiteMesh != null ? PipasModelos.Fisica(kiteMesh.gameObject) : null;
            if (fis != null) fis.FatorComprimento = fatorCauda;
        }
        /// <summary>11/12/2026 (item 3): comprimento da cauda das pipas-modelo em relação ao modelo (laços / 21).</summary>
        float fatorCauda = 1f;
        int lacosInteiros = -1;
        /// <summary>07/12/2026 (item 12): fração da rabiola que sobrou (1 = inteira). A estabilidade acompanha (<see cref="EstabilidadeEf"/>).</summary>
        public float FracaoRabiola => lacosInteiros > 0 ? Mathf.Clamp01(rabiola.Lacos / (float)lacosInteiros) : 1f;
        /// <summary>07/12/2026 (item 12): estabilidade com a rabiola que sobrou: sem rabiola fica 35% (a pipa roda mais).</summary>
        float EstabilidadeEf
        {
            get
            {
                if (tail) return stability * Mathf.Lerp(0.35f, 1f, FracaoRabiola);
                var cf = CaudaModelo;   // 07/12/2026: cauda com física da pipa-modelo cortada também tira estabilidade
                return cf != null && cf.Cortes > 0 ? stability * Mathf.Lerp(0.35f, 1f, cf.FracaoRestante) : stability;
            }
        }
        CaudaFisica caudaCache; GameObject caudaDe;
        /// <summary>07/12/2026 (item 12): a cauda com física da pipa-modelo (nula sem modelo/corpo ainda não montado). Guardada por corpo.</summary>
        public CaudaFisica CaudaModelo
        {
            get
            {
                var go = kiteMesh != null ? kiteMesh.gameObject : null;
                if (go != caudaDe) { caudaDe = go; caudaCache = go != null ? PipasModelos.Fisica(go) : null; }
                return caudaCache;
            }
        }
        /// <summary>07/12/2026 (item 12): a linha <paramref name="linha"/> encostou na cauda do modelo? Corta ali (CaudaFisica).</summary>
        public bool CortarCaudaModelo(Vector3[] linha, int nl, float raio)
        {
            if (tail) return false;
            var cf = CaudaModelo;
            if (cf == null || !cf.isActiveAndEnabled || !cf.CortarSeEncostar(linha, nl, raio, out _)) return false;
            RabiolaCortes++;
            return true;
        }
        /// <summary>07/12/2026 (item 12): pontos da rabiola de laços (0 = sem rabiola visível; a cauda dos modelos é a CaudaFisica).</summary>
        public int PontosRabiola(Vector3[] dst) => tail && (Active || state == EstadoPipa.Cortada) ? rabiola.Pontos(dst) : 0;
        /// <summary>07/12/2026 (item 12): uma linha encostou na rabiola no ponto <paramref name="idx"/>: corta ali. Devolve se cortou.</summary>
        public bool CortarRabiola(int idx)
        {
            if (lacosInteiros < 0) lacosInteiros = rabiola.Lacos;
            bool ok = rabiola.CortarEm(idx);
            if (ok) RabiolaCortes++;
            return ok;
        }
        /// <summary>07/12/2026: quantas vezes a rabiola desta pipa foi cortada (diagnóstico/teste).</summary>
        public int RabiolaCortes { get; private set; }

        /// <summary>Cores dos laços da rabiola (alternadas).</summary>
        public void CoresRabiola(Color a, Color b) { CorRabiolaA = a; CorRabiolaB = b; rabiola.Cores(a, b); }
        /// <summary>Cores atuais da rabiola (o planador usa as mesmas).</summary>
        public Color CorRabiolaA { get; private set; } = new Color(0.9f, 0.22f, 0.27f);
        public Color CorRabiolaB { get; private set; } = new Color(0.96f, 0.95f, 0.92f);

        /// <summary>Move a pipa pousada (escorregou do telhado para a rua).</summary>
        public void MoverPara(Vector3 p)
        {
            PousarEm(p);   // 22/11/2026 (T26): deitada no chão, afastada das paredes (PipaParede.cs)
        }

        public bool Active => state == EstadoPipa.Voando || state == EstadoPipa.Caida || state == EstadoPipa.Recolhendo;
        public bool InWorld => state != EstadoPipa.Guardada;

        /// <summary>Pontos ao longo da linha (com a barriga), da mão até a pipa.</summary>
        public int PontosLinha(Vector3[] outPts)
        {
            if (!Active) return 0;
            int n = Mathf.Min(outPts.Length, linePts.Length);
            float stride = (linePts.Length - 1) / (float)Mathf.Max(1, n - 1);
            var lv = LinhaDesenho;   // 04/12/2026 (ep. 6, avaliador I2): o corte lê a linha DESENHADA (suavizada) — desenhada = colisão
            for (int i = 0; i < n; i++) outPts[i] = lv[Mathf.RoundToInt(i * stride)];
            return n;
        }

        /// <summary>
        /// Linha arrebentou: a pipa fica "avoada" (<see cref="PassoCortada"/>: vai com o vento e desce devagar).
        /// 03/11/2026 (Eduardo: "as pipas não estão avoando quando cortadas, ficam paradas nas linhas"): solta de qualquer engate na
        /// hora, e o pedaço da linha que ficou com a pipa (de <paramref name="fracao"/> até a pipa, 0 = mão, 1 = pipa; no máximo
        /// <see cref="sobraCortadaMax"/> m) vai junto, arrastado pelo vento. Ela só engancha na linha de quem cortou se o
        /// <see cref="CombateLinha"/> deixar (<see cref="PermitirEnganche"/>: cortada por baixo, com sorteio).
        /// </summary>
        public void Cortar(float fracao = 0f)
        {
            if (!Active) return;
            // O buffer da tela é independente de linePts e serve às duas partes do corte.
            var pontosCorte = LinhaNaTela();
            SoltarEngate();
            // 07/12/2026 (reformulação do combate, item 8): perde-se 60% do trecho do ponto do corte até a pipa, medido NA LINHA CURVA
            // desenhada (não em reta), cobrado uma vez por corte (corteId) pelo dono da pipa (JogoEquipamento.CobrarPerdaDoCorte)
            float curva = 0f;
            for (int i = 1; i < linePts.Length; i++) curva += Vector3.Distance(linePts[i - 1], linePts[i]);
            if (float.IsNaN(curva) || float.IsInfinity(curva) || curva < lineLength * 0.98f) curva = lineLength;   // linha ainda não desenhada: no mínimo a esticada
            TrechoCortado = (1f - Mathf.Clamp01(fracao)) * curva;
            aoAbandonarTrecho = null;
            CriarTrechoMao(fracao, pontosCorte);
            PerdaCorte = CorteLinhaCalculo.Perda(TrechoCortado, AjC.combate ?? new CorteLinhaCalculo.Parametros());
            corteId++;
            // 03/11/2026: o pedaço de linha que fica com a pipa, a partir da linha desenhada agora (da pipa para a ponta arrebentada)
            int n = linePts.Length;
            float resto = Mathf.Min((1f - Mathf.Clamp01(fracao)) * lineLength, sobraCortadaMax);   // 12/12/2026 (T1): sem o teto de 15 m
            sobraComp = resto >= 0.5f ? resto : 0f;
            if (sobraComp > 0f)
            {
                float fim = Mathf.Clamp01(fracao);
                if (resto < (1f - fim) * lineLength) fim = 1f - resto / lineLength;
                for (int i = 0; i < n; i++)
                    sobraAnt[i] = NaLinha(pontosCorte, Mathf.Lerp(fim, 1f, (n - 1 - i) / (float)(n - 1)));
                System.Array.Copy(sobraAnt, linePts, n);
                lineObj.SetPositions(linePts);
            }
            podeEnganchar = false; tempoEnganche = 0f; cortadaT = 0f;
            puxaoRestante = 0f; puxaoT = 99f; puxoesCombate = 0;   // 07/12/2026: a linha solta do chão continua do dono (volta ao carretel)
            state = EstadoPipa.Cortada;
            lineObj.enabled = sobraComp > 0f;
            lineWear = 0f;
            tumble = 0f;
            // 06/12/2026 (item 4, "pipa baixa voa longe"): impulso para cima proporcional à altura (era +2 m/s sempre)
            var aj = AjC;
            float h0 = AlturaAcimaDaMao();
            quedaMaxCortada = aj.quedaMaxCortada;
            // Com a mesma massa e Cd, a velocidade terminal varia com 1/sqrt(área).
            // Usa o envelope da vela na escala do jogo, relativo à clássica de altura 1.
            var modelo = ModeloAtual != null && ModeloAtual.StartsWith("ref:") ? PipasModelos.De(ModeloAtual.Substring(4)) : null;
            if (modelo != null && modelo.largura > 0f && modelo.altura > 0f)
            {
                float escala = PipasModelos.EscalaModelo(modelo);
                float envelope = modelo.largura * modelo.altura * escala * escala;
                quedaMaxCortada /= Mathf.Sqrt(Mathf.Max(1f, envelope));
            }
            // 07/12/2026 (reformulação do combate, item 11: "a cortada não dispara"): sem impulso para cima (só não sobe) e a velocidade de
            // lado do corte (até 11 m/s da puxada, CURSOR_CORTE) entra no planeio já limitada a 2× velMaxHorizCortada; o resto cai suave
            // no PassoCortada
            if (velocity.y > 0f) velocity.y = 0f;
            var vHc = Vector3.ClampMagnitude(new Vector3(velocity.x, 0f, velocity.z), 2f * Mathf.Max(0.5f, aj.velMaxHorizCortada));
            velocity = new Vector3(vHc.x, velocity.y, vHc.z);
            if (!Finito(velocity)) velocity = Vector3.zero;
            corteOrigem = position; corteH0 = h0; corteVento = windField.Amostra(position).magnitude; corteLogPendente = true;
            corteVentoH = windField.Amostra(position); corteVentoH.y = 0f; corteVH0 = new Vector3(velocity.x, 0f, velocity.z); corteVy0 = velocity.y;
        }

        /// <summary>07/12/2026 (item 8): número do último corte desta pipa (o dono cobra a perda uma vez por número).</summary>
        public int corteId { get; private set; }
        /// <summary>07/12/2026: trecho (m, na linha curva) do ponto do corte até a pipa no último corte.</summary>
        public float TrechoCortado { get; private set; }
        /// <summary>07/12/2026: linha perdida no último corte (m) = <see cref="CorteLinhaCalculo.Perda"/>(<see cref="TrechoCortado"/>).</summary>
        public float PerdaCorte { get; private set; }

        // ------------------------------------------------------------ 06/12/2026 (item 4): prova da queda ([Avoada])
        Vector3 corteOrigem; float corteH0, corteVento; bool corteLogPendente;
        Vector3 corteVentoH, corteVH0; float corteVy0;
        /// <summary>06/12/2026: a avoada acabou de pousar (estado já Perdida): leva ao chão alcançável (jogador) e registra
        /// h0 (altura acima da mão no corte), vento (m/s), D (m na horizontal do corte ao pouso) e se foi realocada.</summary>
        void PousouAvoada()
        {
            var antes = position;
            PousoNaCidade();
            if (!corteLogPendente) return;
            corteLogPendente = false;
            bool realocada = (position - antes).sqrMagnitude > 0.25f;
            var dd = position - corteOrigem; dd.y = 0f;
            var aj = AjC;
            // 06/12/2026: previsão pela conta exata do modelo (queda H real até onde pousou, vento e velocidade do momento do corte)
            float queda = Mathf.Max(0.1f, quedaMaxCortada), H = Mathf.Max(0f, corteOrigem.y - antes.y);
            float T = H / queda + aj.tauVertCortada * (1f + corteVy0 / queda);
            var vA = corteVentoH * aj.derivaCortada;
            float previsto = (vA * T + (corteVH0 - vA) * aj.tauHorizCortada).magnitude;
            Debug.Log($"[Avoada] dono={owner} h0={corteH0:0.0} H={H:0.0} vento={corteVento:0.0} D={dd.magnitude:0.0} Dprev={previsto:0.0} T={T:0.0} realocada={(realocada ? 1 : 0)} t={cortadaT:0.0}");
        }

        // ------------------------------------------------------------ 03/11/2026 (item 10): pipa avoada
        /// <summary>03/11/2026: maior pedaço de linha (m) que segue com a pipa cortada.</summary>
        // 12/12/2026 (T1, Fatear §3: "preservando o comprimento"): era 15 m — agora o pedaço inteiro, do ponto do corte até a pipa.
        public float sobraCortadaMax = 10000f;

        // ------------------------------------------------------------ 12/12/2026 (T1, Sistema de Fatear §3): a linha que fica na mão
        /// <summary>Esta pipa deixa a parte da linha da mão na mão quando é cortada (a do jogador; Jogo liga).</summary>
        public bool linhaNaMaoAoCortar;
        /// <summary>A parte da linha da mão depois do corte (carretel → ponta arrebentada); null = não há.</summary>
        public TrechoLinha TrechoMao { get; private set; }
        /// <summary>Há linha na mão depois do corte (o Espaço segurado recolhe: Jogo/Entrada).</summary>
        internal System.Action<float> aoAbandonarTrecho;
        public bool TemTrechoMao => TrechoMao != null && !TrechoMao.Acabou;
        /// <summary>Espaço segurado com linha na mão: enrola na velocidade de recolher (<see cref="VelRecolher"/>).</summary>
        public bool RecolhendoTrecho;
        /// <summary>Linhas largadas no chão (o jogador andou além do comprimento): somem depois de pousadas.</summary>
        readonly System.Collections.Generic.List<TrechoLinha> largados = new System.Collections.Generic.List<TrechoLinha>();
        /// <summary>Folga (m) além do comprimento da linha da mão, com a ponta no chão, para ela ser largada.</summary>
        public float folgaLargarTrecho = 0.5f;

        void CriarTrechoMao(float fracao, Vector3[] vis)
        {
            if (!linhaNaMaoAoCortar) return;
            if (TrechoMao != null) { TrechoMao.Destruir(); TrechoMao = null; }
            float fr = Mathf.Clamp01(fracao);
            float comp = fr * lineLength;
            if (comp < 0.5f) return;
            var vk = velocity;
            // 13/12/2026 (T1, rodada 4: salto de 0,6–1,3 m no corte durante o recolher): a linha da mão começa EXATAMENTE nos pontos que
            // estão na tela neste quadro (o LineRenderer: a vista interpolada entre os passos fixos), não na linha do passo — salto zero
            // por construção. Se a linha mostrada até o corte é mais comprida que f×L (barriga), a corda nasce com o comprimento
            // mostrado e encolhe devagar até f×L (TrechoLinha.ComprimentoAlvo), sem puxar os pontos de uma vez.
            float arco = 0f; int nv = vis.Length; float xFim = fr * (nv - 1);
            for (int i = 1; i < nv && i - 1 < xFim; i++) arco += Vector3.Distance(vis[i - 1], vis[i]) * Mathf.Clamp01(xFim - (i - 1));
            TrechoMao = TrechoLinha.Obter(windField, lineObj.sharedMaterial);
            // 13/12/2026 (T1, rodada 5: ainda 0,65 m no corte na ponta durante o recolher): a inércia de cada ponto é a da própria
            // linha desenhada (diferença entre os dois últimos passos mostrados), não a da pipa reduzida pela fração — recolhendo, a
            // linha inteira corre para a mão na velocidade do carretel e com "vk·f" os pontos do meio paravam de repente.
            bool temVista = vistaOk && vistaPassos > 1;
            System.Func<float, Vector3> vel = temVista ? (f => (NaLinha(vistaPtsAtu, f * fr) - NaLinha(vistaPtsAnt, f * fr)) / TrechoLinha.PASSO_PUBLICO) : (System.Func<float, Vector3>)(f => vk * (f * fr));
            TrechoMao.Iniciar(f => NaLinha(vis, f * fr), Mathf.Max(comp, arco), vel, lineObj.startColor);
            TrechoMao.ComprimentoAlvo = comp;
        }

        readonly Vector3[] linhaTela = new Vector3[33];
        /// <summary>13/12/2026 (T1): a linha como está na tela agora (LineRenderer); sem ela, a linha do passo.</summary>
        Vector3[] LinhaNaTela()
        {
            if (lineObj != null && lineObj.enabled && lineObj.useWorldSpace && lineObj.positionCount == linhaTela.Length) { lineObj.GetPositions(linhaTela); return linhaTela; }
            System.Array.Copy(LinhaDesenho, linhaTela, linhaTela.Length);
            return linhaTela;
        }
        /// <summary>Ponto na fração <paramref name="f"/> (0 = mão, 1 = pipa) por índice, como <see cref="PontoNaLinha"/>.</summary>
        static Vector3 NaLinha(Vector3[] lv, float f)
        {
            float x = Mathf.Clamp01(f) * (lv.Length - 1);
            int i = Mathf.Min(Mathf.FloorToInt(x), lv.Length - 2);
            return Vector3.Lerp(lv[i], lv[i + 1], x - i);
        }

        void PassoTrechos(float dt, Vector3 hand)
        {
            var t = TrechoMao;
            if (t != null)
            {
                if (RecolhendoTrecho) t.Recolher(VelRecolher * dt);
                // andou além do comprimento da linha com a ponta no chão: a linha fica no chão
                if (!t.Acabou && t.Esticada(hand, folgaLargarTrecho))
                {
                    // A barriga visual nao representa material adicional.
                    float resto = t.ComprimentoAlvo > 0f ? Mathf.Min(t.Comprimento, t.ComprimentoAlvo) : t.Comprimento;
                    var abandonar = aoAbandonarTrecho;
                    aoAbandonarTrecho = null;
                    t.Largar();
                    largados.Add(t);
                    TrechoMao = null;
                    abandonar?.Invoke(resto);
                }
                else { t.Passo(dt, hand, RecolhendoTrecho); if (t.Acabou) TrechoMao = null; }
            }
            for (int i = largados.Count - 1; i >= 0; i--) { largados[i].Passo(dt, hand); if (largados[i].Acabou) largados.RemoveAt(i); }
        }
        /// <summary>03/11/2026: quanto o ar arrasta o pedaço de linha da avoada (1/s; maior = segue o vento mais rápido).</summary>
        public float arSobraCortada = 3f;
        /// <summary>03/11/2026: fração da gravidade no pedaço de linha (a linha é leve: faz barriga, não despenca).</summary>
        public float pesoSobraCortada = 0.5f;
        /// <summary>03/11/2026: o quanto o vento leva a cortada de lado (era 0,25 fixo no PassoCortada).</summary>
        public float ventoCortada = 0.25f;
        /// <summary>03/11/2026: a avoada desce no máximo a esta velocidade (m/s): "descendo devagar", dá para correr atrás.</summary>
        public float quedaMaxCortada = 4f;   // 06/12/2026 (item 4): era 2,5; no corte vem de AjustesCorteLinha.quedaMaxCortada

        float sobraComp;
        readonly Vector3[] sobraAnt = new Vector3[33];
        bool podeEnganchar, emboladaApara;
        float tempoEnganche;
        /// <summary>03/11/2026: há quanto tempo (s) foi cortada (o <see cref="CombateLinha"/> só deixa aparar no ar depois de um tempo).</summary>
        public float cortadaT { get; private set; }
        /// <summary>03/11/2026: cortada, solta no vento (nem embolada numa linha nem enroscada num poste).</summary>
        public bool Avoada => state == EstadoPipa.Cortada && EmboladaEm == null && !noFixo.HasValue;

        /// <summary>
        /// 03/11/2026 (item 10): o corte foi por baixo (a linha de quem cortou passou por baixo desta): a ponta arrebentada cai em
        /// cima da linha dele e a pipa fica enganchada por <paramref name="segundos"/> s, e depois se solta. Sem esta chamada o
        /// <see cref="Embolar"/> não prende: a pipa avoa.
        /// </summary>
        public void PermitirEnganche(float segundos)
        {
            if (state != EstadoPipa.Cortada) return;
            podeEnganchar = segundos > 0f;
            tempoEnganche = Mathf.Max(0f, segundos);
        }

        /// <summary>03/11/2026: pontos do pedaço de linha da avoada (da pipa até a ponta arrebentada); 0 = sem pedaço ou não avoada.</summary>
        public int PontosSobra(Vector3[] outPts)
        {
            if (!Avoada || sobraComp <= 0f) return 0;
            int n = Mathf.Min(outPts.Length, linePts.Length);
            float stride = (linePts.Length - 1) / (float)Mathf.Max(1, n - 1);
            for (int i = 0; i < n; i++) outPts[i] = linePts[Mathf.RoundToInt(i * stride)];
            return n;
        }

        /// <summary>Quantidade de cortes sucessivos na linha solta desta pipa.</summary>
        public int Fateadas { get; private set; }

        /// <summary>
        /// Corta a linha da avoada no contato medido da pipa até a ponta livre. O trecho junto à pipa permanece
        /// nesta simulação; o trecho da ponta vira corda solta e só desaparece depois de pousar.
        /// </summary>
        public bool FatearSobra(float fracao, float dt)
        {
            // Cada lado precisa permanecer visível/recuperável (mínimo 0,5 m). Como
            // Lpresa = S*f e Llivre = S*(1-f), nenhum corte é possível se S < 1 m.
            // O intervalo válido é [0,5/S, 1-0,5/S]; rejeite antes de tocar no estado.
            if (!Avoada || sobraComp < 1f || float.IsNaN(sobraComp) || float.IsInfinity(sobraComp) ||
                lineObj == null || !lineObj.enabled ||
                float.IsNaN(fracao) || float.IsInfinity(fracao)) return false;
            float anteriorComp = sobraComp;
            // Limitar em metros evita S*(1-f) < 0,5 por arredondamento no extremo.
            float presaComp = Mathf.Clamp(anteriorComp * fracao, 0.5f, anteriorComp - 0.5f);
            float livreComp = anteriorComp - presaComp;
            fracao = presaComp / anteriorComp;
            var antes = (Vector3[])linePts.Clone();
            var anterior = (Vector3[])sobraAnt.Clone();
            float passoTempo = Mathf.Max(1e-4f, dt);

            Vector3 Amostrar(Vector3[] pontos, float f)
            {
                float x = Mathf.Clamp01(f) * (pontos.Length - 1);
                int i = Mathf.Min(Mathf.FloorToInt(x), pontos.Length - 2);
                return Vector3.Lerp(pontos[i], pontos[i + 1], x - i);
            }

            if (livreComp >= 0.5f)
            {
                var fragmento = TrechoLinha.Obter(windField, lineObj.sharedMaterial);
                float curva = 0f;
                Vector3 pAnt = Amostrar(antes, fracao);
                for (int i = 1; i < TrechoLinha.N; i++)
                {
                    float f = fracao + (1f - fracao) * (i / (float)(TrechoLinha.N - 1));
                    var p = Amostrar(antes, f);
                    curva += Vector3.Distance(pAnt, p);
                    pAnt = p;
                }
                fragmento.Iniciar(t =>
                {
                    float f = fracao + (1f - fracao) * t;
                    return Amostrar(antes, f);
                }, Mathf.Max(livreComp, curva), t =>
                {
                    float f = fracao + (1f - fracao) * t;
                    return (Amostrar(antes, f) - Amostrar(anterior, f)) / passoTempo;
                }, lineObj.startColor);
                if (curva > livreComp) fragmento.ComprimentoAlvo = livreComp;
                fragmento.Largar();
                largados.Add(fragmento);
            }

            for (int i = 0; i < linePts.Length; i++)
            {
                float f = fracao * (i / (float)(linePts.Length - 1));
                linePts[i] = Amostrar(antes, f);
                sobraAnt[i] = Amostrar(anterior, f);
            }
            sobraComp = presaComp;
            Fateadas++;
            lineObj.enabled = sobraComp >= 0.5f;
            if (lineObj.enabled) lineObj.SetPositions(linePts);
            Debug.Log($"[Fatear] {owner}: contato em {fracao:P0}; ficou {sobraComp:0.0} m junto à pipa; {livreComp:0.0} m soltos");
            return true;
        }

        /// <summary>
        /// 03/11/2026: o pedaço de linha da avoada: a ponta presa na pipa e o resto segue o líder (inextensível), arrastado pelo vento
        /// e caindo de leve. Fica em <see cref="linePts"/> (a linha desenhada; a pipa cortada não tem mais a linha da mão).
        /// </summary>
        void SimularSobra(float dt)
        {
            int n = linePts.Length;
            if (dt <= 0f) return;
            float seg = sobraComp / (n - 1);
            var w = windField.Amostra(position);
            var deslocamento = position - linePts[0];
            // O arrasto é comum à corrente. Girar os elos preserva o comprimento sem
            // reinjetar a correção de uma restrição como velocidade do próximo elo.
            float arrasto = Mathf.Max(0.001f, arSobraCortada);
            Vector3 relativo = w - deslocamento / dt - Vector3.up * (GRAVIDADE * pesoSobraCortada / arrasto);
            float margem = Mathf.Max(0f, (new Vector2(w.x,w.z).magnitude + 2f) * dt -
                new Vector2(deslocamento.x,deslocamento.z).magnitude);
            float giro = Mathf.Min(margem, relativo.magnitude * dt) / sobraComp;
            Vector3 alvo = relativo.normalized;
            var anterior = linePts[0];
            sobraAnt[0] = anterior;
            linePts[0] = position;
            for (int i = 1; i < n; i++)
            {
                var p = linePts[i];
                var elo = p - anterior;
                anterior = p;
                sobraAnt[i] = p;
                var direcao = elo.sqrMagnitude > 1e-10f ? elo.normalized : Vector3.down;
                if (giro > 0f) direcao = Vector3.RotateTowards(direcao, alvo, giro, 0f);
                linePts[i] = linePts[i - 1] + direcao * Mathf.Min(seg, elo.magnitude);
            }
            ColidirSobra(dt);   // 22/11/2026 (T26): não entra no chão nem na parede
        }

        /// <summary>Some na hora em qualquer estado (pipa caída que foi para a loja, 16/10/2026).</summary>
        public void Sumir()
        {
            Desembolar();   // 29/10/2026 (item 9): sumiu = não fica pendurada (nem é aparada depois)
            if (TrechoMao != null) { TrechoMao.Destruir(); TrechoMao = null; }   // 12/12/2026 (T1)
            SoltarEngate();
            state = EstadoPipa.Guardada;
            SetVisible(false);
        }

        public void Pegar()
        {
            if (state != EstadoPipa.Perdida) return;
            state = EstadoPipa.Guardada;
            SetVisible(false);
        }

        /// <summary>Guarda na hora (entrar numa loja): some do céu e volta para a mão.</summary>
        public void Guardar()
        {
            if (!Active) return;
            // Guardar de imediato (por exemplo, ao entrar numa loja) não é
            // recolher. Só há coleta se o nó já chegou à mão.
            for (int i = emboladasAqui.Count - 1; i >= 0; i--)
            {
                var e = emboladasAqui[i];
                if (e.EmboladaEm != this) { emboladasAqui.RemoveAt(i); continue; }
                if (Vector3.Distance(PontoNaLinha(e.emboladaFracao, out _), anchor) < DIST_APARAR)
                    Aparar(e);
                else e.Desembolar();
            }
            SoltarEngate();
            state = EstadoPipa.Guardada;
            SetVisible(false);
        }

        public float AlturaAcimaDaMao() => position.y - anchor.y;
        /// <summary>Onde a linha está presa (mão de quem empina).</summary>
        public Vector3 Ancora => anchor;

        internal int Lancamento { get; private set; }
        public void Lancar(Vector3 hand)
        {
            Lancamento++;
            emCorteT = 0f;
            aoAbandonarTrecho = null;
            if (lacosInteiros > 0 && rabiola.Lacos < lacosInteiros) rabiola.Comprimento(lacosInteiros);   // 07/12/2026: pipa nova no ar, rabiola inteira
            { var cfl = CaudaModelo; if (cfl != null && cfl.Cortes > 0) cfl.RestaurarCauda(); }
            if (EmboladaEm != null) Desembolar();   // 29/10/2026 (item 9)
            SoltarEngate();
            if (TrechoMao != null) { TrechoMao.Destruir(); TrechoMao = null; }   // 12/12/2026 (T1): a linha da mão sobe com a pipa nova
            amostraPronta = false;
            var w = windField.DirecaoBase();
            anchor = hand;
            position = hand + w * 5f;
            position.y = hand.y + 4f;
            velocity = Vector3.zero;
            lineLength = Vector3.Distance(position, hand);
            heading = 0f;
            tension = 0f;
            taut = 1f;
            lineWear = 0f;
            sobraComp = 0f; podeEnganchar = false; cortadaT = 0f;   // 03/11/2026 (item 10)
            linhaSolta = 0f; puxaoRestante = 0f; puxaoT = 99f; puxoesCombate = 0;   // 07/12/2026: nada de linha solta de antes
            state = EstadoPipa.Voando;
            vistaPassos = 0;   // 18/11/2026 (T2): a suavização recomeça na mão
            alvoAuto = float.NaN; integAuto = 0f;   // item 5: o piloto começa segurando o lado em que a pipa sobe
            rabiola.Reset(position);
            SetVisible(true);
        }

        /// <summary>06/12/2026: velocidade do recolher (m/s) só desta pipa; &lt; 0 = a da config (jogador
        /// <see cref="AjustesCorteLinha.velRecolherJogador"/> = 3; pipa "leve" das crianças <see cref="AjustesCorteLinha.velRecolherNpc"/>).</summary>
        public float velRecolher = -1f;
        /// <summary>Velocidade do recolher em uso (m/s). A pipa do jogador é a única não "leve" que recolhe (F, Jogo.cs).</summary>
        public float VelRecolher => velRecolher > 0f ? velRecolher : Mathf.Max(0.1f, leve ? AjC.velRecolherNpc : AjC.velRecolherJogador);

        public void Recolher()
        {
            if (!Active) return;
            state = EstadoPipa.Recolhendo;
        }

        /// <summary>
        /// 30/10/2026 (Eduardo: "quando apertarmos F a linha só deve ser recolhida se ficar apertado F, se soltar a linha para até onde
        /// ela foi recolhida"): soltou o F, a pipa volta a voar com a linha do tamanho em que parou.
        /// </summary>
        public void PararRecolher()
        {
            if (state != EstadoPipa.Recolhendo) return;
            state = EstadoPipa.Voando;
            lineLength = Mathf.Clamp(Mathf.Min(lineLength, Vector3.Distance(position, anchor) + 0.2f), 1.5f, maxLine);
        }

        /// <summary>Direção pedida no último passo (−1..1: mouse/mão da linha + controle), para o tutorial saber que o jogador virou o bico.</summary>
        public float direcaoPedida;

        /// <summary>
        /// 20/10/2026 (60 fps na alta, 114 pipas das crianças): pipa "leve" = colisão testada uma vez por passo (um raio do começo ao
        /// fim do movimento, em vez de um raio em cada subpasso) e, além de 160 m da câmera, a linha redesenhada a cada 4 cálculos.
        /// A pipa do jogador não é leve (fica exatamente como era).
        /// </summary>
        public bool leve;
        Vector3 inicioPasso; bool subUltimo; int quadroLinha;

        public void Update(float dt, Vector3 hand, ControlesPipa controls, Vector3? jogadorPes = null)
        {
            this.jogadorPes = jogadorPes;
            jogadorMao = jogadorPes.HasValue ? hand : (Vector3?)null;
            linhaComFolgaAtiva = false;
            if (TrechoMao != null || largados.Count > 0) PassoTrechos(dt, hand);   // 12/12/2026 (T1): a linha que ficou na mão
            if (sobDemanda) ConferirMalha(false);
            direcaoPedida = controls != null ? controls.steer : 0f;
            if (state == EstadoPipa.Perdida) ConferirPouso(dt);   // 23/11/2026 (T26): carro passou por cima / chão sumiu: sai e pousa de novo
            if (state == EstadoPipa.Guardada || state == EstadoPipa.Perdida) return;
            if (state == EstadoPipa.Cortada)
            {
                // 04/11/2026: o arrasto quadrático da avoada, integrado passo a passo, divergia com passo grande (pipa leve recebendo de
                // uma vez o tempo acumulado de quando estava parada fora da tela: até 0,4 s em pedaços de 0,05 s → posição NaN, 2× em
                // 25 min de percurso). O passo é dividido em pedaços de no máximo PASSO_CORTADA (o mesmo de quando calculada todo quadro).
                int nc = Mathf.Max(SUBPASSOS, Mathf.CeilToInt(dt / PASSO_CORTADA));
                float hc = dt / nc;
                cortadaT += dt;
                if (emboladaApara && !noFixo.HasValue && EmboladaEm != null && EmboladaEm.Active && dt > 0f)
                {
                    // A linha do dono muda uma vez por atualização, não a cada subpasso da queda.
                    var ponto = EmboladaEm.PontoNaLinha(emboladaFracao, out _);
                    var velocidade = (ponto - pontoResgateAnterior) / dt;
                    bool romper = temVelocidadeResgate && EmboladaEm.Puxando &&
                        (velocidade - velocidadeResgateAnterior).magnitude > romperEnroscoAcel * dt;
                    pontoResgateAnterior = ponto;
                    velocidadeResgateAnterior = velocidade;
                    temVelocidadeResgate = true;
                    if (romper) { Desembolar(); cortadaT = 0f; }
                }
                // 29/10/2026 (item 9): embolada na linha de quem ganhou o Rélo = pendurada nela; senão vai com o vento
                for (int i = 0; i < nc && state == EstadoPipa.Cortada; i++) { if (EmboladaEm != null || noFixo.HasValue) PassoEmbolada(hc); else PassoCortada(hc); }
                // A fração desliza nos subpassos. Referencie a próxima medição à
                // mesma fração, para que deslizamento não pareça puxão do dono.
                if (emboladaApara && EmboladaEm != null && !noFixo.HasValue)
                    pontoResgateAnterior = EmboladaEm.PontoNaLinha(emboladaFracao, out _);
                if (!Valida()) return;
                if (state == EstadoPipa.Cortada || state == EstadoPipa.Perdida) AtualizarVisual(dt);   // aparada: já sumiu
                return;
            }
            anchor = hand;
            float h = dt / SUBPASSOS;
            inicioPasso = position;
            for (int i = 0; i < SUBPASSOS && Active; i++) { subUltimo = i == SUBPASSOS - 1; Passo(h, controls); }
            if (!Valida()) return;
            if (Active) AtualizarVisual(dt);
            if (Active) LinhaNosObstaculos();
        }

        /// <summary>
        /// 04/11/2026: uma pipa cortada de NPC ficou com posição { NaN, Infinity, NaN } (1 vez em ~75 min de percurso; causa ainda não
        /// achada): cada quadro gravava erros e asserts no log. Se a conta sair do número, a pipa volta guardada na mão do dono e
        /// um aviso único diz o estado em que estava (para achar a causa).
        /// </summary>
        bool Valida()
        {
            if (Finito(position) && Finito(velocity)) return true;
            if (!avisouInvalida) { avisouInvalida = true; Debug.LogWarning($"[Pipa] posição inválida ({position}, vel {velocity}) — estado {state}, embolada {EmboladaEm != null}, nó fixo {noFixo.HasValue}, linha {lineLength:F1}, cortadaT {cortadaT:F1}, dono {owner}: guardada"); }
            position = prev = Finito(anchor) ? anchor : Vector3.zero; velocity = Vector3.zero;
            EmboladaEm = null; noFixo = null;
            state = EstadoPipa.Guardada;
            SetVisible(false);
            return false;
        }
        bool avisouInvalida;
        static bool Finito(Vector3 v) => !(float.IsNaN(v.x) || float.IsNaN(v.y) || float.IsNaN(v.z) || float.IsInfinity(v.x) || float.IsInfinity(v.y) || float.IsInfinity(v.z));

        void PassoCortada(float dt)
        {
            var p0 = position; var v0 = velocity;
            var wind = windField.Amostra(position);
            if (!Finito(wind)) { DiagnosticoNaN("vento", p0, v0, dt, wind); wind = Vector3.zero; }
            // 06/12/2026 (item 4, "pipa cortada cai perto"; medido no Play: com o arrasto da pipa leve a queda ficava < 1,5 m/s e a avoada
            // ia 1,2–2,3× mais longe que a conta): a avoada tende, com constantes de tempo, à queda quedaMaxCortada e, na horizontal, a
            // uma fração do vento. Conta exata (1ª ordem): T = H/queda + tauV·(1 + v0/queda); D = deriva·V·T + (vH0 − deriva·V)·tauH
            // (h = 30 m, V = 5 m/s → ~20 m). O balanço de folha tem média zero (não leva a pipa mais longe).
            var aj = AjC;
            float deriva = aj.derivaCortada;
            var alvoH = new Vector3(wind.x * deriva, 0f, wind.z * deriva);
            float aH = 1f - Mathf.Exp(-dt / Mathf.Max(0.05f, aj.tauHorizCortada));
            float aV = 1f - Mathf.Exp(-dt / Mathf.Max(0.05f, aj.tauVertCortada));
            tumble += dt * 2.2f;
            var vH = new Vector3(velocity.x, 0f, velocity.z);
            // 07/12/2026 (item 11): deriva de no máximo derivaMaxCortada m na horizontal desde o corte — o vento que leva vai sumindo nos
            // últimos 30% e, no teto, a parte que afasta é tirada (ela desce ali); velocidade de lado acima de velMaxHorizCortada cai suave
            var fora = position - corteOrigem; fora.y = 0f;
            float dMax = Mathf.Max(5f, aj.derivaMaxCortada), dist = fora.magnitude;
            alvoH *= Mathf.Clamp01((dMax - dist) / (0.3f * dMax));
            vH += (alvoH - vH) * aH;
            float vMaxH = Mathf.Max(0.5f, aj.velMaxHorizCortada), mH = vH.magnitude;
            if (mH > vMaxH) vH *= Mathf.Lerp(1f, vMaxH / mH, 1f - Mathf.Exp(-dt / 0.3f));
            if (dist >= dMax && dist > 1e-3f) { var u = fora / dist; float sai = Vector3.Dot(vH, u); if (sai > 0f) vH -= u * sai; }
            float vy = velocity.y + (-quedaMaxCortada - velocity.y) * aV;
            velocity = new Vector3(vH.x, vy, vH.z);
            var balanco = new Vector3(Mathf.Sin(tumble * 0.7f), 0f, Mathf.Cos(tumble * 0.5f)) * aj.balancoCortada;
            if (!ConferirConta("integração", p0, v0, dt, wind)) return;
            prev = position;
            position += (velocity + balanco) * dt;
            SegurarAvoadaNaCidade();   // 02/12/2026 (item 05): a do jogador não sai da cidade (PipaNaCidade.cs)
            if (state != EstadoPipa.Cortada) return;   // passou do chão: já pousou no chão alcançável
            heading = Tri.Wrap(heading + dt * 1.5f);
            if (Colidir(true)) { state = EstadoPipa.Perdida; PousouAvoada(); }   // 02/12/2026 (item 05): pousa só em lugar alcançável a pé
            else ConferirConta("colisão", p0, v0, dt, wind);
        }

        // ------------------------------------------------------------ 06/12/2026 (item 4): NaN da pipa cortada
        static bool avisouNaN;
        /// <summary>
        /// 06/12/2026 (item 4, NaN 3× no smoke_player.log): depois de cada etapa da conta da cortada, posição/velocidade têm de ser
        /// finitas e a velocidade abaixo de <see cref="AjustesCorteLinha.velMaxCortada"/> (a explosão do arrasto quadrático começa com
        /// velocidade enorme). Senão: registra a 1ª ocorrência (onde, posição/velocidade antes e depois, passo, vento) e volta ao
        /// estado de antes do passo com a velocidade limitada. Devolve falso se precisou proteger.
        /// </summary>
        bool ConferirConta(string onde, Vector3 p0, Vector3 v0, float dt, Vector3 vento)
        {
            float vmax = Mathf.Max(5f, AjC.velMaxCortada);
            if (Finito(position) && Finito(velocity) && velocity.sqrMagnitude <= vmax * vmax) return true;
            DiagnosticoNaN(onde, p0, v0, dt, vento);
            if (!Finito(velocity)) velocity = Finito(v0) ? v0 : Vector3.zero;
            velocity = Vector3.ClampMagnitude(velocity, vmax);
            if (!Finito(position)) position = prev = Finito(p0) ? p0 : (Finito(anchor) ? anchor : Vector3.zero);
            return false;
        }

        void DiagnosticoNaN(string onde, Vector3 p0, Vector3 v0, float dt, Vector3 vento)
        {
            if (avisouNaN) return;
            avisouNaN = true;
            Debug.LogWarning($"[Pipa] NaN/explosão na cortada em '{onde}': dono={owner} estado={state} pos antes={p0} depois={position} " +
                             $"vel antes={v0} depois={velocity} passo={dt:0.000000} vento={vento} embolada={EmboladaEm != null} noFixo={noFixo.HasValue} " +
                             $"cortadaT={cortadaT:0.00} massa={MassaTotal} area={area} drag={drag} (protegido: volta ao passo anterior)");
        }

        void Passo(float dt, ControlesPipa controls)
        {
            float before = lineLength;
            engateT += dt;
            soltouT += dt;
            // 07/12/2026 (combate de pipa, item 3.2): puxões do Espaço — cada um traz puxaoMetros pela mão em puxaoDuracao s
            var ajP = AjC;
            if (controls.puxoes > 0)
            {
                // 08/12/2026: ritmo de agora = 1 / intervalo desde o puxão anterior (a média de 1,5 s do Espaço demora a subir)
                if (state == EstadoPipa.Voando) ritmoInst = puxaoT < 1f ? 1f / Mathf.Max(0.1f, puxaoT) : 1.5f;
                if (state == EstadoPipa.Voando) { puxaoRestante += controls.puxoes * ajP.puxaoMetros; puxoesCombate += controls.puxoes; puxaoT = 0f; }
                controls.puxoes = 0;
            }
            puxaoT += dt;
            float soltaAntesEnrolar = linhaSolta, enrolouSolta = 0f;   // 07/12/2026 (Play): linha solta que foi para o carretel neste passo
            if (state == EstadoPipa.Recolhendo)
            {
                // 07/12/2026 (item 3.4): primeiro enrola a linha solta do chão; depois a esticada (a pipa vem)
                if (linhaSolta > 0f) { linhaSolta = Mathf.Max(0f, linhaSolta - VelRecolher * dt); enrolouSolta = soltaAntesEnrolar - linhaSolta; }
                else lineLength -= VelRecolher * dt;   // 06/12/2026: jogador 3 m/s (decisão do Eduardo; era 15)
            }
            else if (puxaoRestante > 0f && state == EstadoPipa.Voando)
            {
                float vPux = ajP.puxaoMetros / Mathf.Max(0.02f, ajP.puxaoDuracao);
                float dl = Mathf.Min(puxaoRestante, vPux * dt, Mathf.Max(0f, lineLength - 1.5f));
                lineLength -= dl; linhaSolta += dl;   // a linha puxada fica solta no chão (não vai para o carretel)
                puxaoRestante = Mathf.Max(0f, puxaoRestante - vPux * dt);
            }
            else if (controls.pull) lineLength -= pullSpeed * dt;
            // 07/12/2026: carretel de volta na mão e ainda há linha solta no chão — ela é enrolada no carretel (a pipa não vem: só a sobra
            // do chão; com o carretel no chão ela fica lá, à mostra no monte, até recolher)
            if (!controls.maosNaLinha && linhaSolta > 0f && state != EstadoPipa.Recolhendo) { float s0 = linhaSolta; linhaSolta = Mathf.Max(0f, linhaSolta - VelRecolher * dt); enrolouSolta += s0 - linhaSolta; }
            else if (controls.release)
            {
                // 03/11/2026: engarranchada, a linha vai da mão ao nó e do nó à pipa: dar linha mede esse caminho (antes media a reta
                // mão → pipa, mais curta, e soltar não saía do lugar)
                float dist0 = EngateEm != null ? CaminhoPeloNo() - engateSobra : Vector3.Distance(position, anchor);
                float target = Mathf.Min(lineLength + releaseSpeed * dt, dist0 + releaseSlack);
                float antesSoltar = lineLength;
                lineLength = Mathf.Min(Mathf.Max(lineLength, target), Mathf.Max(antesSoltar, maxLine));
                // 07/12/2026 (item 10): dar linha gasta primeiro a linha solta do chão (não sai do carretel duas vezes)
                if (linhaSolta > 0f) linhaSolta = Mathf.Max(0f, linhaSolta - (lineLength - antesSoltar));
            }
            lineLength = Mathf.Clamp(lineLength, 1.5f, Mathf.Max(1.5f, maxLine - linhaSolta));
            float rate = (lineLength - before) / dt;
            RitmoEnrolarSolta = dt > 1e-5f ? enrolouSolta / dt : 0f;
            // puxada de braço: a linha não encurta, mas é puxada (tensão, corte com requiresActivePull)
            bool baixando = controls.baixar && !controls.pull && state == EstadoPipa.Voando;
            if (baixando) rate = Mathf.Min(rate, -pullSpeed);
            bool puxando = Puxando;   // 07/12/2026: a linha corre pela mão no puxão (tensão, corte)
            if (puxando) rate = Mathf.Min(rate, -ajP.puxaoMetros / Mathf.Max(0.02f, ajP.puxaoDuracao));
            // 08/12/2026: toques seguidos do jogador = a linha corre pela mão o tempo todo, como no desbicar (a pipa vem, sem o vento segurar)
            bool ritmoPuxando = !ritmoAutomatico && !leve && state == EstadoPipa.Voando && Mathf.Max(frequenciaPuxoes, ritmoInst) > 0f && puxaoT < ajP.puxaoRitmoJanela;
            if (ritmoPuxando) rate = Mathf.Min(rate, -pullSpeed);
            // 10/12/2026 (áudio 12.48.31): puxada do Espaço do jogador (só o jogador manda puxões; criança tem ritmoAutomatico)
            bool puxadaEspaco = (puxando || ritmoPuxando) && !ritmoAutomatico && !leve && state == EstadoPipa.Voando;
            if (puxadaEspaco && !PuxadaEspaco) ladoPuxada = 0f;
            PuxadaEspaco = puxadaEspaco;
            lineRate = rate;
            emCorteT = Mathf.Max(0f, emCorteT - dt);
            bool soltando = controls.release && !controls.pull && state == EstadoPipa.Voando;
            giroSoltar = Mathf.MoveTowards(giroSoltar, soltando ? 1f : 0f, dt * (soltando ? 3f : 1.5f));

            if (state == EstadoPipa.Recolhendo && Vector3.Distance(position, anchor) < 2f)
            {
                ApararEmboladas();   // 29/10/2026 (item 9): a pipa embolada na linha vem junto e chega na mão
                state = EstadoPipa.Guardada;
                SetVisible(false);
                return;
            }

            if (state == EstadoPipa.Caida)
            {
                tension = 0f;
                taut = 0f;
                slack = true;
                if (controls.pull || controls.baixar)
                {
                    state = EstadoPipa.Voando;
                    var dd = (anchor - position).normalized;
                    velocity = dd * pullSpeed;
                    velocity.y = 4f;
                    heading = 0f;
                }
                else
                {
                    if (apoiada) ConferirPouso(dt);   // 23/11/2026 (T26): carro passou por cima / chão sumiu: sai e pousa de novo
                    if (!apoiada) { PassoCaidaLivre(dt); return; }   // 22/11/2026 (T26): bateu na parede = escorrega e cai até o chão
                    float dist0 = Vector3.Distance(position, anchor);
                    lineLength = Mathf.Clamp(lineLength, dist0, dist0 + 3f);
                    return;
                }
            }

            // 30/10/2026: engarranchada por baixo na linha de outra pipa: daqui até a pipa a linha sai do nó (a parte da mão até o nó
            // fica presa); se a pipa chegou no nó (recolheu até lá) ou a de cima saiu do ar, desengata
            var ancora = anchor; float linha = lineLength;
            if (EngateEm != null)
            {
                if (!EngateEm.Active || EngateEm.EngateEm == this) SoltarEngate();
                else
                {
                    var no = NoDoEngate;
                    float ateNo = Vector3.Distance(anchor, no);
                    // 03/11/2026: a dobra no nó gasta a sobra (engateSobra), que vai sendo recolhida devagar: a pipa não dá pulo e
                    // a linha do carretel não aumenta
                    if (lineLength + engateSobra - ateNo < 2f) SoltarEngate();
                    else { ancora = no; linha = lineLength + engateSobra - ateNo; }
                    // 07/12/2026 (reformulação do combate, item 7: "a pipa é puxada para o centro da disputa"): a sobra da dobra era
                    // recolhida a 1 m/s — com o cruzamento preso (forcar, dobra de até dezenas de metros) isso arrastava a pipa até o nó.
                    // Agora a dobra fica do tamanho que tinha ao enganchar: a pipa só chega mais perto se o dono recolher.
                }
                if (EngateEm == null) linha = lineLength;   // soltou agora: a linha reta (a sobra da dobra já voltou para lineLength)
            }

            var wind = windField.Amostra(position);
            var apparent = wind - velocity;
            float speed = apparent.magnitude;
            float q = 0.5f * DENSIDADE_AR * speed * speed;

            d = position - ancora;
            float dist = Mathf.Max(d.magnitude, 1e-4f);
            d /= dist;
            CalcularBico();

            var windDir = speed > 1e-4f ? apparent / speed : Vector3.zero;
            float power = Mathf.Clamp01(Vector3.Dot(windDir, d) * 1.8f);
            float tautNow0 = taut;

            // vento de lado no plano da pipa (-1 esquerda .. +1 direita de quem empina): na beira da janela do vento ele cresce
            float ventoMag = wind.magnitude;
            float ventoLado = ventoMag > 1e-3f ? Vector3.Dot(wind - d * Vector3.Dot(wind, d), side) / ventoMag : 0f;

            var up2 = nose - windDir * Vector3.Dot(nose, windDir);
            if (up2.sqrMagnitude > 1e-6f) up2.Normalize();

            var force = new Vector3(0f, -GRAVIDADE * MassaTotal, 0f);
            force += windDir * (drag * area * q);
            force += up2 * (lift * area * q * power * (0.25f + 0.75f * tautNow0));
            force += velocity * -0.02f;
            // puxada: a pipa mergulha para onde o bico aponta (para baixar em cima da linha do outro)
            // 26/11/2026 (T04): pipa do jogador = a força entra em entradaPuxada s, com o tranco (FatorPuxada; NPC = 1, como sempre)
            float fatorPuxada = FatorPuxada(baixando, dt);
            if (baixando) force += nose * (mass * BAIXAR_ACEL * (0.4f + 0.6f * tautNow0) * fatorPuxada);
            // 07/12/2026 (item 3.2): o puxão acelera a pipa para onde o bico aponta (o mouse vira o bico, como sempre)
            if (puxando && !puxadaEspaco) force += nose * (mass * ajP.puxaoAcel * (0.4f + 0.6f * tautNow0));
            // 08/12/2026 (Eduardo, vídeo 09.55.06: "ela tinha que vir disparada, rapidão, como se ela estivesse desbicando ... quanto mais
            // rápido apertar, mais rápido ela acelera"): toques seguidos do JOGADOR no Espaço (último há menos de puxaoRitmoJanela s) =
            // a pipa dispara para onde o bico aponta, com a força do desbicar a 2 toques/s e mais forte quanto mais rápido o ritmo
            // (puxaoRitmoAcel × toques/s, até puxaoRitmoAcelMax); o mouse continua virando o bico (sem efeito pronto). Criança fica como era.
            // 09/12/2026 (Play: a 2 toques/s, de bico para cima, a força só levava a pipa para cima da cabeça, 3,6 m/s contra 5,3 do
            // desbicar): nos toques seguidos o bico deita como no desbicar (bloco do heading abaixo) e a força vai pelo bico
            if (ritmoPuxando && !puxadaEspaco) force += nose * (mass * Mathf.Min(ajP.puxaoRitmoAcelMax, ajP.puxaoRitmoAcel * Mathf.Max(frequenciaPuxoes, ritmoInst)) * (0.4f + 0.6f * tautNow0));
            // a curva escorrega para o lado do vento
            float qVento = 0.5f * DENSIDADE_AR * ventoMag * ventoMag;
            force += side * (ventoLado * VENTO_DERIVA * area * qVento * (0.3f + 0.7f * tautNow0));

            velocity += force * (dt / MassaTotal);
            // 10/12/2026 (áudio 12.48.31): puxada do Espaço = a velocidade no plano da pipa É o pedido (lado + mouse vertical) × o ritmo
            // dos toques; a parte ao longo da linha fica com a linha (que corre pela mão). Sem a força do bico nem o vento somando por
            // cima: 1ª medida (força pelo bico + correção) deu 35° para baixo sem mouse em vez dos 15° pedidos.
            if (puxadaEspaco)
            {
                var vAlvo = VelPuxadaEspaco(controls, ventoLado) * FatorRitmoPuxada();
                velocity = d * Vector3.Dot(velocity, d) + side * vAlvo.x + upPerp * vAlvo.y;
            }
            // puxada ou corte: a pipa vai para o lado em que o cursor vira (a velocidade lateral segue o cursor)
            else if ((baixando || emCorte || puxando || ritmoPuxando) && state == EstadoPipa.Voando)
            {
                float alvoLado = controls.steer * (emCorte ? CURSOR_CORTE : CURSOR_PUXADA);
                float lateral = Vector3.Dot(velocity, side);
                velocity += side * ((alvoLado - lateral) * (1f - Mathf.Exp(-(emCorte ? 8f : 5f) * dt)));
            }
            if (assistActive)
            {
                var to = assistTarget - position;
                float dt2 = to.magnitude;
                if (dt2 > 0.3f)
                {
                    to *= Mathf.Min(assistSpeed, dt2 * 1.2f) / dt2;
                    velocity = Vector3.Lerp(velocity, to, 1f - Mathf.Exp(-assistStrength * dt));
                }
            }
            prev = position;
            position += velocity * dt;

            float tensionNow = 0f;
            d = position - ancora;
            float newDist = d.magnitude;
            if (newDist > linha)
            {
                d /= newDist;
                position = ancora + d * linha;
                float radial = Vector3.Dot(velocity, d);
                if (radial > rate)
                {
                    float excess = radial - rate;
                    velocity -= d * excess;
                    tensionNow = (MassaTotal * excess) / dt;
                }
            }
            tension += (tensionNow - tension) * Mathf.Min(1f, dt * 4f);

            float slackLen = linha - Vector3.Distance(position, ancora);
            float targetTaut = 1f - Tri.SmoothStep(slackLen, 0.1f, slackLength);
            taut += (targetTaut - taut) * Mathf.Min(1f, dt * 10f);
            slack = taut < 0.5f;

            if (!leve || subUltimo)
            {
                if (leve) prev = inicioPasso;   // leve: um raio cobrindo os 4 subpassos
                if (Colidir()) return;
                // 30/10/2026: a pipa bateu num poste ou cabo: fica grudada lá e o dono perde a pipa
                if (colideObstaculos && ObstaculosPipa.Toca(prev, position, RAIO_PIPA, out var gancho, out var eixoFio)) { Enroscar(gancho, eixoFio, false); return; }
            }

            float tautNow = taut;
            if (controls.steer != 0f) spinDir = Mathf.Sign(controls.steer);
            else if (giroSoltar <= 0f && Mathf.Abs(ventoLado) > 0.05f) spinDir = Mathf.Sign(ventoLado);
            if (autoSpin) heading += spinDir * slackSpin * (1f - tautNow) * dt;
            // 08/12/2026 (Eduardo, vídeo 09.50.59: "quando eu começo a dar linha a pipa começa a rodar, não é pra deixar assim ... ela
            // tinha que simplesmente ir afastando de boa sem ela rodar"): dar linha não gira mais a pipa no próprio eixo (era
            // GIRO_SOLTAR × giroSoltar) — a linha fica frouxa e ela vai com o vento, de bico para cima.
            if (puxadaEspaco)
            {
                // 10/12/2026 (áudio 12.48.31: "não pode dar direção direto pra baixo"): o bico aponta para a velocidade pedida — nariz =
                // cima·cos(h) + lado·sen(h), então h = atan2(lado, cima). Sem mouse: 15° abaixo da horizontal, de lado
                var vAlvo = VelPuxadaEspaco(controls, ventoLado);
                float alvo = Mathf.Atan2(vAlvo.x, vAlvo.y);
                heading = Tri.Wrap(heading + Tri.Wrap(alvo - heading) * Mathf.Min(1f, dt * 6f));
            }
            else if (baixando || ritmoPuxando)   // 09/12/2026: toques seguidos do Espaço = a pipa desbica (pedido do vídeo 09.55.06)
            {
                // puxada: o bico desce deitado para o lado do vento; com o cursor virado, para o lado do cursor
                float lado = Mathf.Abs(controls.steer) > 0.15f ? Mathf.Sign(controls.steer)
                    : Mathf.Abs(ventoLado) > 0.05f ? Mathf.Sign(ventoLado) : (heading >= 0f ? 1f : -1f);
                float forca = Mathf.Abs(controls.steer) > 0.15f ? Mathf.Abs(controls.steer) : Mathf.Abs(ventoLado) * 2f;
                float alvo = lado * (Mathf.PI - Mathf.Lerp(DEITA_MIN, DEITA_MAX, Mathf.Clamp01(forca)));
                heading = Tri.Wrap(heading + Tri.Wrap(alvo - heading) * Mathf.Min(1f, dt * 4f));
            }
            else
            {
                heading -= Tri.Wrap(heading) * EstabilidadeEf * (0.3f + 0.7f * tautNow) * dt;   // 08/12/2026: segura o bico também dando linha
                // curva com o vento: a favor fica mais rápida, contra mais lenta; e o vento puxa o bico para o lado dele
                float aFavor = Mathf.Clamp(1f + VENTO_CURVA * Mathf.Sign(controls.steer) * ventoLado * 1.5f, 0.4f, 1.9f);
                // 26/11/2026 (T04): pipa do jogador = a curva tem entrada, meio e recuperação (GiroComInercia; NPC = o pedido, como sempre)
                heading += GiroComInercia(controls.steer * steerSpeed * multResposta * aFavor * RespostaPelaTensao(tautNow), dt) * dt;   // 08/12: o mouse manda também dando linha
                heading += ventoLado * VENTO_BICO * tautNow * dt;
            }
            PilotoAutomatico(dt, controls, baixando || ritmoPuxando || puxadaEspaco);
            heading = Tri.Wrap(heading);
        }

        /// <summary>
        /// 10/12/2026 (Eduardo, áudio 12.48.31): velocidade pedida na puxada do Espaço, no plano da pipa (x = para o lado <c>side</c>,
        /// y = para cima <c>upPerp</c>), em m/s. Lado: o do mouse (fica o último), senão o do vento/bico; |lado| = CURSOR_PUXADA ×
        /// max(|mouse de lado|, PUX_LADO_BASE). Cima: −|lado|·tan(PUX_DESCIDA) (diagonal leve para baixo) + mouse vertical × PUX_SUBIR;
        /// a menos de PUX_ALTURA_MIN m acima da mão não desce (e abaixo da metade disso sobe 2 m/s).
        /// </summary>
        float FatorRitmoPuxada() => Mathf.Clamp(Mathf.Max(frequenciaPuxoes, ritmoInst) / PUX_RITMO_REF, 1f, PUX_RITMO_MAX);

        Vector2 VelPuxadaEspaco(ControlesPipa controls, float ventoLado)
        {
            if (Mathf.Abs(controls.steer) > 0.15f) ladoPuxada = Mathf.Sign(controls.steer);
            else if (ladoPuxada == 0f) ladoPuxada = Mathf.Abs(ventoLado) > 0.05f ? Mathf.Sign(ventoLado) : (heading >= 0f ? 1f : -1f);
            float vLado = ladoPuxada * CURSOR_PUXADA * Mathf.Max(Mathf.Abs(controls.steer), PUX_LADO_BASE);
            float vCima = -Mathf.Abs(vLado) * Mathf.Tan(PUX_DESCIDA) + Mathf.Clamp(controls.subir, -1f, 1f) * PUX_SUBIR;
            float altura = position.y - anchor.y;
            if (altura < PUX_ALTURA_MIN) vCima = Mathf.Max(vCima, altura < PUX_ALTURA_MIN * 0.5f ? 2f : 0f);
            return new Vector2(vLado, vCima);
        }

        /// <summary>
        /// Item 5 (29/10/2026): sem comando, segura a pipa no lado <see cref="alvoAuto"/> (erro lateral medido no plano da pipa,
        /// pelo eixo <c>side</c>); com comando, só anota o lado atual para segurar quando o comando acabar.
        /// </summary>
        void PilotoAutomatico(float dt, ControlesPipa controls, bool baixando)
        {
            var agora = position - anchor;
            if (agora.sqrMagnitude < 1e-4f) return;
            float rumo = Mathf.Atan2(agora.x, agora.z) * Mathf.Rad2Deg;
            segurandoAuto = automatico && state == EstadoPipa.Voando && !baixando && !controls.pull && !controls.release && !emCorte
                && !assistActive && Mathf.Abs(controls.steer) < 0.05f && giroSoltar < 0.05f;
            if (!segurandoAuto || float.IsNaN(alvoAuto)) { alvoAuto = rumo; integAuto = 0f; return; }
            // erro lateral (m) no plano da pipa: + = o ponto pedido está para o lado do bico positivo (heading > 0 leva a pipa para +side)
            var alvo = anchor + Quaternion.AngleAxis(Mathf.DeltaAngle(rumo, alvoAuto), Vector3.up) * agora;
            float erro = Vector3.Dot(alvo - position, side);
            integAuto = Mathf.Clamp(integAuto + erro * dt, -AUTO_INT_MAX, AUTO_INT_MAX);
            float lateral = Vector3.Dot(velocity, side);
            float bicoAlvo = Mathf.Clamp(erro * AUTO_BICO - lateral * AUTO_AMORT, -AUTO_BICO_MAX, AUTO_BICO_MAX);
            heading += Tri.Wrap(bicoAlvo - heading) * Mathf.Min(1f, dt * AUTO_RESPOSTA);
            float voltar = Mathf.Clamp(erro * AUTO_VOLTA + integAuto * AUTO_INT, -AUTO_VEL, AUTO_VEL);
            velocity += side * ((voltar - lateral) * (1f - Mathf.Exp(-AUTO_SEGURA * dt)));
        }

        /// <summary>Base local da pipa: d = linha (para fora), upPerp/side no plano da pipa.</summary>
        void CalcularBico()
        {
            upPerp = Vector3.up - d * d.y;
            if (upPerp.sqrMagnitude < 1e-6f) upPerp = new Vector3(-1f, 0f, 0f);
            upPerp.Normalize();
            side = Tri.Cruz(d, upPerp).normalized;
            nose = upPerp * Mathf.Cos(heading) + side * Mathf.Sin(heading);
        }

        bool Colidir(bool free = false)
        {
            // 22/11/2026 (T26, Eduardo: "nenhuma pipa pode bater numa parede e ficar dentro dela, se ela bater na parede ela deve cair
            // no chão"): era um raio no centro que parava a pipa onde batesse (grudada na parede, no alto). Agora (PipaParede.Varrer):
            // parede = escorrega encostada e cai; chão/laje/telhado = pousa deitada. Voando: bateu = Caída (cai até o chão).
            int r = Varrer(free);
            if (r == 0) return false;
            if (free) return r == 2;   // cortada: na parede segue avoada, escorregando; pousou = Perdida
            state = EstadoPipa.Caida;
            return true;
        }

        void AtualizarVisual(float dt)
        {
            vistaOk = false;   // 18/11/2026 (T2): só o caminho normal (voando) é suavizado, abaixo
            suaveAtiva = false;   // 04/12/2026 (ep. 6, frouxa v2): só o caminho normal liga de novo (AtualizarLinhaSuave)
            if (Enroscada) { VisualEnroscada(dt); return; }   // 30/10/2026
            if (Embolada) { VisualEmbolada(dt); return; }   // 29/10/2026 (item 9)
            if (state == EstadoPipa.Cortada || state == EstadoPipa.Perdida)
            {
                d = -velocity;
                if (d.sqrMagnitude < 1e-4f) d = Vector3.up;
                d.Normalize();
            }
            else
            {
                // 03/11/2026: pipa na mão (antes de subir/recolhida) tem posição = âncora -> direção zero e 25 mil avisos
                // "Look rotation viewing vector is zero" com pilha no Player.log (travadas na build): mantém a direção anterior
                var rel = position - (EngateEm != null ? NoDoEngate : anchor);
                if (rel.sqrMagnitude > 1e-8f) d = rel.normalized;
                else if (d.sqrMagnitude < 1e-4f) d = Vector3.up;
            }
            if (ApoioVisual(out var dApoio)) d = dApoio;   // 22/11/2026 (T26): de costas na parede/chão em que encostou
            CalcularBico();
            var back = -d;
            if (Vector3.Cross(back, nose).sqrMagnitude > 1e-8f) kiteMesh.rotation = InclinarVisual(Quaternion.LookRotation(back, nose), dt);   // 26/11 (T04): inclina na curva (só o jogador)
            kiteMesh.position = position;

            rabiola.SetVisible(tail && state != EstadoPipa.Perdida);
            if (state == EstadoPipa.Cortada || state == EstadoPipa.Perdida)
            {
                // 03/11/2026 (item 10): a avoada leva o pedaço da linha arrebentada, arrastado pelo vento; no chão some
                bool comSobra = state == EstadoPipa.Cortada && sobraComp > 0f;
                if (comSobra) { SimularSobra(dt); lineObj.SetPositions(linePts); if (LinhaPx > 0f) LarguraNaTela(); }
                lineObj.enabled = comSobra;
                if (tail) rabiola.Update(dt, position + nose * (-0.45f * ESCALA));
                return;
            }
            lineObj.enabled = true;
            if (leve && (++quadroLinha & 3) != 0)
            {
                var camL = Camera.main;
                if (camL != null && (camL.transform.position - position).sqrMagnitude > 160f * 160f) return;   // longe: a linha espera o 4º cálculo
            }
            if (EngateEm != null)
            {
                // engarranchada: da mão até o nó (esticada, presa na linha de cima) e do nó até a pipa
                var no = NoDoEngate;
                float a1 = Vector3.Distance(anchor, no), a2 = Vector3.Distance(no, position);
                int m = Mathf.Clamp(Mathf.RoundToInt(32f * a1 / Mathf.Max(0.01f, a1 + a2)), 1, 31);
                float folga = Mathf.Max(0f, lineLength + engateSobra - a1 - a2);
                float sag2 = Mathf.Min(a2 * 0.35f, Mathf.Sqrt(folga * a2) * 0.5f) + a2 * 0.01f;
                for (int i = 0; i <= m; i++) { float t = i / (float)m; var p = Vector3.Lerp(anchor, no, t); p.y -= a1 * 0.01f * 4f * t * (1f - t); linePts[i] = p; }
                for (int i = m + 1; i <= 32; i++) { float t = (i - m) / (float)(32 - m); var p = Vector3.Lerp(no, position, t); p.y -= sag2 * 4f * t * (1f - t); linePts[i] = p; }
            }
            else if (voo != null) LinhaCalculada(dt);   // 26/11/2026 (T04): pipa do jogador = barriga pela conta (PipaJogabilidade.cs)
            else
            {
                float dist = Vector3.Distance(position, anchor);
                float slackLen = Mathf.Max(0f, lineLength - dist);
                float sag = Mathf.Min(dist * 0.35f, Mathf.Sqrt(slackLen * dist) * 0.5f) + dist * 0.01f;
                for (int i = 0; i <= 32; i++)
                {
                    float t = i / 32f;
                    var p = Vector3.Lerp(anchor, position, t);
                    p.y -= sag * 4f * t * (1f - t);
                    linePts[i] = p;
                }
            }
            if (state == EstadoPipa.Caida) LinhaNoChao(dt);   // 22/11/2026 (T26): a linha da pipa caída não entra no chão
            if (voo != null) AtualizarLinhaSuave(dt);   // 04/12/2026 (ep. 6, frouxa v2): quina > 2,5° vira curva (esticada ≤ 0,3° não entra)
            AplicarFolgaDoCorpo();     // 13/12/2026: linha visível e usada no corte mantém afastamento dos segmentos ao redor do personagem
            lineObj.SetPositions(LinhaDesenho);
            if (LinhaPx > 0f) LarguraNaTela();
            if (tail) rabiola.Update(dt, position + nose * (-0.45f * ESCALA));
            GuardarVista();   // 18/11/2026 (T2)
        }

        // ------------------------------------------------------------ 18/11/2026 (T2): pipa suave entre os passos fixos
        // Eduardo (vídeo 18/11): "jogabilidade ... tá todo travado". A física da pipa roda em passos fixos de 1/60 s (Jogo.PassoFixo);
        // com o jogo a 35–45 fps o quadro tinha 1 ou 2 passos, alternando, e a pipa (e a câmera, que a segue) andava aos trancos.
        // A pipa do jogador passa a ser MOSTRADA entre os dois últimos passos (Jogo chama Apresentar com a fração do passo seguinte);
        // a física, o combate e a linha usada no corte continuam nos passos fixos, iguais.
        bool vistaOk; int vistaPassos;
        Vector3 vistaPosAnt, vistaPosAtu; Quaternion vistaRotAnt, vistaRotAtu;
        readonly Vector3[] vistaPtsAnt = new Vector3[33], vistaPtsAtu = new Vector3[33], vistaPts = new Vector3[33];
        /// <summary>Onde a pipa aparece neste quadro (interpolada entre os passos fixos); sem suavização = <see cref="position"/>.</summary>
        public Vector3 PosicaoVista { get; private set; }

        void GuardarVista()
        {
            // Interpole a linha base. LinhaDesenho pode conter a folga do corpo aplicada no quadro anterior;
            // reaplicá-la em Apresentar deslocava os mesmos pontos repetidamente e criava segmentos enormes.
            var linhaBase = suaveAtiva ? linhaSuave : linePts;
            if (vistaPassos == 0) { vistaPosAnt = position; vistaRotAnt = kiteMesh.rotation; System.Array.Copy(linhaBase, vistaPtsAnt, 33); }
            else { vistaPosAnt = vistaPosAtu; vistaRotAnt = vistaRotAtu; System.Array.Copy(vistaPtsAtu, vistaPtsAnt, 33); }
            vistaPosAtu = position; vistaRotAtu = kiteMesh.rotation; System.Array.Copy(linhaBase, vistaPtsAtu, 33);
            vistaPassos++; vistaOk = true;
        }

        /// <summary>
        /// 18/11/2026 (T2): mostra a pipa (corpo, linha e rabiola) na fração <paramref name="alfa"/> (0..1) entre o passo fixo anterior e
        /// o último. Chamado pelo Jogo uma vez por quadro, depois dos passos fixos, só para a pipa do jogador.
        /// </summary>
        public void Apresentar(float alfa, Vector3? jogadorPesAtual = null, Vector3? jogadorMaoAtual = null)
        {
            if (jogadorPesAtual.HasValue) jogadorPes = jogadorPesAtual;
            if (jogadorMaoAtual.HasValue) jogadorMao = jogadorMaoAtual;
            PosicaoVista = position;
            if (!vistaOk || !Active || kiteMesh == null) { if (!Active) vistaPassos = 0; return; }
            alfa = Mathf.Clamp01(alfa);
            PosicaoVista = Vector3.LerpUnclamped(vistaPosAnt, vistaPosAtu, alfa);
            kiteMesh.SetPositionAndRotation(PosicaoVista, Quaternion.Slerp(vistaRotAnt, vistaRotAtu, alfa));
            for (int i = 0; i < 33; i++) vistaPts[i] = Vector3.LerpUnclamped(vistaPtsAnt[i], vistaPtsAtu[i], alfa);
            if (jogadorPes.HasValue) { AplicarFolgaDoCorpo(vistaPts, linhaComFolgaCorpo); System.Array.Copy(linhaComFolgaCorpo, vistaPts, 33); linhaComFolgaAtiva = true; }
            lineObj.SetPositions(vistaPts);
            if (tail) rabiola.Deslocar(PosicaoVista - position);
        }

        /// <summary>29/10/2026 (item 6): largura ao longo da linha = LinhaPx na tela em todo ponto: w = LinhaPx · 2·z·tan(fov/2)/altura,
        /// z = profundidade do ponto na câmera. Curva linear em 11 pontos (mais densos perto da mão).</summary>
        void LarguraNaTela(Camera cam = null)
        {
            if (cam == null) cam = Camera.main;
            float b = lineObj.widthMultiplier;
            if (cam == null || b <= 0f) return;
            // 11/11/2026 (item 5): curva = max(1, ...) — nunca mais fina que o diâmetro físico (widthMultiplier) perto da câmera; os
            // pontos vêm do próprio LineRenderer (as linhas embolada/pendurada também passam por aqui)
            float k = PxNoMundo(cam) * LinhaPx / b;
            var c = cam.transform.position; var f = cam.transform.forward;
            int n = PONTOS_LARGURA.Length;
            float zPerto = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                float z = Mathf.Max(0.05f, Vector3.Dot(lineObj.GetPosition(PONTOS_LARGURA[i]) - c, f));
                if (z > 0.3f && z < zPerto) zPerto = z;
                chavesLinha[i] = new Keyframe(PONTOS_LARGURA[i] / 32f, Mathf.Max(1f, k * z));
            }
            // 18/11/2026 (T2): longe, o fio fica transparente (pelo ponto mais perto da câmera: quem está perto nunca some)
            var ajL = AjC;
            float alfaMin = AlfaMinLinha >= 0f ? AlfaMinLinha : ajL.alfaMinLinhaNpc;   // 06/12/2026 (item 4)
            float alfa = corLinha.a * Mathf.Clamp(zPerto < float.MaxValue ? Mathf.Max(1f, ajL.fioCheioM) / zPerto : 1f, Mathf.Clamp01(alfaMin), 1f);
            if (Mathf.Abs(alfa - alfaLinha) > 0.01f)
            {
                alfaLinha = alfa; var cl = corLinha; cl.a = alfa;
                var ml = lineObj.sharedMaterial; if (ml != null) ml.SetColor("_BaseColor", cl);
            }
            for (int i = 0; i < n; i++)   // tangentes = corda de cada trecho (curva linear, sem ondular)
            {
                float si = i > 0 ? (chavesLinha[i].value - chavesLinha[i - 1].value) / (chavesLinha[i].time - chavesLinha[i - 1].time) : 0f;
                float so = i < n - 1 ? (chavesLinha[i + 1].value - chavesLinha[i].value) / (chavesLinha[i + 1].time - chavesLinha[i].time) : si;
                if (i == 0) si = so;
                chavesLinha[i].inTangent = si; chavesLinha[i].outTangent = so;
            }
            curvaLinha.keys = chavesLinha;
            lineObj.widthCurve = curvaLinha;
        }

        // 12/11/2026 (build b7, Praça do Vento: faixas escuras largas): a largura (LinhaPx na tela) era calculada só quando a pipa
        // se atualizava; pipa de criança que não se atualiza fora da tela (no editor a janela Scene sempre vê) ficava com a largura
        // de quando a câmera estava longe (no Centro: ~0,9 m) e, com o jogador chegando, virava faixa. Agora é refeita antes de
        // desenhar, para a câmera principal, em toda linha visível.
        static readonly System.Collections.Generic.List<Pipa> ComLinha = new System.Collections.Generic.List<Pipa>();
        /// <summary>22/11/2026 (T25): todas as pipas que existem (jogador, rivais, empinadores, enroscadas), só leitura: o
        /// <see cref="UI.MetrosPipa"/> põe os metros de linha em cima das que estão no céu.</summary>
        public static System.Collections.Generic.IReadOnlyList<Pipa> Todas => ComLinha;
        static bool larguraLigada;

        static void LigarLarguraNoDesenho()
        {
            if (larguraLigada) return;
            larguraLigada = true;
            UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering += AntesDeDesenhar;
        }

        static void AntesDeDesenhar(UnityEngine.Rendering.ScriptableRenderContext ctx, Camera cam)
        {
            if (cam == null || cam.cameraType != CameraType.Game || cam != Camera.main) return;
            for (int i = ComLinha.Count - 1; i >= 0; i--)
            {
                var p = ComLinha[i];
                if (p.lineObj == null) { ComLinha.RemoveAt(i); continue; }
                if (p.LinhaPx > 0f && p.lineObj.enabled && p.lineObj.isVisible) p.LarguraNaTela(cam);
            }
        }

        /// <summary>11/11/2026 (item 5): tamanho de 1 px da tela a 1 m de profundidade (m).</summary>
        // 18/11/2026 (T2): pixel do render INTERNO (o URP desenha em Screen.height × renderScale e estica): 1 px pedido = 1 px desenhado.
        static float PxNoMundo(Camera cam)
        {
            float esc = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline is UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset u ? Mathf.Clamp(u.renderScale, 0.25f, 2f) : 1f;
            return 2f * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) / Mathf.Max(1f, Screen.height * esc);
        }

        /// <summary>11/11/2026 (item 5): largura do fio da pipa (m) no ponto <paramref name="p"/>: max(<see cref="DIAMETRO_LINHA"/>,
        /// <see cref="LINHA_PX"/> px na profundidade de <paramref name="p"/> na câmera).</summary>
        public static float LarguraFio(Camera cam, Vector3 p)
        {
            if (cam == null) return DIAMETRO_LINHA;
            float z = Mathf.Max(0.05f, Vector3.Dot(p - cam.transform.position, cam.transform.forward));
            return Mathf.Max(DIAMETRO_LINHA, PxNoMundo(cam) * LINHA_PX * z);
        }

        static readonly Keyframe[] chavesTrecho = new Keyframe[2];
        static readonly AnimationCurve curvaTrecho = new AnimationCurve();

        /// <summary>11/11/2026 (item 5): o trecho carretel → mão (<see cref="CarretelNaMao"/>) com a mesma largura da linha
        /// (<see cref="LarguraFio"/> nas duas pontas). Antes copiava a largura fixa da linha (1,2 cm no jogador, 2 cm nas crianças).</summary>
        public static void LarguraTrecho(LineRenderer l)
        {
            int n = l.positionCount;
            if (n < 2) return;
            var cam = Camera.main;
            chavesTrecho[0] = new Keyframe(0f, LarguraFio(cam, l.GetPosition(0)));
            chavesTrecho[1] = new Keyframe(1f, LarguraFio(cam, l.GetPosition(n - 1)));
            float s = chavesTrecho[1].value - chavesTrecho[0].value;
            chavesTrecho[0].outTangent = chavesTrecho[1].inTangent = s;
            curvaTrecho.keys = chavesTrecho;
            l.widthMultiplier = 1f;
            l.widthCurve = curvaTrecho;
        }

        internal void MostrarReplica(Vector3 mao, Vector3 ponta, float dt)
        {
            var peso = dt > 0 ? 1f - Mathf.Exp(-dt / 0.10f) : 1f;
            anchor = Vector3.Lerp(anchor, mao, peso);
            position = Vector3.Lerp(position, ponta, peso);
            kiteMesh.gameObject.SetActive(true);
            kiteMesh.position = position;
            var frente = anchor - position;
            if (Vector3.Cross(frente, Vector3.up).sqrMagnitude > 1e-6f)
                kiteMesh.rotation = Quaternion.LookRotation(frente, Vector3.up);
            for (int i = 0; i < linePts.Length; i++)
                linePts[i] = Vector3.Lerp(anchor, position, i / (float)(linePts.Length - 1));
            lineObj.enabled = true;
            lineObj.SetPositions(linePts);
        }

        internal void AplicarCorteCidade(float metros)
        {
            if (Active && lineLength > 0 && metros <= lineLength)
                Cortar(1f - metros / lineLength);
            else if (Avoada && metros >= 0.5f && sobraComp - metros >= 0.5f)
                FatearSobra(metros / sobraComp, 1f / 60f);
        }

        void SetVisible(bool v)
        {
            kiteMesh.gameObject.SetActive(v);
            lineObj.enabled = v;
            rabiola.SetVisible(v);
        }

        // ------------------------------------------------------------ 29/10/2026 (item 9): embolada na linha de quem ganhou o Rélo
        // Eduardo: "a pipa cortada fica com a rabiola embolada na linha do adversário que ganhou o Rélo, e o jogador consegue aparar".
        // A cortada fica pendurada pela rabiola (ou pela cauda do modelo, ou pelo resto da própria linha) no ponto em que as linhas se
        // cruzaram, a uma fração fixa da linha de quem ganhou: recolhendo a linha (F/Z) o nó vem para a mão e, a DIST_APARAR da mão,
        // a pipa é aparada (AoAparar). Se a linha de quem ganhou some (cortada, guardada sem recolher), a embolada se solta e cai.

        /// <summary>Pipa de quem ganhou o Rélo, em cuja linha esta pipa cortada ficou embolada; nulo = solta no vento.</summary>
        public Pipa EmboladaEm { get; private set; }
        /// <summary>Cortada e pendurada na linha de quem ganhou.</summary>
        public bool Embolada => EmboladaEm != null && state == EstadoPipa.Cortada;
        /// <summary>Quem aparou (dono da linha) e a pipa aparada. Chamado quando a embolada chega na mão de quem ganhou.</summary>
        public static event System.Action<Pipa, Pipa> AoAparar;
        /// <summary>Distância (m) do nó até a mão de quem ganhou em que a pipa embolada é pega.</summary>
        public const float DIST_APARAR = 2.2f;
        /// <summary>Comprimento (m) de rabiola entre a pipa e o nó na linha (o resto fica enrolado em volta da linha).</summary>
        const float RABIOLA_ATE_NO = 1.5f;
        const int PONTOS_ATE_NO = 5;   // 5 trechos de 0,3 m da Rabiola = 1,5 m

        float emboladaFracao, emboladaCorda, emboladaT, emboladaSolta;
        readonly System.Collections.Generic.List<Pipa> emboladasAqui = new System.Collections.Generic.List<Pipa>();
        /// <summary>Pipas cortadas emboladas na linha desta agora.</summary>
        public int QuantasEmboladas => emboladasAqui.Count;

        /// <summary>
        /// Prende esta pipa (acabou de ser cortada: <see cref="Cortar"/>) na linha de <paramref name="vencedor"/>, em
        /// <paramref name="fracao"/> (0 = mão, 1 = pipa) da linha dele. <paramref name="soltaEm"/> &gt; 0: a embolada se solta sozinha
        /// depois desses segundos e quem ganhou NÃO apara (pipa do jogador na linha de um NPC: NPC não captura, Bíblia P2 "11 · Captura").
        /// </summary>
        /// <remarks>
        /// 03/11/2026 (item 10, Eduardo: "quando cortadas devem avoar; só em algumas situações, quando uma linha cruza por BAIXO da
        /// outra, a pipa fica enganchada"): só prende se o corte permitiu (<see cref="PermitirEnganche"/>); senão a chamada é ignorada
        /// e a pipa avoa. Enganchada ela sempre se solta depois do tempo do enganche (o menor entre ele e <paramref name="soltaEm"/>);
        /// com <paramref name="soltaEm"/> = 0 quem ganhou ainda pode recolher a linha e aparar antes de soltar.
        /// </remarks>
        public void Embolar(Pipa vencedor, float fracao, float soltaEm = 0f)
        {
            if (!podeEnganchar) return;
            podeEnganchar = false;
            bool apara = soltaEm <= 0f;
            EmbolarNaLinha(vencedor, fracao, apara ? tempoEnganche : Mathf.Min(soltaEm, tempoEnganche), apara, true);
        }

        /// <summary>
        /// 03/11/2026: aparar no ar: a linha de <paramref name="vencedor"/> pegou o pedaço de linha desta avoada (<see cref="CombateLinha"/>);
        /// fica embolada até ele recolher (<see cref="AoAparar"/>) ou a linha dele sair do ar.
        /// </summary>
        public void ApararNoAr(Pipa vencedor, float fracao)
        {
            if (!Avoada) return;
            EmbolarNaLinha(vencedor, fracao, 0f, true);
        }

        void EmbolarNaLinha(Pipa vencedor, float fracao, float soltaEm, bool apara, bool doCorte = false)
        {
            if (vencedor == null || vencedor == this || state != EstadoPipa.Cortada || !vencedor.Active) return;
            // 06/12/2026 (item 4, "pipa enroscada pula longe"): fração REAL do cruzamento (era mín. 0,12/0,35: a pipa ia para 35% da
            // linha do NPC, até ~35 m de pulo) e, no corte, nó a mais de distMaxNoEmbolar m da pipa = não embola (avoa)
            var aj = AjC;
            float fr = Mathf.Clamp(fracao, Mathf.Clamp01(aj.fracaoMinEmbolar), Mathf.Clamp01(aj.fracaoMaxEmbolar));
            if (doCorte)
            {
                float dNo = Vector3.Distance(vencedor.PontoNaLinha(fr, out _), position);
                if (dNo > aj.distMaxNoEmbolar) { Debug.Log($"[Avoada] dono={owner} não embolou: nó a {dNo:0.0} m (máx {aj.distMaxNoEmbolar:0.0})"); return; }
            }
            EmboladaEm = vencedor;
            emboladaApara = apara;
            emboladaFracao = fr;
            emboladaT = 0f; emboladaSolta = soltaEm;
            if (!vencedor.emboladasAqui.Contains(this)) vencedor.emboladasAqui.Add(this);
            // 06/12/2026 (prova CQ, enrosco forçado: a 2,9 m do nó a pipa era jogada 1,63 m num quadro): a corda começa do tamanho da
            // distância real ao nó e encurta até a da rabiola a 4 m/s em PassoEmbolada (igual ao enrosco no poste) — sem teleporte
            cordaAlvo = PrepararCordaEmbolada();
            var p = vencedor.PontoNaLinha(emboladaFracao, out _);
            emboladaCorda = Mathf.Max(cordaAlvo, Vector3.Distance(position, p));
            pontoResgateAnterior = p;
            temVelocidadeResgate = false;
            velocity *= 0.3f;
        }

        /// <summary>Solta a embolada: ela segue cortada, indo com o vento (cai para quem quiser buscar).</summary>
        public void Desembolar()
        {
            if (EmboladaEm == null) return;
            EmboladaEm.emboladasAqui.Remove(this);
            EmboladaEm = null;
            SoltarCordaEmbolada();
        }

        /// <summary>Ponto da linha desenhada (com a barriga) em <paramref name="f"/> (0 = mão, 1 = pipa) e a direção da linha ali.</summary>
        public Vector3 PontoNaLinha(float f, out Vector3 tangente)
        {
            var lv = LinhaDesenho;   // 04/12/2026 (ep. 6, avaliador I2): a linha DESENHADA (suavizada) — desenhada = colisão
            float x = Mathf.Clamp01(f) * (lv.Length - 1);
            int i = Mathf.Min(Mathf.FloorToInt(x), lv.Length - 2);
            tangente = lv[i + 1] - lv[i];
            if (tangente.sqrMagnitude < 1e-8f) tangente = position - anchor;
            tangente = tangente.sqrMagnitude > 1e-8f ? tangente.normalized : Vector3.up;
            return Vector3.Lerp(lv[i], lv[i + 1], x - i);
        }

        /// <summary>Quem ganhou recolheu a linha até a mão (ou guardou na hora): as emboladas vêm junto e são aparadas.</summary>
        void ApararEmboladas()
        {
            if (emboladasAqui.Count == 0) return;
            var lista = emboladasAqui.ToArray();
            foreach (var e in lista) Aparar(e);
        }

        void Aparar(Pipa e)
        {
            emboladasAqui.Remove(e);
            if (e.EmboladaEm != this || e.state != EstadoPipa.Cortada) return;
            e.EmboladaEm = null;
            e.SoltarCordaEmbolada();
            e.state = EstadoPipa.Guardada;
            e.SetVisible(false);
            AoAparar?.Invoke(this, e);
        }

        /// <summary>Comprimento (m) do centro da pipa até o nó: rabiola de laços, cauda do modelo ou o resto da própria linha.</summary>
        float PrepararCordaEmbolada()
        {
            float base_ = 0.45f * ESCALA;   // do centro até a ponta de baixo, onde a rabiola sai
            if (tail && rabiola.Lacos > 0) { rabiola.Prender(PONTOS_ATE_NO); return RABIOLA_ATE_NO * 0.94f + base_; }
            var fis = PipasModelos.Fisica(kiteMesh.gameObject);
            if (fis != null && fis.TemCauda)
            {
                float usado = fis.PrepararPrender(RABIOLA_ATE_NO, out float raiz);
                if (usado > 0.2f) return usado * 0.94f + raiz;
                fis.Soltar();
            }
            return 1.2f + base_;   // sem cauda: o pedaço da própria linha que ficou enroscado
        }

        void SoltarCordaEmbolada()
        {
            rabiola.Soltar();
            var fis = kiteMesh != null ? PipasModelos.Fisica(kiteMesh.gameObject) : null;
            if (fis != null) fis.Soltar();
            if (lineObj != null) lineObj.enabled = false;
        }

        Vector3 pontoResgateAnterior, velocidadeResgateAnterior;
        bool temVelocidadeResgate;
        public float romperEnroscoAcel = 60f;

        void PassoEmbolada(float dt)
        {
            Vector3 velocidadeNo = emboladaApara && !noFixo.HasValue && temVelocidadeResgate ? velocidadeResgateAnterior : Vector3.zero;
            var p0E = position; var v0E = velocity;   // 06/12/2026 (item 4): para achar/proteger o NaN
            Vector3 P;
            if (noFixo.HasValue) { P = noFixo.Value; emboladaCorda = Mathf.MoveTowards(emboladaCorda, cordaAlvo, 4f * dt); }   // 30/10/2026: enroscada no poste/fio (a linha escorrega até pendurar)
            else
            {
                var v = EmboladaEm;
                if (v == null || !v.Active) { Desembolar(); PassoCortada(dt); return; }
                emboladaT += dt;
                if (emboladaSolta > 0f && emboladaT >= emboladaSolta) { Desembolar(); velocity.y += 1f; cortadaT = 0f; PassoCortada(dt); return; }   // 03/11/2026: soltou do enganche = avoa (a carência do aparar no ar recomeça)
                P = v.PontoNaLinha(emboladaFracao, out var tangE);
                // 07/12/2026 (reformulação do combate, item 13; vídeo 06.37.38): enroscada no ar ela ESCORREGA linha abaixo, para o lado da
                // mão (mais baixo): velocidade ∝ inclinação da linha menos o atrito; linha quase deitada, fica parada no nó
                if (emboladaApara)
                {
                    var ajE = AjC;
                    float desce = tangE.y;   // tangente da mão para a pipa: subindo = descer é ir para a mão
                    float vEsc = ajE.escorregarEnroscada * Mathf.Max(0f, Mathf.Abs(desce) - ajE.atritoEnroscada) * Mathf.Sign(desce);
                    // para a 3 m da mão: chegar na mão (entrar no inventário) é o dono recolher (Espaço segurado), não escorregar sozinha
                    float fMinE = Mathf.Min(0.9f, Mathf.Max(0.02f, 3f / Mathf.Max(1f, v.lineLength)));
                    emboladaFracao = Mathf.Clamp(emboladaFracao - vEsc * dt / Mathf.Max(1f, v.lineLength), fMinE, 0.98f);
                    P = v.PontoNaLinha(emboladaFracao, out _);
                }
                emboladaCorda = Mathf.MoveTowards(emboladaCorda, cordaAlvo, 4f * dt);   // 06/12: a rabiola estica até o nó (sem pulo)
                if (emboladaApara && emboladaT > 1f && (P - v.anchor).magnitude < DIST_APARAR) { v.Aparar(this); return; }
            }

            var wind = windField.Amostra(position);
            var apparent = wind - velocity;
            float speed = apparent.magnitude;
            float q = 0.5f * DENSIDADE_AR * speed * speed;
            tumble += dt * 2.2f;
            var force = new Vector3(0f, -GRAVIDADE * MassaTotal, 0f);
            if (speed > 1e-4f)
            {
                force += apparent * ((drag * 1.8f * area * q) / speed);
                // a vela tremula pendurada (o vento bate de um lado e do outro)
                force.x += 0.3f * area * q * Mathf.Sin(tumble * 1.3f);
                force.z += 0.3f * area * q * Mathf.Cos(tumble * 0.9f);
            }
            velocity += force * (dt / MassaTotal);
            velocity *= 1f - 0.6f * dt;
            prev = position;
            position += velocity * dt;
            // presa pela rabiola: no máximo a corda até o nó (inextensível); a velocidade para fora (relativa ao nó) some
            var r = position - P;
            float L = r.magnitude;
            if (L > emboladaCorda && L > 1e-5f)
            {
                r /= L;
                position = P + r * emboladaCorda;
                float radial = Vector3.Dot(velocity - velocidadeNo, r);
                if (radial > 0f)
                {
                    // O nó recebe a fração f da velocidade da pipa. A reação no
                    // dono também é ponderada por f, logo a massa inversa soma f²/M.
                    var dono = EmboladaEm;
                    if (emboladaApara && !noFixo.HasValue && dono != null && dono.state == EstadoPipa.Voando)
                    {
                        float f = Mathf.Clamp01(emboladaFracao);
                        float razao = MassaTotal / Mathf.Max(1e-6f, dono.MassaTotal);
                        radial /= 1f + f * f * razao;
                        dono.velocity += r * (radial * f * razao);
                    }
                    velocity -= r * radial;
                }
            }
            // nada entra em nada: a rabiola não atravessa telhado/muro/chão — o raio sai do NÓ até a pipa (30/10: do ponto anterior ela
            // ficava presa atrás de uma parede enquanto a linha seguia, a 22 m do nó); bateu = a pipa fica no lado do nó, encostada
            var dn = position - P; float ln = dn.magnitude;
            if (ln > 1e-4f && Physics.Raycast(P, dn / ln, out var hit, ln + 0.15f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore))
            {
                position = P + dn / ln * Mathf.Max(0f, hit.distance - 0.12f);
                velocity = Vector3.ProjectOnPlane(velocity, hit.normal) * 0.5f;
            }
            if (!Finito(P)) DiagnosticoNaN("nó da embolada", p0E, v0E, dt, wind);
            ConferirConta("embolada", p0E, v0E, dt, wind);
        }

        /// <summary>Pendurada pela rabiola: a ponta de baixo da pipa aponta para o nó; a vela fica de frente para o vento e tremula.</summary>
        void VisualEmbolada(float dt)
        {
            var v = EmboladaEm;
            var P = v.PontoNaLinha(emboladaFracao, out var tang);
            var paraNo = P - position;
            if (paraNo.sqrMagnitude < 1e-6f) paraNo = Vector3.up;
            paraNo.Normalize();
            nose = -paraNo;   // presa pela ponta de baixo: o bico fica do lado oposto ao nó
            var w = windField.Amostra(position);
            var face = w - nose * Vector3.Dot(w, nose);
            if (face.sqrMagnitude < 1e-4f) face = Tri.Cruz(nose, tang);
            if (face.sqrMagnitude < 1e-6f) face = Tri.Cruz(nose, Vector3.right);
            face.Normalize();
            var rot = Quaternion.AngleAxis(Mathf.Sin(tumble * 1.7f) * 30f, nose) * Quaternion.LookRotation(face, nose);
            kiteMesh.SetPositionAndRotation(position, rot);
            var cauda = position + nose * (-0.45f * ESCALA);
            var fis = tail ? null : PipasModelos.Fisica(kiteMesh.gameObject);
            if (tail)
            {
                lineObj.enabled = false;
                rabiola.SetVisible(true);
                rabiola.Update(dt, cauda, P, tang);
            }
            else if (fis != null && fis.Presa)
            {
                lineObj.enabled = false;
                fis.pontaPresa = P; fis.eixoPreso = tang;
            }
            else
            {
                // sem cauda: o resto da própria linha, da ponta de baixo até o nó, e enrolado em volta da linha de quem ganhou
                lineObj.enabled = true;
                int n = linePts.Length, ate = 20;
                float corda = Vector3.Distance(cauda, P);
                for (int i = 0; i <= ate; i++)
                {
                    float t = i / (float)ate;
                    var p = Vector3.Lerp(cauda, P, t);
                    p.y -= Mathf.Max(0f, 1.25f - corda) * 0.5f * 4f * t * (1f - t);   // folga: a linha faz barriga
                    lineObj.SetPosition(i, p);
                }
                for (int i = ate + 1; i < n; i++) lineObj.SetPosition(i, Enrolada(P, tang, i - ate));
                if (LinhaPx > 0f) LarguraNaTela();   // 11/11/2026 (item 5)
            }
        }

        /// <summary>Ponto <paramref name="j"/> da parte enrolada em volta da linha, perto do nó (bolo de voltas de 3,5 cm de raio).</summary>
        public static Vector3 Enrolada(Vector3 no, Vector3 eixo, int j)
        {
            var u = Tri.Cruz(eixo, Vector3.up);
            if (u.sqrMagnitude < 1e-6f) u = Tri.Cruz(eixo, Vector3.right);
            u.Normalize();
            var w = Tri.Cruz(eixo, u).normalized;
            float a = j * 2.3f, ao = ((j * 7) % 11 - 5) * 0.022f;   // voltas desencontradas ao longo de ±11 cm: embolado, não mola
            float raio = 0.025f + 0.012f * Mathf.Sin(j * 1.9f);
            return no + eixo * ao + (u * Mathf.Cos(a) + w * Mathf.Sin(a)) * raio;
        }

        // ------------------------------------------------------------ 30/10/2026: postes e fios (enroscar) e linha engarranchada
        // Eduardo: "As pipas também devem colidir com os postes e não atravessar eles e se pegar a pipa ou a linha no poste elas devem
        // ficar grudadas no poste e nos fios e o jogador perde a pipa, a mesma coisa deve ser para as pipas dos NPCs."
        // A pipa (ou a linha) que encosta num poste/cabo (ObstaculosPipa) vira uma pipa enroscada: uma cópia desta (mesmo corpo,
        // rabiola, linha) pendurada no ponto em que prendeu, como a embolada (item 9), só que num ponto fixo; fica lá
        // (PipasEnroscadas). Esta volta para a mão (Guardada) e o dono fica sabendo por AoEnroscar.
        // Eduardo: "quando a linha passar por baixo de outra elas devem ficar engarranchadas uma na outra": a linha de baixo dobra no
        // nó, na linha de cima (EngateEm/engateFracao), e daí até a pipa sai do nó (Passo); o CombateLinha decide quem fica por cima.

        /// <summary>Raio da pipa (m) para encostar em poste/cabo (1,3 m de altura, ~1 m de largura).</summary>
        const float RAIO_PIPA = 0.45f;
        /// <summary>Raio da linha (m) para encostar em poste/cabo.</summary>
        const float RAIO_LINHA = 0.02f;
        /// <summary>Maior pedaço (m) da linha arrebentada pendurado do ponto preso.</summary>
        const float SOBRA_MAX = 5f;

        /// <summary>Esta pipa bate nos postes e cabos da cidade (a enroscada, já presa, não).</summary>
        public bool colideObstaculos = true;
        /// <summary>A pipa de quem empinava (já de volta à mão, perdida) e a enroscada que ficou no poste/fio.</summary>
        public static event System.Action<Pipa, Pipa> AoEnroscar;
        /// <summary>Time.time da última vez que esta pipa enroscou (o dono perdeu a pipa).</summary>
        public float EnroscouEm { get; private set; } = -999f;

        /// <summary>03/11/2026 (item 16): a última cópia desta pipa que ficou enroscada num poste/fio (nula = nunca enroscou).</summary>
        public Pipa UltimaEnroscada { get; private set; }
        /// <summary>03/11/2026 (item 16): o chão embaixo do ponto em que a enroscada está presa (pé do poste / debaixo do fio).</summary>
        public Vector3 PeDoPoste => noFixo.HasValue ? new Vector3(noFixo.Value.x, chaoSob, noFixo.Value.z) : position;

        /// <summary>
        /// 03/11/2026 (item 16, Eduardo: "tem que ter opção de recuperar a pipa"): o dono subiu e tirou a pipa do poste/fio: a
        /// enroscada some do mundo (<see cref="PipasEnroscadas"/> a apaga no próximo quadro).
        /// </summary>
        public void Resgatar()
        {
            if (!Enroscada || raiz == null) return;   // a mais velha pode já ter sido apagada (PipasEnroscadas.MAXIMO)
            noFixo = null;
            state = EstadoPipa.Guardada;
            SetVisible(false);
        }

        /// <summary>11/11/2026 (réu): onde a enroscada está presa (o nó no poste/cabo); nulo = não está presa.</summary>
        public Vector3? PontoPreso => Enroscada ? noFixo : null;

        /// <summary>
        /// 11/11/2026 (réu, Eduardo: "consegue resgatá-la de volta do fio"): a linha do réu enroscou e o jogador puxa: o nó sai do
        /// cabo e vem com a linha do réu até <paramref name="no"/>; a pipa continua pendurada nele (gravidade, vento e sem atravessar
        /// o cenário, PassoEmbolada), com no máximo <paramref name="cordaMax"/> m de linha até o nó.
        /// </summary>
        public void PuxarNoPreso(Vector3 no, float cordaMax)
        {
            if (!Enroscada) return;
            noFixo = no;
            cordaAlvo = Mathf.Min(cordaAlvo, cordaMax);
            chaoSob = Physics.Raycast(no + Vector3.up * 0.2f, Vector3.down, out var h, 80f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore) ? h.point.y : no.y - 8f;
        }

        Vector3? noFixo;
        Vector3 eixoFixo = Vector3.right, sobraDir = Vector3.forward;
        bool enroscadaPelaLinha;
        float cordaAlvo, chaoSob;
        /// <summary>Enroscada num poste/cabo: pendurada no ponto fixo, para sempre.</summary>
        public bool Enroscada => noFixo.HasValue && state == EstadoPipa.Cortada;

        readonly Vector3[] amostra = new Vector3[9], amostraAnt = new Vector3[9];
        bool amostraPronta;

        /// <summary>A linha (9 pontos da desenhada) varreu um poste ou cabo desde o passo anterior? Prende ali.</summary>
        void LinhaNosObstaculos()
        {
            if (!colideObstaculos) return;
            bool salto = false;
            for (int k = 0; k < 9; k++)
            {
                amostra[k] = LinhaDesenho[k * 4];   // 04/12/2026 (ep. 6, I2): postes/cabos contra a linha desenhada
                if (amostraPronta && (amostra[k] - amostraAnt[k]).sqrMagnitude > 15f * 15f) salto = true;   // teleporte: só recomeça
            }
            if (amostraPronta && !salto && ObstaculosPipa.VarreLinha(amostraAnt, amostra, 9, RAIO_LINHA, out var gancho, out var eixo, out _))
            {
                Enroscar(gancho, eixo, true);
                return;
            }
            System.Array.Copy(amostra, amostraAnt, 9);
            amostraPronta = true;
        }

        /// <summary>
        /// Prendeu em <paramref name="gancho"/> (no poste/cabo de direção <paramref name="eixo"/>): pela linha (a pipa fica pendurada
        /// pela própria linha e a sobra da linha arrebentada pende do nó) ou pela própria pipa (presa pela rabiola/cauda, a linha
        /// arrebentada pende dela). Fica lá uma cópia; esta volta para a mão e o dono perde a pipa.
        /// </summary>
        void Enroscar(Vector3 gancho, Vector3 eixo, bool pelaLinha)
        {
            if (!Active) return;
            var presa = new Pipa(windField, CorVela, false) { owner = owner, leve = true, colideObstaculos = false, canCutLines = false, canBeCut = false, donoNpc = donoNpc };   // 23/11 (P07): donoNpc = o dono tira do fio
            presa.CopiarVisualDe(this);
            presa.position = position; presa.prev = position; presa.velocity = velocity * 0.4f; presa.heading = heading; presa.anchor = anchor;
            presa.state = EstadoPipa.Cortada;
            presa.Pendurar(gancho, eixo, pelaLinha, anchor);
            presa.SetVisible(true);
            PipasEnroscadas.Adicionar(presa);
            UltimaEnroscada = presa;   // 03/11/2026 (item 16): o Jogo põe o "E resgatar a pipa" no pé do poste
            SoltarEngate();
            lineWear = 0f; giroSoltar = 0f; amostraPronta = false;
            state = EstadoPipa.Guardada;
            SetVisible(false);
            EnroscouEm = Time.time;
            AoEnroscar?.Invoke(this, presa);
        }

        /// <summary>
        /// 11/12/2026 (item 4, Eduardo: "a pedrinha/réu tem que voltar a ser jogada para resgatar a pipa presa no fio"): depois de
        /// carregar o save, a pipa do jogador que estava no fio volta pendurada no nó <paramref name="gancho"/> (cópia com o visual desta,
        /// pela própria linha, como no <see cref="Enroscar"/>); esta não muda. O resgate é sempre jogando o réu nela.
        /// </summary>
        public Pipa PendurarCopia(Vector3 gancho, Vector3 eixo)
        {
            var presa = new Pipa(windField, CorVela, false) { owner = owner, leve = true, colideObstaculos = false, canCutLines = false, canBeCut = false, donoNpc = false };
            presa.CopiarVisualDe(this);
            var lado = Vector3.Cross(Vector3.up, eixo.sqrMagnitude > 1e-6f ? eixo.normalized : Vector3.right);
            if (lado.sqrMagnitude < 1e-6f) lado = Vector3.forward;
            var pos = gancho + Vector3.down * 1.5f + lado.normalized * 0.3f;
            presa.position = pos; presa.prev = pos; presa.velocity = Vector3.zero; presa.heading = heading; presa.anchor = gancho + lado.normalized * 4f;
            presa.state = EstadoPipa.Cortada;
            presa.Pendurar(gancho, eixo, true, presa.anchor);
            presa.SetVisible(true);
            PipasEnroscadas.Adicionar(presa);
            return presa;
        }

        /// <summary>Mesmo corpo (cópia exata, com as imperfeições e a cauda do modelo), rabiola, linha e acabamento de <paramref name="de"/>.</summary>
        void CopiarVisualDe(Pipa de)
        {
            Object.Destroy(kiteMesh.gameObject);
            // pipa-modelo: construída de novo (a física da cauda guarda o repouso da pose em que nasce; a cópia nasceria torta);
            // a feita à mão: cópia exata (as imperfeições não se refazem)
            kiteMesh = (de.EhModeloRef ? ConstruirMalha(Color.white, modeloRef: de.ModeloAtual.Substring(4)) : Object.Instantiate(de.kiteMesh.gameObject)).transform;
            kiteMesh.SetParent(raiz.transform, false);
            kiteMesh.localScale = de.kiteMesh.localScale;
            kiteMesh.SetPositionAndRotation(de.kiteMesh.position, de.kiteMesh.rotation);
            kiteMesh.gameObject.SetActive(true);
            fatorCauda = de.fatorCauda;   // 11/12/2026 (item 3)
            var fis = PipasModelos.Fisica(kiteMesh.gameObject);
            if (fis != null) { fis.vento = windField; fis.FatorComprimento = fatorCauda; }
            ModeloAtual = de.ModeloAtual; MaterialAtual = de.MaterialAtual; CorVela = de.CorVela; CorBaixo = de.CorBaixo; tail = de.tail; CorVelaRef = de.CorVelaRef;   // 11/11 (1A): + vela tingida
            CorRabiolaA = de.CorRabiolaA; CorRabiolaB = de.CorRabiolaB;
            rabiola.CopiarDe(de.rabiola);
            lacosInteiros = de.lacosInteiros;
            lineObj.sharedMaterial = de.lineObj.sharedMaterial;
            lineObj.widthMultiplier = de.lineObj.widthMultiplier;
            lineObj.startColor = de.lineObj.startColor; lineObj.endColor = de.lineObj.endColor;
            nivelArmacao = de.nivelArmacao; nivelCabresto = de.nivelCabresto;
            AplicarAcabamentoPecas();   // os blocos de material não vêm na cópia
        }

        /// <summary>
        /// 02/12/2026 (lote 02/12, item 07, Eduardo: "precisa ter como eu ignorar minha pipa se ela for cortada"): a cortada (caindo ou
        /// já no chão) fica no mundo como uma cópia (o mesmo corpo, como a enroscada do <see cref="Enroscar"/>) que continua a queda
        /// pelo mesmo <c>PassoCortada</c>/<c>PousarEm</c>; esta volta para a mão, livre para soltar outra pipa. Quem chama atualiza a
        /// cópia (Update) e a destrói (Destruir) quando alguém pega. Fora de Cortada/Perdida devolve null.
        /// </summary>
        public Pipa LargarCaida()
        {
            if (state != EstadoPipa.Cortada && state != EstadoPipa.Perdida) return null;
            if (EmboladaEm != null) Desembolar();
            var c = new Pipa(windField, CorVela, false) { owner = owner, colideObstaculos = false, canCutLines = false, canBeCut = false };
            c.CopiarVisualDe(this);
            c.position = position; c.prev = position; c.velocity = velocity; c.heading = heading; c.anchor = anchor;
            c.state = state;
            if (state == EstadoPipa.Perdida) c.PousarEm(position);
            c.SetVisible(true);
            SoltarEngate();
            lineWear = 0f; giroSoltar = 0f; amostraPronta = false;
            state = EstadoPipa.Guardada;
            SetVisible(false);
            return c;
        }

        /// <summary>02/12/2026 (item 07): pipa caída refeita depois de carregar o save: deitada no chão em <paramref name="p"/>.</summary>
        public static Pipa PousarCaida(Vento vento, Color cor, MaterialPipa material, Vector3 p)
        {
            var c = new Pipa(vento, cor) { colideObstaculos = false, canCutLines = false, canBeCut = false };
            c.SetMaterial(material);
            c.position = p; c.prev = p; c.velocity = Vector3.zero;
            c.state = EstadoPipa.Perdida;
            c.PousarEm(p);
            c.SetVisible(true);
            return c;
        }

        void Pendurar(Vector3 gancho, Vector3 eixo, bool pelaLinha, Vector3 mao)
        {
            noFixo = gancho;
            eixoFixo = eixo.sqrMagnitude > 1e-6f ? eixo.normalized : Vector3.right;
            enroscadaPelaLinha = pelaLinha;
            var lado = mao - gancho; lado.y = 0f;
            sobraDir = lado.sqrMagnitude > 1e-4f ? lado.normalized : Vector3.forward;
            chaoSob = Physics.Raycast(gancho + Vector3.up * 0.2f, Vector3.down, out var h, 80f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore) ? h.point.y : gancho.y - 8f;
            if (pelaLinha)
            {
                // pendurada pela própria linha: cai até ficar a até 6 m do nó (sem chegar no chão), a linha escorrega pelo cabo
                cordaAlvo = Mathf.Clamp(gancho.y - chaoSob - 1.2f, 0.8f, 6f);
                emboladaCorda = Mathf.Max(cordaAlvo, Vector3.Distance(gancho, position));
            }
            else cordaAlvo = emboladaCorda = PrepararCordaEmbolada();   // a rabiola/cauda enrolou no cabo
        }

        /// <summary>Pendurada no ponto preso: pela linha, o cabresto (no bico) aponta para o nó; pela rabiola, a ponta de baixo.</summary>
        void VisualEnroscada(float dt)
        {
            var P = noFixo.Value; var tang = eixoFixo;
            var paraNo = P - position;
            if (paraNo.sqrMagnitude < 1e-6f) paraNo = Vector3.up;
            paraNo.Normalize();
            nose = enroscadaPelaLinha ? paraNo : -paraNo;
            var w = windField.Amostra(position);
            var face = w - nose * Vector3.Dot(w, nose);
            if (face.sqrMagnitude < 1e-4f) face = Tri.Cruz(nose, tang);
            if (face.sqrMagnitude < 1e-6f) face = Tri.Cruz(nose, Vector3.right);
            face.Normalize();
            kiteMesh.SetPositionAndRotation(position, Quaternion.AngleAxis(Mathf.Sin(tumble * 1.7f) * 30f, nose) * Quaternion.LookRotation(face, nose));
            var cauda = position + nose * (-0.45f * ESCALA);
            int n = linePts.Length;
            if (enroscadaPelaLinha)
            {
                if (tail) { rabiola.SetVisible(true); rabiola.Update(dt, cauda); }
                // a sobra da linha arrebentada pende do nó (para o lado de quem empinava); do nó até o cabresto a linha segura a pipa
                int m = n / 2;
                for (int i = 0; i <= m; i++) linePts[i] = SobraOuMao(P, i / (float)m);   // 23/11 (P07): o dono puxando = linha até a mão dele
                float corda = Vector3.Distance(P, position);
                for (int i = m + 1; i < n; i++)
                {
                    float t = (i - m) / (float)(n - 1 - m);
                    var p = Vector3.Lerp(P, position, t);
                    p.y -= Mathf.Max(0f, emboladaCorda - corda) * 0.5f * 4f * t * (1f - t);
                    linePts[i] = p;
                }
                lineObj.enabled = true;
                lineObj.SetPositions(linePts);
                if (LinhaPx > 0f) LarguraNaTela();   // 11/11/2026 (item 5)
                return;
            }
            var fis = tail ? null : PipasModelos.Fisica(kiteMesh.gameObject);
            if (tail) { rabiola.SetVisible(true); rabiola.Update(dt, cauda, P, tang); }
            else if (fis != null && fis.Presa) { fis.pontaPresa = P; fis.eixoPreso = tang; }
            else
            {
                // sem cauda: o pedaço da própria linha da ponta de baixo até o nó, enrolado no cabo (como a embolada)
                int ate = 20;
                float c2 = Vector3.Distance(cauda, P);
                for (int i = 0; i <= ate; i++)
                {
                    float t = i / (float)ate;
                    var p = Vector3.Lerp(cauda, P, t);
                    p.y -= Mathf.Max(0f, 1.25f - c2) * 0.5f * 4f * t * (1f - t);
                    lineObj.SetPosition(i, p);
                }
                for (int i = ate + 1; i < n; i++) lineObj.SetPosition(i, Enrolada(P, tang, i - ate));
                if (LinhaPx > 0f) LarguraNaTela();   // 11/11/2026 (item 5)
                lineObj.enabled = true;
                return;
            }
            // a linha arrebentada pende do cabresto
            for (int i = 0; i < n; i++) linePts[i] = SobraDaPipaOuMao(i / (float)(n - 1));   // 23/11 (P07): o dono puxando = linha até a mão dele
            lineObj.enabled = true;
            lineObj.SetPositions(linePts);
            if (LinhaPx > 0f) LarguraNaTela();   // 11/11/2026 (item 5)
        }

        /// <summary>Ponto da linha arrebentada pendurada de <paramref name="de"/> (s = 0 no ponto preso, 1 na ponta solta), balançando no vento.</summary>
        Vector3 Sobra(Vector3 de, float s)
        {
            float comp = Mathf.Clamp(de.y - chaoSob - 0.4f, 0.2f, SOBRA_MAX);
            var w = windField.Amostra(de); w.y = 0f;
            float bal = Mathf.Sin(tumble * 0.8f + s * 2f) * 0.25f;
            return de + sobraDir * (0.35f * s) + Vector3.down * (comp * s) + w * (0.03f * comp * s * s) + Tri.Cruz(Vector3.up, sobraDir) * (bal * s * s);
        }

        /// <summary>Apaga a pipa do mundo (a enroscada mais velha, quando passam do limite).</summary>
        public void Destruir()
        {
            TrechoMao?.Destruir();
            TrechoMao = null;
            foreach (var t in largados) t.Destruir();
            largados.Clear();
            if (sobDemanda && !vazia) PipasModelos.Devolver(ModeloAtual.StartsWith("ref:") ? ModeloAtual.Substring(4) : null);
            vazia = true;
            ComLinha.Remove(this);
            if (raiz != null) Object.Destroy(raiz);
        }

        // ------------------------------------------------------------ 07/11/2026 (agente QQ, b10; coordenador): corpo sob demanda
        // Censo da b9 (mínimo): 2.506 renderizadores de pipa, 0 visíveis, 542 malhas / 84 MB — as 38 crianças empinadoras têm cada
        // uma uma pipa-modelo diferente (PipasModelos.ParaNpc) e todas ficavam montadas a cidade inteira. A pipa de NPC sob demanda só
        // tem o corpo (o modelo e a cauda) enquanto está à mostra (voando/na mão: kiteMesh ativo) e perto da câmera (até o anel médio
        // do cenário, StreamingSetores.Medio, 110–170 m); longe ou guardada há mais de alguns segundos, o corpo sai (o voo, a linha e a
        // rabiola continuam iguais: a física é da classe, não do corpo) e o prefab do modelo volta para o disco quando ninguém usa.
        // O corpo volta carregado em segundo plano (PipasModelos.Preparar), na mesma pose. A pipa do jogador e a dos rivais não mudam.
        bool sobDemanda, vazia; float semPrecisarDesde = -1f; int proximaConferencia;
        /// <summary>Folga (m) além do anel médio antes de tirar o corpo (não fica montando e desmontando na borda).</summary>
        const float FOLGA_MALHA = 30f, SEGURA_MALHA = 5f;

        /// <summary>Pipa de NPC: o corpo só existe enquanto ela está à mostra e perto (só pipa-modelo; as outras ficam como sempre).</summary>
        public void MalhaSobDemanda()
        {
            if (!EhModeloRef || sobDemanda) return;
            sobDemanda = true;
            if (!vazia) PipasModelos.Usar(ModeloAtual.Substring(4));   // o corpo que já está montado conta como uso
            ConferirMalha(true);
        }

        /// <summary>O corpo da pipa está montado (diagnóstico/censo).</summary>
        public bool ComCorpo => !vazia;
        /// <summary>06/12/2026 (item 4, "rótulo sem pipa"): o corpo está montado E sendo desenhado (objeto ativo no mundo: nem
        /// descarregada, nem escondida). O rótulo de metros (<see cref="UI.MetrosPipa"/>) só aparece assim.</summary>
        public bool CorpoAMostra => !vazia && !Descarregada && kiteMesh != null && kiteMesh.gameObject.activeInHierarchy;

        /// <summary>18/11/2026 (T1): a pipa está fora do mundo (longe da vista): <see cref="Descarregar"/>.</summary>
        public bool Descarregada { get; private set; }

        /// <summary>
        /// 18/11/2026 (T1, Eduardo: "olha o tanto de pipa carregando do outro lado da cidade, isso vai pesar o jogo"): pipa de NPC
        /// longe da vista sai do mundo — o corpo volta para o disco (sob demanda: <see cref="PipasModelos.Devolver"/>), e a linha, a
        /// rabiola e a cauda saem do desenho (o objeto da pipa fica inativo: nada é desenhado, testado na câmera ou animado). Quem
        /// descarrega não chama mais <see cref="Update"/> até recarregar. Recarregar volta tudo na mesma pose (o corpo monta de novo
        /// em segundo plano no próximo passo, como no <see cref="MalhaSobDemanda"/>). A pipa do jogador nunca é descarregada.
        /// </summary>
        public void Descarregar(bool sim)
        {
            if (sim == Descarregada || raiz == null) return;
            Descarregada = sim;
            if (sim) { if (sobDemanda) Desmaterializar(); raiz.SetActive(false); }
            else { raiz.SetActive(true); proximaConferencia = 0; }
        }

        void ConferirMalha(bool agora)
        {
            if (!agora && Time.frameCount < proximaConferencia) return;
            proximaConferencia = Time.frameCount + 15;
            var cam = Camera.main;
            bool amostra = kiteMesh != null && kiteMesh.gameObject.activeSelf;
            float d = cam != null ? Vector3.Distance(cam.transform.position, position) : 0f;
            float lim = PipaVerse.Mundo.StreamingSetores.Medio;
            // 29/11/2026 (i02, Eduardo: "a pipa dependendo da distância some da câmera"): com a pipa no mundo só enquanto o setor dela está
            // carregado (Missao.CuidarDescarga, t03 + i02) o corpo acompanha o mundo — a pipa que está no céu tem corpo, em qualquer
            // distância em que o setor dela está carregado. Antes, além do anel médio de 110 m (Baixa) a pipa no mundo ficava só com a
            // linha e a rabiola, sem a vela (rótulo de metros apontando para o nada). Sem a descarga por setor, fica a regra de antes.
            if (PipaVerse.Demo.Missao.DescarregarLonge) lim = float.PositiveInfinity;
            if (vazia)
            {
                if (amostra && d < lim && PipasModelos.Preparar(ModeloAtual.Substring(4))) Materializar();
                return;
            }
            bool precisa = amostra && d < lim + FOLGA_MALHA;
            if (precisa) { semPrecisarDesde = -1f; return; }
            if (semPrecisarDesde < 0f) semPrecisarDesde = Time.time;
            if (agora || Time.time - semPrecisarDesde > SEGURA_MALHA) Desmaterializar();
        }

        /// <summary>Troca o corpo por um objeto vazio na mesma pose (a física e a linha seguem).</summary>
        void Desmaterializar()
        {
            if (vazia || kiteMesh == null) return;
            var pos = kiteMesh.position; var rot = kiteMesh.rotation; bool ativo = kiteMesh.gameObject.activeSelf; var esc = kiteMesh.localScale;
            Object.Destroy(kiteMesh.gameObject);
            if (EhModeloRef) PipasModelos.Devolver(ModeloAtual.Substring(4));
            kiteMesh = new GameObject("PipaVazia") { layer = Tri.CamadaPipa }.transform;
            kiteMesh.SetParent(raiz.transform, false);
            kiteMesh.localScale = esc;   // quem copia o corpo (CopiarVisualDe) lê a escala daqui
            kiteMesh.SetPositionAndRotation(pos, rot);
            kiteMesh.gameObject.SetActive(ativo);
            vazia = true; semPrecisarDesde = -1f;
        }

        /// <summary>Monta o corpo da pipa-modelo de novo, na pose e no estado do objeto vazio.</summary>
        void Materializar()
        {
            if (!vazia || !EhModeloRef) return;
            var pos = kiteMesh.position; var rot = kiteMesh.rotation; bool ativo = kiteMesh.gameObject.activeSelf;
            Object.Destroy(kiteMesh.gameObject);
            var modelo = ModeloAtual.Substring(4);
            kiteMesh = ConstruirMalha(Color.white, modeloRef: modelo).transform;
            PipasModelos.Usar(modelo);
            var fis = PipasModelos.Fisica(kiteMesh.gameObject);
            if (fis != null) { fis.vento = windField; fis.FatorComprimento = fatorCauda; }   // 11/12/2026 (item 3)
            kiteMesh.SetParent(raiz.transform, false);
            kiteMesh.SetPositionAndRotation(pos, rot);
            kiteMesh.gameObject.SetActive(ativo);
            vazia = false;
            AplicarAcabamentoPecas();
        }

        /// <summary>Linha de cima em que esta está engarranchada por baixo (nulo = solta).</summary>
        public Pipa EngateEm { get; private set; }
        /// <summary>Onde está o nó, na linha de cima (0 = mão de quem está em cima, 1 = pipa dela).</summary>
        public float engateFracao;
        /// <summary>Há quanto tempo (s) está engarranchada.</summary>
        public float engateT;
        /// <summary>O nó: o ponto da linha de cima em que esta linha está presa.</summary>
        public Vector3 NoDoEngate => EngateEm != null ? EngateEm.PontoNaLinha(engateFracao, out _) : anchor;

        /// <summary>
        /// Esta linha passou por baixo da de <paramref name="cima"/> e engarranchou em <paramref name="fracaoCima"/> da linha de cima:
        /// da mão até o nó ela fica presa e do nó até a pipa ela sai dele (a linha dobra ali e não atravessa a outra).
        /// </summary>
        /// <remarks>
        /// 03/11/2026 (Eduardo: "a linha está toda enrolada ... fica soltando linha"): engatar NUNCA dá linha (antes a dobra aumentava
        /// lineLength até passar do maxLine, e cada desengata/engata soltava mais). O que a dobra gasta a mais que a linha que existe vira
        /// <see cref="engateSobra"/> (no máximo <see cref="SOBRA_MAX_ENGATE"/>; mais que isso a linha só encosta, sem nó), recolhida
        /// devagar. Devolve se engatou.
        /// </remarks>
        /// <param name="forcar">11/11/2026 (tarefa 4): cruzamento que tem que terminar em corte — a dobra grande também prende (a sobra é
        /// recolhida devagar, a pipa é puxada para o nó); só não prende com a pipa a menos de 2 m do nó.</param>
        public bool Engatar(Pipa cima, float fracaoCima, bool forcar = false)
        {
            if (cima == null || cima == this || !Active || cima.EngateEm == this) return false;
            EngateEm = cima;
            engateFracao = Mathf.Clamp(fracaoCima, 0.03f, 0.97f);
            var no = NoDoEngate;
            float ateNo = Vector3.Distance(anchor, no), dobrada = ateNo + Vector3.Distance(no, position);
            float sobra = Mathf.Max(0f, dobrada - lineLength);
            if (dobrada - ateNo < 2f || (!forcar && sobra > SOBRA_MAX_ENGATE)) { EngateEm = null; return false; }   // a pipa já está no nó / dobra grande demais: só encosta
            engateT = 0f;
            engateSobra = sobra;
            return true;
        }

        /// <summary>Desengata (a de cima cortou, saiu do ar, a janela do engate acabou, o nó escorregou até a ponta, ou esta chegou no nó).</summary>
        public void SoltarEngate()
        {
            if (EngateEm != null)
            {
                SoltouDe = EngateEm; soltouT = 0f;
                // a dobra some: a linha que a sobra emprestava volta reta (sem passar do maxLine nem da distância até a pipa: sem puxão)
                if (engateSobra > 0f)
                    lineLength = Mathf.Max(lineLength, Mathf.Min(lineLength + engateSobra, Vector3.Distance(anchor, position), maxLine));
            }
            EngateEm = null;
            engateSobra = 0f;
        }

        /// <summary>03/11/2026: linha que a dobra no nó gastou além do <see cref="lineLength"/> no engate (m); recolhida a
        /// <see cref="SOBRA_RECOLHE"/> m/s (a pipa é puxada de leve para o nó, sem pulo).</summary>
        public float engateSobra { get; private set; }
        /// <summary>03/11/2026: dobra maior que isto (m) além da linha que existe não engata (só encosta e desgasta).</summary>
        public const float SOBRA_MAX_ENGATE = 1.5f;
        /// <summary>03/11/2026: quanto da sobra da dobra é recolhido por segundo (m/s).</summary>
        public const float SOBRA_RECOLHE = 1f;
        /// <summary>03/11/2026: de qual linha esta se soltou por último (o <see cref="CombateLinha"/> não reengata o mesmo par logo em seguida).</summary>
        public Pipa SoltouDe { get; private set; }
        /// <summary>03/11/2026: há quanto tempo (s) se soltou de <see cref="SoltouDe"/>.</summary>
        public float soltouT = 999f;
        /// <summary>03/11/2026: tamanho do caminho da linha engarranchada: mão → nó → pipa (m). Solta = a reta mão → pipa.</summary>
        public float CaminhoPeloNo()
        {
            if (EngateEm == null) return Vector3.Distance(anchor, position);
            var no = NoDoEngate;
            return Vector3.Distance(anchor, no) + Vector3.Distance(no, position);
        }

        // ------------------------------------------------------------ visuais
        static Material MaterialLinha(Color c) => MateriaisBase.Unlit(c, true);

        public static Material MaterialLit(Color c, float smooth = 0.45f, float emissao = 0f) => MateriaisBase.Lit(c, smooth, emissao);

        /// <summary>
        /// Corpo da pipa, usado também nas vitrines das lojas. 17/10/2026: é a pipa REALISTA aprovada pelo Eduardo
        /// (<see cref="PipaRealista"/>: varetas de bambu, papel de seda, linha da armação, cabresto, com LOD por distância).
        /// Mesmo padrão de antes: bico em +Y, frente em +Z (virada para quem empina), ponta de baixo em −0,45·escala; 1,3 m de altura.
        /// </summary>
        public static GameObject ConstruirMalha(Color sailColor, string modelo = null, ImperfeicoesPipa imp = null, Color? baixo = null, string simbolo = null,
                                                MaterialPipa material = MaterialPipa.Papel, bool vitrine = false, string modeloRef = null)
        {
            // 28/10/2026: uma das 49 pipas-modelo aprovadas (textura própria; cor/material da skin não se aplicam)
            var g = !string.IsNullOrEmpty(modeloRef) ? PipasModelos.Construir(modeloRef, vitrine)
                : PipaRealista.Construir(sailColor, baixo ?? sailColor, modelo: modelo, imp: imp, simbolo: simbolo, material: material, vitrine: vitrine);
            g.transform.localScale = Vector3.one * ESCALA;
            return g;
        }
    }

    /// <summary>Rabiola: corrente de pontos (Verlet) arrastada pelo vento, desenhada com a malha de FITAS (<see cref="RabiolaFitas"/>).
    /// 03/12/2026 (Eduardo: "exclui essa merda desses laços"): os laços antigos foram apagados do jogo.</summary>
    public class Rabiola
    {
        /// <summary>Máximo de pontos (rabiola longa); <see cref="n"/> = os que estão em uso.</summary>
        const int N = 31;
        const float SEG = 0.3f;
        /// <summary>22/11/2026 (T26): distância mínima (m) da linha da rabiola até a parede (o laço deitado tem ~1 cm de espessura).</summary>
        const float FOLGA_PAREDE = 0.04f;
        int n = 22;
        readonly Vector3[] points = new Vector3[N];
        readonly Vector3[] prev = new Vector3[N];
        readonly LineRenderer obj;
        readonly Vento wind;

        public Rabiola(Transform parent, Vento wind)
        {
            this.wind = wind;
            var go = new GameObject("Rabiola");
            go.transform.SetParent(parent, false);
            obj = go.AddComponent<LineRenderer>();
            obj.positionCount = n;
            obj.widthMultiplier = 0.014f;
            obj.material = Pipa.MaterialLit(new Color(0.33f, 0.33f, 0.33f));
            obj.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // 26/11/2026 (T05, Eduardo: "todas as rabiolas do jogo"): toda rabiola com física (NPCs, rivais, enroscadas, planador) é
            // desenhada com as FITAS; a corrente (vento, chão, parede, embolada) é a mesma. 03/12/2026: sem laços — sem o modelo
            // legível fica só a linha da corrente e o log avisa.
            fitas = RabiolaFitas.Criar(go.transform, corA, SEG * (N - 1));
            if (fitas != null) { fitas.Cores(corA, corB); AplicarVisualFitas(); }
            else Debug.LogError("[Rabiola] sem o modelo de fitas (Rabiola_Fitas sem Read/Write?): rabiola só com a linha");
        }

        float tempo;
        // ---- 01/12/2026 (bug 12): rabiola viva no vento (Vento.Tremor/Turbulencia)
        /// <summary>Passo máximo (s) da corrente: o tempo de um Update maior que isto vira mais passos (até 3).</summary>
        const float PASSO_R = 1f / 30f;
        /// <summary>Passo anterior (s; −1 = nenhum): a velocidade de cada ponto é o último deslocamento dividido por ele.</summary>
        float hAnterior = -1f;
        /// <summary>Fase própria do tremor: cada rabiola bate no seu tempo.</summary>
        readonly float faseTremor = Vento.FaseNovaCauda();
        /// <summary>Vento (com a turbulência miúda) em cada ponto: amostrado a cada 4 pontos e interpolado no meio.</summary>
        readonly Vector3[] ventoR = new Vector3[N];

        /// <summary>01/12/2026 (bug 12): o vento muda devagar ao longo da rabiola — uma amostra (com o vento miúdo) a cada 4 pontos e
        /// na ponta; o meio, interpolado (antes uma Amostra por ponto e sem turbulência: a rabiola inteira no mesmo vento).</summary>
        void AmostrarVento()
        {
            int ultimo = 1;
            for (int i = 1; i < n; i += 4) { ventoR[i] = AmostraR(points[i]); ultimo = i; }
            if (ultimo != n - 1) ventoR[n - 1] = AmostraR(points[n - 1]);
            for (int i = 2; i < n - 1; i++)
            {
                if ((i - 1) % 4 == 0) continue;
                int a = 1 + (i - 1) / 4 * 4, b = Mathf.Min(a + 4, n - 1);
                ventoR[i] = Vector3.Lerp(ventoR[a], ventoR[b], (i - a) / (float)(b - a));
            }
        }
        Vector3 AmostraR(Vector3 p) { var w = wind.Amostra(p); return w + wind.Turbulencia(p, w); }

        // chão sob a ponta da rabiola (um raio a cada 0,2 s): ela deita no chão em vez de atravessar
        float chaoY = float.NegativeInfinity, chaoT;
        // 23/11/2026 (T26): rabiola sólida (ParedeCauda.Solida): último lugar livre e normal em que cada ponto encosta
        readonly Vector3[] okR = new Vector3[N], cnR = new Vector3[N];
        /// <summary>23/11/2026 (T26): a pipa está pousada no chão: a rabiola não sobe com o vento (só cai e deita).</summary>
        public bool pousada;

        /// <summary>17/10/2026 (missão 2.2): rabiola curta/média/longa = 14/22/30 laços (pontos = laços + 1).</summary>
        public void Comprimento(int lacos)
        {
            removida = false;
            int novo = Mathf.Clamp(lacos + 1, 4, N);
            if (novo == n) return;
            for (int i = n; i < novo; i++) { points[i] = points[n - 1] + Vector3.down * ((i - n + 1) * SEG); prev[i] = points[i]; }
            n = novo;
            obj.positionCount = n;
        }

        public void Cores(Color a, Color b)
        {
            corA = a; corB = b;
            fitas?.Cores(a, b);
        }
        Color corA = new Color(0.9f, 0.22f, 0.27f), corB = new Color(0.96f, 0.95f, 0.92f);

        // ------------------------------------------------ 26/11/2026 (T04): rabiola de FITAS (malha do Blender, só a pipa do jogador)
        RabiolaFitas fitas;
        /// <summary>A rabiola está sendo desenhada com a malha de fitas.</summary>
        public bool ComFitas => fitas != null;

        /// <summary>
        /// Desenha a rabiola com a malha de fitas <paramref name="malha"/> ao longo da corrente (nula = as fitas padrão). A física da
        /// corrente (vento, atraso, chão/parede) é a mesma; só o desenho muda (<see cref="RabiolaFitas"/>).
        /// </summary>
        public void UsarFitas(Mesh malha, Material material, AjustesPipaJogador aj)
        {
            if (fitas != null && fitas.Malha == malha && fitas.Material == material) return;
            if (malha == null) return;   // 03/12/2026: nunca volta a laço nenhum; fica com as fitas que já tem
            fitas?.Destruir();
            fitas = null;
            if (malha != null)
            {
                fitas = RabiolaFitas.Criar(obj.transform, malha, material, aj, SEG * (N - 1));
                if (fitas != null)
                {
                    fitas.Cores(corA, corB);
                    // malha inteira (a linha e as fitas juntas): a corrente fica do tamanho da malha (até 9 m)
                    if (fitas.Inteira) Comprimento(Mathf.Clamp(Mathf.CeilToInt(fitas.Comprimento / SEG), 3, N - 1));
                }
            }
            AplicarVisualFitas();
        }

        /// <summary>A linha da corrente some se a malha de fitas já traz a linha (inteira).</summary>
        void AplicarVisualFitas()
        {
            obj.enabled = fitas == null || !(fitas.Inteira || fitas.TemFio);   // 26/11 (T05): o pedaço do Blender já traz o fio
            fitas?.Visivel(visivel && !longe);
        }

        /// <summary>Trechos de 0,3 m em uso (a medida antiga em "laços": pontos − 1).</summary>
        bool removida;
        public int Lacos => removida ? 0 : n - 1;

        // ---- 07/12/2026 (reformulação do combate, item 12): rabiola cortada no ponto em que uma linha encosta
        /// <summary>Pontos da rabiola em uso (0 = a pipa, n−1 = a ponta); 0 se escondida ou longe (não calculada).</summary>
        public int Pontos(Vector3[] dst)
        {
            if (removida || !visivel || longe || dst == null) return 0;
            int m = Mathf.Min(n, dst.Length);
            System.Array.Copy(points, dst, m);
            return m;
        }
        /// <summary>
        /// Corta a rabiola no ponto <paramref name="idx"/> (1 = logo abaixo da pipa): ficam os pontos 0..idx (no mínimo 3), e o pedaço
        /// de idx até a ponta cai sozinho (<see cref="PedacoRabiola"/>, com as velocidades de agora). Devolve se cortou.
        /// </summary>
        public bool CortarEm(int idx)
        {
            if (removida || idx < 0) return false;
            // A corrente precisa de três pontos para simular. Um corte na
            // raiz solta a cauda inteira sem deixar dois laços invisíveis.
            if (idx < 2) idx = 0;
            if (idx >= n - 1) return false;
            PedacoRabiola.Criar(points, prev, idx, n, hAnterior > 0f ? hAnterior : PASSO_R, obj.sharedMaterial, obj.widthMultiplier, corA, corB, wind);
            if (idx == 0) { removida = true; Soltar(); SetVisible(false); return true; }
            n = idx + 1;
            obj.positionCount = n;
            if (presoIdx >= n) presoIdx = -1;
            return true;
        }

        /// <summary>30/10/2026: mesma forma, comprimento e cores de <paramref name="o"/> (a pipa enroscada continua de onde a rabiola estava).</summary>
        public void CopiarDe(Rabiola o)
        {
            Comprimento(o.Lacos);
            for (int i = 0; i < n; i++) { points[i] = o.points[i]; prev[i] = o.prev[i]; }
            obj.sharedMaterial = o.obj.sharedMaterial; obj.widthMultiplier = o.obj.widthMultiplier;
            corA = o.corA; corB = o.corB;
            if (o.fitas != null) { UsarFitas(o.fitas.Malha, o.fitas.Material, o.fitas.Ajustes); Comprimento(o.Lacos); for (int i = 0; i < n; i++) { points[i] = o.points[i]; prev[i] = o.prev[i]; } }   // 26/11 (T04): a enroscada fica com as mesmas fitas
            fitas?.Cores(corA, corB);   // 26/11 (T05): as fitas padrão (NPC) também ficam com as cores de quem foi enroscada
            removida = o.removida;
            if (removida) SetVisible(false);
        }

        public void Reset(Vector3 at)
        {
            for (int i = 0; i < n; i++) { points[i] = at + Vector3.down * (i * SEG); prev[i] = points[i]; }
        }

        public void SetVisible(bool v) { visivel = v && !removida; obj.gameObject.SetActive(visivel && !longe); fitas?.Visivel(visivel && !longe); }
        bool visivel = true, longe;

        /// <summary>17/10/2026 (desempenho, placa de 2 GB): além disto da câmera a rabiola (linha de 1,4 cm, laços de 30 cm) some e não é calculada.</summary>
        public static float DistanciaLonge => PipaVerse.Demo.MenuInicial.MaquinaFraca ? 110f : 160f;

        // 29/10/2026 (item 9): rabiola embolada na linha de outra pipa — o ponto presoIdx fica no nó, os seguintes enrolados na linha
        int presoIdx = -1;
        Vector3 presoP, presoEixo = Vector3.up;
        /// <summary>Prende o ponto <paramref name="idx"/> (trechos de 0,3 m a partir da pipa) no nó; os pontos depois dele enrolam na linha.</summary>
        public void Prender(int idx) => presoIdx = Mathf.Clamp(idx, 2, n - 1);
        /// <summary>A rabiola volta a ficar solta.</summary>
        public void Soltar() => presoIdx = -1;
        /// <summary>18/11/2026 (T2): desenha a rabiola deslocada (a pipa do jogador é mostrada entre dois passos fixos; a física não muda).</summary>
        public void Deslocar(Vector3 delta)
        {
            if (longe || !visivel) return;
            for (int i = 0; i < n; i++) obj.SetPosition(i, points[i] + delta);
            if (fitas != null) { fitas.Desenhar(points, n, delta, pousada ? null : wind, tempo); quadroDeslocar = Time.frameCount; }   // 26/11 (T04; T05: pousada = sem vento nas fitas)
        }
        /// <summary>26/11 (T04): último quadro em que a rabiola foi desenhada pelo Apresentar (a pipa do jogador): o passo fixo não redesenha as fitas.</summary>
        int quadroDeslocar = -10;
        /// <summary>Passo com a rabiola presa no nó <paramref name="no"/> da linha de direção <paramref name="eixo"/>.</summary>
        public void Update(float dt, Vector3 head, Vector3 no, Vector3 eixo)
        {
            presoP = no; presoEixo = eixo.sqrMagnitude > 1e-8f ? eixo.normalized : Vector3.up;
            Update(dt, head);
        }

        public void Update(float dt, Vector3 head)
        {
            if (removida) return;
            var cam = Camera.main;
            bool agoraLonge = cam != null && (cam.transform.position - head).sqrMagnitude > DistanciaLonge * DistanciaLonge;
            if (agoraLonge != longe)
            {
                longe = agoraLonge;
                if (!longe) Reset(head);   // volta pendurada embaixo da pipa e o vento a estica em 1 s
                obj.gameObject.SetActive(visivel && !longe);
                fitas?.Visivel(visivel && !longe);   // 26/11 (T04)
            }
            if (longe) return;
            // 01/12/2026 (bug 12): passos de até PASSO_R s (antes o que passava de 1/30 s se perdia: a rabiola de longe, calculada
            // 1 passo em 2/4, andava em câmera lenta), com a raiz indo do lugar anterior ao novo; velocidade pelo passo anterior
            // (Verlet com passo que muda de tamanho)
            dt = Mathf.Max(dt, 1e-4f);
            int passos = Mathf.Clamp(Mathf.CeilToInt(dt / PASSO_R - 1e-3f), 1, 3);
            float h = Mathf.Min(dt / passos, PASSO_R);
            var head0 = points[0];
            bool teleporte = (head - head0).sqrMagnitude > 25f;
            bool comVento = !pousada;   // 23/11/2026 (T26): pousada = sem vento
            if (comVento) AmostrarVento();
            float L = (n - 1) * SEG;
            int fim = presoIdx > 0 ? Mathf.Min(presoIdx, n - 1) : n - 1;
            for (int sp = 0; sp < passos; sp++)
            {
                var raiz = passos > 1 && !teleporte ? Vector3.Lerp(head0, head, (sp + 1f) / passos) : head;
                points[0] = raiz;
                prev[0] = raiz;
                float hv = hAnterior > 0f ? hAnterior : h, t = tempo + sp * h;
                for (int i = 1; i < n; i++)
                {
                    var p = points[i];
                    var vel = (p - prev[i]) / hv;
                    // vento com a turbulência miúda (AmostrarVento) e o tremor da rabiola: a onda que corre da pipa para a ponta
                    var w = comVento ? ventoR[i] : Vector3.zero;
                    var a = (w - vel) * 6f;
                    a.y -= 9.81f;
                    if (comVento) a += Vento.Tremor(w - vel, i * SEG, L, t, faseTremor);
                    prev[i] = p;
                    points[i] = p + vel * (h * 0.98f) + a * (h * h);
                }
                hAnterior = h;
                // 29/10/2026 (item 9): embolada — o ponto presoIdx fica no nó e os seguintes enrolados na linha (fora do cálculo)
                if (presoIdx > 0)
                {
                    points[fim] = presoP; prev[fim] = presoP;
                    for (int i = fim + 1; i < n; i++) { points[i] = Pipa.Enrolada(presoP, presoEixo, i - fim); prev[i] = points[i]; }
                }
                for (int iter = 0; iter < (presoIdx > 0 ? 8 : 3); iter++)
                {
                    for (int i = 1; i <= fim; i++)
                    {
                        var a = points[i - 1];
                        var b = points[i];
                        var dv = b - a;
                        float len = dv.magnitude;
                        if (len < 1e-6f) len = 1e-6f;
                        float k = (len - SEG) / len;
                        if (presoIdx > 0 && i == fim) points[i - 1] = a + dv * k;   // a ponta presa no nó não sai do lugar
                        else if (i == 1) points[i] = b - dv * k;
                        else { points[i - 1] = a + dv * k * 0.5f; points[i] = b - dv * k * 0.5f; }
                    }
                }
            }
            // 23/11/2026 (T26): chão, parede, teto e beiral em cada ponto e em cada trecho (era 1 chão pela ponta + 2 planos de parede)
            ParedeCauda.Solida(points, prev, okR, cnR, presoIdx > 0 ? fim + 1 : n, FOLGA_PAREDE, 0.3f);
            for (int i = 0; i < n; i++) obj.SetPosition(i, points[i]);
            tempo += dt;
            // 26/11/2026 (T04): com a malha de fitas os laços não existem: as fitas seguem a corrente (já fora do cenário pelo ParedeCauda)
            if (fitas != null && Time.frameCount - quadroDeslocar > 1) fitas.Desenhar(points, n, Vector3.zero, pousada ? null : wind, tempo);
        }
    }
}
