using System.Collections;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using PipaVerse.Demo;
using PipaVerse.UI;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if GENIES_SDK
using Cysharp.Threading.Tasks;
#endif

namespace PipaVerse
{
    public enum TelaDemo { Menu, Criacao, Jogo, Pausa }

    /// <summary>
    /// Camada da demo sobre o jogo: menu → criação do personagem → missão
    /// introdutória (Missao) → exploração livre com lojas, barbearia,
    /// colecionáveis, inventário (bag) e moedas. O progresso fica salvo.
    /// </summary>
    public partial class Jogo
    {
        TelaDemo tela = TelaDemo.Menu;
        bool revisaoFotos;
        EstadoDemo estado;
        MenuInicial menu;
        CriacaoPersonagem criacao;
        /// <summary>Único rig do player: avatar Genies com seu próprio Animator.</summary>
        Avatares.AvatarJogador avatarJogador;
#if GENIES_SDK
        CriacaoGenies criacaoGenies;
#endif
        Dialogo dialogo;
        Inventario inventario;
        Missao missao;
        /// <summary>Campanha da Bíblia Mestra (capítulos em Resources/Historia/capitulos).</summary>
        Historia.MotorHistoria historia;
        Dictionary<string, Vector3> pontosHistoria;
        GameObject bagObj, boneObj, roupaCimaObj, roupaBaixoObj;
        CarretelNaMao carretelJogador;
        int moedasMostradas = -1, safiraMostrada = -1;
        Vector3 lojaPipas, lojaRoupas, barbearia;
        static bool irDiretoParaCriacao;
        /// <summary>01/12/2026: "Modo Online" no menu da cidade (Play direto na cidade no editor): a cidade recarrega e entra no online.</summary>
        static bool irDiretoParaOnline;

        AcessorioDef Acessorio(string id)
        {
            foreach (var a in acessorios) if (a != null && a.id == id) return a;
            return null;
        }

        /// <summary>Alguns moradores usam os bonés, chapéu e mochilas da pasta de objetos.</summary>
        void VestirMoradores()
        {
            // 26/09/2026: os NPCs ficam idênticos aos modelos que o Eduardo criou no Meshy,
            // sem boné nem mochila por cima (nenhum deles tem nos modelos)
            if (NpcsIdenticosAosModelos) return;
            var mapa = new Dictionary<string, string>
            {
                { "Vendedor da loja de pipas", "bone_snapback" },
                { "Pedestre apressado", "bone_ny" },

                { "Passeante da praça", "chapeu_bucket" },
                { "Adolescente do campinho", "mochila_converse" },
                { "Moça no mirante", "mochila_liderpapel" },
                { "Adolescente no topo da escadaria", "mochila_montblank" },
                { "Criança na amarelinha 2", "mochila_bat" },
            };
            foreach (var mo in moradores)
            {
                // com visual Genies o morador segue a imagem de referência: sem boné nem mochila do modelo antigo
                if (ComVisualGenies(mo.name)) continue;
                if (mapa.TryGetValue(mo.name, out var id)) Vestuario.Vestir(mo.transform, Acessorio(id));
                // o adolescente do campinho também usa boné (além da mochila)
                if (mo.name == "Adolescente do campinho") Vestuario.Vestir(mo.transform, Acessorio("bone_iranam"));
            }
        }

        const bool NpcsIdenticosAosModelos = true;

        static bool ComVisualGenies(string nome)
        {
#if GENIES_SDK
            return Avatares.NpcsGenies.TemVisual(nome);
#else
            return false;
#endif
        }

        void IniciarDemo()
        {
            VestirMoradores();
            // 04/11/2026: o menu inicial agora é a cena leve (TelaAbertura); a cidade só carrega depois da escolha do jogador
            var pedido = TelaAbertura.TomarPedido();
            // "Começar de novo" no menu leve: ele já apagou o save (num teste não apaga: o estado novo fica só na memória)
            // 01/12/2026 (Modo Online): o save do online, separado (o da história não é gravado); na história, como antes
            estado = ModoJogo.Online ? EstadoDemo.CarregarOnline() : pedido == TelaAbertura.Escolha.ComecarDeNovo ? EstadoDemo.Novo() : EstadoDemo.Carregar();
            // 01/12/2026 (Modo Online, carteira no servidor): saldo, itens, equipamento, visual e lojas são os da conta (conta_estado)
            if (ModoJogo.Online) Online.EntradaOnline.AplicarNoEstado(estado);
            // 06/11/2026 (PP): saindo do quarto do Prólogo, o estado de lá (nome, apelido, avatar) vem junto, sem depender do disco
            // 02/12/2026 (item 4): o mesmo entre o quarto do jogador e a cidade (porta do quarto → calçada; garagem → quarto)
            vindoDoQuarto = pedido == TelaAbertura.Escolha.SaiuDoQuarto;
            if ((pedido == TelaAbertura.Escolha.PrologoNaRua || vindoDoQuarto || ((pedido == TelaAbertura.Escolha.Continuar || pedido == TelaAbertura.Escolha.Online) && NoQuarto))
                && TomarEstadoDoQuarto() is EstadoDemo doQuarto) estado = doQuarto;
            RecriarResgatesPoste();   // 03/11/2026: pipa que ficou no poste continua com o "E resgatar a pipa" depois de carregar
            var nomes = new string[jogaveis.Length];
            for (int i = 0; i < jogaveis.Length; i++) nomes[i] = jogaveis[i].nome;
#if !GENIES_SDK
            // sem o Genies (celular/web), os modelos do jogador vêm da barbearia; no PC o jogador é só Genies
            Catalogo.AdicionarVisuais(nomes);
#endif
            Catalogo.AdicionarRoupasGenies(roupasGenies);

            var m = JObject.Parse(manifesto.text);
            var pontos = (JObject)m["pontos"];
            lojaPipas = Pos(pontos["lojaPipas"]);
            lojaRoupas = Pos(pontos["lojaRoupas"]);
            // barbearia: porta da casa ao lado da loja de pipas (mesma calçada das lojas)
            barbearia = lojaPipas + new Vector3(14.78f, 0f, 0f);   // porta de vidro da Barbearia da Quebrada (x 39,78), 08/10

            var canvas = hud.canvas;
            // menus e criação num canvas próprio, acima da HUD (a HUD some enquanto estão abertos)
            var mgo = new GameObject("Menus", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            mgo.transform.SetParent(transform, false);
            var menus = mgo.GetComponent<Canvas>();
            menus.renderMode = RenderMode.ScreenSpaceOverlay;
            menus.sortingOrder = 30;
            var sc = mgo.GetComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(1280, 720);
            sc.matchWidthOrHeight = 0.5f;
            mgo.AddComponent<UI.EscalaResponsiva>();
            dialogo = gameObject.AddComponent<Dialogo>();
            dialogo.Configurar(canvas, entrada);
            inventario = gameObject.AddComponent<Inventario>();
            inventario.Configurar(canvas, estado);
            inventario.aoMudarEquipamento = AoMudarEquipamentoComPrevia;
            inventario.vestirPeca = VestirPeca;     // 30/10/2026: roupas do catálogo do avatar na Reelo Wear
            inventario.pecaVestida = PecaVestida;
            inventario.jogadorMasculino = () => MontadoJogador == null || MontadoJogador.Masculino;   // 31/10/2026: aba Masculino/Feminino que abre primeiro
            ConfigurarEquipamento();
            inventario.aoSelecionar = AoSelecionarNaLoja;
            inventario.aoFechar = EncerrarCenaLoja;
            criacao = gameObject.AddComponent<CriacaoPersonagem>();
            criacao.Configurar(menus, nomes, jogador.transform);
            criacao.aoTrocarModelo = AplicarModelo;
            criacao.aoConfirmar = ConfirmarCriacao;
            avatarJogador = gameObject.AddComponent<Avatares.AvatarJogador>();
            avatarJogador.ConfigurarJogador(jogador);
            avatarJogador.AoCarregar += ok => { if (ok) PrenderNoVisual(); };
#if GENIES_SDK
            criacaoGenies = gameObject.AddComponent<CriacaoGenies>();
            criacaoGenies.Configurar(menus, avatarJogador, jogador.transform, roupasGenies);
            criacaoGenies.aoConfirmar = ConfirmarCriacaoGenies;
            criacaoGenies.aoFecharBarbearia = FecharBarbearia;
            criacaoGenies.aoSairBarbearia = CancelarBarbearia;
            // 20/10/2026 (T4): na criação, peça do catálogo escolhida numa vaga tira a roupa da loja dessa vaga (vestido: das duas)
            criacaoGenies.aoCatalogoNaVaga = (cima, baixo) =>
            {
                bool vestido = Catalogo.De(estado.roupaCima)?.parte == "inteira";
                if (cima || (baixo && vestido)) estado.roupaCima = "";
                if (baixo) estado.roupaBaixo = "";
                ColocarRoupasGenies();
            };
            // moradores com avatar Genies (o Digo continua com o modelo dele); 06/11/2026 (PP): no quarto do Prólogo não há moradores
            if (!NoQuarto) gameObject.AddComponent<Avatares.NpcsGenies>();
            // já existe avatar salvo: carrega enquanto o menu está aberto
            avatarJogador.Carregar(estado.avatarGenies).Forget();
#endif
            menu = gameObject.AddComponent<MenuInicial>();
            menu.Configurar(menus);
            telaCarregando = gameObject.AddComponent<TelaCarregando>();
            telaCarregando.Configurar(menus);
            // começar/continuar passam pela tela de carregamento: o jogo monta por baixo e ela some quando tudo está pronto
            // 15/10/2026 (Bíblia Mestra): jogo novo começa pelo Prólogo; a criação do personagem acontece dentro dele
            menu.aoComecar = ComecarJogoNovo;   // 16/10: Cutscene 1 (O Adulto) antes do carregamento
            menu.aoContinuar = () => ComCarregamento(ContinuarExplorando);
            menu.aoReiniciar = Reiniciar;
            menu.aoVoltar = () => { menu.Mostrar(false); tela = TelaDemo.Jogo; Time.timeScale = 1f; };
            menu.aoMenuInicial = VoltarAoMenuInicial;
            menu.aoOnline = IrOnlineNaCidade;   // 01/12/2026: "Modo Online" (só aparece quando este é o menu inicial: Play direto na cidade)
            menu.aoMudarSensibilidade = s => rig.sensibilidade = 0.0025f * s;
            menu.aoMudarQualidade = Qualidade;
            menu.AplicarSalvas();
            foreach (var arg in System.Environment.GetCommandLineArgs())
                if (arg == "-revisao") { StartCoroutine(RevisaoAutomatica()); break; }
                else if (arg == "-medir") { StartCoroutine(MedicaoAutomatica()); break; }

            // ------------------------------------------------ missão
            missao = gameObject.AddComponent<Missao>();
            missao.jogador = jogador;
            missao.digoP = npcDigo;
            missao.digo = npcDigo != null ? (npcDigo.GetComponent<PersonagemMovel>() ?? npcDigo.gameObject.AddComponent<PersonagemMovel>()) : null;
            missao.dialogo = dialogo;
            missao.hud = hud;
            missao.gps = gps;
            missao.pipaJogador = pipa;
            missao.vento = vento;
            missao.entrada = entrada;
            missao.estado = estado;
            missao.criancas = jogaveis;
            missao.carretel = () => CarreteisQuebrada.Criar(1, true);   // 18/11/2026 (T5): os empinadores com a latinha (o carretel antigo foi apagado)
            missao.vestir = (t, i) =>
            {
                // metade dos empinadores com boné ou mochila (variedade na praça)
                string[] ops = { "bone_ny", "mochila_converse", "bone_iranam", "mochila_kawaii", "chapeu_bucket", "mochila_montblank", "bone_snapback", "mochila_bat" };
                if (!NpcsIdenticosAosModelos && i % 2 == 0) Vestuario.Vestir(t, Acessorio(ops[(i / 2) % ops.Length]));
            };
            missao.modeloCachorro = cachorro;
            missao.spawn = spawn;
            missao.aoJogadorCortar = RecompensaCorte;   // +10 Reelo Coins por pipa cortada (JogoRecompensas)
            missao.aoJogadorAparar = AoApararPipa;      // 29/10/2026 (item 9): pipa aparada vai para a bag (JogoAparar)

            // ------------------------------------------------ campanha (Bíblia Mestra, 15/10/2026)
            historia = gameObject.AddComponent<Historia.MotorHistoria>();
            historia.hud = hud;
            historia.dialogo = dialogo;
            historia.gps = gps;
            historia.entrada = entrada;
            historia.estado = estado;
            historia.posJogador = () => jogador.Posicao;
            historia.resolverPonto = PontoHistoria;
            // 01/12/2026 (Eduardo, Modo Online): no online os capítulos não são lidos nem ligados (o MotorHistoria fica vazio: Continuar
            // não acha missão nenhuma); só os marcadores que não são da história (Dona Cida) e as diárias (LigarDiarias)
            // 11/12/2026 (Eduardo): missões do Digo removidas — a história também não lê os capítulos (todas as missões têm o Digo)
            if (!ModoJogo.SemCampanhaDigo)
            {
                historia.CarregarCapitulos();
                RegistrarEventosCapitulo1();
            }
            else LigarMarcadoresMissao();
            missao.aoTutorialDigo = OferecerTutorialDigo;   // 09/12/2026: fim do Prólogo = tutorial curto do Digo (JogoTutorialDigo.cs)

            // ------------------------------------------------ lojas, barbearia, colecionáveis (06/11/2026, PP: só na cidade)
            if (!NoQuarto) LojasEColecionaveis();

            // ------------------------------------------------ tela inicial
            CameraCenica();
            hud.Moedas(estado.reeloCoins, estado.reeloRubis);
            // 01/12/2026 (Modo Online): direto para a cidade sem a história (sem Prólogo, sem cutscene)
            if (ModoJogo.Online && (pedido == TelaAbertura.Escolha.Online || irDiretoParaOnline)) { irDiretoParaOnline = false; tela = TelaDemo.Menu; ComCarregamento(EntrarOnline); }
            // "Começar de novo" (Reiniciar) também é jogo novo: começa pelo Prólogo (15/10/2026; antes ia para a criação antiga e o tutorial)
            else if (irDiretoParaCriacao) { irDiretoParaCriacao = false; ComecarJogoNovo(); }
            // 06/11/2026 (PP): o Prólogo foi pedido na cidade (a cutscene, se havia, já passou lá): começa direto no quarto
            else if (irDiretoParaPrologo && NoQuarto) { irDiretoParaPrologo = false; tela = TelaDemo.Menu; ComCarregamento(IniciarPrologo); }
            // escolha feita no menu leve: segue direto, sem mostrar o menu de novo (a barra continua de onde o menu leve parou)
            else if (pedido == TelaAbertura.Escolha.Continuar) { tela = TelaDemo.Menu; menu.aoContinuar(); }
            else if (pedido == TelaAbertura.Escolha.Comecar || pedido == TelaAbertura.Escolha.ComecarDeNovo) { tela = TelaDemo.Menu; menu.aoComecar(); }
            // 06/11/2026 (PP): saiu pela porta do quarto do Prólogo: a cidade continua o Prólogo na calçada
            else if (pedido == TelaAbertura.Escolha.PrologoNaRua) { tela = TelaDemo.Menu; ComCarregamento(ContinuarPrologoNaRua); }
            // 02/12/2026 (item 4): saiu pela porta do quarto do jogador: o save continua na calçada da G131
            else if (vindoDoQuarto) { tela = TelaDemo.Menu; ComCarregamento(ModoJogo.Online ? EntrarOnline : ContinuarExplorando); }
            else { menu.Mostrar(true, false, !string.IsNullOrEmpty(estado.nome)); tela = TelaDemo.Menu; }
        }

        /// <summary>Portas das lojas e do Hall, colecionáveis da calçada (só na cidade).</summary>
        void LojasEColecionaveis()
        {
            // 11/11/2026 (Eduardo, item 12): Reelo Pipas, Reelo Wear e Barbearia da Quebrada com a porta sempre aberta — o jogador entra
            // andando (JogoInteriores.LojasAndando); o "E entrar" da fachada foi APAGADO. Dentro, o E é só o de comprar/sentar.
            // ConstruirBarbearia();   // 08/10: a fachada nova da Barbearia da Quebrada (Lojas_Reelo) substitui a placa e o poste antigos
            CriarPortasHall();   // 21/10/2026: Hall da Fama — E entrar / E sair, porta sólida (JogoHall)
            if (!estado.Tem("col_carretel"))
                Interativos.Colecionavel("linha_60", Chao(lojaPipas + new Vector3(-2.5f, 0f, 0.9f)), _ => ColetarEquip("col_carretel", "Garrafa PET nível 2 com linha de 60 m", e => Equip.CriarCarretelComLinha(e, 2, "colecionavel")));
            if (!estado.Tem("col_rabiola"))
                Interativos.Colecionavel("rabiola_colorida", Chao(lojaPipas + new Vector3(3.2f, 0f, 0.9f)), _ => ColetarEquip("col_rabiola", "Rabiola nível 2", e => Equip.CriarItem(e, "rabiola", 2, "colecionavel")));
        }

        Vector3 Chao(Vector3 p) => new Vector3(p.x, AlturaChao(p.x, p.z) + 0.05f, p.z);

        /// <summary>Ponto da campanha: nome em Resources/Historia/pontos.json ({"nome":[x,y,z]} ou [x,z]) ou [x,y,z]/[x,z] direto.</summary>
        Vector3? PontoHistoria(JToken t)
        {
            if (t is JArray a) return PontoDe(a);
            if (pontosHistoria == null)
            {
                pontosHistoria = new Dictionary<string, Vector3>();
                var ta = Resources.Load<TextAsset>("Historia/pontos");
                if (ta != null) foreach (var kv in JObject.Parse(ta.text)) if (kv.Value is JArray pa) pontosHistoria[kv.Key] = PontoDe(pa);
            }
            return t != null && pontosHistoria.TryGetValue((string)t, out var p) ? p : (Vector3?)null;
        }

        Vector3 PontoDe(JArray a)
        {
            float x = (float)a[0], z = (float)a[a.Count - 1];
            return new Vector3(x, a.Count >= 3 ? (float)a[1] : AlturaChao(x, z), z);
        }

        void CameraCenica()
        {
            var cam = rig.camera.transform;
            cam.position = spawn + new Vector3(-6f, 9f, 16f);
            cam.LookAt(spawn + new Vector3(8f, 3f, -40f));
        }

        /// <summary>
        /// Níveis de qualidade. Alta: sombras 4096 em 4 cascatas, MSAA 4× + SMAA.
        /// Média: sombras 2048 em 2 cascatas, SMAA, resolução cheia. Baixa (celular):
        /// sombras 1024, resolução 75% com FSR, FXAA.
        /// </summary>
        void Qualidade(int q)
        {
            // 04/11/2026 (etapa 4): escala do render, sombras e MSAA do nível no asset URP (o mesmo perfil aplicado antes da cidade carregar)
            Mundo.PerfilGrafico.AplicarUrp(q);
            Mundo.StreamingSetores.Nivel = q;   // raios do detalhe da cidade por nível (etapa 3)
            var cam = Camera.main;
            if (cam != null)
            {
                var d = cam.GetUniversalAdditionalCameraData();
                // 12/11/2026 (t36): o antisserrilhado segue a nitidez (escolha dele / máquina), não o nível do Automático — FXAA borra
                int nit = Mundo.PerfilGrafico.NivelNitidez >= 0 ? Mundo.PerfilGrafico.NivelNitidez : q;
#if (UNITY_WEBGL || PV_OTIMIZADO) && !UNITY_EDITOR
                d.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;   // 27/10/2026 (Web): SMAA em toda qualidade (FXAA borrava)
#else
                d.antialiasing = nit == 0 ? AntialiasingMode.FastApproximateAntialiasing : AntialiasingMode.SubpixelMorphologicalAntiAliasing;
#endif
                d.antialiasingQuality = nit == 2 ? AntialiasingQuality.High : AntialiasingQuality.Medium;
                d.renderPostProcessing = true;
            }
            // oclusão de ambiente (contato dos pés, cantos, debaixo dos carros): média e alta usam o
            // renderer 0 (com SSAO); a baixa usa o 1 (sem). A feature nunca é desligada no asset —
            // desligada, o build descartava os recursos dela.
            if (cam != null) cam.GetUniversalAdditionalCameraData().SetRenderer(q >= 1 ? 0 : 1);
#if (UNITY_WEBGL || PV_OTIMIZADO) && !UNITY_EDITOR
            GarantirVolume();   // 27/10/2026 (Web): tom ACES, contraste, saturação e vinheta em toda qualidade (bloom/SSAO seguem só na média/alta)
#else
            if (q >= 1) GarantirVolume();
#endif
            // 12/10 (desempenho): na baixa o bloom (brilho) fica desligado — é dos efeitos mais caros em placa integrada
            var volCena = FindAnyObjectByType<Volume>();
            if (volCena != null && volCena.profile != null && volCena.profile.TryGet(out Bloom bloomCena)) bloomCena.active = q >= 1;
            SombrasPequenas(q <= 1, q == 0 || Mundo.OrcamentoVideo.Minimo);   // 12/11 (o12d): + LOD >= 1 na Baixa/Mínimo
            fpsJanela = 0f; fpsQuadros = 0;
        }

        // 20/10/2026 (60 fps em placa de 2 GB): na média e na baixa, objetos pequenos da cidade (< 1,5 m: vasos, lixeiras, placas,
        // janelas, grades) não projetam sombra — cada sombra é redesenhada por cascata. Na alta volta exatamente como era.
        // 12/11/2026 (agente o12d; auditoria de sombras §5 ganho 2): antes só agia debaixo de ReeloCityBairros e uma vez só (se a
        // qualidade era aplicada antes de a cidade carregar, nada acontecia; o que chegava por streaming de setor nunca passava).
        // Agora varre TODAS as cenas carregadas na troca de nível e cada cena que entra depois (a ReeloCity e as cenas de setor do
        // streaming, pelo sceneLoaded) uma vez, em fatias de ~3 ms; nada roda por quadro. Na Baixa/Mínimo também os LOD >= 1
        // (o LOD0 continua projetando quando está perto). Gente, bichos e veículos (Animator/Rigidbody acima) ficam como estão.
        // Recebem sombra igual; ao subir para a Alta (pequenos) ou Média (LOD) volta exatamente como era.
        /// <summary>Diagonal (m) abaixo da qual o objeto não projeta sombra na Média/Baixa.</summary>
        public const float SOMBRA_PEQUENO_M = 1.5f;
        const float FATIA_SOMBRAS_S = 0.003f;
        readonly List<Renderer> semSombraPorMim = new List<Renderer>();   // pequenos
        readonly List<Renderer> semSombraLod = new List<Renderer>();      // LOD >= 1
        readonly Queue<Scene> cenasSombra = new Queue<Scene>();
        bool tirarPequenos, tirarLods, sombrasInscrito, varrendoSombras;
        /// <summary>Quantos renderizadores esta regra tirou da sombra (pequenos / LOD >= 1) e quantas cenas varreu (para medir).</summary>
        public int SombrasTiradasPequenos => semSombraPorMim.Count;
        public int SombrasTiradasLod => semSombraLod.Count;
        public int SombrasCenasVarridas { get; private set; }

        void SombrasPequenas(bool pequenos, bool lods)
        {
            if (!pequenos) DevolverSombras(semSombraPorMim);
            if (!lods) DevolverSombras(semSombraLod);
            bool novo = (pequenos && !tirarPequenos) || (lods && !tirarLods);
            tirarPequenos = pequenos; tirarLods = lods;
            if (!pequenos && !lods) return;
            if (!sombrasInscrito)
            {
                sombrasInscrito = true;
                SceneManager.sceneLoaded += CenaChegouSombras;   // a ReeloCity e as cenas de setor (Addressables: Perto_/Medio_/Longe_)
            }
            if (!novo) return;
            for (int i = 0; i < SceneManager.sceneCount; i++) PedirSombras(SceneManager.GetSceneAt(i));
        }

        void CenaChegouSombras(Scene s, LoadSceneMode modo)
        {
            if (this == null) { SceneManager.sceneLoaded -= CenaChegouSombras; return; }
            PedirSombras(s);
        }

        void PedirSombras(Scene s)
        {
            if (this == null || (!tirarPequenos && !tirarLods) || !s.IsValid() || !s.isLoaded) return;
            cenasSombra.Enqueue(s);
            if (!varrendoSombras && isActiveAndEnabled) StartCoroutine(VarrerSombras());
        }

        static void DevolverSombras(List<Renderer> l)
        {
            // T04 (26/11): só prédio/casa volta a projetar; o resto fica Off para sempre (Mundo.SombraConstrucao)
            foreach (var r in l) if (r != null && Mundo.SombraConstrucao.EhConstrucao(r)) r.shadowCastingMode = ShadowCastingMode.On;
            l.Clear();
        }

        /// <summary>Gente, bicho, veículo ou o jogador (Animator/Rigidbody acima): a sombra dele não é mexida.</summary>
        static bool SombraMovel(Component c) => c.GetComponentInParent<Animator>(true) != null || c.GetComponentInParent<Rigidbody>(true) != null;

        IEnumerator VarrerSombras()
        {
            varrendoSombras = true;
            var lod0 = new HashSet<Renderer>();
            var mrs = new List<MeshRenderer>(); var grupos = new List<LODGroup>(); var raizes = new List<GameObject>();
            float t0 = Time.realtimeSinceStartup;
            while (cenasSombra.Count > 0)
            {
                var s = cenasSombra.Dequeue();
                if (!s.IsValid() || !s.isLoaded) continue;
                semSombraPorMim.RemoveAll(r => r == null); semSombraLod.RemoveAll(r => r == null);   // setores que saíram
                raizes.Clear(); s.GetRootGameObjects(raizes);
                foreach (var raiz in raizes)
                {
                    if (raiz == null) continue;
                    if (tirarLods)
                    {
                        raiz.GetComponentsInChildren(true, grupos);
                        foreach (var g in grupos)
                        {
                            if (Time.realtimeSinceStartup - t0 > FATIA_SOMBRAS_S) { yield return null; t0 = Time.realtimeSinceStartup; }
                            if (g == null || !tirarLods) continue;
                            var lods = g.GetLODs(); if (lods.Length < 2) continue;
                            lod0.Clear(); foreach (var r in lods[0].renderers) if (r != null) lod0.Add(r);
                            bool movel = false, olhou = false;
                            for (int k = 1; k < lods.Length && !movel; k++)
                                foreach (var r in lods[k].renderers)
                                {
                                    if (!(r is MeshRenderer) || r.shadowCastingMode != ShadowCastingMode.On || lod0.Contains(r)) continue;
                                    if (!olhou) { olhou = true; movel = SombraMovel(g); }
                                    if (movel) break;
                                    r.shadowCastingMode = ShadowCastingMode.Off; semSombraLod.Add(r);
                                }
                        }
                    }
                    if (raiz == null) continue;
                    if (tirarPequenos)
                    {
                        raiz.GetComponentsInChildren(true, mrs);
                        for (int i = 0; i < mrs.Count; i++)
                        {
                            if ((i & 255) == 0 && Time.realtimeSinceStartup - t0 > FATIA_SOMBRAS_S) { yield return null; t0 = Time.realtimeSinceStartup; }
                            var r = mrs[i];
                            if (r == null || !tirarPequenos || r.shadowCastingMode != ShadowCastingMode.On || r.bounds.size.magnitude >= SOMBRA_PEQUENO_M) continue;
                            if (SombraMovel(r)) continue;
                            r.shadowCastingMode = ShadowCastingMode.Off; semSombraPorMim.Add(r);
                        }
                    }
                }
                SombrasCenasVarridas++;
            }
            mrs.Clear(); grupos.Clear(); raizes.Clear();
            varrendoSombras = false;
        }

        bool volumePronto;
        /// <summary>Tom, contraste e bloom leves. O volume da cena estava vazio.</summary>
        void GarantirVolume()
        {
            if (volumePronto) return;
            var vol = FindAnyObjectByType<Volume>();
            if (vol == null)
            {
                var go = new GameObject("VolumeRealce");
                vol = go.AddComponent<Volume>();
                vol.isGlobal = true;
                vol.priority = 12f;
            }
            var profile = vol.profile;
            if (profile == null) return;
            if (!profile.TryGet(out Tonemapping tom)) tom = profile.Add<Tonemapping>(true);
            tom.active = true;
            tom.mode.Override(TonemappingMode.ACES);
            if (!profile.TryGet(out ColorAdjustments cor)) cor = profile.Add<ColorAdjustments>(true);
            cor.active = true;
            cor.postExposure.Override(0.15f);
            cor.contrast.Override(12f);
            cor.saturation.Override(8f);
            cor.colorFilter.Override(new Color(1f, 0.985f, 0.96f));
            if (!profile.TryGet(out Bloom bloom)) bloom = profile.Add<Bloom>(true);
            bloom.active = true;
            // 03/11/2026 (vidros dos prédios estourando): só luz de verdade (sol, postes) acende o bloom; pontos isolados fortes cortados
            bloom.threshold.Override(1.2f);
            bloom.clamp.Override(8f);
            bloom.intensity.Override(0.25f);
            bloom.scatter.Override(0.6f);
            if (!profile.TryGet(out Vignette vig)) vig = profile.Add<Vignette>(true);
            vig.active = true;
            vig.intensity.Override(0.14f);
            vig.smoothness.Override(0.42f);
            volumePronto = true;
        }

        // ajuste automático (04/11/2026, etapa 4: Demo.QualidadeAuto): desce com quadro p95 alto e sustentado, sobe só com folga
        // estável e intervalo entre trocas; grava o nível seguro depois de 2 min estável. Antes: abaixo de 50 fps por 5 s descia e
        // nunca subia (e o nível rebaixado ficava gravado).
        float fpsJanela; int fpsQuadros; float fpsEspera = 6f, emJogo; bool seguroGravado;
        readonly QualidadeAuto.Controlador autoQual = new QualidadeAuto.Controlador();
        void AjusteAutomatico()
        {
            if (menu == null) return;
            Mundo.PerfilGrafico.Vigiar();   // 12/11/2026 (t36): toda troca da escala do render/tamanho da tela vai para o log
            if (Time.timeScale == 0f) return;
            float dt = Time.unscaledDeltaTime;
            emJogo += dt;
            if (emJogo > QualidadeAuto.CONFIRMAR_APOS) QualidadeAuto.Confirmar();   // abriu e rodou: a próxima abertura não recupera
            if (menu.escolhaManual) return;
            if (fpsEspera > 0f) { fpsEspera -= dt; autoQual.Zerar(); return; }   // deixa o carregamento/troca assentar
            int d = autoQual.Quadro(dt, menu.Qualidade, 2);
            float escAntes = Mundo.PerfilGrafico.EscalaAtual;
            if (d < 0) { Debug.Log("[Qualidade] Automático desce: " + autoQual.UltimoMotivo); menu.BaixarQualidade(); fpsEspera = 3f; seguroGravado = false; }
            else if (d > 0) { Debug.Log("[Qualidade] Automático sobe: " + autoQual.UltimoMotivo); menu.SubirQualidade(); fpsEspera = 3f; seguroGravado = false; }
            else if (!seguroGravado && autoQual.DesdeTroca > QualidadeAuto.ESTAVEL_GRAVAR) { QualidadeAuto.GravarSeguro(menu.Qualidade); seguroGravado = true; }
            if (d != 0) AvisarResolucao(escAntes);
        }

        /// <summary>
        /// 12/11/2026 (t36): depois de uma troca do Automático, registra o que ficou e — se a escala do render mudou (só no "Automático"
        /// escolhido por ele no menu) — avisa na tela. No Automático padrão a escala não muda: só sombras, distância e densidade.
        /// </summary>
        void AvisarResolucao(float antes)
        {
            float agora = Mundo.PerfilGrafico.EscalaAtual;
            string[] nomes = { "Baixa", "Média", "Alta" };
            bool mudou = Mathf.Abs(agora - antes) >= 0.001f;
            Debug.Log($"[Qualidade] agora {nomes[Mathf.Clamp(menu.Qualidade, 0, 2)]}: render interno {antes:F2} → {agora:F2}{(mudou ? "" : " (resolução mantida)")}");
            if (mudou && hud != null)
                hud.Toast($"Qualidade automática: resolução interna {Mathf.RoundToInt(antes * 100)}% → {Mathf.RoundToInt(agora * 100)}%. Para fixar, escolha a qualidade em Configurações.", "neutro", 5f);
        }

        void OnApplicationQuit() => QualidadeAuto.Confirmar();   // fechou normalmente

        // ================================================================ telas
        TelaCarregando telaCarregando;

        void ComCarregamento(System.Action depois) => StartCoroutine(Carregamento(depois));

        /// <summary>
        /// Barra de carregamento: avatar do jogador (35 %), moradores Genies da cidade (50 %, um a um) e a cena assentando
        /// (15 %, ao menos 1,2 s). Pronto (ou 90 s no máximo), monta o jogo por baixo e a tela some.
        /// </summary>
        IEnumerator Carregamento(System.Action depois)
        {
            menu.Mostrar(false);
            // 04/11/2026: vindo do menu leve, a barra já leu a cena (TelaAbertura); daqui ela anda de p0 a 100 %
            float p0 = TelaAbertura.TomarProgresso();
            telaCarregando.Mostrar(p0);
            // 04/11/2026: o limite conta só tempo de quadros (no máx. 0,25 s cada): vindo do menu leve, a carga começa junto com a
            // montagem da cidade e um quadro travado longo (no editor, minutos) estourava os 90 s antes do avatar ficar pronto
            float t = 0f;
            int volta = 0;
            while (true)
            {
                // 05/11/2026 (agente I): medição da ativação (linhas [Ativacao] no Player.log) — o 1º passo daqui ainda é o quadro
                // da ativação da cena (Jogo.Start); a volta seguinte já vem depois do Start de todos os objetos da cidade
                // 05/11/2026 (agente FF): a volta 0 roda dentro do Jogo.Start (outro ponto do quadro) — medir nela cortava o quadro da
                // ativação em dois; o quadro todo é medido pela TelaAbertura (mesmo ponto do quadro, a cada quadro)
                if (volta > 0) MedidorAtivacao.Quadro("tela de carregamento da cidade");
                t += Mathf.Min(Time.unscaledDeltaTime, 0.25f);
                bool avOk = true; float pAv = 1f, pNpc = 1f; int ok = 0, tot = 0;
#if GENIES_SDK
                avOk = avatarJogador == null || avatarJogador.Pronto || !avatarJogador.Carregando;
                pAv = avOk ? 1f : Mathf.Clamp01(t / 10f) * 0.8f;
                if (Avatares.NpcsGenies.Ativo && FindFirstObjectByType<Avatares.NpcsGenies>() != null)
                {
                    tot = Avatares.NpcsGenies.Total; ok = Avatares.NpcsGenies.Prontos;
                    pNpc = tot < 0 ? 0f : tot == 0 ? 1f : Mathf.Clamp01(ok / (float)tot);
                }
#endif
                // 05/11/2026 (agente I): o trânsito monta aos poucos (TrafegoCidade.Start em vários quadros), aqui por baixo da barra
                bool trOk = !TrafegoCidade.Montando;
                // 05/11/2026 (agente K): os cães da cidade nascem aos poucos (AnimaisCidade.Start em corrotina) e o grupo de motoristas
                // lê os catálogos do avatar em segundo plano (PoolMotoristas) — também por baixo da barra
                trOk &= !AnimaisCidade.Montando;
#if GENIES_SDK
                trOk &= !PoolMotoristas.Preparando;
#endif
                // 05/11/2026 (agente FF): o que saiu do quadro da ativação (FilaCarga: chão molhado, postes, corte por tamanho...) termina aqui
                bool filaOk = FilaCarga.Vazia;
                trOk &= filaOk;
                float pCena = Mathf.Clamp01(t / 1.2f) * (trOk ? 1f : 0.5f);
                // 04/11/2026: shaders da cidade compilados aqui, aos poucos (antes congelava 3–12 s ao chegar em cada bairro novo)
                // 06/11/2026 (PP): os shaders aquecidos são os da cidade — no quarto do Prólogo ficam para a carga da cidade
                bool shOk = NoQuarto || Mundo.AquecerShaders.Passo(); float pSh = NoQuarto ? 1f : Mundo.AquecerShaders.Progresso;
                string txt = !avOk ? "Preparando o seu avatar..." : pNpc < 1f ? (tot > 0 ? $"Chamando os moradores ({ok}/{tot})..." : "Chamando os moradores...") : !shOk ? "Aquecendo o visual da cidade..." : !trOk ? (AnimaisCidade.Montando ? "Soltando os cachorros na rua..." : !filaOk && !TrafegoCidade.Montando ? "Arrumando as ruas..." : "Colocando os carros na rua...") : "Ajustando o vento...";
                telaCarregando.Progresso(p0 + (1f - p0) * 0.88f * (0.3f * pAv + 0.4f * pNpc + 0.2f * pSh + 0.1f * pCena), txt);
                if ((avOk && pNpc >= 1f && pCena >= 1f && shOk && trOk) || t > 90f) break;
                if (volta == 0) MedidorAtivacao.Marcar("Jogo.Start até a tela de carregamento da cidade");
                else if (volta == 1) MedidorAtivacao.Marcar("resto do quadro da ativação (Start dos outros objetos, 1º Update e desenho)");
                volta++;
                yield return null;
            }
            MedidorAtivacao.Marcar("tela de carregamento: avatar, moradores, shaders e trânsito prontos");
            depois?.Invoke();
            float tDepois = Time.realtimeSinceStartup;   // 07/12/2026 (teleporte): o 'depois' pode levar o jogador para longe (ex.: calçada da G131)
            // 04/11/2026 (agente B): as ~120 crianças das pipas nascem numa corrotina, uma por quadro (Missao.MontarMundo, aberta
            // pelo IniciarLivre acima) — por baixo da tela de carregamento, e não nos primeiros segundos de jogo
            const float CRIANCAS = 120f;
            float tC = Time.realtimeSinceStartup;
            while (missao != null && missao.MontandoMundo && Time.realtimeSinceStartup - tC < 30f)
            {
                telaCarregando.Progresso(p0 + (1f - p0) * (0.88f + 0.12f * Mathf.Clamp01(missao.CriancasCriadas / CRIANCAS)), "Chamando a molecada das pipas...");
                yield return null;
                MedidorAtivacao.Quadro("crianças das pipas");
            }
#if GENIES_SDK
            // 07/12/2026 (teleporte): se o 'depois' levou o jogador para longe (Jogador.Teleportar, salto grande), os corpos dos NPCs em volta
            // do destino montam já; a tela de carregamento só sai com eles prontos (no máximo ESPERA_TELA_S depois do 'depois')
            while (!Avatares.NpcsGenies.DestinoPronto && Time.realtimeSinceStartup - tDepois < Avatares.NpcsGenies.ESPERA_TELA_S) yield return null;
#endif
            MedidorAtivacao.Quadro("crianças das pipas"); yield return null;
            MedidorAtivacao.Quadro("crianças das pipas"); yield return null;          // um quadro do jogo já montado por baixo
            MedidorAtivacao.Quadro("crianças das pipas");
            telaCarregando.Concluir(null);
            MedidorAtivacao.Fim();
        }

        void AbrirCriacao()
        {
            menu.Mostrar(false);
            tela = TelaDemo.Criacao;
            entrada.SoltarMouse();
            jogador.Teleportar(spawn);
            jogador.transform.rotation = Tri.Rot(0f);
#if GENIES_SDK
            {
                // motor com o primeiro modelo; o visual é o avatar Genies (carregado aqui se ainda não houver)
                AplicarModelo(Mathf.Clamp(estado.modelo, 0, Mathf.Max(0, jogaveis.Length - 1)));
                criacaoGenies.Mostrar(true, estado.nome);
                if (!avatarJogador.Pronto) avatarJogador.Carregar(estado.avatarGenies).Forget();
                return;
            }
#endif
#pragma warning disable CS0162
            criacao.Mostrar(true, Mathf.Clamp(estado.modelo, 0, Mathf.Max(0, jogaveis.Length - 1)));
#pragma warning restore CS0162
        }

#if GENIES_SDK
        void ConfirmarCriacaoGenies(string nome, string definicao)
        {
            int modelo = Mathf.Clamp(estado.modelo, 0, Mathf.Max(0, jogaveis.Length - 1));
            estado.Resetar();
            if (ModoJogo.Online) ModoJogo.PrepararEstadoOnline(estado);   // 01/12/2026: o online não tem Prólogo
            estado.nome = nome;
            estado.modelo = modelo;
            estado.avatarGenies = definicao ?? "";
            estado.roupaCima = criacaoGenies.RoupaCimaLocal;
            estado.roupaBaixo = criacaoGenies.RoupaBaixoLocal;
            foreach (var roupa in new[] { estado.roupaCima, estado.roupaBaixo })
                if (!string.IsNullOrEmpty(roupa) && !estado.Tem(roupa)) estado.itens.Add(roupa);
            estado.itens.Add("visual_" + modelo);
            estado.bag = "mochila_azul_laranja";
            estado.itens.Add(estado.bag);
            if (ModoJogo.Online) Online.EntradaOnline.AplicarNoEstado(estado);   // 01/12/2026: a conta do servidor manda (sem mochila até a missão)
            estado.Salvar();
            criacaoGenies.Mostrar(false);
            AplicarModelo(modelo);
            AplicarEquipamento();
            EntrarNoJogo();
            jogador.Teleportar(spawn);
            IniciarDepoisDaCriacao();   // 11/12/2026: sem o Prólogo, o tutorial do Digo vem aqui
        }

        void FecharBarbearia()
        {
            estado.avatarGenies = avatarJogador.Definicao();
            estado.Salvar();
            criacaoGenies.Mostrar(false);
            PrenderNoVisual();
            EncerrarCenaLoja();
            EntrarNoJogo();
        }

        void CancelarBarbearia() => CancelarBarbeariaAsync().Forget();

        async UniTask CancelarBarbeariaAsync()
        {
            criacaoGenies.Mostrar(false);
            if (!await avatarJogador.Carregar(estado.avatarGenies))
            {
                criacaoGenies.Mostrar(true, estado.nome, barbearia: true);
                hud.Toast("Não foi possível restaurar o avatar salvo. Tente novamente.", "ruim", 3f);
                return;
            }
            PrenderNoVisual();
            EncerrarCenaLoja();
            EntrarNoJogo();
        }
#endif

        void ConfirmarCriacao(int modelo, string nome)
        {
            estado.Resetar();
            if (ModoJogo.Online) ModoJogo.PrepararEstadoOnline(estado);   // 01/12/2026: o online não tem Prólogo
            estado.nome = nome;
            estado.modelo = modelo;
            estado.itens.Add("visual_" + modelo);
            // mochila inicial conforme o visual (modelos de menina começam com a coelhinho)
            bool menina = jogaveis.Length > modelo && jogaveis[modelo].prefab != null && jogaveis[modelo].prefab.name.Contains("menina");
            estado.bag = menina ? "mochila_kawaii" : "mochila_azul_laranja";
            estado.itens.Add(estado.bag);
            if (ModoJogo.Online) Online.EntradaOnline.AplicarNoEstado(estado);   // 01/12/2026: a conta do servidor manda (sem mochila até a missão)
            estado.Salvar();
            criacao.Mostrar(false);
            AplicarModelo(modelo);
            AplicarEquipamento();
            EntrarNoJogo();
            jogador.Teleportar(spawn);
            IniciarDepoisDaCriacao();   // 11/12/2026: sem o Prólogo, o tutorial do Digo vem aqui
        }

        /// <summary>02/12/2026 (item 4): esta cidade veio da porta do quarto do jogador (não volta para o quarto no Continuar).</summary>
        bool vindoDoQuarto;

        void ContinuarExplorando()
        {
            // 02/12/2026 (Eduardo, item 4: "todo save vai levar ele ao quarto dele"): Continuar no menu da cidade (Play direto na
            // cidade, MenuNaCidade) também abre o quarto; só não volta quem acabou de sair dele pela porta
            if (!NoQuarto && !vindoDoQuarto && estado.campanha.prologoConcluido && !PercursoTeste.Pedido && IrParaOQuarto()) return;
            menu.Mostrar(false);
            AplicarModelo(estado.modelo);
            AplicarEquipamento();
            EntrarNoJogo();
            // 15/10/2026: quem saiu no meio do Prólogo volta para o começo dele
            if (!estado.campanha.prologoConcluido) { IniciarPrologo(); return; }
            // 02/12/2026 (item 4): todo save começa no quarto do jogador (cena Quarto); a história segue quando ele sai pela porta
            if (NoQuarto) { ComecarNoQuarto(); return; }
            // saiu do quarto: na calçada da porta da G131 (antes: o ponto fixo "spawn" na rua, a 44 m do portão)
            vindoDoQuarto = false;
            ColocarNaCalcadaDeCasa(out _);
            Debug.Log("[Save] continuar: saiu do quarto, na calçada da G131");
            // missão da campanha em andamento: retoma do último passo salvo
            if (!string.IsNullOrEmpty(estado.campanha.missao)) { missao.SairDoConvite(); historia.Continuar(); }
            // fez o Prólogo e ainda não fez o tutorial do Digo (nem começou o Capítulo 1): o Digo espera de novo
            else if (!estado.introConcluida && !estado.campanha.capitulosConcluidos.Contains("cap01")) missao.PerguntarTutorialAposPrologo();
            // 19/10/2026: mundo livre; o próximo capítulo/missão está no marcador do mapa (JogoMarcadores)
            else missao.IniciarLivre();
        }

        /// <summary>
        /// 01/12/2026 (Eduardo, Modo Online): entra na cidade sem a história — sem Prólogo, sem cutscene, sem a pergunta do Digo e sem
        /// capítulo: o mundo livre com os empinadores do online (Missao) e as diárias da Dona Cida. Sem personagem ainda (nem no save
        /// do online nem no da história), abre a criação do personagem, que termina no mesmo mundo livre.
        /// </summary>
        void EntrarOnline()
        {
            menu.Mostrar(false);
            AplicarModelo(estado.modelo);
            AplicarEquipamento();
            bool semPersonagem = string.IsNullOrEmpty(estado.nome);
#if GENIES_SDK
            semPersonagem |= string.IsNullOrEmpty(estado.avatarGenies);
#endif
            // 02/12/2026 (item 4, "todo save vai levar ele ao quarto dele"): a criação de personagem nova é na cidade; o save do online
            // com personagem começa no quarto (como a história) e a cidade continua quando ele sai pela porta, na calçada da G131
            if (semPersonagem)
            {
                if (NoQuarto && TelaAbertura.Passar(TelaAbertura.CIDADE, TelaAbertura.Escolha.Online)) return;
                AbrirCriacao(); return;
            }
            if (NoQuarto) { ComecarNoQuarto(); return; }
            if (!vindoDoQuarto && !PercursoTeste.Pedido && IrParaOQuarto()) return;
            EntrarNoJogo();
            vindoDoQuarto = false;
            ColocarNaCalcadaDeCasa(out _);
            Debug.Log("[Save] online: saiu do quarto, na calçada da G131");
            missao.IniciarLivre();
            MostrarAvisosModeracao();   // 01/12/2026: aviso da moderação (Termos, seção 11), uma vez
        }

        /// <summary>01/12/2026: "Modo Online" no menu da cidade (Play direto na cidade): recarrega a cidade já no online (como o Reiniciar).</summary>
        void IrOnlineNaCidade()
        {
            // 01/12/2026: só pelo launcher (bilhete -> sessão -> estado da conta), como no menu leve
            if (!Online.EntradaOnline.PodeEntrar) { menu.Aviso(Online.EntradaOnline.MsgLauncher); return; }
            menu.Aviso("Entrando na sua conta...", 0f);
            Online.EntradaOnline.Conectar(r => { if (this != null) RecarregarNoOnline(); }, msg => { if (this != null) menu.Aviso(msg); });
        }

        void RecarregarNoOnline()
        {
            ModoJogo.Atual = ModoJogo.Tipo.Online;
            irDiretoParaOnline = true;
            Time.timeScale = 1f;
            CargaCidade.Recarregar();
        }

        void EsconderCorpo(bool esconder)
        {
            if (jogador != null) jogador.Visivel(!esconder);
            if (avatarJogador != null && avatarJogador.Raiz != null)
                foreach (var r in avatarJogador.Raiz.GetComponentsInChildren<Renderer>(true))
                    r.enabled = !esconder;
        }

        /// <summary>
        /// 20/10/2026 (meta: 60 fps em PC com placa de 2 GB): "-medir" entra na cidade como o "Continuar explorando" (com o save que
        /// houver), fica 120 s na entrada com a câmera girando devagar (a cidade toda passa pela tela) e fecha. O desempenho.txt
        /// (DiagnosticoDesempenho) ao lado do .exe guarda os números. Com "-pc-fraco" mede o perfil da placa de 2 GB.
        /// </summary>
        IEnumerator MedicaoAutomatica()
        {
            // o save do jogador NUNCA é lido para a medição nem gravado: estado só na memória, com o Prólogo feito (mundo livre)
            EstadoDemo.SemGravar = true;
            Application.runInBackground = true;
            yield return new WaitForSecondsRealtime(1.5f);
            estado.campanha.prologoConcluido = true; estado.introConcluida = true; estado.campanha.missao = "";
            ContinuarExplorando();
            // "-medir -pc-fraco": a qualidade que uma máquina de 2 GB nova recebe (a escolha manual salva neste PC não vale aqui)
            if (Demo.MenuInicial.MaquinaFraca) Qualidade(0);
            if (hud != null) hud.EsconderInicio = true;
            float fim = Time.realtimeSinceStartup + 120f;
            while (Time.realtimeSinceStartup < fim)
            {
                if (dialogo != null && dialogo.Ativo) entrada.Neutralizar();
                rig.yaw += Time.unscaledDeltaTime * 0.25f;   // uma volta a cada ~25 s
                yield return null;
            }
            Application.Quit();
        }

        IEnumerator RevisaoAutomatica()
        {
            revisaoFotos = true;
            Application.runInBackground = true;
            yield return new WaitForSecondsRealtime(1.2f);
            ContinuarExplorando();
            if (hud != null) hud.EsconderInicio = true;
            float limite = Time.realtimeSinceStartup + 28f;
            while (Time.realtimeSinceStartup < limite && (avatarJogador == null || !avatarJogador.Pronto))
                yield return new WaitForSecondsRealtime(0.4f);
            yield return new WaitForSecondsRealtime(8f);
            string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pipa-revisao");
            System.IO.Directory.CreateDirectory(dir);
            Debug.Log("REVISAO passo 01");
            EsconderCorpo(false);
            yield return Foto(dir, "01-praca.png", jogador.Posicao + new Vector3(0f, 1.35f, -3.2f), true);

            Debug.Log("REVISAO passo 02");
            var gari = new Vector3(-32f, 6f, -24f);
            Vector3 focoG = gari + Vector3.up * 1.15f;
            Vector3 peG = gari + new Vector3(2.6f, 0.05f, 1.8f);
            foreach (var v in FindObjectsByType<Varredor>(FindObjectsSortMode.None))
            {
                var p = v.transform.position;
                var f = v.transform.forward;
                f.y = 0f;
                if (f.sqrMagnitude < 0.01f) f = Vector3.forward;
                f.Normalize();
                focoG = p + Vector3.up * 1.15f;
                peG = p + f * 2.5f;
                Debug.Log("REVISAO gari em " + p.ToString("0.0"));
                break;
            }
            EsconderCorpo(true);
            jogador.Teleportar(peG);
            yield return Foto(dir, "02-gari.png", focoG, false);

            Debug.Log("REVISAO passo 03");
            jogador.Teleportar(new Vector3(4f, 1.3f, 52f));
            yield return Foto(dir, "03-escada.png", new Vector3(4f, 1.5f, 45f), false);

            Debug.Log("REVISAO passo 04");
            Transform alta = null;
            float melhor = 0f;
            Bounds caixaAlta = default;
            var raizEsc = GameObject.Find("EscadasLaje");
            if (raizEsc != null)
            {
                foreach (Transform c in raizEsc.transform)
                {
                    if (!c.gameObject.activeInHierarchy) continue;
                    var rs = c.GetComponentsInChildren<Renderer>();
                    if (rs.Length == 0) continue;
                    var b = rs[0].bounds;
                    for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
                    if (b.size.y > melhor) { melhor = b.size.y; alta = c; caixaAlta = b; }
                }
            }
            if (alta != null)
            {
                bool longoX = caixaAlta.size.x >= caixaAlta.size.z;
                var eixoFino = longoX ? Vector3.forward : Vector3.right;
                var origem = caixaAlta.center + Vector3.up * 0.4f;
                bool mais = Physics.Raycast(origem, eixoFino, 4f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore);
                bool menos = Physics.Raycast(origem, -eixoFino, 4f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore);
                var ladoAberto = (mais && !menos) ? -eixoFino : eixoFino;
                var eixoLongo = longoX ? Vector3.right : Vector3.forward;
                float meioFino = longoX ? caixaAlta.extents.z : caixaAlta.extents.x;
                float meioLongo = longoX ? caixaAlta.extents.x : caixaAlta.extents.z;
                var face = caixaAlta.center;
                face.y = caixaAlta.min.y + caixaAlta.size.y * 0.42f;
                var pe = caixaAlta.center + ladoAberto * (meioFino + 8f) - eixoLongo * (meioLongo * 0.35f);
                pe.y = caixaAlta.min.y + 1.7f;
                Debug.Log($"REVISAO escada {alta.name} size={caixaAlta.size} face={face}");
                jogador.Teleportar(pe);
                yield return Foto(dir, "04-predio.png", face, false);
            }

            Debug.Log("REVISAO passo 05");
            var vasos = GameObject.Find("Vasos");
            Renderer planta = null;
            if (vasos != null)
            {
                var fila = new Queue<Transform>();
                fila.Enqueue(vasos.transform);
                int vistos = 0;
                while (fila.Count > 0 && vistos < 6000 && planta == null)
                {
                    var t = fila.Dequeue();
                    vistos++;
                    if (t.name == "planta")
                    {
                        planta = t.GetComponent<Renderer>();
                        if (planta == null && t.childCount > 0 && t.childCount < 12)
                            planta = t.GetComponentInChildren<Renderer>();
                    }
                    for (int i = 0; i < t.childCount; i++) fila.Enqueue(t.GetChild(i));
                }
                Debug.Log("REVISAO vasos vistos=" + vistos + " planta=" + (planta != null));
            }
            if (planta != null)
            {
                var b = planta.bounds;
                jogador.Teleportar(b.center + new Vector3(1.6f, 0.2f, 1.2f));
                yield return Foto(dir, "05-planta.png", b.center + Vector3.up * 0.25f, false);
            }

            Debug.Log("REVISAO passo 06");
            jogador.Teleportar(new Vector3(37f, 4.2f, 16f));
            yield return Foto(dir, "06-campo.png", new Vector3(37f, 3.3f, 8f), false);

            Debug.Log("REVISAO_FOTOS " + dir);
            yield return new WaitForSecondsRealtime(0.8f);
            Application.Quit();
        }

        IEnumerator Foto(string dir, string nome, Vector3 olha, bool rosto)
        {
            yield return null;
            var pe = jogador.Posicao;
            float dx = olha.x - pe.x;
            float dz = olha.z - pe.z;
            if (dx * dx + dz * dz < 0.05f) dz = -1f;
            rig.yaw = Mathf.Atan2(dx, -dz);
            float dist = Mathf.Max(0.5f, new Vector2(dx, dz).magnitude);
            rig.pitch = Mathf.Clamp(Mathf.Atan2(olha.y - (pe.y + 1.55f), dist), -0.45f, 0.55f);
            rig.distancia = rosto ? 2.3f : 3.2f;
            rig.primeiraPessoa = !rosto;
            if (rosto) jogador.Virar(rig.yaw);
            yield return null;
            if (rosto) jogador.Virar(rig.yaw);
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(dir, nome));
            Debug.Log("REVISAO foto " + nome);
            yield return new WaitForSecondsRealtime(0.35f);
        }

        void Reiniciar()
        {
            EstadoDemo.Apagar();
            Time.timeScale = 1f;
            irDiretoParaCriacao = true;
            // 06/11/2026 (PP): jogo novo começa no quarto do Prólogo, que é uma cena própria (a cidade sai da memória)
            // 11/12/2026: sem o Prólogo (missões do Digo removidas) a criação é na cidade
            if (TelaAbertura.QuartoNoBuild && !ModoJogo.SemCampanhaDigo) SceneManager.LoadScene(TelaAbertura.QUARTO);
            else CargaCidade.Recarregar();   // 06/11/2026 (agente QQ): a cidade pode vir do Addressables (buildIndex -1)
        }

        /// <summary>11/12/2026 (documento do Otávio): personagem criado na história sem o tutorial feito = o Digo chama para o
        /// tutorial curto ali mesmo (Missao.PerguntarTutorialAposPrologo → OferecerTutorialDigo); no online ou já feito, jogo livre.</summary>
        void IniciarDepoisDaCriacao()
        {
            if (!ModoJogo.Online && !estado.introConcluida) missao.PerguntarTutorialAposPrologo();
            else missao.IniciarLivre();
        }

        /// <summary>
        /// Jogo novo (menu "Começar" e "Começar de novo"). 11/12/2026 (Eduardo: "Remove a missão inicial do quarto, do digo"): sem
        /// as missões do Digo não há Prólogo — a Cutscene 1 (o adulto) e a criação do personagem na cidade, que termina no jogo livre
        /// (ConfirmarCriacao*). No quarto, vai primeiro para a cidade (a cutscene toca lá, uma vez só).
        /// </summary>
        void ComecarJogoNovo()
        {
            if (!ModoJogo.SemCampanhaDigo) { JogoNovoComCutscene(IniciarPrologo); return; }
            if (NoQuarto && TelaAbertura.Passar(TelaAbertura.CIDADE, TelaAbertura.Escolha.Comecar)) return;
            JogoNovoComCutscene(AbrirCriacao);
        }

        bool voltandoAoMenu;

        /// <summary>
        /// Pausa → "Menu inicial" (05/11/2026, agente V): grava o save (como os outros pontos do jogo, respeitando a medição/teste)
        /// e volta ao menu leve por <see cref="Demo.ReinicioMenu.VoltarAoMenu"/> — na build Windows reinicia o processo (o jogo
        /// fica parado atrás do escurecer), no editor carrega a cena Abertura neste processo (o tempo volta a correr).
        /// </summary>
        void VoltarAoMenuInicial()
        {
            if (voltandoAoMenu) return;   // duplo clique
            voltandoAoMenu = true;
            estado.Salvar();
            Debug.Log("[Pausa] menu inicial: " + (EstadoDemo.SemGravar || EstadoDemo.SemGravarTeste ? "save NÃO gravado (medição/teste)" : "save gravado") + ", voltando ao menu");
            if (!Demo.ReinicioMenu.VoltarAoMenu()) Time.timeScale = 1f;   // mesmo processo: a Abertura não pode abrir pausada
        }

        void EntrarNoJogo()
        {
            tela = TelaDemo.Jogo;
            Time.timeScale = 1f;
            hud.Moedas(estado.reeloCoins, estado.reeloRubis);
            everLocked = false;
            // 04/11/2026 (etapa 4): a abertura anterior não chegou ao fim — o jogo entrou no modo leve sozinho
            if (QualidadeAuto.Recuperado && !avisouRecuperado) { avisouRecuperado = true; hud.Toast("O jogo fechou antes da hora da última vez: abrimos na qualidade Baixa. Dá para mudar em Configurações.", "neutro", 5f); }
        }
        bool avisouRecuperado;


        // ================================================================ personagem
        void AplicarModelo(int i)
        {
#if GENIES_SDK
            // O índice antigo fica apenas no save/catálogo. O player não instancia mais modelos Meshy.
            PrenderNoVisual();
            return;
#else
            if (jogaveis.Length == 0) return;
            i = Mathf.Clamp(i, 0, jogaveis.Length - 1);
            var mj = jogaveis[i];
            var p = jogador.GetComponent<Personagem>();
            // remove o modelo anterior (filho com o Animator)
            for (int c = jogador.transform.childCount - 1; c >= 0; c--)
            {
                var ch = jogador.transform.GetChild(c);
                if (ch.GetComponentInChildren<Animator>() != null || ch.GetComponentInChildren<SkinnedMeshRenderer>() != null) DestroyImmediate(ch.gameObject);
            }
            var inst = Instantiate(mj.prefab, jogador.transform);
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.identity;
            foreach (var t in inst.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Tri.CamadaJogador;
            foreach (var r in inst.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;   // T04 (26/11)
            p.Reconfigurar(mj.clipes, mj.meta, "idle_peso");
            jogador.personagem = p;
            // IK de pés no motor só quando é ele que aparece (com o avatar Genies, o IK roda no Genies)
            var pes = jogador.GetComponent<PesNoChao>();
            if (pes != null) pes.ativo = () => jogador.grounded && !jogador.Escalando && !jogador.PoseAtiva && !(avatarJogador != null && avatarJogador.Pronto);
            jogador.pesComIK = true;
            // bag, boné e carretel depois de a pose de repouso estar aplicada
            p.TocarAgora("idle_peso");
            PrenderNoVisual();
#endif
        }

        void RemoverModeloLegadoDoPlayer()
        {
#if GENIES_SDK
            var p = jogador.GetComponent<Personagem>();
            if (p == null) p = jogador.gameObject.AddComponent<Personagem>();
            p.Suspender();
            jogador.personagem = p;
            for (int i = jogador.transform.childCount - 1; i >= 0; i--)
            {
                var filho = jogador.transform.GetChild(i);
                if (filho.GetComponentInChildren<Animator>(true) != null || filho.GetComponentInChildren<SkinnedMeshRenderer>(true) != null)
                    DestroyImmediate(filho.gameObject);
            }
            var animatorAntigo = jogador.GetComponent<Animator>();
            if (animatorAntigo != null) DestroyImmediate(animatorAntigo);
            var pesAntigos = jogador.GetComponent<PesNoChao>();
            if (pesAntigos != null) DestroyImmediate(pesAntigos);
            var correcaoAntiga = jogador.GetComponent<Avatares.SemPenetracao>();
            if (correcaoAntiga != null) DestroyImmediate(correcaoAntiga);
#endif
        }

        /// <summary>Corpo que aparece: o avatar Genies quando carregado, senão o próprio modelo do jogador.</summary>
        Transform RaizVisual => avatarJogador != null && avatarJogador.Pronto ? avatarJogador.Raiz : jogador.transform;

        /// <summary>Bag, boné e carretel no corpo visível (refeito quando o avatar Genies troca).</summary>
        void PrenderNoVisual()
        {
#if GENIES_SDK
            if (avatarJogador == null || !avatarJogador.Pronto) return;
#endif
            PesNoAvatarGenies();
            if (jogador == null || jogador.personagem == null) return;
            ColocarAcessorios();
            var velho = jogador.GetComponent<CarretelNaMao>();
            if (velho != null) DestroyImmediate(velho);
            if (carretelJogador != null) DestroyImmediate(carretelJogador);
            carretelJogador = Objetos.Carretel(RaizVisual, CarreteisQuebrada.Criar(1, true));   // 18/11/2026 (T5): latinha (o carretel antigo foi apagado)
            if (carretelJogador != null)
            {
                jogador.personagem.carretel = carretelJogador; carretelJogador.jogador = jogador;
                // 18/11/2026 (T5): o carretel é recriado quando o avatar remonta: põe de novo o do nível equipado na mão
                var carEq = Equip.CarretelEquipado(estado.equip);
                carretelJogador.UsarCarretel(carEq != null ? carEq.nivel : 1, Equip.LinhaNoCarretel(estado.equip, carEq)?.nivel ?? 1);
                carretelJogador.UsarCor(CoresCarretel.Equipada(estado.equip));   // 29/11/2026 (item 13): a cor comprada na Reelo Pipas
            }
        }

        /// <summary>
        /// Mochila no avatar Genies do jogador (05/10/2026, tarefa 7): versões encaixadas no corpo no Blender e aprovadas
        /// (tools/mochila: corpo rígido no Spine2Bind + alças com os pesos da pele), em Resources/MochilasGenies/&lt;id&gt;.glb,
        /// vestidas religando os ossos pelo nome (RoupasGenies.Vestir). Sem versão aprovada (bolsa do morcego), não aparece.
        /// </summary>
        static GameObject MochilaGenies(string id) => string.IsNullOrEmpty(id) ? null : Resources.Load<GameObject>("MochilasGenies/" + id);

        void ColocarAcessorios()
        {
            if (bagObj != null) Destroy(bagObj);
            if (boneObj != null) Destroy(boneObj);
            // roupa primeiro: a mochila e o boné são medidos sobre o corpo já vestido
            ColocarRoupasGenies();
            // mochila encaixada no corpo Genies no Blender (aprovada): sem moldagem por código
            if (avatarJogador != null && avatarJogador.Pronto)
            {
                // 01/12/2026 (Modo Online): sem mochila até a missão de boas-vindas — bag vazia = nada nas costas (na história, a de sempre)
                var mg = MochilaGenies(string.IsNullOrEmpty(BagVista) ? (ModoJogo.Online ? "" : "mochila_azul_laranja") : BagVista);
                // 03/11/2026: sem FormaCorpo — a mochila já vem encaixada do Blender e a moldagem de 29/10 a tirava do lugar
                if (mg != null) bagObj = Demo.RoupasGenies.Vestir(avatarJogador.Raiz, mg, Tri.CamadaJogador, false);
                // 06/12/2026 (item 6): a mochila veio do Blender encaixada no corpo nu; com camisa/jaqueta por cima as alças ficavam dentro do
                // tecido e apareciam através dele (manchas azul-marinho nas costas/axila na bike) — afasta para fora da roupa vestida
                if (bagObj != null) Demo.MochilaSobreRoupa.Ajustar(bagObj, avatarJogador.Raiz);
                if (bagObj != null) MateriaisUrp(bagObj);
            }
            if (!string.IsNullOrEmpty(BoneVisto)) boneObj = Vestuario.Vestir(RaizVisual, Acessorio(BoneVisto));
            foreach (var go in new[] { bagObj, boneObj })
                if (go != null) foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Tri.CamadaJogador;
        }

        /// <summary>
        /// 03/11/2026: a mochila do .glb vinha com o shader glTF/PbrMetallicRoughness e não aparecia na build otimizada (posta nas
        /// costas, renderer ligado). Troca por URP/Lit com a mesma cor, textura e face dupla — o shader do resto do avatar.
        /// </summary>
        static void MateriaisUrp(GameObject raiz)
        {
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null) { Debug.LogWarning("[Mochila] URP/Lit não está no build"); return; }
            foreach (var r in raiz.GetComponentsInChildren<Renderer>(true))
            {
                var ms = r.sharedMaterials;
                for (int i = 0; i < ms.Length; i++)
                {
                    var m = ms[i];
                    if (m == null || m.shader == null || !m.shader.name.StartsWith("glTF/")) continue;
                    var n = new Material(lit) { name = m.name + "_urp" };
                    if (m.HasProperty("baseColorFactor")) n.SetColor("_BaseColor", m.GetColor("baseColorFactor"));
                    if (m.HasProperty("baseColorTexture") && m.GetTexture("baseColorTexture") != null) n.SetTexture("_BaseMap", m.GetTexture("baseColorTexture"));
                    if (m.HasProperty("metallicFactor")) n.SetFloat("_Metallic", m.GetFloat("metallicFactor"));
                    if (m.HasProperty("roughnessFactor")) n.SetFloat("_Smoothness", 1f - m.GetFloat("roughnessFactor"));
                    n.SetFloat("_Cull", 0f);   // face dupla, como no .glb
                    ms[i] = n;
                }
                r.sharedMaterials = ms;
            }
        }

        Demo.RoupaGeniesDef RoupaGenies(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            foreach (var r in roupasGenies) if (r != null && r.id == id) return r;
            return null;
        }

        /// <summary>Roupas Genies da loja: só no avatar Genies (os modelos Meshy têm outro esqueleto).</summary>
        void ColocarRoupasGenies()
        {
            // 20/10/2026: some já neste quadro (o Destroy só vale no fim do quadro e a peça velha aparecia junto da nova)
            if (roupaCimaObj != null) { roupaCimaObj.SetActive(false); Destroy(roupaCimaObj); }
            if (roupaBaixoObj != null) { roupaBaixoObj.SetActive(false); Destroy(roupaBaixoObj); }
            roupaCimaObj = roupaBaixoObj = null;
            if (avatarJogador == null || !avatarJogador.Pronto) return;
            var cima = RoupaGenies(RoupaCimaVista);
            var baixo = cima != null && cima.parte == "inteira" ? null : RoupaGenies(RoupaBaixoVista);
            // 20/10/2026 (roupa por cima da outra na Reelo Wear): a roupa da loja era vestida POR CIMA da camisa/calça que o
            // avatar já usa (peças do catálogo próprio da ficha), sem tirar nada. Agora a vaga ocupada pela roupa da loja esconde
            // as peças do catálogo da mesma vaga (a ficha não muda: tirou a roupa da loja, a original volta) e o recorte da pele
            // é refeito para a combinação que sobrou.
            bool inteira = cima != null && cima.parte == "inteira";
            // as peças do catálogo da vaga saem ANTES de vestir (a roupa da loja não se prende aos ossos extras delas)
            avatarJogador.Montado?.OcultarVagas(cima != null, baixo != null || inteira);
            if (cima != null) roupaCimaObj = Demo.RoupasGenies.Vestir(avatarJogador.Raiz, cima.modelo, Tri.CamadaJogador);
            if (baixo != null) roupaBaixoObj = Demo.RoupasGenies.Vestir(avatarJogador.Raiz, baixo.modelo, Tri.CamadaJogador);
            // 20/10/2026 (T4): além de esconder a peça do catálogo da vaga, recorta o corpo base debaixo da roupa da loja
            // (a regata/cueca pretas e a pele do corpo base atravessavam a blusa e a calça da loja)
            avatarJogador.Montado?.VagasDeFora(roupaCimaObj, roupaBaixoObj, inteira);
            // a peça de cima continua tirada enquanto a capa da barbearia estiver vestida
            if (roupaCimaObj != null && capaBarbeiro != null) roupaCimaObj.SetActive(false);
        }

        /// <summary>IK aplicado aos ossos do próprio Genies, depois da avaliação de seus clipes.</summary>
        void PesNoAvatarGenies()
        {
            if (avatarJogador == null || !avatarJogador.Pronto || avatarJogador.AnimatorVisivel == null) return;
            var raizG = avatarJogador.Raiz.gameObject;
            var pes = raizG.GetComponent<PesNoChao>();
            if (pes == null) pes = raizG.AddComponent<PesNoChao>();
            if (pes.Configurar(jogador.transform, jogador.personagem, avatarJogador.AnimatorVisivel))
                pes.ativo = () => jogador.grounded && !jogador.Escalando && !jogador.PoseAtiva;
            // animações calculadas no Blender (escada…) aplicadas direto nos ossos do Genies
            var pose = raizG.GetComponent<PoseCalculadaGenies>();
            if (pose == null) pose = raizG.AddComponent<PoseCalculadaGenies>();
            pose.Configurar(jogador, raizG.transform);
            jogador.poseGenies = true;
            var contatos = raizG.GetComponent<Avatares.ContatosJogadorGenies>();
            if (contatos == null) contatos = raizG.AddComponent<Avatares.ContatosJogadorGenies>();
            contatos.Configurar(jogador, avatarJogador.AnimatorVisivel);
        }

        int modeloAplicado = -1;

        /// <summary>Pipa (modelo, linha, rabiola), boné, bag e visual conforme o que está equipado.</summary>
        void AplicarEquipamento()
        {
            if (modeloAplicado != estado.modelo && tela == TelaDemo.Jogo) { AplicarModelo(estado.modelo); }
            modeloAplicado = estado.modelo;
            AplicarPipaEquipada();   // 16/10/2026: conjunto equipado (JogoEquipamento)
            ColocarAcessorios();
            hud.Moedas(estado.reeloCoins, estado.reeloRubis);
        }

        // ================================================================ lojas e itens
        void AbrirLoja(string loja)
        {
            if (!estado.introConcluida)
            {
                hud.Toast("Primeiro fala com o Digo, ele tá te esperando!", "neutro", 2f);
                return;
            }
#if GENIES_SDK
            // barbearia é só do avatar Genies (o jogador nunca usa modelo Meshy como visual)
            if (loja == "barbearia" && !avatarJogador.Pronto)
            {
                hud.Toast("Seu avatar ainda está carregando. Tente de novo em instantes.", "neutro", 2.4f);
                return;
            }
#endif
            entrada.SoltarMouse();
            // dentro da sala: cadeira do barbeiro, provador ou pipa na mão, com o painel à direita
            IniciarCenaLoja(loja);
            inventario.modoCena = cenaLoja != null;
#if GENIES_SDK
            if (loja == "barbearia" && avatarJogador.Pronto)
            {
                tela = TelaDemo.Criacao;
                criacaoGenies.Mostrar(true, estado.nome, barbearia: true);
                return;
            }
#endif
            inventario.Abrir(loja);
        }

        void Coletar(string flag, string item, string nome)
        {
            estado.itens.Add(flag);
            if (!estado.Tem(item)) estado.itens.Add(item);
            estado.Salvar();
            hud.Toast($"{nome} guardado na bag! (Enter)", "bom", 2.4f);
        }

        void ConstruirBarbearia()
        {
            // placa e poste de barbeiro na fachada (o prédio é o mesmo do mapa)
            var g = new GameObject("Barbearia");
            float y = AlturaChao(barbearia.x, barbearia.z);
            g.transform.position = new Vector3(barbearia.x, y, barbearia.z);
            var placa = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(placa.GetComponent<Collider>());
            placa.transform.SetParent(g.transform, false);
            placa.transform.localScale = new Vector3(4.2f, 0.8f, 0.12f);
            placa.transform.localPosition = new Vector3(0f, 3.75f, -1.4f);
            placa.GetComponent<MeshRenderer>().material = Pipa.MaterialLit(new Color(0.12f, 0.16f, 0.3f), 0.4f);
            var cgo = new GameObject("texto", typeof(Canvas));
            cgo.transform.SetParent(placa.transform.parent, false);
            var cv = cgo.GetComponent<Canvas>();
            cv.renderMode = RenderMode.WorldSpace;
            var rt = (RectTransform)cgo.transform;
            rt.sizeDelta = new Vector2(420, 80);
            rt.localScale = Vector3.one * 0.01f;
            rt.localPosition = new Vector3(0f, 3.75f, -1.33f); // na frente da placa (lado da rua)
            rt.localRotation = Quaternion.Euler(0, 180f, 0);
            var t = UIUtil.Texto(cgo.transform, "t", "BARBEARIA DO TONHO", 44, new Color(1f, 0.95f, 0.8f), TextAnchor.MiddleCenter, FontStyle.Bold);
            UIUtil.Esticar(t.rectTransform);
            // poste listrado girando
            var poste = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(poste.GetComponent<Collider>());
            poste.transform.SetParent(g.transform, false);
            poste.transform.localScale = new Vector3(0.22f, 0.5f, 0.22f);
            poste.transform.localPosition = new Vector3(2.4f, 2.2f, -1.3f);
            var tex = new Texture2D(64, 64);
            for (int yy = 0; yy < 64; yy++) for (int xx = 0; xx < 64; xx++)
            {
                int k = ((xx + yy) / 8) % 3;
                tex.SetPixel(xx, yy, k == 0 ? new Color(0.85f, 0.15f, 0.15f) : k == 1 ? Color.white : new Color(0.15f, 0.3f, 0.8f));
            }
            tex.Apply();
            var pm = Pipa.MaterialLit(Color.white, 0.5f, 0.2f);
            pm.SetTexture("_BaseMap", tex);
            poste.GetComponent<MeshRenderer>().material = pm;
            poste.AddComponent<Gira>();
        }

        // ================================================================ laço
        bool PodeTravarMouse()
        {
            // 18/11/2026 (T6, Eduardo: "o mouse eu clico, ele não fica dentro do jogo… não consigo movimentar a câmera"): com uma
            // fala/narração na tela o clique não prendia o mouse (o Prólogo começa com falas e o mouse vinha solto do menu). Agora
            // prende também na fala (na conversa enquadrada a câmera segue em quem fala), menos na pergunta (1/2 se clicam);
            // o clique no Continuar segue da UI.
            if (tela != TelaDemo.Jogo || gps.open || inventario.Aberto || (dialogo.Ativo && dialogo.Perguntando) || escolhendoManobra || Historia.CampoTextoUI.AlgumAberto) return false;   // escolhendo manobra (tecla da vaga vazia, 20/10/2026) o clique é da UI
            return EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject();
        }

        /// <summary>
        /// 18/11/2026 (T6): durante esta fala a câmera do jogo gira com o mouse (narração, fala no cartão do alto).
        /// Não na pergunta (o mouse fica solto para os botões), nem com a câmera tomada por outra coisa (conversa enquadrada,
        /// foto/carretel na mão, cena de loja, transição) — senão o giro acumulado daria um pulo da câmera quando ela voltasse.
        /// </summary>
        bool FalaDeixaOlhar() => !dialogo.Perguntando && !Dialogo.EmConversa && !CorpoNaFoto && cenaLoja == null && !emTransicao;

        /// <summary>Planar com a pipa: junto com a pipa (19/10/2026: o tutorial de planar da demo saiu).</summary>
        bool PlanarLiberado() => PipaLiberada();

        bool PipaLiberada()
        {
            if (emPrologo) return false;   // 15/10/2026: no Prólogo não tem pipa
            return true;
        }

        /// <summary>Antes da jogabilidade: menus, pausa, diálogo. Devolve true se o quadro de jogo deve ser pulado.</summary>
        bool DemoAntesDoJogo(float dt)
        {
            var esc = entrada.TeclaPressionada(UnityEngine.InputSystem.Key.Escape) || entrada.PadPressionado(9) && tela == TelaDemo.Pausa
                || entrada.toquePressionado.Contains("menu");   // 29/10/2026 (item 11): botão "Menu" do toque abre/fecha a pausa

            if (tela == TelaDemo.Menu || tela == TelaDemo.Criacao || tela == TelaDemo.Pausa)
            {
                if (esc && tela == TelaDemo.Pausa) { menu.Mostrar(false); tela = TelaDemo.Jogo; Time.timeScale = 1f; }
                entrada.Neutralizar();
                // o mundo continua vivo atrás do menu (moradores, pipas)
                return false;
            }
            if (esc && !gps.open)
            {
                if (inventario.Aberto) inventario.Fechar();
                else if (escolhendoManobra) FecharEscolhaManobra();   // 20/10/2026: Esc fecha o seletor de manobra (sem o Tab), não pausa
                else
                {
                    entrada.SoltarMouse();
                    tela = TelaDemo.Pausa;
                    Time.timeScale = 0f;
                    menu.Mostrar(true, true);
                }
                entrada.Neutralizar();
                return false;
            }
            // 20/10/2026: a bag foi para o Enter, e o Enter também passa a fala do diálogo (Dialogo.LerEntrada). Se a fala estava na
            // tela neste quadro, o Enter é só do diálogo — mesmo que ele tenha acabado de fechar com esse Enter (não abre a bag junto).
            bool dialogoNesteQuadro = dialogo.Ativo;
            dialogo.LerEntrada();
            if (dialogo.Ativo || dialogoNesteQuadro)
            {
                // 18/11/2026 (T6): na fala o jogador não anda nem age, mas olha em volta com o mouse (antes a câmera ficava parada)
                float olharX = entrada.acoes.lookDX, olharY = entrada.acoes.lookDY;
                entrada.Neutralizar();
                if (dialogo.Ativo && FalaDeixaOlhar()) { entrada.acoes.lookDX = olharX; entrada.acoes.lookDY = olharY; }
                return false;
            }
            if (entrada.acoes.inventory) { if (inventario.Aberto) inventario.Fechar(); else AbrirBag(); }
            if (inventario.Aberto) { entrada.Neutralizar(); return false; }
            return false;
        }

        /// <summary>
        /// 22/11/2026 (T28, Eduardo: manobras em Q, E, R, T): de bike ou de skate o E é a vaga 2 das manobras, então DESCER passou
        /// para o F (em cima da bike/skate o F não faz nada: Jogo.Atalhos não solta a pipa). Subir continua no E (a pé o E não é
        /// vaga). No controle (X) e no toque ("interagir") continua o botão de interagir de sempre — lá não há vagas.
        /// </summary>
        bool DescerApertado => entrada.TeclaPressionada(UnityEngine.InputSystem.Key.F)
            || (entrada.acoes.interact && !entrada.TeclaPressionada(UnityEngine.InputSystem.Key.E));

        /// <summary>
        /// Abre a bag (tecla Entrada.TECLA_INVENTARIO). 20/10/2026: de bike, de skate ou empinando ela já abre na aba de manobras
        /// daquele esporte — é lá que se troca a manobra das teclas Q E R T (o aviso em cima do minimapa manda para cá).
        /// </summary>
        void AbrirBag()
        {
            string modo = ModoManobras();
            if (escolhendoManobra) FecharEscolhaManobra();
            entrada.SoltarMouse();
            if (modo != null) inventario.AbrirManobras(modo); else inventario.Abrir();
        }

        /// <summary>16/10/2026: os controles da bike/skate aparecem só nos 5 s depois de montar.</summary>
        const float DICA_MONTAR_S = 5f;
        float montouBikeEm = -99f, montouSkateEm = -99f;
        bool estavaNaBike, estavaNoSkate;

        void DemoDepoisDaEntrada()
        {
            bool naBike = pedalar != null && pedalar.Ativo && !pedalar.Animando, noSkate = skate != null && skate.Ativo;
            if (naBike && !estavaNaBike) montouBikeEm = Time.time;
            if (noSkate && !estavaNoSkate) montouSkateEm = Time.time;
            estavaNaBike = naBike; estavaNoSkate = noSkate;
            if (tela != TelaDemo.Jogo || dialogo.Ativo || inventario.Aberto || gps.open) { hud.Prompt(""); return; }
            if (EsporteControla) { hud.Prompt(DicaEsporte); return; }                              // quadra/pelada: dica do esporte (16/10)
            if (ReuEmAndamento) { hud.Prompt(""); return; }                                      // 11/11/2026: jogando o réu (JogoReu.cs)
            var perto = InterativoDoE();   // 11/11/2026 (item 9): o mais próximo; no quarto do Prólogo, o que o jogador olha
            // bike: subir e descer só no E (Eduardo, 05/10); vale a bike se ela estiver mais perto que o interativo
            if (pedalar != null && pedalar.Ativo)
            {
                // 12/11/2026 (t26, vídeo Elevador.mp4): na porta do elevador das torres o E já sobe/desce; a bike fica estacionada ali
                if (!pedalar.Animando && Centro.ElevadorTorre.EhBotoeira(perto))
                {
                    hud.Prompt($"E  {perto.rotulo}   ·   a bike fica aqui");
                    if (entrada.acoes.interact) perto.aoInteragir?.Invoke();
                    return;
                }
                hud.Prompt(pedalar.Animando || Time.time - montouBikeEm > DICA_MONTAR_S ? "" : "F  descer da bike   ·   W pedala   ·   S freia   ·   A/D vira   ·   Shift acelera   ·   Espaço pula (A/D = de lado)   ·   C empina   ·   " + Entrada.LetrasVagas() + " manobras");   // 20/10/2026: teclas das vagas   // montando/descendo: sem dica
                if (DescerApertado) pedalar.AlternarMontar(false);   // 22/11/2026 (T28): era o E (o E virou a vaga 2 das manobras)
                return;
            }
            // skate (14/10): subir e descer também só no E; pose provisória até as animações do skatista saírem do Blender
            if (empurrarBike != null && empurrarBike.Ocupado)                                         // empurrando a bike (16/10)
            {
                hud.Prompt(empurrarBike.Empurrando ? "Z  soltar a bike" : "");
                if (entrada.acoes.pegarSkate) empurrarBike.AlternarEmpurrar();
                return;
            }
            if (carregarSkate != null && carregarSkate.Ocupado)                                     // skate na mão (16/10)
            {
                hud.Prompt(carregarSkate.Carregando ? "Z  largar o skate" : "");
                if (entrada.acoes.pegarSkate) carregarSkate.AlternarPegar();
                return;
            }
            if (skate != null && skate.Ativo)
            {
                hud.Prompt(Time.time - montouSkateEm > DICA_MONTAR_S ? "" : "F  descer do skate   ·   Shift rema   ·   S freia   ·   A/D vira   ·   Espaço ollie   ·   " + Entrada.LetrasVagas() + " manobras equipadas");   // 20/10/2026: eram 1–4
                if (DescerApertado) skate.AlternarMontar(false);     // 22/11/2026 (T28): era o E
                return;
            }
            float dBike = pedalar != null && !empinando && !pipa.InWorld && !(planador != null && planador.Ativo) ? pedalar.DistanciaBike() : float.PositiveInfinity;
            float dSkate = skate != null && !empinando && !pipa.InWorld && !(planador != null && planador.Ativo) ? skate.DistanciaSkate() : float.PositiveInfinity;
            float dPerto = perto != null ? Vector3.Distance(perto.transform.position, jogador.Posicao) : float.PositiveInfinity;
            if (dSkate < dPerto && dSkate < dBike)
            {
                hud.Prompt("E  subir no skate   ·   Z  pegar o skate");
                if (entrada.acoes.interact) skate.AlternarMontar(true);
                else if (entrada.acoes.pegarSkate) carregarSkate?.AlternarPegar();
                return;
            }
            if (dBike < dPerto)
            {
                hud.Prompt("E  montar na bike   ·   Z  empurrar a bike");
                if (entrada.acoes.interact) pedalar.AlternarMontar(true);
                else if (entrada.acoes.pegarSkate) empurrarBike?.AlternarEmpurrar();
                return;
            }
            if (perto == null && OferecerReu()) return;                                           // 11/11/2026: "E  jogar réu" olhando a pipa no fio
            hud.Prompt(perto != null ? $"E  {perto.rotulo}" : "");
            if (perto != null && entrada.acoes.interact) perto.aoInteragir?.Invoke();
        }

        void DemoQuadro(float dt)
        {
            if (tela == TelaDemo.Jogo) AjusteAutomatico();
            if (tela == TelaDemo.Menu || (tela == TelaDemo.Criacao && cenaLoja == null))
            {
                // câmera parada numa vista da cidade (a rig não roda)
                CameraCenica();
            }
            missao?.Atualizar(dt);
            // carretel na mão só com a pipa fora da mochila
            if (carretelJogador != null) carretelJogador.Visivel(pipa.Active);
            hud.canvas.enabled = tela == TelaDemo.Jogo;
            hud.EsconderInicio = revisaoFotos || dialogo.Ativo || inventario.Aberto;
            if (estado.reeloCoins != moedasMostradas || estado.reeloRubis != safiraMostrada)
            {
                moedasMostradas = estado.reeloCoins;
                safiraMostrada = estado.reeloRubis;
                hud.Moedas(estado.reeloCoins, estado.reeloRubis);
            }
            // 02/12/2026 (item 05): o "escorrega do telhado para a rua" (NavMesh a 40 m) que ficava aqui foi substituído pelo
            // Pipa.PousoNaCidade (PipaNaCidade.cs): a cortada do jogador pousa só dentro da cidade, em chão alcançável a pé
            AtualizarPipaCaida();
        }
    }

    /// <summary>Poste de barbeiro girando.</summary>
    public class Gira : MonoBehaviour
    {
        void Update() => transform.Rotate(0f, 90f * Time.deltaTime, 0f);
    }
}

