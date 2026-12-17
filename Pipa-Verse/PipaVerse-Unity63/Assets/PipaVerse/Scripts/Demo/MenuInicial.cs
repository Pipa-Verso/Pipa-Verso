using PipaVerse.UI;
using UnityEngine;
using UnityEngine.UI;

namespace PipaVerse.Demo
{
    /// <summary>
    /// Tela inicial no visual Pipaverso (07/10): a ilustração da Reelo City de fundo (Resources/TelaInicial/fundo),
    /// o logo em cima (TelaInicial/logo, balançando de leve como pipa) e um cartão de papel com os botões
    /// ("Continuar explorando" quando há progresso salvo, "Começar jogo"/"Começar de novo", "Configurações", "Sair").
    /// O mesmo menu é a pausa (Esc): sem a ilustração, o jogo escurecido atrás, "Voltar ao jogo", "Reiniciar demo",
    /// "Menu inicial" (05/11/2026: salva e volta ao menu leve, <see cref="aoMenuInicial"/>).
    /// 04/11/2026: o menu inicial do jogo roda na cena leve "Abertura" (<see cref="TelaAbertura"/>), sem a cidade; dentro da
    /// ReeloCity este mesmo componente é a pausa (e o menu antigo quando o Play do editor abre a cidade direto).
    /// 01/12/2026 (Eduardo, Modo História × Modo Online): com <see cref="aoOnline"/> ligado, o menu inicial abre com os dois modos
    /// ("Modo História", "Modo Online", Configurações, Sair). "Modo História" mostra no mesmo cartão os botões de hoje (Continuar
    /// explorando / Começar jogo, Começar de novo) mais "Voltar" para os modos. Na pausa do online não há "Reiniciar demo".
    /// </summary>
    public class MenuInicial : MonoBehaviour
    {
        RectTransform raiz, fundo, logo, cartao, config, rodape;
        Image escurecer;
        Button bPrincipal, bSegundo, bConfig, bMenuInicial, bSair;
        /// <summary>01/12/2026: os dois modos e o "Voltar" do Modo História para os modos.</summary>
        Button bHistoria, bOnline, bVoltarModos;
        /// <summary>01/12/2026: "Modo Online" no menu inicial (quem abriu o menu entra no online). null = menu sem os modos, como antes.</summary>
        public System.Action aoOnline;
        /// <summary>01/12/2026: o cartão do menu inicial está mostrando os dois modos (false = os botões do Modo História).</summary>
        bool escolhendoModo;
        Text tPrincipal, tSegundo, sobretitulo, frase;
        const string FRASE = "A rua chama. <color=#ed7e2e>Solta a pipa.</color>";
        public System.Action aoComecar, aoContinuar, aoReiniciar, aoVoltar;
        /// <summary>Pausa → "Menu inicial" (05/11/2026): quem abriu a pausa salva e volta ao menu. null = o botão não aparece.</summary>
        public System.Action aoMenuInicial;
        public System.Action<float> aoMudarSensibilidade;
        public System.Action<int> aoMudarQualidade;
        Text sensTexto, qualTexto;
        float sens = 1f;
        int qual = 2;
        bool pausa, temProgresso;

        public bool Aberto => raiz.gameObject.activeSelf;

        /// <summary>
        /// Últimos valores desta execução (04/11/2026): o menu leve e o da cidade são objetos diferentes, e o
        /// <see cref="QualidadeAuto.NivelInicial"/> é decidido uma vez só — sem isto a qualidade escolhida no menu leve voltava
        /// à inicial quando a cidade entrava. −1 = ainda não houve menu nesta execução.
        /// </summary>
        static int sessaoQual = -1, sessaoManual = -1;
        static float sessaoSens = -1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ZerarSessao() { sessaoQual = sessaoManual = -1; sessaoSens = -1f; }   // Play sem recarregar o domínio

        /// <summary>Imagem de Resources como sprite (null se faltar).</summary>
        static Sprite Carregar(string caminho)
        {
            var tex = Resources.Load<Texture2D>(caminho);
            // 06/11/2026 (agente JJ): FullRect — a Image da UI desenha o retângulo do sprite; o contorno "Tight" (TraceShape) só custava tempo
            return tex != null ? Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f, 0, FilaCarga.EntradaComoAntes ? SpriteMeshType.Tight : SpriteMeshType.FullRect) : null;
        }

        public void Configurar(Canvas canvas)
        {
            raiz = UIUtil.Vazio(canvas.transform, "menu");
            UIUtil.Esticar(raiz);

            // ------------------------------------------------ fundo: a ilustração cobre a tela toda (corta as sobras)
            fundo = UIUtil.Vazio(raiz, "fundo"); UIUtil.Esticar(fundo);
            var bg = UIUtil.Painel(fundo, "fundo_cor", new Color(0.57f, 0.85f, 1f)); UIUtil.Esticar(bg);
            var spFundo = Carregar("TelaInicial/fundo");
            if (spFundo != null)
            {
                var img = UIUtil.Imagem(fundo, "ilustracao", spFundo, Color.white);
                img.rectTransform.anchorMin = img.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                var fit = img.gameObject.AddComponent<AspectRatioFitter>();
                fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent; fit.aspectRatio = spFundo.rect.width / spFundo.rect.height;
            }
            // pausa: o jogo escurecido atrás; também segura os cliques
            escurecer = UIUtil.Painel(raiz, "escurecer", new Color(Pv.Tinta.r, Pv.Tinta.g, Pv.Tinta.b, 0.5f)).GetComponent<Image>();
            UIUtil.Esticar(escurecer.rectTransform); escurecer.raycastTarget = true;

            // ------------------------------------------------ logo
            var spLogo = Carregar("TelaInicial/logo");
            var li = UIUtil.Imagem(raiz, "logo", spLogo, Color.white);
            logo = li.rectTransform; li.preserveAspect = true;
            UIUtil.Ancorar(logo, new Vector2(0.5f, 1f), new Vector2(0, -6), new Vector2(465, 310));

            // ------------------------------------------------ cartão com os botões
            cartao = Pv.Cartao(raiz, "cartao", null, 26f);
            UIUtil.Ancorar(cartao, new Vector2(0.5f, 1f), new Vector2(0, -352), new Vector2(380, 300));
            var papel = cartao.Find("papel");
            sobretitulo = Pv.Sobretitulo(papel, "Bem-vindo a Reelo City");
            UIUtil.Ancorar(sobretitulo.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -12), new Vector2(330, 18));
            sobretitulo.alignment = TextAnchor.MiddleCenter;
            frase = Pv.Texto(papel, "frase", FRASE, 26, Pv.Tinta, TextAnchor.MiddleCenter, true);
            frase.resizeTextForBestFit = true; frase.resizeTextMinSize = 12; frase.resizeTextMaxSize = 26;   // 01/12/2026: o aviso do online cabe na linha
            UIUtil.Ancorar(frase.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -32), new Vector2(350, 34));
            // 08/12/2026 (pente fino de design): os avisos do online ("Não deu para entrar no online agora. Tente de novo pelo
            // launcher.", recusas do servidor) quebravam em 2–3 linhas na letra 26 e vazavam da caixa de 34 un. por cima do
            // sobretítulo e do 1º botão (o melhor-encaixe com Overflow não olha a altura): agora a letra desce até caber em 2 linhas
            Pv.Caber(frase, 12, 26);

            bPrincipal = Pv.Botao(papel, "principal", "", Pv.Laranja, () => { if (pausa || temProgresso) { if (pausa) aoVoltar?.Invoke(); else aoContinuar?.Invoke(); } else aoComecar?.Invoke(); }, 320, 54);
            tPrincipal = bPrincipal.GetComponentInChildren<Text>();
            bSegundo = Pv.Botao(papel, "segundo", "", Color.white, () => aoReiniciar?.Invoke(), 320, 46, 20);
            tSegundo = bSegundo.GetComponentInChildren<Text>();
            bConfig = Pv.Botao(papel, "config", "Configurações", Color.white, () => AbrirConfig(true), 320, 46, 20);
            bMenuInicial = Pv.Botao(papel, "menu_inicial", "Menu inicial", Color.white, () => aoMenuInicial?.Invoke(), 320, 46, 20);
            bSair = Pv.Botao(papel, "sair", "Sair", Color.white, Sair, 320, 46, 20);
            // 01/12/2026 (Modo História × Modo Online): mesmo botão do cartão — o principal em laranja, o outro em papel branco
            bHistoria = Pv.Botao(papel, "modo_historia", "Modo História", Pv.Laranja, () => { escolhendoModo = false; Arrumar(); }, 320, 54);
            bOnline = Pv.Botao(papel, "modo_online", "Modo Online", Color.white, () => aoOnline?.Invoke(), 320, 54);
            bVoltarModos = Pv.Botao(papel, "voltar_modos", "Voltar", Color.white, () => { escolhendoModo = true; Arrumar(); }, 320, 46, 20);

            // ------------------------------------------------ rodapé: os controles, numa pílula de papel
            rodape = Pv.Cartao(raiz, "rodape", null, 15f, 4f);
            UIUtil.Ancorar(rodape, new Vector2(0.5f, 0f), new Vector2(0, 14), new Vector2(760, 30));
            var rt = Pv.Texto(rodape.Find("papel"), "t", "WASD andar · Shift correr · Espaço pular · E interagir · F pipa · M mapa · " + Entrada.NomeTeclaInventario + " bag · V câmera · H controles · Esc menu", 12, Pv.Mudo, TextAnchor.MiddleCenter);
            UIUtil.Esticar(rt.rectTransform, 4);
            // 08/12/2026 (pente fino de design): com "Enter bag" a linha dos controles tem ~775 un. na letra 12 e a pílula só 752 de
            // texto: quebrava em 2 linhas numa pílula de 1 linha (o texto vazava por cima e por baixo). A pílula acompanha o texto.
            Pv.AcompanharTexto(rodape, rt, 12f, 0f, 0f, 1200f, 30f);

            // ------------------------------------------------ configurações (cartão por cima, com o fundo escurecido)
            config = UIUtil.Vazio(raiz, "configuracoes"); UIUtil.Esticar(config);
            var vel = UIUtil.Painel(config, "veu", new Color(Pv.Tinta.r, Pv.Tinta.g, Pv.Tinta.b, 0.35f)); UIUtil.Esticar(vel); vel.GetComponent<Image>().raycastTarget = true;
            var cc = Pv.Cartao(config, "cartao", null, 26f);
            UIUtil.Ancorar(cc, new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(470, 492));   // 08/12/2026: + linha Tela cheia (era 384); 472 → 492 (pente fino, abaixo)
            var cp = cc.Find("papel");
            var cs = Pv.Sobretitulo(cp, "Sistema"); UIUtil.Ancorar(cs.rectTransform, new Vector2(0, 1), new Vector2(26, -16), new Vector2(200, 18));
            var ct = Pv.Texto(cp, "titulo", "Configurações", 34, Pv.Tinta, TextAnchor.MiddleLeft, true); UIUtil.Ancorar(ct.rectTransform, new Vector2(0, 1), new Vector2(24, -34), new Vector2(400, 40));
            // 08/12/2026 (pente fino de design): os tracejados das duas primeiras linhas ficavam em -128 e -192, colados no pé dos
            // botões − / + (face até -129/-193, sombra até -134/-198) e desenhados POR CIMA deles; o 3º ficava no meio do vão. Agora os
            // três ficam no meio do vão (14 un. da face de cima, 14 do que vem embaixo), e Dia e noite / Tela descem para caber
            sensTexto = Linha(cp, -96, "Sensibilidade da câmera", () => { sens = Mathf.Max(0.3f, sens - 0.1f); Atualizar(); }, () => { sens = Mathf.Min(2.5f, sens + 0.1f); Atualizar(); });
            Pv.LinhaTracejada(cp, -142, 420);
            // 04/11/2026 (etapa 4): Automático, Baixa, Média, Alta — o − / + passa por essas quatro (o Automático é o padrão)
            qualTexto = Linha(cp, -160, "Qualidade gráfica", () => EscolherQualidade(-1), () => EscolherQualidade(+1));
            Pv.LinhaTracejada(cp, -206, 420);
            LinhaDiaNoite(cp, -215);
            Pv.LinhaTracejada(cp, -308, 420);
            LinhaTelaCheia(cp, -317);   // 08/12/2026 (Eduardo: "tá faltando a opção de deixar no modo tela cheia")
            var pronto = Pv.Botao(cp, "pronto", "Pronto", Pv.Laranja, () => AbrirConfig(false), 180, 48, 22);
            UIUtil.Ancorar((RectTransform)pronto.transform, new Vector2(0.5f, 0f), new Vector2(0, 24), new Vector2(180, 48));
            config.gameObject.SetActive(false);

            sens = PlayerPrefs.GetFloat("pipaverse.sens", 1f);
            // 04/11/2026 (etapa 4): o nível de abertura vem do QualidadeAuto (decidido antes da cidade carregar; recuperação
            // depois de fechar antes da hora). Antes: sem escolha manual o PC abria sempre na Alta e só descia depois de travar.
            qual = QualidadeAuto.NivelInicial();
            escolhaManual = QualidadeAuto.Manual;
            if (sessaoSens > 0f) sens = sessaoSens;
            if (sessaoQual >= 0) { qual = sessaoQual; escolhaManual = sessaoManual == 1; }
        }

        /// <summary>Placa fraca (até 2,5 GB de vídeo ou integrada): menos avatares Genies carregados ao mesmo tempo (12/10).</summary>
        public static bool MaquinaFraca => NivelDaMaquina() == 0;

        /// <summary>Nível inicial pela placa: até 2,5 GB de vídeo ou vídeo integrado = baixa; até 4,5 GB = média; acima = alta.</summary>
        public static int NivelDaMaquina()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return 0;   // 26/10/2026: na Web (navegador, até 2 GB de memória) é sempre o perfil leve
#endif
            if (Application.platform == RuntimePlatform.WebGLPlayer) return 0;
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-pc-fraco") >= 0) return 0;   // teste: simula placa fraca
            // 06/11/2026 (agente RR): a placa/RAM reais, ou as de -vram N / -ram N (teste do perfil mínimo nesta máquina)
            if (Mundo.OrcamentoVideo.Minimo) return 0;
            int vram = Mundo.OrcamentoVideo.VramMb;
            int ram = Mundo.OrcamentoVideo.RamMb;
            string nome = SystemInfo.graphicsDeviceName.ToLowerInvariant();
            bool integrada = nome.Contains("intel") || nome.Contains("uhd") || nome.Contains("iris") || nome.Contains("vega") || (nome.Contains("radeon") && nome.Contains("graphics"));
            if (vram <= 2600 || (ram > 0 && ram <= 4600) || integrada) return 0;
            if (vram <= 4600 || (ram > 0 && ram <= 8200)) return 1;
            return 2;
        }

        /// <summary>Linha de configuração: rótulo à esquerda, valor e botões − / + à direita. Devolve o texto do valor.</summary>
        Text Linha(Transform pai, float y, string rotulo, System.Action menos, System.Action mais)
        {
            var r = Pv.Texto(pai, "rot_" + rotulo, rotulo, 15, Pv.Tinta);
            UIUtil.Ancorar(r.rectTransform, new Vector2(0, 1), new Vector2(26, y), new Vector2(210, 30));
            var v = Pv.Texto(pai, "val_" + rotulo, "", 18, Pv.Tinta, TextAnchor.MiddleCenter, true);
            // 08/12/2026 (pente fino de design): -76 → -71: o valor ficava 5 un. à esquerda do meio entre o − e o + (vão de 0 un. para
            // o − e de 10 para o +); agora 5 e 5
            UIUtil.Ancorar(v.rectTransform, new Vector2(1, 1), new Vector2(-71, y), new Vector2(110, 30));
            var bm = Pv.Botao(pai, "menos", "-", Color.white, menos, 40, 36, 24);
            UIUtil.Ancorar((RectTransform)bm.transform, new Vector2(1, 1), new Vector2(-186, y + 3), new Vector2(40, 36));
            var bp = Pv.Botao(pai, "mais", "+", Pv.Amarelo, mais, 40, 36, 24);
            UIUtil.Ancorar((RectTransform)bp.transform, new Vector2(1, 1), new Vector2(-26, y + 3), new Vector2(40, 36));
            return v;
        }

        // ------------------------------------------------ dia e noite (29/10/2026, item 11: "hoje fica muito tempo escuro")
        readonly Image[] faceModo = new Image[3];

        /// <summary>Linha "Dia e noite": três botões (Automático, Dia, Noite); o escolhido fica amarelo. Mouse e toque (botões de UI).</summary>
        void LinhaDiaNoite(Transform pai, float y)
        {
            var r = Pv.Texto(pai, "rot_dianoite", "Dia e noite", 15, Pv.Tinta);
            UIUtil.Ancorar(r.rectTransform, new Vector2(0, 1), new Vector2(26, y), new Vector2(210, 30));
            string[] nomes = { "Automático", "Dia", "Noite" };
            for (int i = 0; i < 3; i++)
            {
                int modo = i;
                var b = Pv.Botao(pai, "modo_" + i, nomes[i], Color.white, () => EscolherModo(modo), 130, 44, 18);
                // 08/12/2026 (pente fino de design): passo 142 → 144 (vão 14, o mesmo da linha Tela): a fileira terminava em 440 e o
                // + das linhas de cima em 444; agora as três fileiras fecham na mesma borda (margem 26 dos dois lados)
                UIUtil.Ancorar((RectTransform)b.transform, new Vector2(0, 1), new Vector2(26 + i * 144, y - 36), new Vector2(130, 44));
                faceModo[i] = (Image)b.targetGraphic;
            }
            MarcarModo();
        }

        void EscolherModo(int m)
        {
            CicloDiaNoite.DefinirModo((CicloDiaNoite.ModoDiaNoite)m);
            if (!EstadoDemo.SemGravar && !EstadoDemo.SemGravarTeste) { PlayerPrefs.SetInt(CicloDiaNoite.CHAVE_MODO, m); PlayerPrefs.Save(); }   // teste não muda a escolha dele
            MarcarModo();
        }

        void MarcarModo()
        {
            int atual = (int)CicloDiaNoite.Modo;
            for (int i = 0; i < 3; i++) if (faceModo[i] != null) faceModo[i].color = i == atual ? Pv.Amarelo : Color.white;
        }

        void AbrirConfig(bool v)
        {
            config.gameObject.SetActive(v);
            if (v) { config.SetAsLastSibling(); MarcarModo(); MarcarTela(TelaCheiaAgora); }
            else if (soConfig) { soConfig = false; cartao.gameObject.SetActive(true); raiz.gameObject.SetActive(false); }
        }

        bool soConfig;

        /// <summary>
        /// 12/12/2026 (T3, lobby online): só o cartão de Configurações (sensibilidade, qualidade, dia e noite, tela cheia) por cima do
        /// lobby, sem o fundo, o logo e o cartão dos botões; "Pronto" fecha e devolve o lobby.
        /// </summary>
        public void SoConfiguracoes()
        {
            soConfig = true;
            raiz.gameObject.SetActive(true);
            raiz.SetAsLastSibling();
            fundo.gameObject.SetActive(false);
            escurecer.gameObject.SetActive(false);
            logo.gameObject.SetActive(false);
            rodape.gameObject.SetActive(false);
            cartao.gameObject.SetActive(false);
            AbrirConfig(true);
        }

        // ------------------------------------------------ tela cheia (08/12/2026, Eduardo: "tá faltando a opção de deixar no modo tela cheia")
        /// <summary>Escolha guardada: 1 = tela cheia, 0 = janela (a própria Unity também lembra o modo entre as sessões).</summary>
        public const string CHAVE_TELA = "pipaverse.telacheia";
        readonly Image[] faceTela = new Image[2];
        /// <summary>A janela está em tela cheia agora (qualquer modo que não seja janela).</summary>
        public static bool TelaCheiaAgora => Screen.fullScreenMode != FullScreenMode.Windowed;

        /// <summary>Linha "Tela cheia": dois botões (Tela cheia, Janela); o escolhido fica amarelo. Mouse e toque.</summary>
        void LinhaTelaCheia(Transform pai, float y)
        {
            var r = Pv.Texto(pai, "rot_telacheia", "Tela", 15, Pv.Tinta);
            UIUtil.Ancorar(r.rectTransform, new Vector2(0, 1), new Vector2(26, y), new Vector2(210, 30));
            string[] nomes = { "Tela cheia", "Janela" };
            for (int i = 0; i < 2; i++)
            {
                bool cheia = i == 0;
                var b = Pv.Botao(pai, "tela_" + i, nomes[i], Color.white, () => EscolherTela(cheia), 202, 44, 18);
                UIUtil.Ancorar((RectTransform)b.transform, new Vector2(0, 1), new Vector2(26 + i * 216, y - 36), new Vector2(202, 44));   // 08/12/2026 (pente fino): 214 → 216, fecha em 444 como as outras linhas
                faceTela[i] = (Image)b.targetGraphic;
            }
            MarcarTela(TelaCheiaAgora);
        }

        /// <summary>Tela cheia na resolução do monitor (janela sem bordas, como o jogo abre) ou janela com 80 % do monitor.</summary>
        public static void AplicarTela(bool cheia)
        {
            // resolução do monitor (Display.main; se vier estranha, a resolução atual da tela)
            int w = Display.main.systemWidth, h = Display.main.systemHeight;
            if (w < 640 || h < 480) { w = Screen.currentResolution.width; h = Screen.currentResolution.height; }
            if (cheia) Screen.SetResolution(w, h, FullScreenMode.FullScreenWindow);
            else Screen.SetResolution(Mathf.RoundToInt(w * 0.8f), Mathf.RoundToInt(h * 0.8f), FullScreenMode.Windowed);
            Debug.Log($"[Tela] {(cheia ? "tela cheia" : "janela")} pedida ({w}x{h})");
        }

        /// <summary>Ao abrir o .exe: vale a escolha guardada (sem escolha, fica como o jogo abre: tela cheia).</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void TelaGuardada()
        {
#if !UNITY_EDITOR
            int v = PlayerPrefs.GetInt(CHAVE_TELA, -1);
            if (v >= 0 && (v == 1) != TelaCheiaAgora) AplicarTela(v == 1);
#endif
        }

        void EscolherTela(bool cheia)
        {
            AplicarTela(cheia);
            if (!EstadoDemo.SemGravar && !EstadoDemo.SemGravarTeste) { PlayerPrefs.SetInt(CHAVE_TELA, cheia ? 1 : 0); PlayerPrefs.Save(); }   // teste não muda a escolha dele
            MarcarTela(cheia);
        }

        /// <summary>Botão escolhido em amarelo (a troca de modo só vale no quadro seguinte, então quem chama diz qual).</summary>
        void MarcarTela(bool cheia)
        {
            if (faceTela[0] != null) faceTela[0].color = cheia ? Pv.Amarelo : Color.white;
            if (faceTela[1] != null) faceTela[1].color = cheia ? Color.white : Pv.Amarelo;
        }

        void Sair()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        /// <summary>O jogador escolheu a qualidade no menu (o ajuste automático não mexe mais).</summary>
        public bool escolhaManual;
        public int Qualidade => qual;

        /// <summary>Ajuste automático: desce um nível (sem marcar como escolha do jogador).</summary>
        public void BaixarQualidade()
        {
            if (qual == 0) return;
            qual--;
            Atualizar();
        }

        /// <summary>Ajuste automático: sobe um nível (folga estável).</summary>
        public void SubirQualidade()
        {
            if (qual == 2) return;
            qual++;
            Atualizar();
        }

        /// <summary>− / + nas configurações: Automático (0), Baixa (1), Média (2), Alta (3).</summary>
        void EscolherQualidade(int passo)
        {
            int sel = escolhaManual ? qual + 1 : 0;
            sel = Mathf.Clamp(sel + passo, 0, 3);
            escolhaManual = sel > 0;
            if (escolhaManual) qual = sel - 1;
            QualidadeAuto.MarcarAutoExplicito(!escolhaManual);   // 12/11/2026 (t36): "Automático" escolhido por ele = pode mexer na resolução, com aviso
            if (!EstadoDemo.SemGravar && !QualidadeAuto.SoTeste) PlayerPrefs.SetInt(QualidadeAuto.CHAVE_MANUAL, escolhaManual ? 1 : 0);
            Atualizar();
        }

        /// <summary>Aplica as configurações salvas (chamar depois de ligar os eventos).</summary>
        public void AplicarSalvas() => Atualizar();

        void Atualizar()
        {
            sensTexto.text = $"{sens:0.0}×";
            string[] nomes = { "Baixa", "Média", "Alta" };
            qualTexto.text = escolhaManual ? nomes[qual] : "Auto · " + nomes[qual];
            qualTexto.fontSize = escolhaManual ? 18 : 15;
            sessaoSens = sens; sessaoQual = qual; sessaoManual = escolhaManual ? 1 : 0;
            if (!EstadoDemo.SemGravar && !QualidadeAuto.SoTeste)   // 20/10/2026: a medição automática (-medir) não muda as preferências do jogador
            {
                PlayerPrefs.SetFloat("pipaverse.sens", sens);
                PlayerPrefs.SetInt("pipaverse.qual", qual);
            }
            aoMudarSensibilidade?.Invoke(sens);
            // 12/11/2026 (t36): a nitidez (escala do render/antisserrilhado) segue o nível só na escolha dele; no Automático é a da máquina
            Mundo.PerfilGrafico.DefinirNitidez(QualidadeAuto.Nitidez(qual, escolhaManual));
            aoMudarQualidade?.Invoke(qual);
        }

        /// <summary>Menu inicial (pausa = false) ou de pausa.</summary>
        /// <summary>
        /// 01/12/2026 (Modo Online): aviso no lugar da frase do cartão ("Abra o Pipa Verso pelo launcher", "Entrando na sua conta...",
        /// recusa do servidor). <paramref name="segundos"/> &lt;= 0 = fica até o próximo aviso.
        /// </summary>
        public void Aviso(string texto, float segundos = 7f)
        {
            if (frase == null) return;
            CancelInvoke(nameof(TirarAviso));
            frase.text = "<color=#c0392b>" + texto + "</color>";
            if (segundos > 0f) Invoke(nameof(TirarAviso), segundos);
        }

        void TirarAviso() { if (frase != null) frase.text = pausa ? "Respira. <color=#ed7e2e>O vento espera.</color>" : FRASE; }

        public void Mostrar(bool v, bool pausa = false, bool temProgresso = false)
        {
            this.pausa = pausa;
            this.temProgresso = temProgresso;
            raiz.gameObject.SetActive(v);
            if (!v) return;
            raiz.SetAsLastSibling();
            escolhendoModo = !pausa && aoOnline != null;   // 01/12/2026: o menu inicial abre nos dois modos
            Arrumar();
        }

        /// <summary>Monta o cartão para o que está na tela: pausa, os dois modos ou os botões do Modo História (antes, o fim do Mostrar).</summary>
        void Arrumar()
        {
            bool modos = !pausa && escolhendoModo;
            config.gameObject.SetActive(false);
            fundo.gameObject.SetActive(!pausa);
            escurecer.gameObject.SetActive(pausa);
            logo.gameObject.SetActive(!pausa);
            rodape.gameObject.SetActive(!Entrada.ModoToque);
            sobretitulo.text = Espacado(pausa ? "Jogo pausado" : modos ? "Escolha como jogar" : temProgresso ? "Bem-vindo de volta" : "Bem-vindo a Reelo City");
            frase.text = pausa ? "Respira. <color=#ed7e2e>O vento espera.</color>" : FRASE;
            tPrincipal.text = pausa ? "Voltar ao jogo" : temProgresso ? "Continuar explorando" : "Começar jogo";
            // 01/12/2026: na pausa do online não há "Reiniciar demo" (ele apaga o save e começa o Prólogo, que é da história)
            bool segundo = !modos && (pausa ? !ModoJogo.Online : temProgresso);
            bPrincipal.gameObject.SetActive(!modos);
            bSegundo.gameObject.SetActive(segundo);
            bHistoria.gameObject.SetActive(modos);
            bOnline.gameObject.SetActive(modos);
            bVoltarModos.gameObject.SetActive(!pausa && !modos && aoOnline != null);
            tSegundo.text = pausa ? "Reiniciar demo" : "Começar de novo";
            bMenuInicial.gameObject.SetActive(pausa && aoMenuInicial != null);   // só na pausa (no menu inicial já se está nele)
            // empilha os botões visíveis e ajusta o cartão
            float y = -78f;
            foreach (var b in new[] { bHistoria, bOnline, bPrincipal, bSegundo, bVoltarModos, bConfig, bMenuInicial, bSair })
            {
                if (!b.gameObject.activeSelf) continue;
                var r = (RectTransform)b.transform; float h = r.sizeDelta.y;
                UIUtil.Ancorar(r, new Vector2(0.5f, 1f), new Vector2(0, y), r.sizeDelta);
                y -= h + 14f;
            }
            float alto = -y + 8f;
            cartao.sizeDelta = new Vector2(380, alto);
            // pausa: cartão no meio da tela; inicial: logo em cima e o cartão logo abaixo
            if (pausa) UIUtil.Ancorar(cartao, new Vector2(0.5f, 0.5f), new Vector2(0, 10), cartao.sizeDelta);
            else PosicionarCartaoInicial();
        }

        /// <summary>Altura da tela (unidades do canvas) com que o cartão do menu inicial foi posicionado; -1 = ainda não.</summary>
        float alturaArrumada = -1f;

        /// <summary>
        /// Menu inicial: o cartão logo abaixo do logo, terminando acima da pílula dos controles (antes, o fim do Arrumar).
        /// 08/12/2026 (pente fino de design): (1) o logo novo é desenhado até a borda de baixo da imagem (o "VERSO"); com 5 botões
        /// (Modo História com save: Continuar, Começar de novo, Voltar, Configurações, Sair) o cartão subia até 270 em 16:9 e cobria
        /// a metade de baixo do "VERSO". Agora o logo encolhe só o necessário para terminar acima do cartão (contando o balanço de
        /// 4 un.); com o cartão no lugar de sempre (318) ele fica do tamanho de sempre. (2) No quadro em que o menu abre, o canvas
        /// pode ainda não ter a escala final (o CanvasScaler e a EscalaResponsiva aplicam no Update deles), então a conta é refeita
        /// no Update quando a altura da tela muda — antes o cartão podia ficar na posição calculada com a altura do 1º quadro.
        /// </summary>
        void PosicionarCartaoInicial()
        {
            // 01/12/2026: com 5 botões (Modo História + "Voltar") o cartão passava por cima da pílula dos controles no rodapé.
            // Sobe o cartão só o necessário para terminar acima do rodapé, sem passar por cima do desenho do logo.
            float alto = cartao.sizeDelta.y;
            float telaAlta = ((RectTransform)cartao.parent).rect.height;
            float topo = 318f;
            if (telaAlta > 0f) topo = Mathf.Clamp(telaAlta - 56f - alto, 236f, 318f);
            UIUtil.Ancorar(cartao, new Vector2(0.5f, 1f), new Vector2(0, -topo), cartao.sizeDelta);
            float escala = topo >= 318f ? 1f : Mathf.Clamp((topo - 8f - 4f - 6f) / 310f, 0.6f, 1f);   // 8 de folga, 4 do balanço, 6 do topo
            logo.sizeDelta = new Vector2(465f, 310f) * escala;
            alturaArrumada = telaAlta;
        }

        static string Espacado(string s) { var sb = new System.Text.StringBuilder(); foreach (var c in s.ToUpperInvariant()) { sb.Append(c); if (c != ' ') sb.Append(' '); } return sb.ToString(); }

        void Update()
        {
            if (!soConfig && raiz != null && raiz.gameObject.activeSelf && rodape.gameObject.activeSelf == Entrada.ModoToque)
                rodape.gameObject.SetActive(!Entrada.ModoToque);
            // o logo balança de leve, como pipa no vento
            if (logo != null && logo.gameObject.activeInHierarchy)
            {
                float t = Time.unscaledTime;
                logo.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 0.9f) * 1.6f);
                logo.anchoredPosition = new Vector2(0, -6 + Mathf.Sin(t * 1.3f) * 4f);
            }
            // 08/12/2026 (pente fino de design): a escala do canvas chegou (ou a janela mudou de tamanho): refaz a posição do cartão
            if (!pausa && cartao != null && raiz.gameObject.activeSelf
                && Mathf.Abs(((RectTransform)cartao.parent).rect.height - alturaArrumada) > 0.5f)
                PosicionarCartaoInicial();
        }
    }
}
