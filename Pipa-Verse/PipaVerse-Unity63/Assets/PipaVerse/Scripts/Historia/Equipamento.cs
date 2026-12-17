using System;
using System.Collections.Generic;
using System.Linq;

namespace PipaVerse.Demo
{
    /// <summary>
    /// Um item de equipamento de pipa que o jogador possui (16/10/2026, Bíblia Mestra P1 "Pipas, componentes e
    /// compatibilidade", "Linha", "Bag, montagem, casa segura"; P2 "Linha nova e reposição", "Proteção").
    /// Cada item é uma instância própria: tem nível, origem e proteção que o acompanham ao montar, desmontar ou trocar.
    /// </summary>
    [Serializable]
    public class ItemEq
    {
        public string uid = "";
        /// <summary>pipa (montada) · armacao · vela · cabresto · rabiola · reforcos · linha · carretel</summary>
        public string tipo = "";
        /// <summary>Nível original (1–10). Na linha, o desgaste reduz só os metros; o nível original fica registrado.</summary>
        public int nivel = 1;
        /// <summary>Linha: metros restantes.</summary>
        public float metros;
        /// <summary>11/12/2026 (item 17b): linha: o total de metros dos rolinhos que foram para ela (o "cheio" que o Completar devolve;
        /// 0 = save antigo, vale a metragem do rolinho do nível). Sem teto por nível.</summary>
        public float metrosCheio;
        /// <summary>inicial · loja_coins · loja_rubis · colecionavel · missao · bau_equip · torneio_campeao · torneio · campanha</summary>
        public string origem = "";
        /// <summary>Protegido contra captura (compra direta com Rubis, nível 10, torneio, primeira pipa da campanha).</summary>
        public bool protegido;
        /// <summary>Pipa montada: skin aplicada ("" = aparência padrão).</summary>
        public string skin = "";
        /// <summary>Componente: uid da pipa montada em que está. Linha: uid do carretel em que está instalada.</summary>
        public string dentro = "";
        /// <summary>bag · bau (casa segura) · loja (pipa perdida esperando recuperação) · poste (03/11/2026: enroscada num poste/fio,
        /// esperando o resgate no pé do poste) · chao (02/12/2026, item 07: cortada e caída no mapa, esperando o dono buscar)</summary>
        public string local = "bag";
        /// <summary>03/11/2026 (item 16): pipa resgatada do poste/fio: volta rasgada e só sobe depois de restaurada (<see cref="Equip.Restaurar"/>).</summary>
        public bool rasgada;
        /// <summary>03/11/2026 (item 16): onde está o pé do poste em que a pipa enroscou (local = "poste"), para refazer o resgate depois de carregar o save.</summary>
        public float posteX, posteY, posteZ;
        /// <summary>11/12/2026 (item 4): o nó no cabo/poste em que a pipa ficou pendurada (local = "poste"; noY = 0 = save antigo, sem o nó),
        /// para pendurar a pipa de novo depois de carregar o save e o resgate ser sempre jogando o réu.</summary>
        public float noX, noY, noZ;
        /// <summary>02/12/2026 (lote 02/12, item 07): onde a pipa cortada ficou caída no mapa (local = "chao").</summary>
        public float chaoX, chaoY, chaoZ;
        /// <summary>02/12/2026 (item 07): até quando (UTC, segundos Unix) só o dono pode pegar a caída; depois qualquer um pega.</summary>
        public long chaoFim;
        public string nome = "";
        // 17/10/2026 (missão 2.2 "Mede direito"): pipa construída pelo jogador. Vazio = a pipa padrão (quadrada fina, cor da skin).
        /// <summary>quadrada (11/11/2026: só a quadrada de 3 varetas)</summary>
        public string formato = "";
        /// <summary>fina · grossa</summary>
        public string vareta = "";
        /// <summary>Cores das duas folhas de seda e da rabiola (#RRGGBB).</summary>
        public string corCima = "", corBaixo = "", corRabA = "", corRabB = "";
        /// <summary>curta · media · longa</summary>
        public string rabiola = "";
        /// <summary>Imperfeições da construção à mão (ficam para sempre na pipa).</summary>
        public ImperfeicoesPipa imperf;
        /// <summary>Missão 2.3: símbolo de recortes de seda (SimboloPipa: "forma|RRGGBB|tam|u|v|giro;...").</summary>
        public string simbolo = "";
        public bool Construida => !string.IsNullOrEmpty(formato);
        /// <summary>
        /// 18/10/2026: material da vela (Papel · Plastico · Tecido). Vem da skin aplicada (pipa de plástico/tecido da Reelo Pipas)
        /// e fica gravado no save. Saves antigos = Papel.
        /// </summary>
        public MaterialPipa material = MaterialPipa.Papel;
        /// <summary>Plástico e tecido aguentam chuva (o sistema de chuva vai usar; pipa de papel não sobe na chuva).</summary>
        public bool Impermeavel => material.Impermeavel();
    }

    /// <summary>Todo o equipamento de pipa do jogador, gravado junto com o EstadoDemo.</summary>
    [Serializable]
    public class EstadoEquipamento
    {
        public List<ItemEq> itens = new List<ItemEq>();
        /// <summary>uid da pipa montada equipada ("" = nenhuma).</summary>
        public string pipa = "";
        /// <summary>uid do carretel equipado ("" = nenhum).</summary>
        public string carretel = "";
        /// <summary>Maior nível já alcançado pelo personagem (permanente; nunca diminui).</summary>
        public int maiorNivel = 1;
        /// <summary>
        /// 02/12/2026 (Eduardo, item 4: o baú do quarto "vai ser o inventário completo onde ele vai poder guardar itens lá"): ids de
        /// <see cref="EstadoDemo.itens"/> (roupas, peças do avatar, bonés, mochilas) guardados no baú do quarto. Fora da lista = na bag
        /// (save antigo sem o campo: lista vazia, tudo continua na bag). O equipamento de pipa usa <see cref="ItemEq.local"/>.
        /// </summary>
        public List<string> objetosNoBau = new List<string>();
        public int proxUid = 1;
        /// <summary>Skins de pipa compradas (coleção; ficam protegidas com o dono).</summary>
        public List<string> skins = new List<string>();
        /// <summary>29/11/2026 (item 13): cores do carretel novo compradas na Reelo Pipas (ids de <see cref="CoresCarretel"/>; a de fábrica não entra).</summary>
        public List<string> coresCarretel = new List<string>();
        /// <summary>29/11/2026 (item 13): cor equipada do carretel na mão ("" = a de fábrica, branco).</summary>
        public string corCarretel = "";
        /// <summary>Já convertido do save antigo (pipa/linha/rabiola por id do catálogo).</summary>
        public bool migrado;
    }

    /// <summary>
    /// Regras de equipamento da Bíblia Mestra. Tudo aqui é cálculo sobre o EstadoEquipamento (sem Unity), para
    /// poder ir para o servidor depois sem mudar as regras.
    /// Espaço (Eduardo, 02/12/2026): bag "mantém como está" (uma pipa além da equipada) e baú do quarto sem limite — ver
    /// <see cref="PipasExtrasNaBagMax"/> e <see cref="BauSemLimite"/>. Pendências da Bíblia que NÃO foram inventadas: fórmula de
    /// redução da linha na captura, recompra de conjuntos.
    /// </summary>
    public static class Equip
    {
        public static readonly string[] Componentes = { "armacao", "vela", "cabresto", "rabiola", "reforcos" };

        // P1 "Tabela de preços por componente e capacidades de carretel" (índice = nível; 0 não existe)
        static readonly int[] precoCoins = { 0, 50, 100, 200, 300, 500, 800, 1200, 1800, 2600, 0 };
        static readonly int[] precoRubis = { 0, 3, 5, 10, 15, 25, 40, 60, 90, 130, 200 };
        static readonly int[] capacidade = { 0, 50, 60, 80, 100, 125, 150, 180, 220, 260, 300 };
        // 02/12/2026 (Eduardo, item 4): espaço da bag e do baú — os dois números num lugar só
        /// <summary>Bag: "Mantém como está" (Eduardo, 02/12/2026) — uma pipa além da equipada (Bíblia P1); o resto não tem limite.</summary>
        public const int PipasExtrasNaBagMax = 1;
        /// <summary>
        /// Baú do quarto: "Inventário completo" (Eduardo, 02/12/2026) — SEM LIMITE de espaços (os níveis 19/26/33/47 da Bíblia P1
        /// deixaram de limitar e foram apagados). Por isso nada mais é recusado por "baú cheio": o que não cabe na bag vai para o baú.
        /// </summary>
        public const bool BauSemLimite = true;
        /// <summary>Aviso quando um item novo não cabe na bag e vai para o baú do quarto.</summary>
        public const string MsgMochilaCheia = "Mochila cheia: o item foi para o baú do seu quarto.";
        /// <summary>P1: com 30 m ou menos a linha não permite soltar pipa.</summary>
        public const float MetrosMinimos = 30f;

        /// <summary>Preço em Coins de um componente/linha/carretel do nível (0 = não vendido por Coins: nível 10).</summary>
        public static int PrecoCoins(int nivel) => nivel >= 1 && nivel <= 10 ? precoCoins[nivel] : 0;
        public static int PrecoRubis(int nivel) => nivel >= 1 && nivel <= 10 ? precoRubis[nivel] : 0;
        /// <summary>Capacidade do carretel; a linha nova do nível vem com essa metragem (linha inicial nível 1 = 50 m).</summary>
        public static int Capacidade(int nivel) => capacidade[Math.Clamp(nivel, 1, 10)];
        // 11/12/2026 (Eduardo, item 3: "opção de aumentar o tamanho da rabiola"): os três tamanhos que a pipa já tinha (ItemEq.rabiola:
        // curta 14, média 21, longa 30 laços da corrente — Jogo.LacosRabiola); cada compra sobe um tamanho.
        /// <summary>Próximo tamanho da rabiola ("" = média) ou null se já é a longa.</summary>
        public static string RabiolaMaior(string atual) => atual == "curta" ? "media" : atual == "longa" ? null : "longa";
        /// <summary>Nome do tamanho para a loja.</summary>
        public static string NomeTamanhoRabiola(string t) => t == "curta" ? "curta" : t == "longa" ? "longa" : "média";
        /// <summary>Preço (Coins) de subir a rabiola um tamanho: o mesmo da rabiola nível 1 nova.</summary>
        public static int PrecoAumentarRabiola => PrecoCoins(1);
        /// <summary>P2: completar a linha custa 40% da linha nova em Coins (níveis 1–9); nível 10 custa 3 Rubis.</summary>
        public static int PrecoCompletarCoins(int nivel) => nivel >= 10 ? 0 : (int)Math.Round(PrecoCoins(nivel) * 0.4);
        public const int PrecoCompletarRubisNivel10 = 3;
        /// <summary>P1: recuperar a pipa na loja pela faixa do maior nível registrado.</summary>
        public static int PrecoRecuperacao(int maiorNivel) => maiorNivel >= 8 ? 500 : maiorNivel >= 5 ? 350 : 250;
        // 03/11/2026 (item 16): restaurar a pipa rasgada (resgatada do poste). Decisão: custa Reelo Coins, na hora, pela bag
        // (sem timer: o jogador já foi até o poste; um timer só faria esperar). Proposta a calibrar com o designer.
        /// <summary>03/11/2026: restaurar custa esta porcentagem do preço em Coins de um componente do nível da pipa (níveis 1–9; o 10 usa o 9).</summary>
        public static int RestaurarPorcento = 60;
        /// <summary>03/11/2026: custo mínimo (Coins) de restaurar.</summary>
        public static int RestaurarMinimo = 25;
        /// <summary>03/11/2026: preço em Coins de restaurar esta pipa rasgada (nível 1 = 30, nível 4 = 180, nível 9 = 1560).</summary>
        public static int PrecoRestaurar(EstadoEquipamento e, ItemEq pipa) =>
            Math.Max(RestaurarMinimo, PrecoCoins(Math.Clamp(NivelPipa(e, pipa), 1, 9)) * RestaurarPorcento / 100);

        /// <summary>P2: skin básica, mínimo de 1.000 Coins por modelo.</summary>
        public const int PrecoSkinBasica = 1000;

        // ------------------------------------------------------------ 18/11/2026 (T5): pipa básica grátis da Reelo Pipas
        /// <summary>Origem da pipa básica grátis (não desmonta e não vende).</summary>
        public const string OrigemGratis = "loja_gratis";
        public const string NomePipaGratis = "Pipa quadrada básica";

        /// <summary>Sem nenhuma pipa inteira (não rasgada) na bag: a Reelo Pipas dá a básica de graça.</summary>
        public static bool SemPipaParaSoltar(EstadoEquipamento e) => !e.itens.Any(i => i.tipo == "pipa" && i.local == "bag" && !i.rasgada);

        /// <summary>
        /// 18/11/2026 (T5, Eduardo: "tem que ter uma pipa básica de graça aqui na loja ... para vir recuperar a pipa"): a quadrada
        /// básica, já montada e equipada, para quem ficou sem pipa (perdeu, ficou no poste, rasgou). O nível acompanha o carretel
        /// equipado (diferença máxima de 1), para ela sempre poder subir com a linha que o jogador tem.
        /// </summary>
        public static ItemEq PegarPipaGratis(EstadoEquipamento e, out string motivo)
        {
            motivo = "";
            if (!SemPipaParaSoltar(e)) { motivo = "Você já tem pipa na bag. A básica grátis é para quem ficou sem pipa."; return null; }
            // a básica grátis perdida (na loja) some: a nova substitui (nada de item fantasma para recuperar)
            foreach (var velha in e.itens.Where(i => i.tipo == "pipa" && i.origem == OrigemGratis && i.local == "loja").ToList())
            { e.itens.RemoveAll(i => i.dentro == velha.uid); e.itens.Remove(velha); }
            var c = CarretelEquipado(e);
            int maior = c == null ? 1 : Math.Max(c.nivel, LinhaNoCarretel(e, c)?.nivel ?? c.nivel);
            int nivel = Math.Clamp(maior - 1, 1, 9);
            var p = CriarPipa(e, nivel, OrigemGratis, "bag", NomePipaGratis);
            var atual = PipaEquipada(e);
            if ((atual == null || atual.rasgada || atual.local != "bag") && Compativel(e, p, c, out _)) e.pipa = p.uid;
            motivo = e.pipa == p.uid ? $"{NomePipaGratis} (nível {nivel}) é sua e já está equipada." : $"{NomePipaGratis} (nível {nivel}) está na sua bag.";
            return p;
        }

        public static string NomeTipo(string tipo) => tipo switch
        {
            "pipa" => "Pipa",
            "armacao" => "Armação",
            "vela" => "Vela",
            "cabresto" => "Cabresto",
            "rabiola" => "Rabiola",
            "reforcos" => "Reforços",
            "linha" => "Linha",
            "carretel" => "Carretel",
            _ => tipo
        };

        public static ItemEq De(EstadoEquipamento e, string uid) => string.IsNullOrEmpty(uid) ? null : e.itens.Find(i => i.uid == uid);
        public static ItemEq PipaEquipada(EstadoEquipamento e) => De(e, e.pipa);
        public static ItemEq CarretelEquipado(EstadoEquipamento e) => De(e, e.carretel);
        public static ItemEq LinhaNoCarretel(EstadoEquipamento e, ItemEq carretel) =>
            carretel == null ? null : e.itens.Find(i => i.tipo == "linha" && i.dentro == carretel.uid);
        public static List<ItemEq> ComponentesDe(EstadoEquipamento e, ItemEq pipa) =>
            pipa == null ? new List<ItemEq>() : e.itens.Where(i => i.dentro == pipa.uid && i.tipo != "linha").ToList();
        public static bool Equipado(EstadoEquipamento e, ItemEq it) => it != null && (it.uid == e.pipa || it.uid == e.carretel);

        /// <summary>Nível de uso de uma pipa montada = o menor nível entre seus componentes.</summary>
        public static int NivelPipa(EstadoEquipamento e, ItemEq pipa)
        {
            var c = ComponentesDe(e, pipa);
            return c.Count == 0 ? pipa?.nivel ?? 1 : c.Min(x => x.nivel);
        }

        /// <summary>P2: um componente protegido protege a pipa montada inteira; a skin sozinha não protege.</summary>
        public static bool Protegida(EstadoEquipamento e, ItemEq pipa) =>
            pipa != null && (pipa.protegido || ComponentesDe(e, pipa).Any(c => c.protegido));

        public static bool EhCampeao(ItemEq pipa) => pipa != null && pipa.origem == "torneio_campeao";
        // 18/11/2026 (T5): a pipa básica grátis da Reelo Pipas também não desmonta (senão viraria peças grátis para vender)
        public static bool Desmontavel(ItemEq pipa) => pipa != null && pipa.origem != "torneio_campeao" && pipa.origem != "torneio" && pipa.origem != OrigemGratis;

        static ItemEq Novo(EstadoEquipamento e, string tipo, int nivel, string origem, string local = "bag")
        {
            var it = new ItemEq
            {
                uid = "eq" + e.proxUid++,
                tipo = tipo,
                nivel = Math.Clamp(nivel, 1, 10),
                origem = origem,
                local = local,
                nome = (tipo == "carretel" ? PipaVerse.Demo.CarreteisQuebrada.Nome(nivel) : NomeTipo(tipo)) + " nível " + Math.Clamp(nivel, 1, 10),   // 18/11 (T5): latinha, PET, lata, carretilha
                // P2: compra direta com Rubis e nível 10 protegem; item comum de baú abaixo do 10 não
                protegido = origem == "loja_rubis" || origem == "torneio_campeao" || origem == "torneio" || nivel >= 10,
            };
            if (tipo == "linha") it.metros = it.metrosCheio = Capacidade(it.nivel);
            e.itens.Add(it);
            return it;
        }

        /// <summary>Pipa completa: os cinco componentes no mesmo nível (P2: a pipa final tem um nível único).</summary>
        public static ItemEq CriarPipa(EstadoEquipamento e, int nivel, string origem, string local = "bag", string nome = null)
        {
            var p = Novo(e, "pipa", nivel, origem, local);
            if (!string.IsNullOrEmpty(nome)) p.nome = nome;
            else p.nome = "Pipa nível " + p.nivel;
            foreach (var c in Componentes) { var k = Novo(e, c, nivel, origem, local); k.dentro = p.uid; }
            return p;
        }

        public static ItemEq CriarItem(EstadoEquipamento e, string tipo, int nivel, string origem, string local = "bag") => Novo(e, tipo, nivel, origem, local);

        /// <summary>Carretel com linha nova do mesmo nível já instalada.</summary>
        public static ItemEq CriarCarretelComLinha(EstadoEquipamento e, int nivel, string origem, string local = "bag")
        {
            var c = Novo(e, "carretel", nivel, origem, local);
            var l = Novo(e, "linha", nivel, origem, local);
            l.dentro = c.uid;
            return c;
        }

        /// <summary>Jogador novo (P1): pipa branca básica + linha inicial de 50 m (carretel nível 1).</summary>
        public static void Inicial(EstadoEquipamento e)
        {
            e.itens.Clear(); e.skins.Clear();
            e.proxUid = 1; e.maiorNivel = 1;
            e.objetosNoBau.Clear();
            var p = CriarPipa(e, 1, "inicial", "bag", "Pipa branca");
            var c = CriarCarretelComLinha(e, 1, "inicial");
            e.pipa = p.uid; e.carretel = c.uid;
            e.migrado = true;
        }

        // ------------------------------------------------------------ espaço
        /// <summary>Itens soltos num local (componente montado e linha instalada não ocupam espaço próprio).</summary>
        public static IEnumerable<ItemEq> Soltos(EstadoEquipamento e, string local) =>
            e.itens.Where(i => i.local == local && string.IsNullOrEmpty(i.dentro));

        /// <summary>Itens guardados no baú do quarto: equipamento solto (uma pipa montada conta um) + objetos (roupas, bonés, mochilas…).</summary>
        public static int ItensNoBau(EstadoEquipamento e) => Soltos(e, "bau").Count() + (e.objetosNoBau?.Count ?? 0);

        /// <summary>Pipas na bag além da equipada (P1: a bag permite uma pipa adicional além da equipada).</summary>
        public static int PipasExtrasNaBag(EstadoEquipamento e) =>
            Soltos(e, "bag").Count(i => i.tipo == "pipa" && i.uid != e.pipa);

        /// <summary>Cabe mais este item na bag? Só a pipa tem limite (<see cref="PipasExtrasNaBagMax"/>).</summary>
        public static bool CabeNaBag(EstadoEquipamento e, string tipo, int quantos = 1) =>
            tipo != "pipa" || PipasExtrasNaBag(e) + quantos <= PipasExtrasNaBagMax;

        /// <summary>
        /// 02/12/2026 (item 4): onde entra um item NOVO (compra, prêmio, diária, pipa aparada/achada/resgatada): na bag se couber; senão
        /// no baú do quarto (sem limite, <see cref="BauSemLimite"/>) — quem chama avisa com <see cref="MsgMochilaCheia"/>.
        /// </summary>
        public static string LocalParaNovo(EstadoEquipamento e, string tipo) => CabeNaBag(e, tipo) ? "bag" : "bau";

        /// <summary>O objeto (id de EstadoDemo.itens) está guardado no baú do quarto?</summary>
        public static bool ObjetoNoBau(EstadoEquipamento e, string id) => e.objetosNoBau != null && e.objetosNoBau.Contains(id);

        /// <summary>
        /// 02/12/2026 (item 4): guarda (<paramref name="destino"/> = "bau") ou tira ("bag") um objeto do baú do quarto. O que está
        /// vestido/em uso (<paramref name="emUso"/>) não vai para o baú.
        /// </summary>
        public static bool MoverObjeto(EstadoEquipamento e, string id, string destino, bool emUso, out string motivo)
        {
            motivo = "";
            e.objetosNoBau ??= new List<string>();
            if (string.IsNullOrEmpty(id)) { motivo = "Escolha um item."; return false; }
            if (destino == "bau")
            {
                if (emUso) { motivo = "Tire (desvista) antes de guardar no baú."; return false; }
                if (!e.objetosNoBau.Contains(id)) e.objetosNoBau.Add(id);
                return true;
            }
            e.objetosNoBau.Remove(id);
            return true;
        }

        // ------------------------------------------------------------ compatibilidade (P1)
        /// <summary>
        /// Confere o conjunto pipa + carretel (com a linha): diferença máxima de um nível entre todos os itens e
        /// sem pular níveis (no máximo um acima do maior nível já alcançado). Exceções: a linha conta pelo nível
        /// original (o desgaste não rebaixa), e a pipa exclusiva do campeão pode ser usada com a linha e o carretel atuais.
        /// </summary>
        public static bool Compativel(EstadoEquipamento e, ItemEq pipa, ItemEq carretel, out string motivo)
        {
            motivo = "";
            var niveis = new List<int>();
            bool campeao = EhCampeao(pipa);
            if (pipa != null && !campeao) niveis.AddRange(ComponentesDe(e, pipa).Select(c => c.nivel));
            if (carretel != null)
            {
                niveis.Add(carretel.nivel);
                var l = LinhaNoCarretel(e, carretel);
                if (l != null) niveis.Add(l.nivel);
            }
            if (niveis.Count == 0) return true;
            int min = niveis.Min(), max = niveis.Max();
            if (max - min > 1) { motivo = $"Conjunto incompatível: nível {min} com nível {max} (a diferença máxima é de um nível)."; return false; }
            if (max > e.maiorNivel + 1) { motivo = $"Não dá para pular níveis: você chegou no nível {e.maiorNivel}; o próximo é o {e.maiorNivel + 1}."; return false; }
            return true;
        }

        /// <summary>Pode soltar a pipa agora? (pipa equipada, carretel com linha acima de 30 m, conjunto compatível)</summary>
        public static bool PodeEmpinar(EstadoEquipamento e, out string motivo)
        {
            var p = PipaEquipada(e);
            if (p == null || p.local == "loja" || p.local == "poste") { motivo = "Você está sem pipa equipada. Abra a bag (Enter)."; return false; }
            if (p.rasgada) { motivo = "Sua pipa está rasgada. Abra a bag (Enter) e restaure antes de soltar."; return false; }   // 03/11/2026 (item 16)
            var c = CarretelEquipado(e);
            var l = LinhaNoCarretel(e, c);
            if (c == null || l == null) { motivo = "Seu carretel está sem linha. Instale uma linha pela bag (Enter)."; return false; }
            if (l.metros <= MetrosMinimos) { motivo = $"Linha com {l.metros:0} m: com 30 m ou menos não dá para soltar. Complete na loja ou troque pela bag."; return false; }
            return Compativel(e, p, c, out motivo);
        }

        /// <summary>Registra o maior nível usado (permanente).</summary>
        public static void RegistrarNivel(EstadoEquipamento e)
        {
            var p = PipaEquipada(e); var c = CarretelEquipado(e);
            int max = e.maiorNivel;
            if (p != null && !EhCampeao(p)) foreach (var k in ComponentesDe(e, p)) max = Math.Max(max, k.nivel);
            if (c != null) { max = Math.Max(max, c.nivel); var l = LinhaNoCarretel(e, c); if (l != null) max = Math.Max(max, l.nivel); }
            e.maiorNivel = Math.Min(10, max);
        }

        // ------------------------------------------------------------ ações
        public static bool EquiparPipa(EstadoEquipamento e, ItemEq pipa, out string motivo)
        {
            motivo = "";
            if (pipa == null || pipa.tipo != "pipa") { motivo = "Isso não é uma pipa."; return false; }
            if (pipa.local != "bag") { motivo = "Leve a pipa para a bag antes de equipar."; return false; }
            if (!Compativel(e, pipa, CarretelEquipado(e), out motivo)) return false;
            e.pipa = pipa.uid;
            RegistrarNivel(e);
            return true;
        }

        public static bool EquiparCarretel(EstadoEquipamento e, ItemEq carretel, out string motivo)
        {
            motivo = "";
            if (carretel == null || carretel.tipo != "carretel") { motivo = "Isso não é um carretel."; return false; }
            if (carretel.local != "bag") { motivo = "Leve o carretel para a bag antes de equipar."; return false; }
            if (!Compativel(e, PipaEquipada(e), carretel, out motivo)) return false;
            e.carretel = carretel.uid;
            RegistrarNivel(e);
            return true;
        }

        /// <summary>
        /// P2: instala a linha no carretel (grátis). 11/12/2026 (item 17b): sem limite de metros por nível; com linha já instalada,
        /// os metros somam. O conjunto continua sujeito à compatibilidade.
        /// </summary>
        public static bool InstalarLinha(EstadoEquipamento e, ItemEq linha, ItemEq carretel, out string motivo)
        {
            motivo = "";
            if (linha == null || linha.tipo != "linha" || carretel == null) { motivo = "Escolha uma linha e um carretel."; return false; }
            if (linha.local != "bag" || carretel.local != "bag") { motivo = "A linha e o carretel precisam estar na bag."; return false; }
            // 11/12/2026 (Eduardo, item 17b: "tirar o limite de distância de linha por nível; cada rolinho tem aquela quantidade de linha;
            // se ele comprar 3 e quiser pôr tudo no carretel, pode, e a distância soma sem limite"): sem teto de capacidade do carretel;
            // com linha já instalada, os metros do rolinho novo SOMAM aos dela (o rolinho é gasto) e o nível dela não muda.
            var jaNoCarretel = LinhaNoCarretel(e, carretel);
            if (jaNoCarretel != null && jaNoCarretel != linha)
            {
                float cheio = Cheio(jaNoCarretel) + Cheio(linha);   // o Completar volta a essa soma (sem teto por nível)
                jaNoCarretel.metros = (float)Math.Round(jaNoCarretel.metros + Math.Max(0f, linha.metros), 1);
                jaNoCarretel.metrosCheio = (float)Math.Round(cheio, 1);
                // 11/12/2026 (CQ do item 17b): a soma não rebaixa o nível da linha (o nível da linha instalada fica)
                e.itens.Remove(linha);
                if (carretel.uid == e.carretel) RegistrarNivel(e);
                return true;
            }
            var antiga = jaNoCarretel;
            string dentroAntes = linha.dentro;
            linha.dentro = carretel.uid;
            if (antiga != null) antiga.dentro = "";
            if (carretel.uid == e.carretel && !Compativel(e, PipaEquipada(e), carretel, out motivo))
            {
                linha.dentro = dentroAntes;
                if (antiga != null) antiga.dentro = carretel.uid;
                return false;
            }
            if (carretel.uid == e.carretel) RegistrarNivel(e);
            return true;
        }

        /// <summary>
        /// 11/12/2026 (Eduardo, item 3: "colocar na loja a opção de comprar a rabiola"; CQ: "a rabiola comprada vai para a pipa
        /// equipada, sem desmontar"): a rabiola <paramref name="nova"/> entra na pipa equipada no lugar da que estava (que volta solta
        /// para a bag, ou o baú). A pipa continua a mesma (uid, skin e tamanho da rabiola). Só não entra se o conjunto ficar com mais
        /// de um nível de diferença (a regra de montar) ou incompatível com o carretel: aí fica na bag e <paramref name="motivo"/> diz.
        /// </summary>
        public static bool PorRabiolaNaPipa(EstadoEquipamento e, ItemEq nova, out string motivo)
        {
            motivo = "";
            var pipa = PipaEquipada(e);
            if (nova == null || nova.tipo != "rabiola" || pipa == null) { motivo = "Sem pipa equipada: a rabiola ficou na bag."; return false; }
            if (pipa.local != "bag") { motivo = "A pipa equipada não está com você: a rabiola ficou na bag."; return false; }
            var comps = ComponentesDe(e, pipa);
            var velha = comps.Find(c => c.tipo == "rabiola");
            if (!EhCampeao(pipa))
            {
                var niveis = comps.Where(c => c != velha).Select(c => c.nivel).Append(nova.nivel).ToList();
                if (niveis.Max() - niveis.Min() > 1) { motivo = $"A rabiola nível {nova.nivel} não combina com a sua pipa (diferença máxima de um nível): ficou na bag."; return false; }
            }
            string localAntes = nova.local;
            nova.dentro = pipa.uid; nova.local = pipa.local;
            if (velha != null) { velha.dentro = ""; velha.local = LocalParaNovo(e, "rabiola"); }
            if (!Compativel(e, pipa, CarretelEquipado(e), out var m))
            {
                nova.dentro = ""; nova.local = localAntes;
                if (velha != null) { velha.dentro = pipa.uid; velha.local = pipa.local; }
                motivo = m + " A rabiola ficou na bag."; return false;
            }
            RegistrarNivel(e);
            return true;
        }

        /// <summary>Monta uma pipa com um componente de cada tipo (diferença máxima de um nível entre eles).</summary>
        public static bool Montar(EstadoEquipamento e, List<ItemEq> pecas, out ItemEq pipa, out string motivo)
        {
            pipa = null; motivo = "";
            if (pecas == null || pecas.Count != Componentes.Length || Componentes.Any(t => pecas.Count(p => p.tipo == t) != 1))
            { motivo = "Para montar precisa de uma armação, uma vela, um cabresto, uma rabiola e reforços."; return false; }
            string local = pecas[0].local;
            if (pecas.Any(p => p.local != local || !string.IsNullOrEmpty(p.dentro))) { motivo = "As peças precisam estar soltas no mesmo lugar."; return false; }
            int min = pecas.Min(p => p.nivel), max = pecas.Max(p => p.nivel);
            if (max - min > 1) { motivo = $"Peças de nível {min} e {max} não combinam (diferença máxima de um nível)."; return false; }
            if (local == "bag" && !CabeNaBag(e, "pipa")) { motivo = "A bag só leva uma pipa além da equipada. Guarde uma no baú do seu quarto."; return false; }
            pipa = new ItemEq { uid = "eq" + e.proxUid++, tipo = "pipa", nivel = min, origem = "montada", local = local, nome = "Pipa nível " + min };
            e.itens.Add(pipa);
            foreach (var p in pecas) p.dentro = pipa.uid;
            return true;
        }

        /// <summary>P1/P2: desmonta se houver espaço para as peças; pipa de torneio não desmonta; cada peça mantém sua origem.</summary>
        public static bool Desmontar(EstadoEquipamento e, ItemEq pipa, out string motivo)
        {
            motivo = "";
            if (pipa == null || pipa.tipo != "pipa") { motivo = "Isso não é uma pipa."; return false; }
            if (!Desmontavel(pipa)) { motivo = "Pipa exclusiva de torneio não pode ser desmontada."; return false; }
            if (Equipado(e, pipa)) { motivo = "Equipe outra pipa antes de desmontar esta."; return false; }
            if (pipa.local == "loja") { motivo = "Recupere a pipa na loja primeiro."; return false; }
            if (pipa.local == "poste") { motivo = "Resgate a pipa do poste primeiro."; return false; }
            if (pipa.rasgada) { motivo = "Restaure a pipa antes de desmontar."; return false; }   // 03/11/2026: as peças não saem inteiras de uma pipa rasgada
            var pecas = ComponentesDe(e, pipa);
            foreach (var p in pecas) p.dentro = "";
            e.itens.Remove(pipa);
            return true;
        }

        /// <summary>Move um item solto (com o que estiver dentro dele) entre a bag e o baú do quarto (o baú não tem limite).</summary>
        public static bool Mover(EstadoEquipamento e, ItemEq it, string destino, out string motivo)
        {
            motivo = "";
            if (it == null || !string.IsNullOrEmpty(it.dentro)) { motivo = "Escolha um item solto."; return false; }
            if (Equipado(e, it)) { motivo = "Item equipado não vai para o baú."; return false; }
            if (destino == "bag" && !CabeNaBag(e, it.tipo)) { motivo = "A bag só leva uma pipa além da equipada."; return false; }
            it.local = destino;
            foreach (var d in e.itens.Where(i => i.dentro == it.uid)) d.local = destino;
            return true;
        }

        /// <summary>
        /// 07/12/2026 (reformulação do combate, item 8; substitui o desgaste fixo de 10%): a linha instalada perde
        /// <paramref name="metros"/> (60% do trecho do ponto do corte até a pipa, medido na linha curva — Pipa.PerdaCorte). Nunca
        /// negativo nem NaN; a metragem não fica abaixo de 0. Devolve quanto saiu de fato.
        /// </summary>
        public static float PerderLinha(EstadoEquipamento e, float metros)
        {
            var l = LinhaNoCarretel(e, CarretelEquipado(e));
            return PerderTrecho(l, metros);
        }

        internal static float PerderTrecho(ItemEq l, float metros)
        {
            if (l == null || float.IsNaN(metros) || metros <= 0f) return 0f;
            float antes = l.metros;
            l.metros = (float)Math.Round(Math.Max(0f, l.metros - metros), 1);
            return antes - l.metros;
        }

        /// <summary>P2: completar restaura metragem e nível originais da linha instalada (preço fixo, não por metro).</summary>
        public static void CompletarLinha(ItemEq linha) { if (linha != null) linha.metros = linha.metrosCheio = Cheio(linha); }

        /// <summary>
        /// 11/12/2026 (Eduardo, item 17b: "tirar o limite de distância de linha por nível ... a distância soma sem limite"): os metros
        /// da linha cheia = a soma dos rolinhos que foram para ela (nunca o teto do nível). Save antigo (sem a soma gravada): o rolinho
        /// do nível, ou os metros que ela tem, o que for maior.
        /// </summary>
        public static float Cheio(ItemEq linha) => linha == null ? 0f : Math.Max(linha.metrosCheio > 0f ? linha.metrosCheio : Capacidade(linha.nivel), linha.metros);

        /// <summary>P1: pipa não recolhida em 5 minutos segue para recuperação na loja (preserva configuração e desgaste).</summary>
        public static void MandarParaLoja(EstadoEquipamento e, ItemEq pipa)
        {
            if (pipa == null) return;
            pipa.local = "loja";
            foreach (var d in e.itens.Where(i => i.dentro == pipa.uid)) d.local = "loja";
            if (e.pipa == pipa.uid) e.pipa = "";
        }

        // ------------------------------------------------------------ 03/11/2026 (item 16): pipa enroscada no poste/fio
        /// <summary>
        /// 03/11/2026: a pipa enroscou num poste/fio: sai do equipamento e fica "no poste" até o jogador ir ao pé do poste e
        /// resgatar (<see cref="ResgatarDoPoste"/>). Antes ia direto para a loja e o jogador perdia a pipa.
        /// </summary>
        public static void MandarParaPoste(EstadoEquipamento e, ItemEq pipa, float x, float y, float z, float noX = 0f, float noY = 0f, float noZ = 0f)
        {
            if (pipa == null) return;
            pipa.local = "poste";
            pipa.posteX = x; pipa.posteY = y; pipa.posteZ = z;
            pipa.noX = noX; pipa.noY = noY; pipa.noZ = noZ;   // 11/12/2026 (item 4)
            foreach (var d in e.itens.Where(i => i.dentro == pipa.uid)) d.local = "poste";
            if (e.pipa == pipa.uid) e.pipa = "";
        }

        /// <summary>03/11/2026: pipas esperando resgate no poste.</summary>
        public static IEnumerable<ItemEq> NoPoste(EstadoEquipamento e) => e.itens.Where(i => i.tipo == "pipa" && i.local == "poste");

        /// <summary>
        /// 03/11/2026: tirou a pipa do poste: volta RASGADA. Sem pipa equipada, volta equipada na bag; senão na bag (se couber) ou
        /// no baú do quarto (sem limite). <paramref name="destino"/> = bag · bau.
        /// </summary>
        public static bool ResgatarDoPoste(EstadoEquipamento e, ItemEq pipa, out string destino, out string motivo)
        {
            destino = ""; motivo = "";
            if (pipa == null || pipa.local != "poste") { motivo = "Essa pipa não está no poste."; return false; }
            bool semPipa = PipaEquipada(e) == null;
            destino = semPipa ? "bag" : LocalParaNovo(e, "pipa");
            pipa.local = destino;
            foreach (var d in e.itens.Where(i => i.dentro == pipa.uid)) d.local = destino;
            pipa.rasgada = true;
            if (semPipa && destino == "bag") e.pipa = pipa.uid;
            return true;
        }

        // ------------------------------------------------------------ 02/12/2026 (lote 02/12, item 07): pipa cortada caída no mapa
        // Eduardo: "Precisa ter como eu ignorar minha pipa se ela for cortada ... tem a rota localização com um tempo pra poder ir
        // buscar e se não for buscar ela deve ficar no mapa pra qualquer um pegar ... se tiver com skin comprada a skin volta pro dono
        // e o resto da pipa fica com o outro". A cortada sai do equipamento na hora (o jogador pode equipar outra da bag ou pegar a
        // grátis na loja) e fica "no chão" até ele buscar; acabou o tempo, qualquer um pega.

        /// <summary>02/12/2026 (item 07): tempo (s) em que só o dono pode pegar a pipa caída (o mesmo das 5 min da Bíblia P1).</summary>
        public const int ChaoSegundos = 300;

        /// <summary>02/12/2026 (item 07): a pipa foi cortada e está caída em (x, y, z): sai do equipamento e da bag até o dono buscar.</summary>
        public static void MandarParaChao(EstadoEquipamento e, ItemEq pipa, float x, float y, float z, long fimUtc)
        {
            if (pipa == null) return;
            pipa.local = "chao";
            pipa.chaoX = x; pipa.chaoY = y; pipa.chaoZ = z; pipa.chaoFim = fimUtc;
            foreach (var d in e.itens.Where(i => i.dentro == pipa.uid)) d.local = "chao";
            if (e.pipa == pipa.uid) e.pipa = "";
        }

        /// <summary>02/12/2026 (item 07): pipas caídas no mapa esperando o dono.</summary>
        public static IEnumerable<ItemEq> NoChao(EstadoEquipamento e) => e.itens.Where(i => i.tipo == "pipa" && i.local == "chao");

        /// <summary>
        /// 02/12/2026 (item 07): o dono pegou a caída: volta inteira (sem custo). Sem pipa equipada, volta equipada na bag; senão na bag
        /// (se couber) ou no baú do quarto (sem limite), como o resgate do poste.
        /// </summary>
        public static bool PegarDoChao(EstadoEquipamento e, ItemEq pipa, out string destino, out string motivo)
        {
            destino = ""; motivo = "";
            if (pipa == null || pipa.local != "chao") { motivo = "Essa pipa não está caída no mapa."; return false; }
            bool semPipa = PipaEquipada(e) == null;
            destino = semPipa ? "bag" : LocalParaNovo(e, "pipa");
            pipa.local = destino;
            foreach (var d in e.itens.Where(i => i.dentro == pipa.uid)) d.local = destino;
            if (semPipa && destino == "bag") e.pipa = pipa.uid;
            if (destino == "bau") motivo = MsgMochilaCheia;
            return true;
        }

        /// <summary>02/12/2026 (item 07): protegida (P2: Rubis, nível 10, torneio) ou a primeira da campanha não fica com outro: volta ao dono.</summary>
        public static bool PodeSerLevada(EstadoEquipamento e, ItemEq pipa) =>
            pipa != null && !Protegida(e, pipa) && !EhCampeao(pipa) && pipa.origem != "campanha";

        /// <summary>
        /// 02/12/2026 (item 07): acabou o tempo e outro pegou a caída: a pipa sai do equipamento do dono; a skin comprada fica com o dono
        /// (continua na coleção <see cref="EstadoEquipamento.skins"/>). Devolve a skin ("" = sem skin).
        /// </summary>
        public static string LevadaDoChao(EstadoEquipamento e, ItemEq pipa)
        {
            if (pipa == null || pipa.local != "chao") return "";
            string skin = pipa.skin ?? "";
            if (skin != "" && !e.skins.Contains(skin)) e.skins.Add(skin);
            e.itens.RemoveAll(i => i.dentro == pipa.uid);
            e.itens.Remove(pipa);
            if (e.pipa == pipa.uid) e.pipa = "";
            return skin;
        }

        /// <summary>03/11/2026: restaura a pipa rasgada (o pagamento de <see cref="PrecoRestaurar"/> é feito por quem chama, como no Recuperar).</summary>
        public static bool Restaurar(EstadoEquipamento e, ItemEq pipa, out string motivo)
        {
            motivo = "";
            if (pipa == null || pipa.tipo != "pipa" || !pipa.rasgada) { motivo = "Essa pipa não está rasgada."; return false; }
            if (pipa.local != "bag" && pipa.local != "bau") { motivo = "A pipa precisa estar na bag ou no baú."; return false; }
            pipa.rasgada = false;
            return true;
        }

        public static bool Recuperar(EstadoEquipamento e, ItemEq pipa, out string motivo)
        {
            motivo = "";
            if (pipa == null || pipa.local != "loja") { motivo = "Essa pipa não está na loja."; return false; }
            bool semPipa = PipaEquipada(e) == null;
            // 02/12/2026 (item 4): com a bag cheia a pipa recuperada vai para o baú do quarto (antes era recusada)
            string local = semPipa ? "bag" : LocalParaNovo(e, "pipa");
            pipa.local = local;
            foreach (var d in e.itens.Where(i => i.dentro == pipa.uid)) d.local = local;
            if (semPipa) e.pipa = pipa.uid;
            if (local == "bau") motivo = MsgMochilaCheia;
            return true;
        }

        /// <summary>
        /// Atributos fictícios do jogo (P1: alcance, controle, estabilidade, resposta e resistência) aplicados ao voo.
        /// A Bíblia não fixa números: alcance = metros da linha; o resto é proposta suave, por nível.
        /// </summary>
        // ------------------------------------------------------------ venda à loja (P1: recompra por 35% do valor de referência)
        /// <summary>
        /// Pode vender este item à loja? Valor = 35% do preço em Coins do nível (valor de referência). O que a Bíblia deixou
        /// para alinhamento NÃO é vendido (sem inventar regra): pipa montada (recompra de conjunto), linha gasta (desgaste),
        /// nível 10 (sem preço em Coins), prêmios de torneio (não vão para a loja), item equipado.
        /// </summary>
        public static bool PodeVender(EstadoEquipamento e, ItemEq it, out int valor, out string motivo)
        {
            valor = 0; motivo = "";
            if (it == null || it.local != "bag" || !string.IsNullOrEmpty(it.dentro)) { motivo = "Só itens soltos da bag."; return false; }
            if (Equipado(e, it)) { motivo = "Tire do equipamento antes de vender."; return false; }
            if (it.origem == "torneio" || it.origem == "torneio_campeao") { motivo = "Prêmios de torneio não são vendidos à loja (só troca direta ou consignado)."; return false; }
            if (it.origem == "campanha") { motivo = "A primeira pipa da campanha não pode ser perdida."; return false; }
            if (it.tipo == "pipa") { motivo = "Desmonte a pipa para vender as peças (a recompra de conjuntos ainda vai ser definida)."; return false; }
            if (it.nivel >= 10) { motivo = "Itens nível 10 ainda não têm valor de recompra definido."; return false; }
            if (it.tipo == "linha" && it.metros < Cheio(it) - 0.01f) { motivo = "Linha gasta: complete antes de vender (a recompra com desgaste ainda vai ser definida)."; return false; }
            if (it.tipo == "carretel" && LinhaNoCarretel(e, it) != null) { motivo = "Tire a linha do carretel antes de vender."; return false; }
            valor = (int)Math.Floor(PrecoCoins(it.nivel) * 0.35);
            return true;
        }

        public static bool Vender(EstadoEquipamento e, ItemEq it, out int valor, out string motivo)
        {
            if (!PodeVender(e, it, out valor, out motivo)) return false;
            e.itens.Remove(it);
            return true;
        }

        // ------------------------------------------------------------ baús de equipamentos (P1 + P2 §13)
        /// <summary>Uma oferta de baú: as peças exatas (tipo, nível) e o preço final em Rubis, mostrados antes de comprar.</summary>
        [Serializable]
        public class OfertaBau
        {
            public string categoria;
            public List<string> tipos = new List<string>();
            public List<int> niveis = new List<int>();
            public int precoRubis;
        }

        /// <summary>Comum: 3 peças níveis 1–4 · Avançado: 4 peças 5–7 · Lendário: 5 peças 8–10.</summary>
        public static (int pecas, int min, int max) Faixa(string categoria) => categoria == "lendario" ? (5, 8, 10) : categoria == "avancado" ? (4, 5, 7) : (3, 1, 4);

        static readonly string[] TiposBau = { "armacao", "vela", "cabresto", "rabiola", "reforcos", "linha", "carretel" };

        /// <summary>
        /// Três ofertas geradas sem cobrar (P1). O conjunto respeita a compatibilidade (no máximo um nível de diferença entre as
        /// peças). Skins nos baús avançado/lendário ficam para quando houver o catálogo de skins avançadas/lendárias.
        /// </summary>
        public static List<OfertaBau> GerarOfertas(string categoria, Random r)
        {
            var (n, min, max) = Faixa(categoria);
            var lista = new List<OfertaBau>();
            for (int k = 0; k < 3; k++)
            {
                var o = new OfertaBau { categoria = categoria };
                int baseN = r.Next(min, max + 1);
                int lado = baseN == max ? -1 : baseN == min ? 1 : (r.Next(2) == 0 ? -1 : 1);   // um só sentido: no máximo 1 nível de diferença
                var tipos = TiposBau.OrderBy(_ => r.Next()).Take(n).ToList();
                foreach (var t in tipos)
                {
                    int nv = Math.Clamp(baseN + (r.Next(3) == 0 ? lado : 0), min, max);
                    o.tipos.Add(t); o.niveis.Add(nv);
                }
                o.precoRubis = PrecoBau(o);
                lista.Add(o);
            }
            return lista;
        }

        /// <summary>P2 §13: soma dos preços em Rubis dos itens exatos, −15%, arredondado para cima.</summary>
        public static int PrecoBau(OfertaBau o)
        {
            int soma = 0;
            for (int i = 0; i < o.tipos.Count; i++) soma += PrecoRubis(o.niveis[i]);
            return (soma * 85 + 99) / 100;   // inteiro: 240 → 204 exato, 45 → 38,25 → 39 (sem erro de ponto flutuante)
        }

        /// <summary>Entrega as peças do baú (origem "bau_equip": abaixo do nível 10 não ganham proteção só por virem do baú).</summary>
        public static void AbrirBau(EstadoEquipamento e, OfertaBau o)
        {
            for (int i = 0; i < o.tipos.Count; i++) CriarItem(e, o.tipos[i], o.niveis[i], "bau_equip");
        }

        public static void Atributos(EstadoEquipamento e, out float alcance, out float resistencia, out float estabilidade, out int nivelRabiola)
        {
            var p = PipaEquipada(e);
            var l = LinhaNoCarretel(e, CarretelEquipado(e));
            alcance = l != null ? l.metros : 0f;
            var comps = ComponentesDe(e, p);
            float media = comps.Count > 0 ? (float)comps.Average(c => c.nivel) : 1f;
            if (l != null) media = (media * comps.Count + l.nivel) / (comps.Count + 1);
            resistencia = 1f + 0.08f * (media - 1f);
            var rab = comps.Find(c => c.tipo == "rabiola");
            nivelRabiola = rab != null ? rab.nivel : 0;
            // antes: sem rabiola 3,0 e com a rabiola colorida 3,6 — a rabiola nível 4 chega no 3,6 e o teto fica em 4,2
            estabilidade = 3f + (rab != null ? Math.Min(1.2f, 0.2f * (rab.nivel - 1)) : 0f);
        }
    }
}
