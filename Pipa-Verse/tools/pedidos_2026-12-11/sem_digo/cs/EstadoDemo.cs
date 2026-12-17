using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using PipaVerse.Historia;
using UnityEngine;

namespace PipaVerse.Demo
{
    /// <summary>
    /// Progresso do jogador guardado entre sessões: personagem criado, introdução concluída, inventário, pipa
    /// equipada, moedas e campanha. Desde 15/10/2026 vai para Persistencia (arquivo local hoje, servidor depois);
    /// saves antigos do PlayerPrefs são migrados na primeira leitura.
    /// Moedas pela Bíblia Mestra: Reelo Coins e Reelo Rubi (substituem Relo Coin / Relo Safira).
    /// </summary>
    [System.Serializable]
    public class EstadoDemo
    {
        /// <summary>2 = save com Reelo Coins/Rubi e campanha (15/10/2026).</summary>
        public int versao = 2;
        public string nome = "";
        /// <summary>Apelido que a rua usa (prólogo, cena 2); "" = usa o nome.</summary>
        public string apelido = "";
        /// <summary>índice do modelo escolhido na criação (corpo/rosto/cabelo/roupa)</summary>
        public int modelo = 0;
        public bool introConcluida;
        // saldo inicial de todo jogo novo (Novo/Resetar): 19/10/2026, o Eduardo fixou 2000 Reelo Coins + 300 Reelo Rubis
        // (apresentação das lojas). Saves já existentes mantêm o saldo que têm.
        public const int COINS_INICIAIS = 2000, RUBIS_INICIAIS = 300;
        public int reeloCoins = COINS_INICIAIS;
        public int reeloRubis = RUBIS_INICIAIS;
        /// <summary>Ids de créditos/débitos já aplicados (Carteira): impede pagar o mesmo prêmio duas vezes.</summary>
        public List<string> transacoes = new List<string>();
        public EstadoCampanha campanha = new EstadoCampanha();
        public List<string> itens = new List<string>();
        // pipa equipada
        public string pipaModelo = "pipa_branca";
        public string linha = "linha_50";
        public string rabiola = "";
        /// <summary>boné (loja de roupas); "" = sem boné</summary>
        public string bone = "";
        /// <summary>cor da bag (loja de roupas)</summary>
        public string bag = "mochila_azul_laranja";
        /// <summary>roupa Genies de cima (ou vestido) vestida; "" = a do avatar</summary>
        public string roupaCima = "";
        /// <summary>roupa Genies de baixo vestida; "" = a do avatar</summary>
        public string roupaBaixo = "";
        /// <summary>definição do avatar Genies (JSON); "" = ainda não criado</summary>
        public string avatarGenies = "";
        /// <summary>
        /// 18/11/2026 (T10, Eduardo: "não faz sentido o jogador poder mudar as características físicas toda vez… é só na primeira
        /// vez que ele escolhe"): corpo, pele, cabelo e rosto já foram escolhidos (no espelho, uma vez). Daí em diante o espelho não
        /// abre mais o físico e o guarda-roupa abre direto nas roupas. Saves de antes do campo: ver <see cref="MigrarFisico"/>.
        /// </summary>
        public bool fisicoEscolhido;
        /// <summary>Equipamento de pipa por instância: pipa montada, peças, linhas, carretéis, baú (16/10/2026).</summary>
        public EstadoEquipamento equip = new EstadoEquipamento();
        /// <summary>Bike do jogador: manobras (coleção e 4 vagas), cores e onde ela está (16/10/2026, Bicicletaria.cs).</summary>
        public EstadoBike bike = new EstadoBike();
        /// <summary>Skate do jogador: manobras, peças, estampa/cores e onde ele está (17/10/2026, LojaSkate.cs).</summary>
        public EstadoSkate skate = new EstadoSkate();
        /// <summary>Manobras de pipa do jogador: coleção e 4 vagas (17/10/2026, ManobrasPipa.cs).</summary>
        public EstadoPipaManobras pipaManobras = new EstadoPipaManobras();
        /// <summary>
        /// 02/12/2026 (item 14, Eduardo: "ficar ali tipo na rodinha de skil quando to a pé pra eu selecionar ele pra poder equipar"):
        /// as 4 vagas da roda A PÉ (a mesma barra das manobras, teclas Q E R T; JogoManobras, modo "ape"). "" = vazia; "skate" = o
        /// skate guardado na bag. O item 08 (provocações) usa esta mesma lista.
        /// </summary>
        public List<string> vagasApe = new List<string> { "", "", "", "" };
        /// <summary>Missões diárias (28/10/2026): cortes do dia e ajudas à Dona Cida (Diarias/RegrasDiarias.cs).</summary>
        public Diarias.EstadoDiarias diarias = new Diarias.EstadoDiarias();
        /// <summary>09/12/2026: tutorial do Digo e missões "A roda da Vila" com o Otávio (Historia/RodaVila.cs, JogoRodaVila*.cs).</summary>
        public EstadoRodaVila rodaVila = new EstadoRodaVila();

        const string Chave = "pipaverse.demo";   // save antigo (PlayerPrefs)
        /// <summary>
        /// 01/12/2026 (Modo Online): o save da história continua na chave "jogador"; o online tem a dele ("jogador_online") e nunca
        /// grava por cima do da história.
        /// </summary>
        const string ChaveHistoria = "jogador", ChaveOnline = "jogador_online";
        static string ChaveSave => ModoJogo.Online ? ChaveOnline : ChaveHistoria;
        /// <summary>Chave em que ESTE estado grava (a do modo em que foi lido/criado): um estado do online nunca grava na da história,
        /// mesmo que o modo mude depois (volta ao menu no editor). Fora do JSON.</summary>
        [System.NonSerialized] string chave;
        string MinhaChave => string.IsNullOrEmpty(chave) ? ChaveSave : chave;

        public static EstadoDemo Carregar()
        {
            var s = Persistencia.Atual.Ler(ChaveSave);
            bool migrar = false;
            if (string.IsNullOrEmpty(s) && !ModoJogo.Online) { s = PlayerPrefs.GetString(Chave, ""); migrar = !string.IsNullOrEmpty(s); }   // 01/12/2026: o save antigo é da história
            if (string.IsNullOrEmpty(s)) return Novo();
            try
            {
                var e = JsonUtility.FromJson<EstadoDemo>(s) ?? Novo();
                var j = JObject.Parse(s);
                if (((int?)j["versao"] ?? 1) < 2)
                {
                    // demo → v2: Relo Coin/Safira viram Reelo Coins/Rubi; quem já concluiu a introdução fez o tutorial básico
                    e.reeloCoins = (int?)j["reloCoin"] ?? e.reeloCoins;
                    e.reeloRubis = (int?)j["reloSafira"] ?? e.reeloRubis;
                    e.campanha ??= new EstadoCampanha();
                    e.campanha.tutorialBasico = e.introConcluida;
                    e.versao = 2;
                    migrar = true;
                }
                e.transacoes ??= new List<string>();
                e.campanha ??= new EstadoCampanha();
                e.equip ??= new EstadoEquipamento();
                e.equip.objetosNoBau ??= new List<string>();   // 02/12/2026 (item 4): save antigo = nada no baú (tudo continua na bag)
                e.bike ??= new EstadoBike();
                e.skate ??= new EstadoSkate();
                e.diarias ??= new Diarias.EstadoDiarias();
                // 09/12/2026: save de antes do arco do Otávio = tudo preservado, o arco liberado e o tutorial do Digo opcional
                if (RodaVila.Migrar(e)) migrar = true;
                // 11/12/2026 (Eduardo): Prólogo e Cap. 1–2 removidos — save parado neles volta ao jogo livre (tutorial do Digo segue o RodaVila)
                if (ModoJogo.TirarMissoesDoDigo(e)) migrar = true;
                MigrarFisico(e, j);   // 18/11/2026 (T10): só na memória; o save não é regravado por isto
                Bike.Normalizar(e.bike); SkateLoja.Normalizar(e.skate);   // saves de antes das peças (17/10/2026)
                if (!e.equip.migrado) { e.MigrarEquipamento(); migrar = true; }
                if (e.LimparPipasRemovidas()) migrar = true;   // 18/11/2026 (T4): skins apagadas saem do save e o valor volta
                e.chave = ChaveSave;
                if (migrar) e.Salvar();
                return e;
            }
            catch (System.Exception ex) { Debug.LogWarning($"[Save] save ilegível, começando do zero: {ex.Message}"); return Novo(); }
        }

        /// <summary>
        /// 18/11/2026 (T10): save sem o campo <see cref="fisicoEscolhido"/> (de antes do pedido): quem já tem avatar gravado ou já
        /// passou do Prólogo escolheu o físico e não é obrigado a escolher de novo.
        /// </summary>
        public static void MigrarFisico(EstadoDemo e, JObject j)
        {
            if (e == null || (j != null && j["fisicoEscolhido"] != null)) return;
            e.fisicoEscolhido = !string.IsNullOrEmpty(e.avatarGenies) || (e.campanha != null && e.campanha.prologoConcluido);
        }

        public static EstadoDemo Novo()
        {
            var e = new EstadoDemo();
            e.chave = ChaveSave;
            e.itens.Add("pipa_branca");
            e.itens.Add("linha_50");
            Equip.Inicial(e.equip);
            RodaVila.Migrar(e);   // 09/12/2026: jogo novo = o tutorial do Digo vem depois do Prólogo
            ModoJogo.TirarMissoesDoDigo(e);   // 11/12/2026: sem o Prólogo (jogo novo: criação e depois o tutorial do Digo)

            return e;
        }

        /// <summary>Volta ao começo mantendo o mesmo objeto (quem guarda a referência continua valendo).</summary>
        public void Resetar()
        {
            var n = Novo();
            nome = n.nome; apelido = n.apelido; modelo = n.modelo; introConcluida = false;
            reeloCoins = n.reeloCoins; reeloRubis = n.reeloRubis; transacoes = n.transacoes; campanha = n.campanha;
            itens = n.itens; pipaModelo = n.pipaModelo; linha = n.linha; rabiola = n.rabiola; bone = n.bone; bag = n.bag; avatarGenies = n.avatarGenies;
            roupaCima = n.roupaCima; roupaBaixo = n.roupaBaixo; equip = n.equip; bike = n.bike; skate = n.skate; diarias = n.diarias;
            fisicoEscolhido = false;   // 18/11/2026 (T10): jogo novo escolhe o físico de novo (no espelho do Prólogo)
            rodaVila = n.rodaVila;     // 09/12/2026: o arco do Otávio volta ao começo
            ModoJogo.TirarMissoesDoDigo(this);   // 11/12/2026: sem o Prólogo (o tutorial do Digo vem depois da criação)
        }

        /// <summary>20/10/2026: medição automática (-medir) — nada é gravado no save do jogador.</summary>
        public static bool SemGravar;

        /// <summary>
        /// 20/10/2026: trava de teste no editor que sobrevive ao recarregar do domínio ao entrar em Play (o static acima volta a
        /// false e o menu gravava o save antes de o teste ligá-lo). Ligada por tools/ue/rs/sem_gravar.cs; vale 40 min.
        /// </summary>
        public static bool SemGravarTeste
        {
            get
            {
#if UNITY_EDITOR
                var ate = UnityEditor.SessionState.GetString("PV_SemGravarAte", "");
                return long.TryParse(ate, out var t) && System.DateTime.UtcNow.Ticks < t;
#else
                return false;
#endif
            }
        }

        public void Salvar()
        {
            if (SemGravar || SemGravarTeste) return;
            Persistencia.Atual.Gravar(MinhaChave, JsonUtility.ToJson(this, true));
        }

        public static void Apagar()
        {
            Persistencia.Atual.Apagar(ChaveSave);
            if (ModoJogo.Online) return;   // 01/12/2026: o save antigo (PlayerPrefs) é da história; apagar o online não mexe nele
            PlayerPrefs.DeleteKey(Chave);
            PlayerPrefs.Save();
        }

        /// <summary>
        /// 01/12/2026 (Modo Online): o estado do online (chave "jogador_online"), já como "depois do Prólogo" (sem a história). Se o
        /// online ainda não tem personagem, o nome, o apelido e o corpo/rosto/cabelo vêm do save da história — só LIDOS (o save da
        /// história não é gravado). Moedas, itens, equipamento e diárias do online são só dele. Sem personagem em nenhum dos dois,
        /// o jogo abre a criação do personagem.
        /// </summary>
        public static EstadoDemo CarregarOnline()
        {
            var e = Carregar();   // ModoJogo.Online: lê só a chave do online
            if (string.IsNullOrEmpty(e.nome))
            {
                try
                {
                    var s = Persistencia.Atual.Ler(ChaveHistoria);
                    var h = string.IsNullOrEmpty(s) ? null : JsonUtility.FromJson<EstadoDemo>(s);
                    if (h != null && !string.IsNullOrEmpty(h.nome))
                    {
                        e.nome = h.nome; e.apelido = h.apelido; e.modelo = h.modelo; e.avatarGenies = h.avatarGenies ?? "";
                        MigrarFisico(h, JObject.Parse(s));
                        e.fisicoEscolhido = h.fisicoEscolhido;
                    }
                }
                catch (System.Exception ex) { Debug.LogWarning($"[Save] online: não deu para ler o personagem da história: {ex.Message}"); }
            }
            ModoJogo.PrepararEstadoOnline(e);
            return e;
        }

        /// <summary>
        /// Save antigo (pipa/linha/rabiola por id) → equipamento novo: pipa branca nível 1 + carretel nível 1 com 50 m;
        /// o carretel +10 m vira carretel nível 2 com linha; a rabiola colorida, rabiola nível 2. As pipas coloridas compradas (skins
        /// Verde/Sol/Céu/Fogo, apagadas em 18/11/2026) não viram skin: o valor delas volta em <see cref="LimparPipasRemovidas"/>.
        /// </summary>
        public void MigrarEquipamento()
        {
            Equip.Inicial(equip);
            if (Tem("linha_60") || Tem("linha_70")) Equip.CriarCarretelComLinha(equip, 2, "colecionavel");
            if (Tem("rabiola_colorida")) Equip.CriarItem(equip, "rabiola", 2, "colecionavel");
        }

        /// <summary>Aviso da última limpeza de skins apagadas ("" = nada mudou); o jogo mostra uma vez e zera.</summary>
        public static string AvisoPipasRemovidas = "";

        /// <summary>
        /// 18/11/2026 (TAREFA 4): save antigo com pipa/skin que não existe mais (<see cref="Catalogo.SkinsRemovidas"/>). Ao carregar: a skin
        /// sai da coleção (equip.skins) e da lista antiga (itens); a pipa que estava com ela volta à aparência padrão (a quadrada, papel)
        /// e o valor pago volta em Reelo Coins, uma vez só (transação "t4_devolve_&lt;id&gt;"). Skin com id que nenhum catálogo conhece
        /// (nem o fixo nem o das pipas-modelo) também sai, sem valor (só quando o catálogo das pipas-modelo carregou, para nunca apagar
        /// uma pipa-modelo por falha de leitura). Nada fica como item fantasma. Devolve true se mudou o save.
        /// </summary>
        public bool LimparPipasRemovidas()
        {
            bool mudou = false;
            int devolvido = 0;
            var nomes = new List<string>();
            bool catalogoModelosOk = PipasModelos.Todas.Length > 0 && Catalogo.Itens.Exists(i => !string.IsNullOrEmpty(i.modeloRef));
            bool Some(string id) => !string.IsNullOrEmpty(id) && (Catalogo.SkinsRemovidas.ContainsKey(id) || (catalogoModelosOk && Catalogo.De(id) == null));
            void Devolver(string id)
            {
                if (!Catalogo.SkinsRemovidas.TryGetValue(id, out int valor) || Carteira.JaAplicado(this, "t4_devolve_" + id)) return;
                reeloCoins += valor; transacoes.Add("t4_devolve_" + id);   // como Carteira.Aplicar, sem gravar no meio da leitura
                devolvido += valor; nomes.Add(id);
            }
            equip.skins ??= new List<string>();
            for (int i = equip.skins.Count - 1; i >= 0; i--)
                if (Some(equip.skins[i])) { Devolver(equip.skins[i]); equip.skins.RemoveAt(i); mudou = true; }
            for (int i = itens.Count - 1; i >= 0; i--)
                if (Catalogo.SkinsRemovidas.ContainsKey(itens[i])) { Devolver(itens[i]); itens.RemoveAt(i); mudou = true; }
            foreach (var p in equip.itens)
                if (p != null && Some(p.skin)) { Devolver(p.skin); p.skin = ""; p.material = MaterialPipa.Papel; mudou = true; }
            if (Catalogo.SkinsRemovidas.ContainsKey(pipaModelo ?? "")) { Devolver(pipaModelo); pipaModelo = "pipa_branca"; mudou = true; }
            if (devolvido > 0)
            {
                AvisoPipasRemovidas = $"Algumas pipas antigas saíram da Reelo Pipas: você recebeu {devolvido} Reelo Coins de volta.";
                Debug.Log($"[Save] T4: skins apagadas tiradas do save ({string.Join(", ", nomes)}); devolvidos {devolvido} Reelo Coins.");
            }
            else if (mudou) Debug.Log("[Save] T4: skins sem modelo tiradas do save (já devolvidas antes ou desconhecidas).");
            return mudou;
        }

        public bool Tem(string item) => itens.Contains(item);

        public void Adicionar(string item)
        {
            itens.Add(item);
            Salvar();
        }
    }

    /// <summary>Catálogo de itens da demo (valores fictícios de teste).</summary>
    public static class Catalogo
    {
        public class Item
        {
            public string id, nome, tipo, descricao;
            public int preco;
            public Color cor = Color.white;
            /// <summary>metros de linha (tipo linha)</summary>
            public int metros;
            /// <summary>roupa Genies: "cima", "baixo" ou "inteira"</summary>
            public string parte;
            // 16/10/2026: cartões de equipamento e ofertas da loja de pipas (Inventario)
            /// <summary>uid do item de equipamento (ItemEq) que este cartão mostra.</summary>
            public string uid = "";
            /// <summary>Tipo real do equipamento (pipa, armacao, linha, carretel…); "tipo" é o modelo da vitrine.</summary>
            public string eqTipo = "";
            public int nivel;
            /// <summary>21/10/2026 (T19): carretel do jogador com linha instalada = nível dessa linha (0 = sem linha); o cartão e a mão do avatar mostram a linha.</summary>
            public int linhaNivel;
            public int precoRubis;
            /// <summary>Oferta da loja: comprar · completar · recuperar ("" = item comum).</summary>
            public string oferta = "";
            /// <summary>18/10/2026: skin de pipa — material da vela (Papel · Plastico · Tecido).</summary>
            public MaterialPipa material = MaterialPipa.Papel;
            /// <summary>Skin bicolor: cor da folha de baixo (null = a mesma de <see cref="cor"/>).</summary>
            public Color? corBaixo;
            /// <summary>Cor da folha de baixo da skin.</summary>
            public Color CorBaixo => corBaixo ?? cor;
            /// <summary>28/10/2026: skin que troca a pipa inteira por uma das 49 pipas-modelo aprovadas (<see cref="PipasModelos"/>); "" = pipa de sempre tingida.</summary>
            public string modeloRef = "";
            /// <summary>31/10/2026: aba Masculino/Feminino da Reelo Wear (roupas, bonés e bags); Unissex aparece nas duas.</summary>
            public PipaVerse.AvatarProprio.PublicoPeca publico;
            /// <summary>29/11/2026 (item 13): cartão de cor do carretel novo (id de <see cref="CoresCarretel"/>; "" = cartão comum).</summary>
            public string corCarretel = "";
        }

        /// <summary>28/10/2026: as 49 pipas-modelo aprovadas entram como skins da Reelo Pipas (preço pela complexidade de cada uma).</summary>
        static Catalogo()
        {
            try { PipasModelos.AdicionarAoCatalogo(Itens); }
            catch (System.Exception e) { Debug.LogError("[Catalogo] pipas-modelo: " + e.Message); }
            // 09/12/2026: estampas da roda da Vila (prêmio da M03, fora da venda) e o Emblema Da Roda da Vila (M06)
            try { RodaVila.AdicionarAoCatalogo(Itens); }
            catch (System.Exception e) { Debug.LogError("[Catalogo] roda da Vila: " + e.Message); }
        }

        /// <summary>
        /// 18/11/2026 (TAREFA 4, Eduardo: "você excluiu as pipas que eu pedi, mas não removeu da loja e nem do inventário"): skins
        /// APAGADAS do catálogo. Eram a pipa antiga tingida (Verde/Sol/Céu/Fogo) e as impermeáveis da pipa clássica de 2 varetas
        /// (18/10), sem modelo próprio desde 11/11 (só a quadrada de 3 varetas ficou). Valor = o que a loja cobrava; um save antigo
        /// que tenha alguma recebe esse valor de volta em Reelo Coins ao carregar (<see cref="EstadoDemo.LimparPipasRemovidas"/>).
        /// Lista também em tools/pedidos_2026-11-18/t4/lista_removidas.txt.
        /// </summary>
        public static readonly Dictionary<string, int> SkinsRemovidas = new Dictionary<string, int>
        {
            { "pipa_verde", 1000 }, { "pipa_sol", 1000 }, { "pipa_ceu", 1000 }, { "pipa_fogo", 1000 },
            { "pipa_plastico_vermelho", 2000 }, { "pipa_plastico_azul", 2000 }, { "pipa_plastico_amarelo", 2000 }, { "pipa_plastico_fume", 2000 },
            { "pipa_tecido_vermelho", 2000 }, { "pipa_tecido_azul", 2000 }, { "pipa_tecido_verde", 2000 }, { "pipa_tecido_bicolor", 2000 },
            // 11/11/2026: os 5 losangos (pipas-modelo) apagados junto com a pipa de 2 varetas — preço do catálogo de 28/10
            { "pipa_modelo_losango_chevron", 2300 }, { "pipa_modelo_losango_quatro", 2500 }, { "pipa_modelo_losango_listrado", 2250 },
            { "pipa_modelo_losango_arco_iris", 2450 }, { "pipa_modelo_losango_degrade", 2750 },
        };

        public static readonly List<Item> Itens = new List<Item>
        {
            new Item { id = "pipa_branca", nome = "Aparência padrão", tipo = "skin", preco = 0, cor = Color.white, descricao = "A pipa de todo começo." },
            new Item { id = "linha_50", nome = "Linha 50 m", tipo = "linha", preco = 0, metros = 50, descricao = "Carretel básico." },
            new Item { id = "linha_60", nome = "Carretel +10 m", tipo = "linha", preco = 60, metros = 60, descricao = "Linha de 60 m." },
            new Item { id = "linha_70", nome = "Carretel +20 m", tipo = "linha", preco = 110, metros = 70, descricao = "Linha de 70 m." },
            new Item { id = "rabiola_colorida", nome = "Rabiola colorida", tipo = "rabiola", preco = 40, descricao = "Fitas coloridas; a pipa fica mais estável." },   // 04/12/2026: rabiola de fitas (os laços saíram do jogo)
            // loja de roupas: bonés, chapéu e mochilas (modelos 3D da pasta "Objetos dos npcs")
            new Item { id = "bone_iranam", nome = "Boné aba reta preto", tipo = "bone", preco = 60, cor = new Color(0.12f, 0.12f, 0.14f), descricao = "Aba reta com detalhe vermelho." },
            new Item { id = "bone_ny", nome = "Boné NY", tipo = "bone", preco = 80, cor = new Color(0.2f, 0.17f, 0.15f), descricao = "Clássico da quebrada." },
            new Item { id = "bone_snapback", nome = "Boné bege", tipo = "bone", preco = 50, cor = new Color(0.85f, 0.72f, 0.55f), descricao = "Snapback liso." },
            new Item { id = "chapeu_bucket", nome = "Chapéu bucket", tipo = "bone", preco = 70, cor = new Color(0.35f, 0.38f, 0.36f), descricao = "Bucket de brim." },
            new Item { id = "mochila_azul_laranja", nome = "Mochila azul e laranja", tipo = "bag", preco = 0, cor = new Color(0.3f, 0.2f, 0.6f), descricao = "A mochila de sempre." },
            new Item { id = "mochila_montblank", nome = "Mochila preta", tipo = "bag", preco = 90, cor = new Color(0.12f, 0.14f, 0.18f), descricao = "Discreta e firme." },
            new Item { id = "mochila_converse", nome = "Mochila vermelha", tipo = "bag", preco = 90, cor = new Color(0.8f, 0.15f, 0.12f), descricao = "Estilo tênis de cano alto." },
            new Item { id = "mochila_kawaii", nome = "Mochila coelhinho", tipo = "bag", preco = 0, cor = new Color(1f, 0.75f, 0.7f), descricao = "Fofa demais." },
            new Item { id = "mochila_liderpapel", nome = "Mochila rosa", tipo = "bag", preco = 90, cor = new Color(0.85f, 0.45f, 0.4f), descricao = "Cabe tudo." },
            new Item { id = "mochila_bat", nome = "Bolsa morceguinho", tipo = "bag", preco = 100, cor = new Color(0.85f, 0.55f, 0.55f), descricao = "Para quem gosta de diferente." },
                };

        public static Item De(string id) => Itens.Find(i => i.id == id);

        static bool pecasAvatar;

        /// <summary>
        /// 30/10/2026: roupas do catálogo próprio do avatar vendidas na Reelo Wear (coleção Quebrada/Jotaz, entradas com
        /// precoLoja &gt; 0). Viram itens "peca" com o id da peça; vestir muda a ficha do avatar (AvatarMontado), não roupaCima/roupaBaixo.
        /// </summary>
        public static void AdicionarPecasAvatar()
        {
            if (pecasAvatar) return;
            var cat = PipaVerse.AvatarProprio.CatalogoAvatar.Instancia;
            if (cat == null) return;
            pecasAvatar = true;
            foreach (var e in cat.entradas)
                if (e != null && e.precoLoja > 0 && De(e.id) == null)
                    Itens.Add(new Item { id = e.id, nome = e.nome, tipo = "peca", preco = e.precoLoja, cor = Color.white, parte = e.categoria,
                        descricao = DescricaoPeca(e.categoria), publico = e.publico });
        }

        static string DescricaoPeca(string categoria) => categoria switch
        {
            "Shirt" => "Camiseta · coleção Reelo Wear.",
            "Hoodie" => "Moletom · coleção Reelo Wear.",
            "Jacket" => "Jaqueta · coleção Reelo Wear.",
            "Pants" => "Calça · coleção Reelo Wear.",
            "Shorts" => "Bermuda/short · coleção Reelo Wear.",
            "Skirt" => "Saia · coleção Reelo Wear.",
            "Dress" => "Vestido · coleção Reelo Wear.",
            "Hat" => "Boné/acessório de cabeça · coleção Reelo Wear.",
            "Shoes" => "Calçado · coleção Reelo Wear.",
            "Luvas" => "Luvas/munhequeiras · coleção Reelo Wear.",
            "Meias" => "Meião/polainas · coleção Reelo Wear.",
            "Cinto" => "Cinto · coleção Reelo Wear.",
            _ => "Coleção Reelo Wear.",
        };

        /// <summary>
        /// Roupas Genies da loja de roupas: sempre grátis (a EULA do Genies SDK, §7(f),
        /// não deixa cobrar do jogador pelo que é do SDK). Só cobramos pelos nossos itens.
        /// </summary>
        public static void AdicionarRoupasGenies(RoupaGeniesDef[] defs)
        {
            Itens.RemoveAll(i => i.tipo == "roupa");
            if (defs == null) return;
            foreach (var d in defs)
                if (d != null && d.modelo != null)
                    Itens.Add(new Item { id = d.id, nome = d.nome, tipo = "roupa", preco = 0, cor = Color.white, parte = d.parte,
                        descricao = d.parte == "baixo" ? "Peça de baixo · coleção Genies." : d.parte == "inteira" ? "Vestido · coleção Genies." : "Peça de cima · coleção Genies.",
                        publico = PublicoRoupaLoja(d.id, d.parte) });
        }

        /// <summary>
        /// 31/10/2026: aba das roupas antigas da Reelo Wear (RoupasGenies), classificadas pelo nome (relatório em
        /// tools/roupas/unity/publico_antigas.json): vestidos, saias, croppeds, short arco-íris e moletom de florzinha = Feminino;
        /// as outras servem aos dois (Unissex). Bonés e bags são Unissex.
        /// </summary>
        static PipaVerse.AvatarProprio.PublicoPeca PublicoRoupaLoja(string id, string parte)
        {
            if (parte == "inteira") return PipaVerse.AvatarProprio.PublicoPeca.Feminino;   // vestidos e chemise
            switch (id)
            {
                case "roupa_shirt_1_es":   // Cropped arco-íris
                case "roupa_shirt_3_ad":   // Cropped coração
                case "roupa_hoodie_5_aw":  // Moletom de florzinha
                case "roupa_skirt_1_ad":   // Saia de pregas
                case "roupa_skirt_1_es":   // Saia jeans
                case "roupa_shorts_1_es":  // Short arco-íris
                    return PipaVerse.AvatarProprio.PublicoPeca.Feminino;
                default:
                    return id != null && id.Contains("_skirt_") ? PipaVerse.AvatarProprio.PublicoPeca.Feminino : PipaVerse.AvatarProprio.PublicoPeca.Unissex;
            }
        }

        /// <summary>Visuais da barbearia (rosto e cabelo vêm juntos em cada modelo 3D).</summary>
        public static void AdicionarVisuais(string[] nomes)
        {
            Itens.RemoveAll(i => i.tipo == "visual");
            for (int k = 0; k < nomes.Length; k++)
                Itens.Add(new Item { id = "visual_" + k, nome = nomes[k], tipo = "visual", preco = 30, cor = new Color(0.9f, 0.8f, 0.7f), descricao = "Rosto e cabelo novos." });
        }
    }
}
