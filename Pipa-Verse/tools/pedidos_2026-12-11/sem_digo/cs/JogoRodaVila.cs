using System.Collections;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using PipaVerse.Demo;
using PipaVerse.Historia;
using PipaVerse.Online;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// 09/12/2026 (Eduardo: "Agora vamos criar missões para o jogo tanto modo historia quanto modo online, tu vai fazer exatamente o que
    /// ta descrito neste html" — Pipa_Verso_Implementacao_Tutorial_e_Missoes_Otavio.html, v1.0): o arco "A roda da Vila", 6 missões
    /// solo com um único Otávio (NPC 01). Aqui fica o que é comum às seis:
    ///  • o Otávio: um só por jogo, criado no ponto do próximo encontro, com o "!" em cima da cabeça quando tem missão para o jogador;
    ///    "E  falar com o Otávio" apresenta a missão (fala + cartão com a recompensa) e aceitar começa; "Agora não" adia;
    ///  • cada conclusão libera só a próxima: o mesmo Otávio vai para o próximo encontro e o "!" aparece lá;
    ///  • missão aceita fica "em andamento" no save com o último objetivo concluído: sair da área (ou entrar numa loja) pausa, e falar
    ///    com ele de novo retoma dali (o duelo da M01 recomeça com o placar zerado);
    ///  • recompensa uma vez por missão por jogador: no Modo História pela Carteira (id "missao:roda_vila:N") + a lista "pagas"; no
    ///    Online o servidor confere e paga (missoes.ts, mesmo id) e devolve saldo, itens, equipamento e o progresso;
    ///  • durante as missões e o tutorial a pipa do jogador sai do combate da molecada (Missao.jogadorForaDoCombate).
    /// As missões estão em JogoRodaVilaDuelo/Vento/Estampa/Convites/Posicoes/Ceu.cs; o tutorial em JogoTutorialDigo.cs.
    /// </summary>
    public partial class Jogo
    {
        EstadoRodaVila RV => estado?.rodaVila;
        PersonagemMovel otavio;
        Rival otavioRival;
        ExclamacaoMissao otavioExcl;
        Interativo falarOtavio;
        EscolhaUI escolhaRoda;
        /// <summary>A pipa do Otávio no ar (o PilotarOtavio passa a pipa e o Rival a cada quadro).</summary>
        bool otavioVoa;
        /// <summary>IA do duelo (só no relô); fora dele o Otávio só empina.</summary>
        IaDueloPipa otavioIa;
        /// <summary>A pipa que o Rival do Otávio "vê" (a do jogador no duelo; null fora dele).</summary>
        Pipa otavioAlvo;
        /// <summary>Missão do arco rodando agora (0 = nenhuma).</summary>
        int rodaMissao;
        Coroutine rodaCo;
        bool rodaLigada, conversandoOtavio;
        Vector3 rodaAreaCentro; float rodaAreaRaio;
        /// <summary>Objetos de cena da missão (NPCs, bike, fitas, prévias): somem no fim ou na pausa.</summary>
        readonly List<GameObject> rodaObjetos = new List<GameObject>();
        /// <summary>Pipas de NPC da missão atual (somem no fim ou na pausa).</summary>
        readonly List<Pipa> rodaPipas = new List<Pipa>();
        const string MARCA_RODA = "roda_vila";
        string marcaRodaAntes = "";
        float proximoOtavio;
        static readonly Color CorOtavio = new Color(0.16f, 0.42f, 0.95f);

        /// <summary>Tutorial do Digo, duelo ou missão do arco: corte/enrosco não cobra linha nem vira pipa caída no mapa (JogoEquipamento.AtualizarPipaCaidaNoMapa):
        /// o jogador relança ali mesmo.</summary>
        public bool RodaSemPerdaDeCorte => tutorialDigoAtivo || dueloAtivo || rodaMissao != 0;

        /// <summary>Liga o arco (chamado com os marcadores de missão, na história e no online).</summary>
        void LigarRodaVila()
        {
            if (rodaLigada) return;
            rodaLigada = true;
            if (estado != null && RodaVila.Migrar(estado)) estado.Salvar();
            StartCoroutine(LacoRodaVila());
            StartCoroutine(PilotarOtavio());
        }

        IEnumerator LacoRodaVila()
        {
            var espera = new WaitForSeconds(0.25f);
            while (true)
            {
                yield return espera;
                try { AtualizarRodaVila(); }
                catch (System.Exception e) { Debug.LogException(e); }
            }
        }

        EscolhaUI EscolhaRoda()
        {
            if (escolhaRoda == null) { escolhaRoda = gameObject.AddComponent<EscolhaUI>(); escolhaRoda.Configurar(hud.canvas, entrada); }
            return escolhaRoda;
        }

        void AtualizarRodaVila()
        {
            var r = RV;
            if (r == null || estado == null || jogador == null) return;
            if (!r.iniciado && RodaVila.Migrar(estado)) estado.Salvar();   // estado trocado (jogo novo, online carregado depois)
            bool mundo = tela == TelaDemo.Jogo && !emPrologo;
            AtualizarTreinoDigo(mundo);
            AtualizarMarcasDigo(mundo);   // 11/12/2026: tutorial e relô do Digo marcados no mapa (JogoDesafioDigo.cs)
            int m = RodaVila.Liberada(r);
            bool arcoFeito = r.etapa > RodaVila.MISSOES;
            if (m == 0 && !arcoFeito)
            {
                // jogo novo (antes do tutorial) ou estado zerado: sem Otávio
                if (otavio != null && rodaMissao == 0) TirarOtavio();
                MostrarMarcaRoda(false, 0);
                return;
            }
            if (!mundo) { MostrarMarcaRoda(false, 0); if (otavioExcl != null) otavioExcl.mostrar = false; return; }
            if (otavio == null && Time.time >= proximoOtavio)
            {
                proximoOtavio = Time.time + 10f;   // ficha faltando: tenta de novo daqui a pouco, sem encher o Console
                CriarOtavio(arcoFeito ? RodaVila.Encontro(RodaVila.MISSOES, r) : PontoEncontroAtual(), arcoFeito || m == 1);
            }
            if (otavio == null) return;
            if (rodaMissao != 0)
            {
                ConferirAreaRoda();
                MostrarMarcaRoda(false, 0);
                if (otavioExcl != null) otavioExcl.mostrar = false;
                if (falarOtavio != null) falarOtavio.ativo = false;
                return;
            }
            bool livre = !MotorHistoria.EmMissao && !MotorHistoria.EmCena && !DentroDeLoja && !dialogo.Ativo && !EscolhaUI.AlgumaAtiva && !tutorialDigoAtivo;
            bool temMissao = m != 0;
            if (otavioExcl != null) otavioExcl.mostrar = temMissao && livre;
            if (falarOtavio != null) falarOtavio.ativo = temMissao && livre && !conversandoOtavio;
            MostrarMarcaRoda(temMissao && livre, m);
        }

        /// <summary>Onde o Otávio espera agora (encontro gravado; senão o da missão liberada).</summary>
        Vector3 PontoEncontroAtual()
        {
            var r = RV;
            return r != null && r.temEncontro ? r.encontro : RodaVila.Encontro(Mathf.Max(1, r != null ? r.etapa : 1), r);
        }

        /// <summary>O "!" no GPS (e a linha na lista de missões do mapa) enquanto a missão espera o jogador.</summary>
        void MostrarMarcaRoda(bool mostrar, int m)
        {
            string chave = mostrar && otavio != null ? m + "|" + Mathf.RoundToInt(otavio.transform.position.x) + "|" + Mathf.RoundToInt(otavio.transform.position.z) : "";
            if (chave == marcaRodaAntes) return;
            marcaRodaAntes = chave;
            if (gps == null) return;
            if (!mostrar || otavio == null) { gps.RemoverMarcador(MARCA_RODA); return; }
            gps.MarcadorMissao(MARCA_RODA, $"{RodaVila.ARCO} · {RodaVila.Titulo(m)} · fale com o Otávio", "secundaria", otavio.transform.position, "!");
        }

        /// <summary>Linha da lista de missões do mapa (JogoMarcadores).</summary>
        List<string> LinhasRodaVila()
        {
            var l = new List<string>();
            var r = RV; if (r == null) return l;
            int m = RodaVila.Liberada(r);
            if (m == 0) return l;
            string onde = rodaMissao != 0 ? "em andamento" : r.emAndamento ? "pausada · fale com o Otávio" : "fale com o Otávio (!)";
            l.Add($"{RodaVila.ARCO} — {RodaVila.Codigo(m)} {RodaVila.Titulo(m)} · {onde}");
            return l;
        }

        // ---------------------------------------------------------------- o Otávio (um só)
        /// <summary>NPC com ficha Genies (como as crianças da história), sem depender da Missao: nome do objeto = nome do orador do diálogo.</summary>
        PersonagemMovel CriarNpcRoda(string ficha, string nome, Vector3 pos)
        {
            var velho = GameObject.Find(nome); if (velho != null) Destroy(velho);
            var txt = Resources.Load<TextAsset>("GeniesNpcs/" + ficha);
            if (txt == null) { Debug.LogError("[RodaVila] falta Resources/GeniesNpcs/" + ficha); return null; }
            var g = AvatarProprio.MontadorAvatar.Montar(txt.text, nome, null, false);
            if (g == null) return null;
            g.name = nome;
            g.layer = Tri.CamadaMoradores;
            g.transform.position = pos;
            var vis = Resources.Load<TextAsset>("GeniesNpcs/" + ficha + "_visual");
            if (vis != null) Avatares.NpcsGenies.AplicarVisual(g.transform, g.GetComponentInChildren<Animator>(), JsonUtility.FromJson<Avatares.NpcsGenies.Visual>(vis.text));
            var pj = jogador.GetComponent<Personagem>();
            var pers = g.AddComponent<Personagem>();
            if (pj != null) pers.Reconfigurar(pj.clipes, pj.metaJson, "idle_peso");
            var m = g.AddComponent<PersonagemMovel>();
            m.Configurar();
            Objetos.Carretel(g.transform, missao != null ? missao.carretel?.Invoke() : null);
            return m;
        }

        /// <summary>Pipa de NPC da roda: a quadrada da história tingida, nível 1 em tudo (linha, carretel de 50 m), sem cortar ninguém.</summary>
        Pipa PipaNpcRoda(string dono, Color cor)
        {
            var kite = new Pipa(vento, cor) { owner = dono, tail = true };
            PipasModelos.AplicarNpc(kite, new PipasModelos.EscolhaNpc { modelo = PipasModelos.Distribuicao.quadradaHistoria, tingir = true,
                cor = cor, rabiolaA = cor, rabiolaB = new Color(0.98f, 0.97f, 0.94f) });
            kite.CoresRabiola(cor, new Color(0.98f, 0.97f, 0.94f));
            kite.canCutLines = false; kite.canBeCut = false;
            kite.nivelLinha = 1; kite.maxLine = 50f;   // nível 1: carretel latinha com 50 m (Equip.capacidade[1])
            return kite;
        }

        void CriarOtavio(Vector3 pos, bool empinando)
        {
            pos = NoNavMesh(pos, 8f);
            string ficha = Resources.Load<TextAsset>("GeniesNpcs/" + RodaVila.FICHA_OTAVIO) != null ? RodaVila.FICHA_OTAVIO : RodaVila.FICHA_OTAVIO_RESERVA;
            otavio = CriarNpcRoda(ficha, RodaVila.OTAVIO, pos);
            if (otavio == null) return;
            // 11/12/2026 (Eduardo: "troque o npc que ta como otavio hoje por esse ai"): o visual é o Otávio feito no Blender
            otavio.gameObject.AddComponent<Avatares.OtavioNovoVisual>();
            var p = otavio.GetComponent<Personagem>();
            var kite = PipaNpcRoda(RodaVila.OTAVIO, CorOtavio);
            otavioRival = new Rival(p, kite, vento) { aggression = 0f, assist = 10f, alcance = 22f, altura = 18f, desvio = 0f };
            otavio.gameObject.AddComponent<EmpinarComoJogador>().Configurar(otavioRival, otavio.transform);
            otavioExcl = otavio.gameObject.AddComponent<ExclamacaoMissao>();
            otavioExcl.mostrar = false;
            falarOtavio = Interativos.Criar("falar_otavio", pos + Vector3.up, "falar com o Otávio", 2.8f, FalarComOtavio);
            falarOtavio.transform.SetParent(otavio.transform, true);
            falarOtavio.ativo = false;
            otavio.OlharPara(pos + DirVento() * 3f);
            if (RV != null && RV.etapa >= RodaVila.MISSOES) AplicarEstampaOtavio();   // M06 e depois do arco: a estampa da M03
            OtavioEmpinar(empinando);
        }

        void TirarOtavio()
        {
            OtavioEmpinar(false);
            if (otavio != null) Destroy(otavio.gameObject);
            otavio = null; otavioRival = null; otavioExcl = null; falarOtavio = null; otavioIa = null; otavioAlvo = null;
            MostrarMarcaRoda(false, 0);
        }

        /// <summary>O Otávio empinando (o Rival anima e pilota) ou parado com a pipa guardada.</summary>
        void OtavioEmpinar(bool v)
        {
            if (otavio == null || otavioRival == null) return;
            if (v)
            {
                otavio.Parar(); otavio.travaAnim = true;
                otavioRival.esperarCeu = false;
                otavioVoa = true;
            }
            else
            {
                otavioVoa = false;
                otavioRival.kite.Sumir();
                otavio.travaAnim = false;
                otavio.GetComponent<Personagem>()?.Tocar("idle_peso", 0.2f);
            }
        }

        /// <summary>Leva o mesmo Otávio para outro ponto: andando se o jogador está perto, senão aparece lá (sem duplicar).</summary>
        void MoverOtavio(Vector3 destino, bool empinarLa)
        {
            if (otavio == null) return;
            destino = NoNavMesh(destino, 8f);
            if (Plano(otavio.transform.position - destino) < 4f)
            {
                // já está lá (M02→M03 no mesmo lugar, fim do arco na roda): não recolhe a pipa à toa
                if (empinarLa && !otavioVoa) OtavioEmpinar(true);
                else if (!empinarLa && otavioVoa) OtavioEmpinar(false);
                return;
            }
            OtavioEmpinar(false);
            bool perto = Vector3.Distance(jogador.Posicao, otavio.transform.position) < 35f && Vector3.Distance(destino, otavio.transform.position) < 90f;
            if (!perto)
            {
                if (otavio.agente != null && otavio.agente.isOnNavMesh) otavio.agente.Warp(destino); else otavio.transform.position = destino;
                otavio.OlharPara(destino + DirVento() * 3f);
                if (empinarLa) OtavioEmpinar(true);
                return;
            }
            var m = otavio;
            m.Ir(destino, 3f, () =>
            {
                if (m == null) return;
                m.OlharPara(jogador.Posicao);
                if (empinarLa && rodaMissao == 0) OtavioEmpinar(true);
            });
        }

        /// <summary>Pilota a pipa do Otávio a cada quadro (como as crianças da Vila na 2.5) e, no duelo, o combate e as falas.</summary>
        IEnumerator PilotarOtavio()
        {
            while (true)
            {
                yield return null;
                float dt = Time.deltaTime;
                PassoPilotosRoda(dt);
                try { AtualizarSeletorPerfil(); } catch (System.Exception e) { Debug.LogException(e); }   // F9 (teste): a tecla é lida a cada quadro
                if (otavio == null || otavioRival == null || !otavioVoa) continue;
                try
                {
                    if (otavioIa != null) otavioIa.Passo(dt, otavioAlvo, vento);
                    otavioRival.contact = dueloAtivo && combateRoda.EmContato(otavioRival.kite);
                    otavioRival.Update(dt, otavioAlvo);
                    otavioRival.kite.Update(dt, otavioRival.hand, otavioRival.controls);
                    if (dueloAtivo) PassoCombateDuelo(dt);
                    if (dialogo.Ativo && FalaAtual() == otavio.name)
                    {
                        var para = jogador.Posicao - otavio.transform.position; para.y = 0f;
                        if (para.sqrMagnitude > 1e-4f) otavio.transform.rotation = Quaternion.LookRotation(para);
                        otavioRival.model.alvoOlhar = jogador.Posicao + Vector3.up * 1.2f;
                    }
                }
                catch (System.Exception e) { Debug.LogException(e); }
            }
        }

        /// <summary>Empinadores da roda (M04–M06): cada um com o seu Rival, só empinando (sem alvo, sem combate).</summary>
        readonly List<Rival> pilotosRoda = new List<Rival>();

        void PassoPilotosRoda(float dt)
        {
            PassoPilotos(pilotosRoda, dt);
            PassoPilotos(pilotosFinal, dt);
        }

        static void PassoPilotos(List<Rival> lista, float dt)
        {
            for (int i = 0; i < lista.Count; i++)
            {
                var rv = lista[i];
                if (rv == null || rv.model == null) continue;
                try
                {
                    rv.contact = false;
                    rv.Update(dt, null);
                    rv.kite.Update(dt, rv.hand, rv.controls);
                }
                catch (System.Exception e) { Debug.LogException(e); }
            }
        }

        /// <summary>Fala solta em cima da cabeça (não segura o controle: usada no duelo).</summary>
        void FalaSoltaOtavio(string texto)
        {
            if (otavio == null || string.IsNullOrEmpty(texto)) return;
            UI.BalaoCartoon.Mostrar(otavio.transform, texto, 3.8f, RodaVila.OTAVIO);
        }

        /// <summary>Diálogo da missão (câmera no orador e cartão de baixo, como nas missões da história).</summary>
        IEnumerator FalarRoda(params Dialogo.Fala[] falas)
        {
            bool antes = MotorHistoria.EmCena;
            MotorHistoria.EmCena = true;
            yield return Falar(falas);
            MotorHistoria.EmCena = antes;
        }

        // ---------------------------------------------------------------- conversa: apresentar, aceitar, adiar, retomar
        void FalarComOtavio()
        {
            if (conversandoOtavio || dialogo.Ativo || rodaMissao != 0 || otavio == null) return;
            int m = RodaVila.Liberada(RV); if (m == 0) return;
            StartCoroutine(ConversaOtavio(m));
        }

        static string FalaConvite(int m)
        {
            switch (m)
            {
                case 1: return RodaVila.M01_CONVITE;
                case 2: return RodaVila.M02_INICIO;
                case 3: return RodaVila.M03_INICIO;
                case 4: return RodaVila.M04_INICIO;   // 10/12/2026: falas inventadas (o documento não tem)
                case 5: return RodaVila.M05_INICIO;
                case 6: return RodaVila.M06_INICIO;
                default: return null;
            }
        }

        static string ObjetivoMissao(int m)
        {
            switch (m)
            {
                case 1: return "Relô melhor de cinco: quem cortar três primeiro leva";
                case 2: return "Ache um lugar com saída para o vento e faça um voo de teste";
                case 3: return "Escolha a estampa da pipa da roda";
                case 4: return "Pegue a bike e chame as duas turmas para a roda";
                case 5: return "Ponha cada um num ponto de lançamento livre";
                default: return "Suba a pipa junto com o Otávio e abra a roda";
            }
        }

        static string TextoRecompensa(int m)
        {
            string t = $"{RodaVila.Coins[m]} Reelo Coins";
            if (m == 1) t += $" + Linha nível {RodaVila.NIVEL_LINHA_M01} ({Equip.Capacidade(RodaVila.NIVEL_LINHA_M01)} m)";
            else if (m == 3) t += " + a estampa escolhida";
            else if (m == 6) t += " + " + RodaVila.NOME_EMBLEMA;
            return t;
        }

        IEnumerator ConversaOtavio(int m)
        {
            conversandoOtavio = true;
            var r = RV;
            otavio.OlharPara(jogador.Posicao);
            bool retomar = r.emAndamento;
            string fala = FalaConvite(m);
            if (retomar) yield return FalarRoda(F(RodaVila.OTAVIO, RodaVila.OTAVIO_RETOMAR));
            else if (fala != null) yield return FalarRoda(F(RodaVila.OTAVIO, fala));
            int esc = -1;
            string cartao = $"{RodaVila.Codigo(m)} · {RodaVila.Titulo(m)} · {ObjetivoMissao(m)} · Recompensa: {TextoRecompensa(m)}";
            if (retomar) cartao = $"{RodaVila.Codigo(m)} · {RodaVila.Titulo(m)} · continuar de onde parou";
            EscolhaRoda().Perguntar(RodaVila.OTAVIO, cartao, new[] { retomar ? "Continuar" : "Aceitar", "Agora não" }, k => esc = k);
            while (esc < 0) yield return null;
            if (esc != 0) { conversandoOtavio = false; FalaSoltaOtavio(RodaVila.OTAVIO_ADIAR); yield break; }   // adiou: o "!" continua lá
            if (!retomar)
            {
                bool fim = !ModoJogo.Online, okSrv = true; string erroSrv = null;
                if (ModoJogo.Online) ChamarMissoes("missoes_aceitar", new JObject { ["missao"] = m }, _ => fim = true, e => { okSrv = false; erroSrv = e; fim = true; });
                while (!fim) yield return null;
                if (!okSrv) { hud.Toast(erroSrv, "ruim", 3.5f); conversandoOtavio = false; yield break; }
                r.emAndamento = true; r.objetivo = 0;
                estado.Salvar();
            }
            conversandoOtavio = false;
            ComecarMissaoRoda(m);
        }

        // ---------------------------------------------------------------- rodar, pausar, concluir
        void ComecarMissaoRoda(int m)
        {
            rodaMissao = m;
            if (otavioExcl != null) otavioExcl.mostrar = false;
            if (falarOtavio != null) falarOtavio.ativo = false;
            MostrarMarcaRoda(false, 0);
            if (missao != null) missao.jogadorForaDoCombate = true;
            rodaAreaCentro = otavio != null ? otavio.transform.position : jogador.Posicao; rodaAreaRaio = 90f;
            IEnumerator co;
            if (RV.objetivo >= 99) co = ConcluirMissaoRoda(m);   // tudo feito, faltou receber (o servidor recusou ou o jogo fechou)
            else switch (m)
            {
                case 1: co = MissaoDuelo(); break;
                case 2: co = MissaoVento(); break;
                case 3: co = MissaoEstampa(); break;
                case 4: co = MissaoConvites(); break;
                case 5: co = MissaoPosicoes(); break;
                default: co = MissaoCeu(); break;
            }
            hud.Toast($"{RodaVila.ARCO} · {RodaVila.Codigo(m)} · {RodaVila.Titulo(m)}", "neutro", 3.5f);
            rodaCo = StartCoroutine(RodarMissaoRoda(co));
        }

        IEnumerator RodarMissaoRoda(IEnumerator co) { yield return co; rodaCo = null; }

        /// <summary>Área da missão: sair dela (ou entrar numa loja) pausa (<see cref="PausarMissaoRoda"/>).</summary>
        void AreaRoda(Vector3 centro, float raio) { rodaAreaCentro = centro; rodaAreaRaio = raio; }

        void ConferirAreaRoda()
        {
            if (rodaMissao == 0 || conversandoOtavio) return;
            var d = jogador.Posicao - rodaAreaCentro; d.y = 0f;
            if (DentroDeLoja || (rodaAreaRaio > 0f && d.magnitude > rodaAreaRaio)) PausarMissaoRoda();
        }

        /// <summary>Jogador saiu no meio: a missão para; o que já foi feito fica no save (objetivo, convites...). A M01 volta a ficar
        /// disponível com o placar zerado. O Otávio volta para o encontro com o "!".</summary>
        void PausarMissaoRoda()
        {
            int m = rodaMissao;
            if (m == 0) return;
            if (rodaCo != null) { StopCoroutine(rodaCo); rodaCo = null; }
            var r = RV;
            if (m == 1)
            {
                r.emAndamento = false; r.objetivo = 0;
                hud.Toast("Você saiu do relô. Fale com o Otávio para tentar de novo (o placar volta a zero).", "neutro", 4.5f);
                SalvarProgressoRoda(m, true);
            }
            else
            {
                hud.Toast($"{RodaVila.Titulo(m)} pausada. Fale com o Otávio para continuar de onde parou.", "neutro", 4.5f);
                SalvarProgressoRoda(m, false);
            }
            FimMissaoRoda();
            MoverOtavio(PontoEncontroAtual(), m == 1);
        }

        /// <summary>Limpa a cena da missão (NPCs, bike, fitas, pipas de NPC, objetivos) e devolve o jogo livre.</summary>
        void FimMissaoRoda()
        {
            if (rodaMissao == 1 || dueloAtivo) FimDuelo();
            if (escolhaRoda != null && escolhaRoda.Ativa) escolhaRoda.Cancelar();
            LimparCenaRoda();
            rodaMissao = 0;
            if (missao != null) missao.jogadorForaDoCombate = false;
            hud.Objetivo("", false);
            hud.Dica("");
            gps?.Limpar();
            marcaRodaAntes = "~";   // o "!" volta no próximo laço
        }

        void LimparCenaRoda()
        {
            foreach (var k in rodaPipas) if (k != null) k.Sumir();
            rodaPipas.Clear();
            foreach (var g in rodaObjetos) if (g != null) Destroy(g);
            rodaObjetos.Clear();
            pilotosRoda.Clear();
            foreach (var l in rotulosRoda) if (l != null) rotulos.Remove(l);
            rotulosRoda.Clear();
            if (previaEstampa != null) { previaEstampa.Sumir(); previaEstampa = null; }
        }

        /// <summary>Guarda o progresso da missão (save local; no online também no servidor). <paramref name="desistiu"/> = a M01 parou.</summary>
        void SalvarProgressoRoda(int m, bool desistiu)
        {
            estado.Salvar();
            if (!ModoJogo.Online) return;
            var r = RV;
            var p = new JObject { ["missao"] = m, ["objetivo"] = r.objetivo, ["parou"] = desistiu };
            if (r.temPontoRoda) p["pontoRoda"] = Vetor(r.pontoRoda);
            if (!string.IsNullOrEmpty(r.estampa)) p["estampa"] = r.estampa;
            p["convites"] = new JArray(r.convite1, r.convite2);
            var ps = new JArray(); foreach (var v in r.posicoes) ps.Add(Vetor(v)); p["posicoes"] = ps;
            ChamarMissoes("missoes_progresso", p, null, e => Debug.LogWarning("[RodaVila] progresso no servidor: " + e));
        }

        static JObject Vetor(Vector3 v) => new JObject { ["x"] = Mathf.Round(v.x * 100f) / 100f, ["y"] = Mathf.Round(v.y * 100f) / 100f, ["z"] = Mathf.Round(v.z * 100f) / 100f };

        /// <summary>
        /// Missão cumprida: paga (uma vez), libera só a próxima, leva o Otávio ao próximo encontro e devolve o jogo livre. No online
        /// quem confere e paga é o servidor (missoes_concluir); se ele recusar, a missão fica no último objetivo e falar com o Otávio
        /// tenta de novo.
        /// </summary>
        IEnumerator ConcluirMissaoRoda(int m)
        {
            var r = RV;
            r.objetivo = 99;   // tudo feito: só falta receber
            estado.Salvar();
            string extra = "";
            bool primeiraVez = !r.pagas.Contains(m);
            if (primeiraVez && m == 1) extra = $" · Linha nível {RodaVila.NIVEL_LINHA_M01} ({Equip.Capacidade(RodaVila.NIVEL_LINHA_M01)} m)";
            else if (primeiraVez && m == 3 && RodaVila.EhEstampa(r.estampa)) extra = " · Estampa " + RodaVila.EstampaDe(r.estampa).nome + " (bag, pipas)";
            else if (primeiraVez && m == 6) extra = " · " + RodaVila.NOME_EMBLEMA;
            if (ModoJogo.Online)
            {
                bool fim = false, okSrv = false; string erroSrv = null; JToken resp = null;
                var p = new JObject { ["missao"] = m, ["pedidoId"] = "" };
                if (r.temPontoRoda) p["pontoRoda"] = Vetor(r.pontoRoda);
                if (!string.IsNullOrEmpty(r.estampa)) p["estampa"] = r.estampa;
                p["convites"] = new JArray(r.convite1, r.convite2);
                var ps = new JArray(); foreach (var v in r.posicoes) ps.Add(Vetor(v)); p["posicoes"] = ps;
                ChamarMissoes("missoes_concluir", p, x => { resp = x; okSrv = true; fim = true; }, e => { erroSrv = e; fim = true; });
                while (!fim) yield return null;
                if (!okSrv)
                {
                    hud.Toast(erroSrv + " Fale com o Otávio para tentar receber de novo.", "ruim", 4.5f);
                    FimMissaoRoda();
                    yield break;
                }
                LojaServidor.Aplicar(estado, resp);   // saldo, itens, equipamento e o progresso (rodaVila)
                estado.Salvar();
                if ((bool?)resp?["pago"] == true) Audio.SonsCidade.Moedas();
            }
            else
            {
                if (primeiraVez)
                {
                    if (m == 1)
                    {
                        // 10/12/2026: só a linha nível 2 (os carretéis vão ser reformulados)
                        string onde = Equip.LocalParaNovo(estado.equip, "linha");
                        Equip.CriarItem(estado.equip, "linha", RodaVila.NIVEL_LINHA_M01, RodaVila.ORIGEM, onde);
                        extra += onde == "bag" ? " na bag" : " no baú do quarto";
                    }
                    else if (m == 3 && RodaVila.EhEstampa(r.estampa))
                    {
                        estado.equip.skins ??= new List<string>();
                        if (!estado.equip.skins.Contains(r.estampa)) estado.equip.skins.Add(r.estampa);
                    }
                    else if (m == 6 && !estado.itens.Contains(RodaVila.EMBLEMA)) estado.itens.Add(RodaVila.EMBLEMA);
                    r.pagas.Add(m);
                }
                AvancarRoda(r, m);
                // as moedas pela Carteira (id único): mesmo se o jogo fechar no meio, nunca paga duas vezes
                if (Carteira.Aplicar(estado, RodaVila.IdPagamento(m), RodaVila.Coins[m], 0)) Audio.SonsCidade.Moedas();
                else estado.Salvar();
            }
            hud.Moedas(estado.reeloCoins, estado.reeloRubis);
            hud.Toast($"Missão concluída · {RodaVila.Titulo(m)} · +{RodaVila.Coins[m]} Reelo Coins{extra}", "bom", 5f);
            FimMissaoRoda();
            // o mesmo Otávio vai para o próximo encontro (o "!" aparece lá); no fim do arco ele fica empinando na roda
            if (r.etapa <= RodaVila.MISSOES) MoverOtavio(PontoEncontroAtual(), r.etapa == 1);
            else MoverOtavio(RodaVila.Encontro(RodaVila.MISSOES, r), true);
        }

        /// <summary>Conclusão no save local: a missão entra nas concluídas e só a próxima fica liberada, com o próximo encontro.</summary>
        static void AvancarRoda(EstadoRodaVila r, int m)
        {
            if (!r.concluidas.Contains(m)) r.concluidas.Add(m);
            r.etapa = Mathf.Max(r.etapa, m + 1);
            r.emAndamento = false; r.objetivo = 0;
            if (r.etapa <= RodaVila.MISSOES) { r.encontro = RodaVila.Encontro(r.etapa, r); r.temEncontro = true; }
        }

        /// <summary>Chama uma rota das missões no servidor (online).</summary>
        void ChamarMissoes(string rota, JObject pedido, System.Action<JToken> ok, System.Action<string> falha)
        {
            LojaServidor.Chamar(rota, pedido, r =>
            {
                if (this == null) return;
                if (r is JObject o && o["rodaVila"] is JObject rv && estado != null) { RodaVila.AplicarDoServidor(estado, rv); estado.Salvar(); }
                ok?.Invoke(r);
            }, e => { if (this != null) falha?.Invoke(e); });
        }
    }
}
