using System.Collections;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using PipaVerse.Demo;
using PipaVerse.Diarias;
using PipaVerse.Historia;
using UnityEngine;
using UnityEngine.AI;

namespace PipaVerse
{
    /// <summary>
    /// Missões diárias (Pipaverso-Missoes-Diarias.html + Bíblia Mestra Parte 2, que manda no calendário, no recebimento, na expiração
    /// e na progressão). Regras em Diarias/RegrasDiarias.cs (as mesmas do servidor online); aqui fica o que o jogador vê e faz:
    ///  - a Dona Cida na frente da G132 (marcador "dona_cida"), com o pedido do dia, a prévia da peça e a entrega;
    ///  - as sete tarefas (roupa na Reelo Wear, gato nas vielas, recado ao Seu Antônio no Centro, cachorro e Lucas na Praça do
    ///    Vento, bicicleta na Reelo Bikes, chave perto da casa), uma por dia da semana;
    ///  - o objetivo dos 10 cortes no mundo aberto (+100 Coins no 10º) e as linhas na lista de missões do mapa;
    ///  - a limpeza à meia-noite de Brasília (roupa/chave saem da bag, gato/cachorro/Lucas/bicicleta voltam).
    /// Configuração (fichas das NPCs): Resources/Historia/diarias.json.
    /// </summary>
    public partial class Jogo
    {
        const string ITEM_ROUPA = "missao_roupa_cida", ITEM_CHAVE = "missao_chave_cida";
        const float PERTO_DA_CIDA = 4.5f;

        class ConfigDiarias
        {
            public string fichaCida = "moradora_alegre", fichaAntonio = "seu_ze__idoso", fichaLucas = "crianca_na_amarelinha_1", corGato = "Laranjado";
            public float[] centroReelo = { 371f, 371.5f }, pracaDoVento = { 771f, 40f };
            public List<string> requer = new List<string> { "cap02" };
        }

        ConfigDiarias cfgDiarias;
        bool diariasLigadas;
        Vector3 casaCida;
        PersonagemMovel donaCida;
        Interativo falarCida;
        EscolhaUI escolhaDiarias;
        bool conversandoCida;
        // objetos da tarefa de hoje (somem na entrega ou na virada)
        readonly List<GameObject> objetosDiaria = new List<GameObject>();
        PersonagemMovel antonio, lucas;
        Cachorro caoCida;
        GatoMissao gatoCida;
        Bicicleta bikeCida;
        string tarefaMontada = "";

        EstadoDiarias D => estado.diarias;

        // ------------------------------------------------------------ ligar
        void LigarDiarias()
        {
            if (diariasLigadas || estado == null) return;
            diariasLigadas = true;
            cfgDiarias = new ConfigDiarias();
            var ta = Resources.Load<TextAsset>("Historia/diarias");
            if (ta != null) { try { JsonUtility.FromJsonOverwrite(ta.text, cfgDiarias); } catch (System.Exception e) { Debug.LogWarning("[Diárias] diarias.json: " + e.Message); } }
            estado.diarias ??= new EstadoDiarias();
            // itens de missão na bag (Bíblia: "Roupa da Dona Cida — Item de missão"); fora da lista fixa do catálogo
            if (Catalogo.De(ITEM_ROUPA) == null) Catalogo.Itens.Add(new Catalogo.Item { id = ITEM_ROUPA, nome = "Roupa da Dona Cida", tipo = "missao", preco = 0, descricao = "Roupa da Dona Cida — Item de missão" });
            if (Catalogo.De(ITEM_CHAVE) == null) Catalogo.Itens.Add(new Catalogo.Item { id = ITEM_CHAVE, nome = "Chave da Dona Cida", tipo = "missao", preco = 0, descricao = "Chave da Dona Cida — Item de missão" });
            var p = PontoHistoria(new JArray(-45.8f, 56.0f));
            foreach (var m in marcadoresMissao) if (m.id == "dona_cida") p = m.pos;
            casaCida = ChaoDaRua(p ?? new Vector3(-45.8f, 0.16f, 56f));
            // 10 cortes no mundo aberto: o corte da molecada da cidade (Missao.PassoLivre) fora das missões da história e das lojas
            var antes = missao.aoJogadorCortar;
            missao.aoJogadorCortar = () => { antes?.Invoke(); CorteNoMundoAberto(); };
            StartCoroutine(LacoDiarias());
        }

        /// <summary>O chão mais baixo debaixo do ponto (28/10/2026, teste em Play: o ponto do marcador vinha em cima do toldo da
        /// G132 e a Dona Cida nascia na laje). A calçada é o último chão que o raio encontra.</summary>
        static Vector3 ChaoDaRua(Vector3 p)
        {
            var hits = Physics.RaycastAll(p + Vector3.up * 1f, Vector3.down, 8f, ~0, QueryTriggerInteraction.Ignore);
            float y = p.y; bool achou = false;
            foreach (var h in hits) if (!achou || h.point.y < y) { y = h.point.y; achou = true; }
            var q = new Vector3(p.x, y, p.z);
            return NavMesh.SamplePosition(q, out var n, 1.5f, NavMesh.AllAreas) ? n.position : q;
        }

        bool DiariasLiberadas => estado?.campanha != null && cfgDiarias.requer.TrueForAll(Feito) && tela == TelaDemo.Jogo && !emPrologo;

        IEnumerator LacoDiarias()
        {
            while (true)
            {
                yield return new WaitForSeconds(0.5f);
                if (estado == null || estado.diarias == null) continue;
                if (RegrasDiarias.Virar(D, RegrasDiarias.Hoje()))
                {
                    LimparTarefaDiaria();
                    hud.Toast("A ajuda à Dona Cida de ontem não foi concluída e expirou.", "neutro", 4f);
                }
                if (D.dia != 0 && tarefaMontada != "" && tarefaMontada != TarefaHoje.id) LimparTarefaDiaria();
                if (!DiariasLiberadas) { if (donaCida != null) donaCida.gameObject.SetActive(false); gps?.RemoverMarcador(MARCA_ALVO); continue; }
                if (donaCida == null) CriarDonaCida();
                else if (!donaCida.gameObject.activeSelf) donaCida.gameObject.SetActive(true);
                if (falarCida != null) falarCida.ativo = !MotorHistoria.EmMissao && !DentroDeLoja && !conversandoCida;
                // tarefa aceita e ainda não entregue: monta os objetos dela (também ao voltar ao jogo depois de sair)
                if (D.aceita && !D.entregue && tarefaMontada == "") MontarTarefaDiaria();
                AtualizarTarefaDiaria();
                AtualizarBoasVindas();   // 01/12/2026 (Modo Online): missão de boas-vindas da mochila (JogoBoasVindas.cs)
            }
        }

        RegrasDiarias.Tarefa TarefaHoje => RegrasDiarias.TarefaDe(D.dia);

        // ------------------------------------------------------------ cortes
        void CorteNoMundoAberto()
        {
            if (estado?.diarias == null || MotorHistoria.EmMissao || DentroDeLoja) return;
            RegrasDiarias.Virar(D, RegrasDiarias.Hoje());
            int bonus = RegrasDiarias.ContarCorte(D, true);
            if (bonus > 0)
            {
                estado.reeloCoins += bonus;
                hud.Moedas(estado.reeloCoins, estado.reeloRubis);
                hud.Toast($"Objetivo diário concluído — +{bonus} Coins", "bom", 3.5f);
                Audio.SonsCidade.Moedas();
            }
            estado.Salvar();
        }

        /// <summary>Linhas da lista de missões do mapa (JogoMarcadores): cortes do dia e a ajuda à Dona Cida.</summary>
        List<string> LinhasDiarias()
        {
            var l = new List<string>();
            if (estado?.diarias == null || cfgDiarias == null || !cfgDiarias.requer.TrueForAll(Feito)) return l;
            if (BoasVindasPendente) l.Add(LinhaBoasVindas());   // 01/12/2026 (Modo Online)
            int c = Mathf.Min(D.dia == RegrasDiarias.Hoje() ? D.cortes : 0, RegrasDiarias.CortesPorDia);
            l.Add(c >= RegrasDiarias.CortesPorDia ? "Cortes no mundo aberto — 10/10 · concluído" : $"Cortes no mundo aberto — {c}/{RegrasDiarias.CortesPorDia}");
            int feitas = 0; foreach (var f in D.feitasSemana) if (f) feitas++;
            var t = TarefaHoje;
            string onde = D.entregue ? "próxima ajuda amanhã" : D.feita ? "volte e fale com a Dona Cida" : D.aceita ? t.objetivo : "fale com a Dona Cida";
            l.Add($"Ajuda à Dona Cida — {feitas}/7 · {onde}");
            return l;
        }

        // ------------------------------------------------------------ Dona Cida
        PersonagemMovel CriarNpcDiaria(string ficha, string nome, Vector3 pos)
        {
            var velho = GameObject.Find(nome); if (velho != null) Destroy(velho);
            var txt = Resources.Load<TextAsset>("GeniesNpcs/" + ficha);
            if (txt == null) { Debug.LogError("[Diárias] falta Resources/GeniesNpcs/" + ficha); return null; }
            var g = AvatarProprio.MontadorAvatar.Montar(txt.text, nome, null, false);
            if (g == null) return null;
            g.layer = Tri.CamadaMoradores;
            g.transform.position = pos;
            var vis = Resources.Load<TextAsset>("GeniesNpcs/" + ficha + "_visual");
            if (vis != null) Avatares.NpcsGenies.AplicarVisual(g.transform, g.GetComponentInChildren<Animator>(), JsonUtility.FromJson<Avatares.NpcsGenies.Visual>(vis.text));
            var pj = jogador.GetComponent<Personagem>();
            var pers = g.AddComponent<Personagem>();
            if (pj != null) pers.Reconfigurar(pj.clipes, pj.metaJson, "idle_peso");
            var m = g.AddComponent<PersonagemMovel>();
            m.Configurar();
            return m;
        }

        void CriarDonaCida()
        {
            donaCida = CriarNpcDiaria(cfgDiarias.fichaCida, "Dona Cida", casaCida);
            if (donaCida == null) return;
            donaCida.OlharPara(casaCida + Vector3.back * 3f);
            falarCida = Interativos.Criar("dona_cida", casaCida + Vector3.up * 1f, "falar com a Dona Cida", 2.6f, FalarComCida);
            falarCida.transform.SetParent(donaCida.transform, true);
            if (escolhaDiarias == null) { escolhaDiarias = gameObject.AddComponent<EscolhaUI>(); escolhaDiarias.Configurar(hud.canvas, entrada); }
        }

        static string NomePeca(string tipo, int nivel) => $"{Equip.NomeTipo(tipo)} nível {nivel}";

        void FalarComCida()
        {
            if (conversandoCida || dialogo.Ativo) return;
            RegrasDiarias.Virar(D, RegrasDiarias.Hoje());
            var t = TarefaHoje;
            donaCida?.OlharPara(jogador.Posicao);
            conversandoCida = true;
            System.Action fim = () => conversandoCida = false;
            if (BoasVindasPendente) { FalarBoasVindas(fim); return; }   // 01/12/2026 (Modo Online): primeiro a missão de boas-vindas
            if (D.entregue) { dialogo.Falar(fim, Dialogo.F("Dona Cida", "Obrigada pela ajuda de hoje! Amanhã tenho outro pedido.")); return; }
            if (D.aceita && D.feita) { EntregarParaCida(fim); return; }
            if (D.aceita) { dialogo.Falar(fim, Dialogo.F("Dona Cida", LembreteTarefa(t.id))); return; }
            // pedido do dia, com a prévia da peça (a pipa de domingo é surpresa: não aparece)
            dialogo.Falar(() =>
            {
                string premio = NomePeca(t.peca, RegrasDiarias.NivelPeca(D));
                escolhaDiarias.Perguntar("Dona Cida", $"Ajuda de {t.diaSemana} · Recompensa: {premio}", new[] { "Aceitar o pedido", "Agora não" }, k =>
                {
                    if (k == 0 && RegrasDiarias.PodeAceitar(D))
                    {
                        D.aceita = true; D.feita = false; D.etapa = "";
                        estado.Salvar();
                        MontarTarefaDiaria();
                        hud.Toast($"Ajuda à Dona Cida · {t.objetivo}", "neutro", 3.5f);
                    }
                    fim();
                });
            }, Dialogo.F("Dona Cida", PedidoTarefa(t.id)));
        }

        static string PedidoTarefa(string id)
        {
            switch (id)
            {
                case "roupa": return "Deixei uma roupa separada na loja, mas não consigo buscar hoje. Você pode pegar para mim?";
                case "gato": return "Meu gato saiu pelo portão e sumiu nas vielas. Você pode procurar e trazer ele de volta?";
                case "recado": return "Pode avisar o Seu Antônio que amanhã vou buscar minha encomenda? Depois volta para me contar se conseguiu falar com ele.";
                case "cachorro": return "Meu cachorro saiu e foi para a praça. Você pode procurar por lá e trazer ele para casa?";
                case "bicicleta": return "A bicicleta que deixei no conserto ficou pronta. Você pode buscar na bicicletaria e trazer aqui?";
                case "filho": return "Meu filho está na Praça do Vento e já está na hora de voltar. Você pode chamar ele e acompanhar até aqui?";
                default: return "Acho que minha chave caiu aqui perto. Você pode procurar e trazer para mim?";
            }
        }

        static string LembreteTarefa(string id)
        {
            switch (id)
            {
                case "roupa": return "A roupa está separada na Reelo Wear, é só pedir no balcão.";
                case "gato": return "Ele deve estar escondido aqui nas vielas.";
                case "recado": return "O Seu Antônio fica lá no Centro Reelo.";
                case "cachorro": return "Ele foi para a Praça do Vento, perto dos bancos.";
                case "bicicleta": return "A bicicleta está na Reelo Bikes, aqui da Vila.";
                case "filho": return "O Lucas está na Praça do Vento, perto dos bancos.";
                default: return "Ela caiu aqui perto, procura no chão.";
            }
        }

        static string FalaEntrega(string id, bool pipa)
        {
            switch (id)
            {
                case "roupa": return "Era essa mesmo! Obrigada por buscar. Tenho uma armação de pipa para você.";
                case "gato": return "Aí está você, danadinho! Obrigada por trazer meu gato. Esta vela de pipa é sua.";
                case "recado": return "Ótimo! Obrigada por avisar. Pode ficar com este cabresto.";
                case "cachorro": return "Olha quem voltou! Obrigada por cuidar dele. Separei uma rabiola para sua pipa.";
                case "bicicleta": return "Obrigada por buscar! Estes reforços de pipa são para você.";
                case "filho": return "Obrigada por chamar ele e trazer até aqui. Tenho uma linha de pipa para você.";
                default:
                    return pipa ? "Achou! Você me ajudou tanto nesses dias que preparei uma pipa para agradecer. Ela é sua! O carretel também é para você."
                                : "Achou! Obrigada. Este carretel é para você.";   // semana incompleta, sem a pipa (aprovada pelo Eduardo, 28/10)
            }
        }

        /// <summary>O que precisa estar com o jogador na entrega (o gato, o cachorro, o Lucas, a bicicleta, a roupa, a chave).</summary>
        /// <summary>Quem acompanha o jogador chegou com ele: perto da Dona Cida ou junto do jogador (que está falando com ela).
        /// 28/10/2026, teste em Play: atrás do jogador, o cachorro e o Lucas paravam a 4,5–4,6 m dela e a entrega falhava.</summary>
        bool Junto(Component c) => c != null && (Vector3.Distance(c.transform.position, casaCida) < PERTO_DA_CIDA
                                                 || Vector3.Distance(c.transform.position, jogador.Posicao) < JUNTO_DO_JOGADOR);
        const float JUNTO_DO_JOGADOR = 3.5f;

        string FaltaNaEntrega(string id)
        {
            switch (id)
            {
                case "roupa": return estado.Tem(ITEM_ROUPA) ? "" : "Cadê a roupa? Ela estava separada na Reelo Wear.";
                case "chave": return estado.Tem(ITEM_CHAVE) ? "" : "Cadê a chave? Procura aqui perto.";
                case "gato": return Junto(gatoCida) ? "" : "Cadê o gato? Traz ele aqui pertinho de mim.";
                case "cachorro": return Junto(caoCida) ? "" : "Cadê o cachorro? Traz ele aqui pertinho.";
                case "filho": return Junto(lucas) ? "" : "Cadê o Lucas? Ele tem que vir com você.";
                case "bicicleta": return bikeCida != null && Vector3.Distance(bikeCida.transform.position, casaCida) < PERTO_DA_CIDA + 1f ? "" : "Traz a bicicleta aqui na frente de casa.";
                default: return "";
            }
        }

        void EntregarParaCida(System.Action fim)
        {
            var t = TarefaHoje;
            string falta = FaltaNaEntrega(t.id);
            if (falta != "") { dialogo.Falar(fim, Dialogo.F("Dona Cida", falta)); return; }
            var r = RegrasDiarias.Entregar(D, estado.equip);
            if (!r.pago) { fim(); return; }
            estado.itens.Remove(ITEM_ROUPA); estado.itens.Remove(ITEM_CHAVE);   // a roupa e a chave saem da bag na entrega
            estado.Salvar();
            dialogo.Falar(() =>
            {
                var nomes = new List<string>();
                foreach (var it in r.recebidos) nomes.Add(it.tipo == "pipa" ? $"{it.nome} (nível {it.nivel})" : NomePeca(it.tipo, it.nivel));
                // 02/12/2026 (item 4): bag cheia = a pipa semanal foi para o baú do quarto
                hud.Toast("Recebido: " + string.Join(" + ", nomes) + (r.noBau ? ". " + Equip.MsgMochilaCheia : "") + " · próxima ajuda amanhã", "bom", 5f);
                LimparTarefaDiaria();
                fim();
            }, Dialogo.F("Dona Cida", FalaEntrega(t.id, r.pipaSemanal)));
        }

        // ------------------------------------------------------------ montar cada tarefa
        Vector3 NoChao(Vector3 desejado, Vector3 referencia, float raio = 20f) => ChaoAlcancavel.PontoAPe(desejado, referencia, raio);

        Vector3 BancoPerto(float[] centro, float raio)
        {
            var c = new Vector3(centro[0], 0f, centro[1]);
            c.y = AlturaChao(c.x, c.z);
            var lugar = LugaresCidade.Instancia != null ? LugaresCidade.Instancia.Escolher(LugaresCidade.Tipo.Banco, c, raio, new System.Random(D.dia)) : null;
            return lugar != null ? lugar.chegada : NoNavMesh(c);
        }

        /// <summary>O lugar mais perto do centro, na ordem dos tipos pedidos (o primeiro tipo que tiver um dentro do raio).</summary>
        LugaresCidade.Lugar LugarPerto(float[] centro, float raio, params LugaresCidade.Tipo[] tipos)
        {
            if (LugaresCidade.Instancia == null) return null;
            var c = new Vector3(centro[0], 0f, centro[1]); c.y = AlturaChao(c.x, c.z);
            foreach (var t in tipos)
            {
                var l = LugaresCidade.Instancia.Escolher(t, c, raio, new System.Random(D.dia));
                if (l != null) return l;
            }
            return null;
        }

        Interativo InterativoDiaria(string nome, Vector3 pos, string rotulo, float alcance, System.Action ao)
        {
            var i = Interativos.Criar("diaria_" + nome, pos, rotulo, alcance, ao);
            objetosDiaria.Add(i.gameObject);
            return i;
        }

        void MontarTarefaDiaria()
        {
            LimparObjetosDiaria();
            var t = TarefaHoje;
            tarefaMontada = t.id;
            switch (t.id)
            {
                case "roupa": MontarRoupa(); break;
                case "gato": MontarGato(); break;
                case "recado": MontarRecado(); break;
                case "cachorro": MontarCachorro(); break;
                case "bicicleta": MontarBicicleta(); break;
                case "filho": MontarFilho(); break;
                case "chave": MontarChave(); break;
            }
            hud.Objetivo(D.feita ? "Volte e fale com a Dona Cida" : t.objetivo);
        }

        void MarcarFeita(string objetivo)
        {
            D.feita = true;
            estado.Salvar();
            hud.Objetivo(objetivo);
            gps.MarcarMundo(casaCida);
        }

        // segunda: a roupa reservada na Reelo Wear (balcão, por dentro)
        Interativo pacoteRoupa;
        void MontarRoupa()
        {
            if (D.feita) { if (!estado.Tem(ITEM_ROUPA)) estado.Adicionar(ITEM_ROUPA); gps.MarcarMundo(casaCida); return; }
            gps.MarcarMundo(lojaRoupas);
            pacoteRoupa = InterativoDiaria("roupa", lojaRoupas, "pegar a roupa da Dona Cida", 1.8f, () =>
            {
                dialogo.Falar(() =>
                {
                    estado.Adicionar(ITEM_ROUPA);
                    hud.Toast("Roupa da Dona Cida — Item de missão (na bag)", "bom", 3f);
                    MarcarFeita("Leve a roupa para a Dona Cida");
                    if (pacoteRoupa != null) pacoteRoupa.ativo = false;
                }, Dialogo.F("Vendedora da loja de roupas", "A roupa dela está separada aqui. Pode levar."));
            });
            pacoteRoupa.ativo = false;   // só por dentro da loja (AtualizarTarefaDiaria põe no balcão)
        }

        // terça: o gato nas vielas
        void MontarGato()
        {
            var pf = Resources.Load<GameObject>("Animais/Gatos/Gato_" + cfgDiarias.corGato);
            if (pf == null) { Debug.LogError("[Diárias] falta o gato Gato_" + cfgDiarias.corGato); return; }
            var desejado = D.feita ? jogador.Posicao - jogador.transform.forward * 1.5f : casaCida + new Vector3(14f, 0f, -9f);
            var pos = NoChao(desejado, D.feita ? jogador.Posicao : casaCida, 25f);
            var go = Instantiate(pf, pos, Quaternion.identity);
            go.name = "Gato_DonaCida";
            objetosDiaria.Add(go);
            gatoCida = go.AddComponent<GatoMissao>();
            gatoCida.jogador = jogador.transform;
            if (D.feita) { gatoCida.Pegar(jogador.transform); gps.MarcarMundo(casaCida); return; }
            var pegar = InterativoDiaria("gato", pos, "pegar gato", 1.6f, () => { });
            pegar.aoInteragir = () =>
            {
                gatoCida.Pegar(jogador.transform);
                pegar.ativo = false;
                hud.Toast("O gato vem com você. Leve ele para a Dona Cida.", "bom", 3f);
                MarcarFeita("Leve o gato para a Dona Cida");
            };
            gps.MarcarMundo(pos);
        }

        // quarta: o recado ao Seu Antônio no Centro Reelo
        void MontarRecado()
        {
            if (D.feita) { gps.MarcarMundo(casaCida); return; }
            var lugar = LugarPerto(cfgDiarias.centroReelo, 60f, LugaresCidade.Tipo.Banco, LugaresCidade.Tipo.Vitrine, LugaresCidade.Tipo.Porta);
            var pos = lugar != null ? lugar.chegada : BancoPerto(cfgDiarias.centroReelo, 60f);
            antonio = CriarNpcDiaria(cfgDiarias.fichaAntonio, "Seu Antônio", pos);
            if (antonio != null) { objetosDiaria.Add(antonio.gameObject); if (lugar != null) antonio.OlharPara(pos + lugar.olhar * 3f); }
            gps.MarcarMundo(pos);
            Interativo falar = null;
            falar = InterativoDiaria("recado", pos + Vector3.up, "dar o recado da Dona Cida", 2.4f, () =>
            {
                antonio?.OlharPara(jogador.Posicao);
                dialogo.Falar(() => { if (falar != null) falar.ativo = false; MarcarFeita("Volte e confirme para Dona Cida"); },
                    Dialogo.F("Seu Antônio", "Pode dizer que está tudo certo. Vou deixar a encomenda separada."));
            });
        }

        // quinta: o cachorro na Praça do Vento
        void MontarCachorro()
        {
            if (missao.modeloCachorro == null || missao.modeloCachorro.prefab == null) { Debug.LogError("[Diárias] sem modelo de cachorro"); return; }
            var pos = D.feita ? NoChao(jogador.Posicao - jogador.transform.forward * 1.5f, jogador.Posicao, 10f) : BancoPerto(cfgDiarias.pracaDoVento, 70f);
            var gc = new GameObject("Cachorro_DonaCida");
            gc.transform.position = pos;
            objetosDiaria.Add(gc);
            caoCida = gc.AddComponent<Cachorro>();
            caoCida.Configurar(missao.modeloCachorro);
            if (D.feita) { caoCida.Seguir(jogador.transform); gps.MarcarMundo(casaCida); return; }
            caoCida.PararOlhando(pos + Vector3.forward);
            var chamar = InterativoDiaria("cachorro", pos, "chamar cachorro", 2.4f, () => { });
            chamar.aoInteragir = () =>
            {
                caoCida.Seguir(jogador.transform);
                chamar.ativo = false;
                hud.Toast("O cachorro vem com você. Leve ele para a Dona Cida.", "bom", 3f);
                MarcarFeita("Leve o cachorro para a Dona Cida");
            };
            gps.MarcarMundo(pos);
        }

        /// <summary>Quem entrega a bicicleta: o vendedor da Reelo Bikes mais perto da loja (Eduardo, 28/10: faz o papel do mecânico).
        /// O nome é o do objeto na cena, para o diálogo enquadrar quem fala.</summary>
        static string VendedorBikes(Vector3 loja)
        {
            string melhor = "Vendedor da Reelo Bikes"; float dm = float.PositiveInfinity;
            foreach (var b in new[] { "Vendedor da Reelo Bikes Vila", "Vendedor da Reelo Bikes Laje", "Vendedor da Reelo Bikes Centro" })
            {
                var go = GameObject.Find(b);
                if (go == null) continue;
                float d = (go.transform.position - loja).sqrMagnitude;
                if (d < dm) { dm = d; melhor = b; }
            }
            return melhor;
        }

        // sexta: a bicicleta da Dona Cida na Reelo Bikes (o jogador empurra pelo guidão: BikeEmpurrar)
        void MontarBicicleta()
        {
            var modelo = GameObject.Find("BMX_Lilas_campinho") ?? GameObject.Find("BMX_Azul_inicio");
            if (modelo == null) { Debug.LogError("[Diárias] sem bicicleta modelo no mapa"); return; }
            var loja = PontoLoja("loja_bikes_", casaCida, bicicletariaFora);
            var pos = D.feita ? NoChao(jogador.Posicao + jogador.transform.right * 1.2f, jogador.Posicao, 8f) : NoChao(loja + new Vector3(1.5f, 0f, 0f), loja, 6f);
            var go = Instantiate(modelo, modelo.transform.parent);
            go.name = "BMX_DonaCida";
            objetosDiaria.Add(go);
            bikeCida = go.GetComponent<Bicicleta>();
            bikeCida.Estacionar(pos, 0f);
            if (D.feita) { gps.MarcarMundo(casaCida); return; }
            gps.MarcarMundo(loja);
            Interativo pedir = null;
            pedir = InterativoDiaria("bicicleta", loja, "buscar a bicicleta da Dona Cida", 2.6f, () =>
            {
                dialogo.Falar(() =>
                {
                    if (pedir != null) pedir.ativo = false;
                    hud.Toast("Empurre a bicicleta pelo guidão (Z) até a casa da Dona Cida.", "neutro", 4f);
                    MarcarFeita("Leve a bicicleta para a Dona Cida");
                }, Dialogo.F(VendedorBikes(loja), "Está pronta. Essa aqui é a bicicleta dela. Pode levar."));
            });
        }

        // sábado: o Lucas na Praça do Vento
        void MontarFilho()
        {
            var pos = D.feita ? NoChao(jogador.Posicao - jogador.transform.forward * 1.5f, jogador.Posicao, 10f) : BancoPerto(cfgDiarias.pracaDoVento, 70f);
            lucas = CriarNpcDiaria(cfgDiarias.fichaLucas, "Lucas", pos);
            if (lucas == null) return;
            objetosDiaria.Add(lucas.gameObject);
            var seg = lucas.gameObject.AddComponent<SeguidorJogador>();
            if (D.feita) { seg.alvo = jogador.transform; gps.MarcarMundo(casaCida); return; }
            gps.MarcarMundo(pos);
            Interativo chamar = null;
            chamar = InterativoDiaria("filho", pos + Vector3.up, "Sua mãe está chamando", 2.4f, () =>
            {
                lucas.OlharPara(jogador.Posicao);
                dialogo.Falar(() => { if (chamar != null) chamar.ativo = false; seg.alvo = jogador.transform; MarcarFeita("Leve o Lucas para a Dona Cida"); },
                    Dialogo.F("Lucas", "Beleza, vamos voltar."));
            });
        }

        // domingo: a chave perdida perto da casa
        void MontarChave()
        {
            if (D.feita) { if (!estado.Tem(ITEM_CHAVE)) estado.Adicionar(ITEM_CHAVE); gps.MarcarMundo(casaCida); return; }
            var r = new System.Random(D.semente ^ D.dia);
            float ang = (float)r.NextDouble() * Mathf.PI * 2f;
            var pos = NoChao(casaCida + new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * (6f + (float)r.NextDouble() * 6f), casaCida, 14f);
            var chave = CriarChaveNoChao(pos);
            chaveCida = chave;
            objetosDiaria.Add(chave);
            Interativo pegar = null;
            pegar = InterativoDiaria("chave", pos, "pegar a chave", 1.8f, () =>
            {
                estado.Adicionar(ITEM_CHAVE);
                hud.Toast("Chave da Dona Cida — Item de missão (na bag)", "bom", 3f);
                if (chave != null) Destroy(chave);
                if (pegar != null) pegar.ativo = false;
                MarcarFeita("Leve a chave para a Dona Cida");
            });
            gps.MarcarMundo(pos);
        }

        /// <summary>A chave no chão, dourada e girando de leve (como os colecionáveis), com destaque visual (Bíblia).</summary>
        static GameObject CriarChaveNoChao(Vector3 pos)
        {
            var go = new GameObject("Chave_DonaCida");
            go.transform.position = pos + Vector3.up * 0.08f;
            var mat = Pipa.MaterialLit(new Color(0.85f, 0.68f, 0.22f), 0.75f);
            GameObject Peca(PrimitiveType t, Vector3 escala, Vector3 local)
            {
                var p = GameObject.CreatePrimitive(t); Object.Destroy(p.GetComponent<Collider>());
                p.transform.SetParent(go.transform, false); p.transform.localScale = escala; p.transform.localPosition = local;
                p.GetComponent<MeshRenderer>().sharedMaterial = mat; return p;
            }
            var argola = Peca(PrimitiveType.Cylinder, new Vector3(0.05f, 0.006f, 0.05f), Vector3.zero);
            argola.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Peca(PrimitiveType.Cube, new Vector3(0.012f, 0.06f, 0.006f), new Vector3(0f, -0.055f, 0f));
            Peca(PrimitiveType.Cube, new Vector3(0.02f, 0.008f, 0.006f), new Vector3(0.01f, -0.075f, 0f));
            go.AddComponent<Flutua>();
            return go;
        }

        // ------------------------------------------------------------ a cada meio segundo
        const string MARCA_ALVO = "diaria_alvo";
        GameObject chaveCida;

        /// <summary>Onde está o que a Dona Cida pediu hoje (null: já está com o jogador ou não há o que procurar).</summary>
        Vector3? AlvoDiaria()
        {
            if (!D.aceita || D.entregue || D.feita) return null;
            switch (tarefaMontada)
            {
                case "roupa": return lojaRoupas;
                case "gato": return gatoCida != null ? gatoCida.transform.position : (Vector3?)null;
                case "recado": return antonio != null ? antonio.transform.position : (Vector3?)null;
                case "cachorro": return caoCida != null ? caoCida.transform.position : (Vector3?)null;
                case "bicicleta": return bikeCida != null ? bikeCida.transform.position : (Vector3?)null;
                case "filho": return lucas != null ? lucas.transform.position : (Vector3?)null;
                case "chave": return chaveCida != null ? chaveCida.transform.position : (Vector3?)null;
            }
            return null;
        }

        /// <summary>28/10/2026 (Eduardo: "não vi os ícones das missões secundárias"): o alvo da tarefa ganha o círculo azul com o "C"
        /// no mapa e no minimapa, como os marcadores de missão.</summary>
        void AtualizarIconeDiaria()
        {
            var alvo = DiariasLiberadas ? AlvoDiaria() : null;
            if (alvo == null) { gps.RemoverMarcador(MARCA_ALVO); return; }
            gps.MarcadorMissao(MARCA_ALVO, "Ajuda à Dona Cida · " + TarefaHoje.objetivo, "secundaria", alvo.Value, "C");
        }

        const float CAO_PERDIDO = 30f;

        /// <summary>O cachorro segue pelo NavMesh, que é cortado entre a Praça do Vento e a Vila: longe do jogador, ele reaparece
        /// atrás dele (como o gato e o Lucas), para o acompanhamento não se perder.</summary>
        void CachorroAlcanca()
        {
            if (tarefaMontada != "cachorro" || !D.feita || caoCida == null) return;
            if (Vector3.Distance(caoCida.transform.position, jogador.Posicao) < CAO_PERDIDO) return;
            if (!NavMesh.SamplePosition(jogador.Posicao - jogador.transform.forward * 1.6f, out var h, 3f, NavMesh.AllAreas)) return;
            var ag = caoCida.GetComponent<NavMeshAgent>();
            if (ag != null && ag.isOnNavMesh) ag.Warp(h.position); else caoCida.transform.position = h.position;
            caoCida.Seguir(jogador.transform);
        }

        void AtualizarTarefaDiaria()
        {
            AtualizarIconeDiaria();
            if (!D.aceita || D.entregue || tarefaMontada == "") return;
            CachorroAlcanca();
            if (tarefaMontada == "roupa" && pacoteRoupa != null && !D.feita)
            {
                Transform sala = null;
                bool naLoja = DentroDeLoja && interiorAtual == "roupas" && salas.TryGetValue("roupas", out sala) && sala != null;
                pacoteRoupa.ativo = naLoja;
                if (naLoja) { var b = sala.Find("balcao"); if (b != null) pacoteRoupa.transform.position = b.position + b.right * 0.6f; }
            }
        }

        // ------------------------------------------------------------ limpar (entrega ou virada)
        void LimparObjetosDiaria()
        {
            foreach (var o in objetosDiaria) if (o != null) Destroy(o);
            objetosDiaria.Clear();
            antonio = lucas = null; caoCida = null; gatoCida = null; bikeCida = null; pacoteRoupa = null; chaveCida = null;
            gps?.RemoverMarcador(MARCA_ALVO);
            tarefaMontada = "";
        }

        void LimparTarefaDiaria()
        {
            if (bikeCida != null && empurrarBike != null && empurrarBike.Empurrando) empurrarBike.SoltarNaHora();
            LimparObjetosDiaria();
            bool mudou = estado.itens.Remove(ITEM_ROUPA) | estado.itens.Remove(ITEM_CHAVE);
            if (mudou) estado.Salvar();
            if (!MotorHistoria.EmMissao) { hud.Objetivo("", false); gps.Limpar(); }
        }
    }
}
