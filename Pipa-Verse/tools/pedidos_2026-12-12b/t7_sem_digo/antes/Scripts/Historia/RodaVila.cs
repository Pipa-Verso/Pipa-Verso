using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using PipaVerse.Demo;
using UnityEngine;

namespace PipaVerse.Historia
{
    /// <summary>
    /// 09/12/2026 (Eduardo: "Pipa_Verso_Implementacao_Tutorial_e_Missoes_Otavio.html", v1.0 de 09/12/2026, escopo aprovado para
    /// teste): progresso, por jogador, do tutorial curto do Digo e do arco "A roda da Vila" (6 missões solo com o Otávio). Vai no
    /// save (EstadoDemo.rodaVila) no Modo História e no Online (no online o servidor confere e paga: missoes.ts).
    /// Saves antigos não têm o campo: <see cref="RodaVila.Migrar"/> decide na primeira leitura.
    /// </summary>
    [System.Serializable]
    public class EstadoRodaVila
    {
        /// <summary>O save já passou pela migração do arco (save de antes de 09/12/2026 = false até a primeira leitura).</summary>
        public bool iniciado;
        /// <summary>Tutorial do Digo concluído (fora da numeração das missões).</summary>
        public bool tutorialFeito;
        /// <summary>Save antigo que já tinha o jogo livre: o tutorial fica com o Digo, opcional, sem travar nada.</summary>
        public bool tutorialOpcional;
        /// <summary>Missão liberada (1–6). 0 = nada liberado (antes do tutorial); 7 = arco concluído.</summary>
        public int etapa;
        /// <summary>A missão <see cref="etapa"/> foi aceita e ainda não terminou.</summary>
        public bool emAndamento;
        /// <summary>Último objetivo concluído da missão em andamento (a missão retoma dali).</summary>
        public int objetivo;
        public List<int> concluidas = new List<int>();
        /// <summary>Missões com a recompensa já entregue (uma vez por missão por jogador).</summary>
        public List<int> pagas = new List<int>();
        /// <summary>Onde o Otávio espera o jogador para a missão liberada (o "!" fica nele).</summary>
        public Vector3 encontro; public bool temEncontro;
        /// <summary>M01: ponto do encontro guardado no aceite (quem sai do duelo volta para cá).</summary>
        public Vector3 pontoDuelo; public bool temPontoDuelo;
        /// <summary>M02: o lugar escolhido no teste de voo = ponto da roda (M03, M05 e M06).</summary>
        public Vector3 pontoRoda; public bool temPontoRoda;
        /// <summary>M03: id da estampa escolhida (<see cref="RodaVila.Estampas"/>).</summary>
        public string estampa = "";
        /// <summary>M04: convites feitos (cada grupo independente).</summary>
        public bool convite1, convite2;
        /// <summary>M05: ponto de lançamento de cada um dos três (Tuca, Mel, Piazinho), na ordem de <see cref="RodaVila.NomesRoda"/>.</summary>
        public List<Vector3> posicoes = new List<Vector3>();
    }

    /// <summary>
    /// 09/12/2026: dados fixos do arco "A roda da Vila": títulos, recompensas, falas (texto exato do documento), estampas da M03,
    /// emblema da M06, perfis de dificuldade da IA e os pontos de encontro na Vila (coordenadas do Unity, pelos pontos já usados na
    /// campanha: Pracinha, campinho, mirante, rua da casa do jogador e beco; todos passam pelo NavMesh antes de usar).
    /// </summary>
    public static class RodaVila
    {
        public const int MISSOES = 6;
        public const string ARCO = "A roda da Vila";
        public static readonly string[] Titulos = { "", "Relô de cinco", "Onde bate o vento", "Pipa da Vila", "Espalha a notícia", "Cada um no seu canto", "Céu da Vila" };
        /// <summary>Reelo Coins de cada missão (total 520).</summary>
        public static readonly int[] Coins = { 0, 100, 60, 50, 70, 90, 150 };
        /// <summary>Id do pagamento de cada missão: o mesmo do servidor (missoes.ts), uma vez por jogador.</summary>
        public static string IdPagamento(int m) => "missao:roda_vila:" + m;
        public static string Titulo(int m) => m >= 1 && m <= MISSOES ? Titulos[m] : "";
        public static string Codigo(int m) => "M0" + m;

        /// <summary>M01: Linha nível 2 avulsa (60 m, Equip.Capacidade(2)), na bag. 10/12/2026 (Eduardo: "Sobre os carreteis, eu irei
        /// reformular eles, então por enquanto foque apenas no nivel das linhas"): só a linha, sem carretel (servidor: o mesmo, missoes.ts).</summary>
        public const int NIVEL_LINHA_M01 = 2;
        public const string ORIGEM = "missao";
        /// <summary>M06: emblema cosmético (sem atributos). Prefixo "missao_": o online mantém no save (LojaServidor.SoDoJogo).
        /// O visual (distintivo de lata com seis pipinhas em roda) é montado no EmblemaRodaVila.</summary>
        public const string EMBLEMA = "missao_emblema_roda_vila";
        public const string NOME_EMBLEMA = "Emblema Da Roda da Vila";
        public const string DESCRICAO_EMBLEMA = "Distintivo de lata de quem juntou a molecada pra empinar na Vila: seis pipas em roda, uma de cada canto, com as linhas descendo pro mesmo carretel. Prêmio de A roda da Vila. Cosmético, sem atributos.";

        // ------------------------------------------------------------ NPCs
        public const string OTAVIO = "Otávio";
        /// <summary>Ficha Genies do Otávio quando o modelo aprovado entrar no jogo (Resources/GeniesNpcs/otavio.json); até lá, a reserva.</summary>
        public const string FICHA_OTAVIO = "otavio", FICHA_OTAVIO_RESERVA = "adolescente_do_campinho";
        /// <summary>Os três da M05/M06 (Tuca é da turma que já empina; Mel e o Piazinho são do segundo grupo) e a Lia (turma que já
        /// empina, vai para a roda da M06 sem posição da M05). Fichas Genies que já existem (não há fichas próprias desses NPCs).</summary>
        public static readonly string[] NomesRoda = { "Tuca", "Mel", "Piazinho" };
        public static readonly string[] FichasRoda = { "adolescente_no_topo_da_escadaria", "empinadora_menina_2", "crianca_na_amarelinha_1" };
        public const string LIA = "Lia", FICHA_LIA = "crianca_na_amarelinha_2";

        // ------------------------------------------------------------ pontos (Unity)
        /// <summary>Tutorial: a Pracinha (pontos.json "pracinha_pipas"), lugar aberto perto da casa.</summary>
        public static readonly Vector3 PONTO_TUTORIAL = new Vector3(-18f, 6.03f, -26f);
        /// <summary>M01: o Otávio empinando no campinho.</summary>
        public static readonly Vector3 ENCONTRO_M01 = new Vector3(37f, 3f, 8f);
        /// <summary>M02: perto dos dois pontos de lançamento (em volta do mirante; os dois pontos saem do vento real, no jogo).</summary>
        public static readonly Vector3 CENTRO_M02 = new Vector3(0f, 13f, -88f);
        /// <summary>M04: entrada do trecho (rua da casa do jogador), com a bike; os dois convites.</summary>
        public static readonly Vector3 ENCONTRO_M04 = new Vector3(-12f, 0.16f, 57.4f);
        public static readonly Vector3 CONVITE_1 = new Vector3(37f, 3f, 8f);      // turma que já empina (campinho)
        public static readonly Vector3 CONVITE_2 = new Vector3(16.5f, 3f, 34f);   // o Piazinho e a Lia (beco)

        /// <summary>Onde o Otávio espera para a missão <paramref name="m"/> (M03, M05 e M06 dependem do ponto da roda).</summary>
        public static Vector3 Encontro(int m, EstadoRodaVila r)
        {
            var roda = r != null && r.temPontoRoda ? r.pontoRoda : CENTRO_M02;
            switch (m)
            {
                case 1: return ENCONTRO_M01;
                case 2: return CENTRO_M02;
                case 3: return roda;
                case 4: return ENCONTRO_M04;
                default: return roda;
            }
        }

        // ------------------------------------------------------------ falas (texto exato do documento de 09/12/2026)
        public const string TUTORIAL_FIM = "Agora você tá pronto pra explorar o mapa, cagoneti. Bora lá! Você pode encontrar missões enquanto anda por aí. Viu um ponto de exclamação em cima de alguém? Chega lá e troca uma ideia com essa pessoa pra começar a missão.";

        public const string M01_CONVITE = "Ô, bora um relô? Quem cortar três primeiro leva!";
        public const string M01_ACEITE = "Fechou! Bota a tua no alto que a minha já vai.";   // ficha do NPC 01
        public const string M01_ESCAPA = "Ih, virou na hora certa! Quase peguei.";
        public static readonly string[] M01_OTAVIO_CORTA = { "Peguei! Tua linha ficou dando sopa ali, hein.", "Peguei! Bora pra próxima?" };
        public const string M01_CORTADO_POR_BAIXO = "Ah, não! Cê veio por baixo e eu nem vi.";
        public const string M01_CORTADO = "Eita, esse corte foi bonito!";
        public const string M01_OTAVIO_DOIS = "Mais um e eu fecho. Vai deixar mesmo?";
        public const string M01_JOGADOR_VENCE = "Mandou bem! Ó, tô querendo juntar a molecada pra empinar aqui na Vila. Cola comigo depois?";
        public const string M01_OTAVIO_VENCE = "Essa foi minha! Se quiser outra, cola aí. Agora cê já viu como eu jogo.";

        public const string M02_INICIO = "A molecada tá tentando subir pipa naquele cantinho ali. Bora achar um lugar que dê pra todo mundo?";
        public const string M02_ERRO = "Pegou na beirada! Olha pra onde a fita tá puxando e tenta com mais espaço.";
        public const string M02_CERTO = "Aí, ó! Subiu limpa. É aqui que a gente vai fazer a roda.";

        public const string M03_INICIO = "Essa aqui vai subir primeiro. Qual cor dá pra enxergar lá do outro lado da Vila?";
        public const string M03_FIM = "Aí sim. Quando essa daqui subir, a molecada já vai sacar que começou.";

        public const string M04_PIAZINHO_MEDO = "Eu vou passar vergonha, mano. A minha nem sobe direito.";
        public const string M04_PIAZINHO_TOPA = "Se vai dar pra tentar de boa, fechou. Vou levar a minha também.";

        public const string M05_CONFLITO = "Ô, se eu lançar daqui, minha linha vai pegar na tua!";
        public const string M05_OK = "Agora deu. Daqui eu consigo correr sem trombar em ninguém.";

        public const string M06_INICIO = "Bora subir junto? Quando a nossa firmar, a gente dá o toque pros outros.";
        public const string M06_PIAZINHO = "Ô, Otávio! Olha a minha! Dessa vez ficou!";
        public const string M06_OTAVIO = "Ficou mesmo! Agora segura aí que eu quero ver essa pipa lá em cima.";

        // ------------------------------------------------------------ falas inventadas (10/12/2026, Eduardo: "Pode inventar as falas com
        // base nas missões"): onde o documento não tem fala. Otávio: criança, frases curtas, gíria de pipa, sem palavrão (ficha do NPC 01).
        public const string OTAVIO_ADIAR = "De boa. Tô por aqui, é só chegar.";
        public const string OTAVIO_RETOMAR = "Voltou! Bora terminar o que a gente começou?";

        public const string M04_INICIO = "Agora falta a molecada. Pega a bike ali e chama a turma do campinho e a do beco!";
        public const string M04_TUCA_OI = "E aí! Veio tirar um relô com a gente?";
        public const string M04_TUCA_TOPA = "Roda da Vila? Opa, a gente cola! É só falar onde.";
        public const string M04_MEL_TOPA = "Vou levar a minha, ela sobe rapidinho.";
        public const string M04_TUCA_DEPOIS = "Firmeza, a gente tá por aqui.";
        public const string M04_LIA_OI = "Roda da Vila? Eu topo na hora! Fala com ele, ó.";
        public const string M04_LIA_TOPA = "Aí sim! Eu fico do lado dele.";
        public const string M04_PIAZINHO_DEPOIS = "Tá… depois a gente vê.";

        public const string M05_INICIO = "A molecada tá vindo! Se todo mundo lançar do mesmo lugar, vai dar enrosco. Me ajuda a pôr cada um no seu canto?";
        public const string M05_PONTOS = "Olha os pontos no chão, do A ao E. Põe cada um num lugar que a linha de um não cruze a do outro.";
        public const string M05_FIM = "Agora sim! Cada um no seu canto. Quando quiser abrir a roda, é só falar comigo.";

        public const string M06_FIRMOU = "Firmou! Ô molecada, pode soltar!";
        /// <summary>Na hora de soltar (Tuca, Mel, Piazinho, Lia): o piazinho fica quieto, o momento dele vem depois.</summary>
        public static readonly string[] M06_SOLTA = { "Lá vai a minha!", "Sobe, sobe!", null, "Vai, agora é tu!" };
        public const string M06_FIM = "Olha isso! A Vila inteira vai ver a roda lá de cima. Toma, esse emblema é teu: quem junta a roda tem que ter.";

        // o Digo no treino (o documento: "Digo explica o comando"; a dica na tela continua com os controles da plataforma)
        public const string DIGO_BORA = "Bora ali na Pracinha, lá tem espaço pra soltar.";
        public static readonly string[] DIGO_PASSOS =
        {
            "Fica de costas pro vento e solta. Ela sobe sozinha.",
            "Subiu! Agora dá linha que ela vai lá pra cima.",
            "Puxa a linha pra ela ganhar força.",
            "Tá vendo o bico? Pra onde ele aponta, ela vai.",
            "Sente a linha: bamba ela fica mole, esticada ela te obedece.",
        };
        public const string DIGO_CAIU = "Caiu? De boa, puxa que ela volta.";
        public const string DIGO_RELANCAR = "Solta de novo daqui mesmo, cola aí.";

        // ------------------------------------------------------------ M03: estampas (cosmético, sem atributo; a pipa de sempre em duas cores)
        public class Estampa { public string id, nome; public Color cima, baixo; }
        public static readonly Estampa[] Estampas =
        {
            new Estampa { id = "estampa_vila_laranja_azul", nome = "Laranja e azul", cima = new Color(1f, 0.5f, 0.08f), baixo = new Color(0.12f, 0.35f, 0.9f) },
            new Estampa { id = "estampa_vila_amarelo_preto", nome = "Amarelo e preto", cima = new Color(1f, 0.85f, 0.1f), baixo = new Color(0.1f, 0.1f, 0.12f) },
            new Estampa { id = "estampa_vila_vermelho_branco", nome = "Vermelho e branco", cima = new Color(0.9f, 0.12f, 0.15f), baixo = new Color(0.97f, 0.96f, 0.93f) },
            new Estampa { id = "estampa_vila_verde_rosa", nome = "Verde e rosa", cima = new Color(0.15f, 0.75f, 0.3f), baixo = new Color(1f, 0.35f, 0.7f) },
        };
        public static Estampa EstampaDe(string id) { foreach (var e in Estampas) if (e.id == id) return e; return null; }
        public static bool EhEstampa(string id) => EstampaDe(id) != null;

        /// <summary>
        /// Estampas (skin "pipa de sempre" bicolor, preço 0: fora da venda da Reelo Pipas) e o emblema (item de missão) entram no
        /// catálogo do jogo. Chamado pelo construtor estático do <see cref="Catalogo"/>: precisa existir antes da leitura do save
        /// (EstadoDemo.LimparPipasRemovidas tira do save skin que o catálogo não conhece).
        /// </summary>
        public static void AdicionarAoCatalogo(List<Catalogo.Item> itens)
        {
            foreach (var e in Estampas)
                if (!itens.Exists(i => i.id == e.id))
                    itens.Add(new Catalogo.Item { id = e.id, nome = "Estampa da Vila · " + e.nome, tipo = "skin", preco = 0, cor = e.cima, corBaixo = e.baixo,
                        material = MaterialPipa.Papel, descricao = "Prêmio da missão Pipa da Vila. Só a aparência: os atributos são os do equipamento." });
            if (!itens.Exists(i => i.id == EMBLEMA))
                itens.Add(new Catalogo.Item { id = EMBLEMA, nome = NOME_EMBLEMA, tipo = "missao", preco = 0, cor = new Color(1f, 0.55f, 0.1f),
                    descricao = DESCRICAO_EMBLEMA });
        }

        // ------------------------------------------------------------ IA do duelo: 5 perfis (dificuldade separada do nível do equipamento)
        [System.Serializable]
        public struct PerfilIa
        {
            public string nome;
            /// <summary>s entre ver uma oportunidade de verdade e agir (só age se ela continuar).</summary>
            public float reacao;
            /// <summary>s mínimos entre o fim de um ataque e o próximo.</summary>
            public float intervaloAtaque;
            /// <summary>s em que ele deixa a linha exposta depois de atacar ou defender (a brecha que o jogador vê).</summary>
            public float abertura;
            /// <summary>0–1: chance de ler o histórico recente do jogador (lado e altura de onde ele vem).</summary>
            public float adaptacao;
            /// <summary>Puxões por segundo quando serra (ritmo da puxada).</summary>
            public float puxadas;
            /// <summary>0–1: quanto o cruzamento cai em cima da linha do jogador (1 = na linha).</summary>
            public float precisao;
        }
        public const int PERFIL_FACIL = 1;
        public static readonly PerfilIa[] Perfis =
        {
            new PerfilIa { nome = "Muito fácil",   reacao = 1.6f,  intervaloAtaque = 10f, abertura = 3.5f, adaptacao = 0f,   puxadas = 0.8f, precisao = 0.35f },
            new PerfilIa { nome = "Fácil",         reacao = 1.1f,  intervaloAtaque = 7f,  abertura = 2.5f, adaptacao = 0f,   puxadas = 1.2f, precisao = 0.55f },
            new PerfilIa { nome = "Normal",        reacao = 0.75f, intervaloAtaque = 4.5f, abertura = 1.6f, adaptacao = 0.3f, puxadas = 1.8f, precisao = 0.7f },
            new PerfilIa { nome = "Difícil",       reacao = 0.45f, intervaloAtaque = 3f,  abertura = 1f,   adaptacao = 0.6f, puxadas = 2.4f, precisao = 0.85f },
            new PerfilIa { nome = "Muito difícil", reacao = 0.25f, intervaloAtaque = 2f,  abertura = 0.6f, adaptacao = 0.9f, puxadas = 3f,   precisao = 0.95f },
        };

        // ------------------------------------------------------------ progresso
        public static bool Concluiu(EstadoRodaVila r, int m) => r != null && r.concluidas.Contains(m);
        public static bool Pago(EstadoRodaVila r, int m) => r != null && r.pagas.Contains(m);
        /// <summary>A missão liberada agora (1–6) ou 0 (nada / arco concluído).</summary>
        public static int Liberada(EstadoRodaVila r) => r != null && r.etapa >= 1 && r.etapa <= MISSOES ? r.etapa : 0;

        /// <summary>
        /// Save sem o arco (de antes de 09/12/2026) ou jogo novo: jogo novo começa sem nada (o tutorial libera a M01). Save antigo
        /// com o jogo livre (introdução concluída ou Capítulo 1 feito) mantém tudo e já recebe o arco: M01 liberada e o tutorial
        /// opcional com o Digo. Devolve true se mudou.
        /// </summary>
        public static bool Migrar(EstadoDemo e)
        {
            if (e == null) return false;
            e.rodaVila ??= new EstadoRodaVila();
            var r = e.rodaVila;
            r.concluidas ??= new List<int>(); r.pagas ??= new List<int>(); r.posicoes ??= new List<Vector3>(); r.estampa ??= "";
            if (r.iniciado) return false;
            r.iniciado = true;
            bool jaLivre = e.introConcluida || (e.campanha != null && (e.campanha.capitulosConcluidos.Contains("cap01") || e.campanha.tutorialBasico));
            if (jaLivre && !r.tutorialFeito) { r.tutorialOpcional = true; if (r.etapa == 0) r.etapa = 1; }
            return true;
        }

        /// <summary>
        /// Online: o progresso que o servidor devolve (missoes.ts: conta_estado e as rotas missoes_*) vira o do save do online. O
        /// servidor é quem manda (aceite, objetivos, conclusão e pagamento); o encontro sai da missão liberada.
        /// </summary>
        public static void AplicarDoServidor(EstadoDemo e, JObject j)
        {
            if (e == null || j == null) return;
            e.rodaVila ??= new EstadoRodaVila();
            var r = e.rodaVila;
            r.iniciado = true;
            r.tutorialFeito = (bool?)j["tutorialFeito"] ?? r.tutorialFeito;
            r.tutorialOpcional = false;
            r.etapa = (int?)j["etapa"] ?? r.etapa;
            r.emAndamento = (bool?)j["emAndamento"] ?? false;
            int obj = (int?)j["objetivo"] ?? 0;
            if (!(r.objetivo >= 99 && r.emAndamento)) r.objetivo = obj;   // "só falta receber" fica até o servidor pagar
            r.concluidas = Inteiros(j["concluidas"]);
            r.pagas = Inteiros(j["pagas"]);
            r.temPontoRoda = LerVetor(j["pontoRoda"], out r.pontoRoda);
            r.estampa = (string)j["estampa"] ?? "";
            if (j["convites"] is JArray c && c.Count >= 2) { r.convite1 = (bool?)c[0] ?? false; r.convite2 = (bool?)c[1] ?? false; }
            r.posicoes = new List<Vector3>();
            if (j["posicoes"] is JArray ps) foreach (var p in ps) if (LerVetor(p, out var v)) r.posicoes.Add(v);
            if (r.etapa >= 1 && r.etapa <= MISSOES) { r.encontro = Encontro(r.etapa, r); r.temEncontro = true; }
        }

        static List<int> Inteiros(JToken t)
        {
            var l = new List<int>();
            if (t is JArray a) foreach (var x in a) { var n = (int?)x; if (n.HasValue && !l.Contains(n.Value)) l.Add(n.Value); }
            return l;
        }

        static bool LerVetor(JToken t, out Vector3 v)
        {
            v = Vector3.zero;
            if (!(t is JObject o) || o["x"] == null || o["z"] == null) return false;
            v = new Vector3((float?)o["x"] ?? 0f, (float?)o["y"] ?? 0f, (float?)o["z"] ?? 0f);
            return true;
        }

        /// <summary>Tutorial concluído: a M01 fica liberada (uma vez).</summary>
        public static void ConcluirTutorial(EstadoRodaVila r)
        {
            r.tutorialFeito = true; r.tutorialOpcional = false;
            if (r.etapa == 0) r.etapa = 1;
        }
    }
}
