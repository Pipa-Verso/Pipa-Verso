# PP (06/11/2026): quarto do Prólogo numa cena própria — mudanças no Jogo (JogoPrologo, Jogo, JogoDemo, cutscenes)
import sys, os
base = sys.argv[1]


def abrir(n):
    return open(os.path.join(base, n), encoding='utf-8', newline='').read()


def gravar(n, s):
    open(os.path.join(base, n), 'w', encoding='utf-8', newline='').write(s)


def rep(s, a, b):
    CR, LF = chr(13), chr(10)
    for eol in (CR + LF, LF):
        aa, bb = a.replace(LF, eol), b.replace(LF, eol)
        if s.count(aa) == 1: return s.replace(aa, bb)
    raise SystemExit(f'trecho nao achado 1 vez: {a[:90]!r}')


# ------------------------------------------------------------------ JogoPrologo.cs
s = abrir('JogoPrologo.cs')
s = rep(s, '''using UnityEngine;
using UnityEngine.UI;
#if GENIES_SDK''', '''using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if GENIES_SDK''')
s = rep(s, '''        // ================================================================ início
        void IniciarPrologo()
        {
            menu.Mostrar(false);''', '''        // ================================================================ cena própria do quarto (06/11/2026, agente PP)
        // LEI do Eduardo (06/11/2026): "a cena do quarto abre SÓ o quarto". Antes o quarto era um objeto dentro da ReeloCity e o Novo
        // Jogo carregava a cidade inteira só para mostrá-lo (12 GB de RAM e a placa de 2 GB cheia já no quarto). Agora o quarto (as duas
        // salas do Prólogo, o jogador, a câmera, a luz e o pós) é a cena Quarto, com este mesmo Jogo: Novo Jogo e Continuar com o
        // Prólogo por fazer abrem só ela (TelaAbertura). Ao sair pela porta (depois da cutscene P3) o quarto sai da memória, a cidade
        // carrega com a tela de carregamento e continua o Prólogo na calçada da G131 (ContinuarPrologoNaRua), no mesmo ponto de antes.

        /// <summary>Este Jogo está na cena do quarto do Prólogo (sem a cidade).</summary>
        bool NoQuarto => gameObject.scene.name == TelaAbertura.QUARTO;
        /// <summary>O Prólogo foi pedido na cidade (Continuar no meio dele, -revisao, editor): abre a cena do quarto e começa lá.</summary>
        static bool irDiretoParaPrologo;
        /// <summary>O estado do jogo que sai do quarto pela porta (nome, apelido, avatar, roupas) e entra na cidade sem passar pelo disco.</summary>
        static EstadoDemo estadoDoQuarto;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ZerarQuarto() { irDiretoParaPrologo = false; estadoDoQuarto = null; }

        /// <summary>As salas do Prólogo estão nesta cena (na cena do quarto; na cidade só numa build antiga).</summary>
        static bool SalasDoPrologoAqui()
        {
            var raiz = GameObject.Find("Interiores");
            return raiz != null && raiz.transform.Find("Interior_prologo_adulto") != null;
        }

        /// <summary>Ponto de entrada do quarto do adulto (o jogador fica no chão do quarto enquanto a cena carrega e a cutscene toca).</summary>
        static Vector3? EntradaDoQuarto()
        {
            var raiz = GameObject.Find("Interiores");
            var sala = raiz != null ? raiz.transform.Find("Interior_prologo_adulto") : null;
            var e = sala != null ? sala.Find("entrada") : null;
            return e != null ? e.position : (Vector3?)null;
        }

        /// <summary>Estado levado do quarto para a cidade (uma vez; depois null).</summary>
        static EstadoDemo TomarEstadoDoQuarto() { var e = estadoDoQuarto; estadoDoQuarto = null; return e; }

        /// <summary>Saiu pela porta do quarto: escurece, grava, e a cidade carrega por cima da tela de carregamento (o quarto sai antes).</summary>
        IEnumerator IrParaCidadeDoQuarto()
        {
            emTransicao = true;
            if (escurecer == null) CriarEscurecer();
            escurecer.gameObject.SetActive(true);
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.28f) { escurecer.color = new Color(0, 0, 0, t); yield return null; }
            escurecer.color = Color.black;
            estado.Salvar();
            estadoDoQuarto = estado;
            Debug.Log("[Prologo] saiu do quarto: carregando a cidade (o quarto sai da memória antes)");
            if (!TelaAbertura.Passar(TelaAbertura.CIDADE, TelaAbertura.Escolha.PrologoNaRua)) { estadoDoQuarto = null; emTransicao = false; }
        }

        /// <summary>
        /// Na cidade, vindo da porta do quarto: o Prólogo continua na calçada da G131 (o mesmo ponto e a mesma câmera de quando o
        /// quarto era dentro da cidade), com o Digo esperando e o reencontro 0,9 s depois.
        /// </summary>
        void ContinuarPrologoNaRua()
        {
            menu.Mostrar(false);
            AplicarModelo(estado.modelo);
            AplicarEquipamento();
            EntrarNoJogo();
            emPrologo = true;
            MotorHistoria.EmCena = true;   // campanha: sem briga
            fragEspelho = fragRoupa = fragCaderno = vozChamou = portaLiberada = true;   // o quarto já foi feito
            EncerrarPassosQuarto();
            if (campoTexto == null) { campoTexto = gameObject.AddComponent<CampoTextoUI>(); campoTexto.Configurar(hud.canvas, entrada); }
            if (somPrologo == null) { somPrologo = gameObject.AddComponent<AudioSource>(); somPrologo.playOnAwake = false; somPrologo.spatialBlend = 0f; }
            pipa.Guardar();
            HudDoMundo(false);
            hud.Objetivo("");
            rig.primeiraPessoa = false;
            distanciaFora = 5.5f;   // a distância da câmera na rua depois do quarto (EntrarSalaPrologo)
            ColocarNaCalcadaDoPrologo();
            Invoke(nameof(Reencontro), 0.9f);
        }

        // ================================================================ início
        void IniciarPrologo()
        {
            // 06/11/2026 (PP): na cidade não há mais o quarto: abre a cena dele e começa lá
            if (!NoQuarto && !SalasDoPrologoAqui() && TelaAbertura.QuartoNoBuild)
            {
                Debug.Log("[Prologo] pedido na cidade: abrindo a cena do quarto");
                irDiretoParaPrologo = true;
                Time.timeScale = 1f;
                SceneManager.LoadScene(TelaAbertura.QUARTO);
                return;
            }
            menu.Mostrar(false);''')
s = rep(s, '''        void SairParaORuaDepoisDoVideo()
        {
            LimparInterativos();
            hud.Objetivo("");
            Vector3 porta = PortaCasaJogador(out var fora);
            StartCoroutine(Transicao(() =>
            {
                if (salaPrologo != null) salaPrologo.gameObject.SetActive(false);
                salaPrologo = null;
                CameraInterior.Sair();   // 20/10/2026: na rua volta o céu, o corte distante e a câmera solta
                LuzDeDentro(false);
                rig.distancia = distanciaFora;
                gps.MostrarMini(true);
                // o encontro é na calçada, além do toldo da porta (1,8 m): o Digo espera 2,2 m adiante, para o lado da
                // rua por onde os dois vão correr; a câmera fica atrás do jogador, na calçada (fora do toldo)
                var rua = Vector3.Cross(Vector3.up, fora);
                jogador.Teleportar(porta + fora * 2.6f);
                jogador.transform.rotation = Quaternion.LookRotation(rua);
                rig.yaw = Mathf.Atan2(rua.x, -rua.z);
                rig.pitch = 0.12f;
                var d = missao.digo;
                if (d != null)
                {
                    d.gameObject.SetActive(true);
                    d.Configurar();
                    var pd = porta + fora * 2.6f + Vector3.Cross(Vector3.up, fora) * 2.2f;
                    if (d.agente != null && d.agente.isOnNavMesh) d.agente.Warp(pd); else d.transform.position = pd;
                    d.OlharPara(jogador.Posicao);
                }
            }));
            Invoke(nameof(Reencontro), 0.9f);
        }''', '''        void SairParaORuaDepoisDoVideo()
        {
            LimparInterativos();
            hud.Objetivo("");
            // 06/11/2026 (PP): na cena do quarto a rua é outra cena: o quarto sai da memória e a cidade continua daqui
            if (NoQuarto) { StartCoroutine(IrParaCidadeDoQuarto()); return; }
            StartCoroutine(Transicao(ColocarNaCalcadaDoPrologo));
            Invoke(nameof(Reencontro), 0.9f);
        }

        /// <summary>Fora do quarto, na calçada da porta da G131, de lado para a rua; o Digo 2,2 m adiante (mesmo ponto de sempre).</summary>
        void ColocarNaCalcadaDoPrologo()
        {
            Vector3 porta = PortaCasaJogador(out var fora);
            if (salaPrologo != null) salaPrologo.gameObject.SetActive(false);
            salaPrologo = null;
            CameraInterior.Sair();   // 20/10/2026: na rua volta o céu, o corte distante e a câmera solta
            LuzDeDentro(false);
            rig.distancia = distanciaFora;
            gps.MostrarMini(true);
            // o encontro é na calçada, além do toldo da porta (1,8 m): o Digo espera 2,2 m adiante, para o lado da
            // rua por onde os dois vão correr; a câmera fica atrás do jogador, na calçada (fora do toldo)
            var rua = Vector3.Cross(Vector3.up, fora);
            jogador.Teleportar(porta + fora * 2.6f);
            jogador.transform.rotation = Quaternion.LookRotation(rua);
            rig.yaw = Mathf.Atan2(rua.x, -rua.z);
            rig.pitch = 0.12f;
            var d = missao.digo;
            if (d != null)
            {
                d.gameObject.SetActive(true);
                d.Configurar();
                var pd = porta + fora * 2.6f + Vector3.Cross(Vector3.up, fora) * 2.2f;
                if (d.agente != null && d.agente.isOnNavMesh) d.agente.Warp(pd); else d.transform.position = pd;
                d.OlharPara(jogador.Posicao);
            }
            Debug.Log($"[Prologo] na calçada da porta da {CASA_JOGADOR}: jogador em {jogador.Posicao:F2}");
        }''')
gravar('JogoPrologo.cs', s)

# ------------------------------------------------------------------ Jogo.cs
s = abrir('Jogo.cs')
s = rep(s, '''            spawn = Pos(pontos["spawn"]);''', '''            spawn = Pos(pontos["spawn"]);
            // 06/11/2026 (PP): na cena do quarto não há cidade embaixo do ponto de nascer: o jogador espera no chão do quarto
            if (NoQuarto && EntradaDoQuarto() is Vector3 entradaQuarto) spawn = entradaQuarto;''')
s = rep(s, '''            gameObject.AddComponent<AnimaisCidade>(); // cães de rua (kit Bublisher, 05/10)''',
        '''            if (!NoQuarto) gameObject.AddComponent<AnimaisCidade>(); // cães de rua (kit Bublisher, 05/10); no quarto do Prólogo não há rua''')
gravar('Jogo.cs', s)

# ------------------------------------------------------------------ JogoDemo.cs
s = abrir('JogoDemo.cs')
s = rep(s, '''            estado = pedido == TelaAbertura.Escolha.ComecarDeNovo ? EstadoDemo.Novo() : EstadoDemo.Carregar();''',
        '''            estado = pedido == TelaAbertura.Escolha.ComecarDeNovo ? EstadoDemo.Novo() : EstadoDemo.Carregar();
            // 06/11/2026 (PP): saindo do quarto do Prólogo, o estado de lá (nome, apelido, avatar) vem junto, sem depender do disco
            if (pedido == TelaAbertura.Escolha.PrologoNaRua && TomarEstadoDoQuarto() is EstadoDemo doQuarto) estado = doQuarto;''')
s = rep(s, '''            // moradores com avatar Genies (o Digo continua com o modelo dele)
            gameObject.AddComponent<Avatares.NpcsGenies>();''', '''            // moradores com avatar Genies (o Digo continua com o modelo dele); 06/11/2026 (PP): no quarto do Prólogo não há moradores
            if (!NoQuarto) gameObject.AddComponent<Avatares.NpcsGenies>();''')
s = rep(s, '''            // ------------------------------------------------ lojas, barbearia, colecionáveis
            interativosFachada.Add(''', '''            // ------------------------------------------------ lojas, barbearia, colecionáveis (06/11/2026, PP: só na cidade)
            if (!NoQuarto) LojasEColecionaveis();

            // ------------------------------------------------ tela inicial
            CameraCenica();
            hud.Moedas(estado.reeloCoins, estado.reeloRubis);
            // "Começar de novo" (Reiniciar) também é jogo novo: começa pelo Prólogo (15/10/2026; antes ia para a criação antiga e o tutorial)
            if (irDiretoParaCriacao) { irDiretoParaCriacao = false; JogoNovoComCutscene(IniciarPrologo); }
            // 06/11/2026 (PP): o Prólogo foi pedido na cidade (a cutscene, se havia, já passou lá): começa direto no quarto
            else if (irDiretoParaPrologo && NoQuarto) { irDiretoParaPrologo = false; tela = TelaDemo.Menu; ComCarregamento(IniciarPrologo); }
            // escolha feita no menu leve: segue direto, sem mostrar o menu de novo (a barra continua de onde o menu leve parou)
            else if (pedido == TelaAbertura.Escolha.Continuar) { tela = TelaDemo.Menu; menu.aoContinuar(); }
            else if (pedido == TelaAbertura.Escolha.Comecar || pedido == TelaAbertura.Escolha.ComecarDeNovo) { tela = TelaDemo.Menu; menu.aoComecar(); }
            // 06/11/2026 (PP): saiu pela porta do quarto do Prólogo: a cidade continua o Prólogo na calçada
            else if (pedido == TelaAbertura.Escolha.PrologoNaRua) { tela = TelaDemo.Menu; ComCarregamento(ContinuarPrologoNaRua); }
            else { menu.Mostrar(true, false, !string.IsNullOrEmpty(estado.nome)); tela = TelaDemo.Menu; }
        }

        /// <summary>Portas das lojas e do Hall, colecionáveis da calçada (só na cidade).</summary>
        void LojasEColecionaveis()
        {
            interativosFachada.Add(''')
s = rep(s, '''                Interativos.Colecionavel("rabiola_colorida", Chao(lojaPipas + new Vector3(3.2f, 0f, 0.9f)), _ => ColetarEquip("col_rabiola", "Rabiola nível 2", e => Equip.CriarItem(e, "rabiola", 2, "colecionavel")));

            // ------------------------------------------------ tela inicial
            CameraCenica();
            hud.Moedas(estado.reeloCoins, estado.reeloRubis);
            // "Começar de novo" (Reiniciar) também é jogo novo: começa pelo Prólogo (15/10/2026; antes ia para a criação antiga e o tutorial)
            if (irDiretoParaCriacao) { irDiretoParaCriacao = false; JogoNovoComCutscene(IniciarPrologo); }
            // escolha feita no menu leve: segue direto, sem mostrar o menu de novo (a barra continua de onde o menu leve parou)
            else if (pedido == TelaAbertura.Escolha.Continuar) { tela = TelaDemo.Menu; menu.aoContinuar(); }
            else if (pedido == TelaAbertura.Escolha.Comecar || pedido == TelaAbertura.Escolha.ComecarDeNovo) { tela = TelaDemo.Menu; menu.aoComecar(); }
            else { menu.Mostrar(true, false, !string.IsNullOrEmpty(estado.nome)); tela = TelaDemo.Menu; }
        }''', '''                Interativos.Colecionavel("rabiola_colorida", Chao(lojaPipas + new Vector3(3.2f, 0f, 0.9f)), _ => ColetarEquip("col_rabiola", "Rabiola nível 2", e => Equip.CriarItem(e, "rabiola", 2, "colecionavel")));
        }''')
s = rep(s, '''                bool shOk = Mundo.AquecerShaders.Passo(); float pSh = Mundo.AquecerShaders.Progresso;''',
        '''                // 06/11/2026 (PP): os shaders aquecidos são os da cidade — no quarto do Prólogo ficam para a carga da cidade
                bool shOk = NoQuarto || Mundo.AquecerShaders.Passo(); float pSh = NoQuarto ? 1f : Mundo.AquecerShaders.Progresso;''')
s = rep(s, '''        void Reiniciar()
        {
            EstadoDemo.Apagar();
            Time.timeScale = 1f;
            irDiretoParaCriacao = true;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }''', '''        void Reiniciar()
        {
            EstadoDemo.Apagar();
            Time.timeScale = 1f;
            irDiretoParaCriacao = true;
            // 06/11/2026 (PP): jogo novo começa no quarto do Prólogo, que é uma cena própria (a cidade sai da memória)
            if (TelaAbertura.QuartoNoBuild) SceneManager.LoadScene(TelaAbertura.QUARTO);
            else SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }''')
gravar('JogoDemo.cs', s)
print('ok')

# ------------------------------------------------------------------ cutscenes: gancho de teste para pular (percurso do quarto)
s = abrir('JogoCutscene.cs')
s = rep(s, '''        const float SEGURAR_ESC_PULAR = 1f;''', '''        const float SEGURAR_ESC_PULAR = 1f;
        /// <summary>06/11/2026 (PP): teste automático (-teste-quarto, editor) — as cutscenes pulam como se o Esc fosse segurado.</summary>
        public static bool PularCutscenesTeste;''')
s = rep(s, '''                if (segurando >= SEGURAR_ESC_PULAR) break;''', '''                if (segurando >= SEGURAR_ESC_PULAR || PularCutscenesTeste) break;''')
gravar('JogoCutscene.cs', s)
s = abrir('JogoCutscenesIntro.cs')
s = rep(s, '''                    if (segurando >= SEGURAR_ESC_PULAR) { pulou = true; break; }''', '''                    if (segurando >= SEGURAR_ESC_PULAR || PularCutscenesTeste) { pulou = true; break; }''')
gravar('JogoCutscenesIntro.cs', s)
print('ok cutscenes')

# ------------------------------------------------------------------ ganchos do teste do quarto (TesteQuarto.cs)
s = abrir('JogoPrologo.cs')
s = rep(s, '''        /// <summary>Estado levado do quarto para a cidade (uma vez; depois null).</summary>''', '''        /// <summary>Teste (-teste-quarto): o jogador está numa sala do Prólogo, na cena do quarto.</summary>
        internal bool TesteNoQuarto => NoQuarto && salaPrologo != null && salaPrologo.gameObject.activeInHierarchy && tela == TelaDemo.Jogo;
        /// <summary>Teste: o Prólogo continua na cidade, já fora do quarto, com o jogo na tela.</summary>
        internal bool TesteNaRua => !NoQuarto && salaPrologo == null && tela == TelaDemo.Jogo && telaCarregando != null && !telaCarregando.Aberta;
        /// <summary>Teste: sai pela porta como depois do apelido e da cutscene P3.</summary>
        internal void TesteSairDoQuarto() { fragEspelho = fragRoupa = fragCaderno = vozChamou = portaLiberada = true; EncerrarPassosQuarto(); SairParaORuaDepoisDoVideo(); }
        /// <summary>Teste: pausa → Menu inicial.</summary>
        internal void TesteVoltarAoMenu() => VoltarAoMenuInicial();

        /// <summary>Estado levado do quarto para a cidade (uma vez; depois null).</summary>''')
gravar('JogoPrologo.cs', s)
print('ok ganchos jogo')

# ------------------------------------------------------------------ sistemas da cidade que também valiam dentro do quarto
s = abrir('JogoPrologo.cs')
s = rep(s, '''        /// <summary>Estado levado do quarto para a cidade (uma vez; depois null).</summary>''', '''        /// <summary>
        /// Na cidade estes sistemas também agiam dentro do quarto e fazem parte do que se vê e se ouve nele: o ciclo de dia e noite
        /// (luz ambiente, reflexo, exposição e balanço de branco do pós), os sons (ambiente e passos pelo chão) e a montagem do
        /// jogador/câmera do GTA4 (tremor, desfoque, clima, movimento). Na cena do quarto eles nascem aqui, iguais, uma vez.
        /// </summary>
        void SistemasDoQuarto()
        {
            if (CicloDiaNoite.Instancia == null) new GameObject("CicloDiaNoite").AddComponent<CicloDiaNoite>();
            if (FindFirstObjectByType<Audio.SonsCidade>() == null && Audio.BancoSons.Atual != null) new GameObject("SonsCidade").AddComponent<Audio.SonsCidade>();
            if (GTA4.MontagemJogadorMundo.Ligado && FindFirstObjectByType<GTA4.MontagemJogadorMundo>() == null) new GameObject("GTA4_JogadorMundo").AddComponent<GTA4.MontagemJogadorMundo>();
        }

        /// <summary>Estado levado do quarto para a cidade (uma vez; depois null).</summary>''')
gravar('JogoPrologo.cs', s)
s = abrir('Jogo.cs')
s = rep(s, '''            IniciarPercursoSePedido();   // 04/11/2026: -percurso = teste de desempenho repetível (JogoPercurso.cs)''', '''            IniciarPercursoSePedido();   // 04/11/2026: -percurso = teste de desempenho repetível (JogoPercurso.cs)
            if (NoQuarto) SistemasDoQuarto();   // 06/11/2026 (PP): dia/noite, sons e câmera/jogador do GTA4, como na cidade''')
gravar('Jogo.cs', s)
print('ok sistemas')
