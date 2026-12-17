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
        /// <summary>Equipamento de pipa por instância: pipa montada, peças, linhas, carretéis, baú (16/10/2026).</summary>
        public EstadoEquipamento equip = new EstadoEquipamento();
        /// <summary>Bike do jogador: manobras (coleção e 4 vagas), cores e onde ela está (16/10/2026, Bicicletaria.cs).</summary>
        public EstadoBike bike = new EstadoBike();
        /// <summary>Skate do jogador: manobras, peças, estampa/cores e onde ele está (17/10/2026, LojaSkate.cs).</summary>
        public EstadoSkate skate = new EstadoSkate();
        /// <summary>Manobras de pipa do jogador: coleção e 4 vagas (17/10/2026, ManobrasPipa.cs).</summary>
        public EstadoPipaManobras pipaManobras = new EstadoPipaManobras();
        /// <summary>Missões diárias (28/10/2026): cortes do dia e ajudas à Dona Cida (Diarias/RegrasDiarias.cs).</summary>
        public Diarias.EstadoDiarias diarias = new Diarias.EstadoDiarias();

        const string Chave = "pipaverse.demo";   // save antigo (PlayerPrefs)
        const string ChaveSave = "jogador";

        public static EstadoDemo Carregar()
        {
            var s = Persistencia.Atual.Ler(ChaveSave);
            bool migrar = false;
            if (string.IsNullOrEmpty(s)) { s = PlayerPrefs.GetString(Chave, ""); migrar = !string.IsNullOrEmpty(s); }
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
                e.bike ??= new EstadoBike();
                e.skate ??= new EstadoSkate();
                e.diarias ??= new Diarias.EstadoDiarias();
                Bike.Normalizar(e.bike); SkateLoja.Normalizar(e.skate);   // saves de antes das peças (17/10/2026)
                if (!e.equip.migrado) { e.MigrarEquipamento(); migrar = true; }
                if (MigrarPipas3Varetas(e)) migrar = true;   // 11/11/2026: pipas de 2 varetas → raia (3 varetas)
                if (migrar) e.Salvar();
                return e;
            }
            catch (System.Exception ex) { Debug.LogWarning($"[Save] save ilegível, começando do zero: {ex.Message}"); return Novo(); }
        }

        public static EstadoDemo Novo()
        {
            var e = new EstadoDemo();
            e.itens.Add("pipa_branca");
            e.itens.Add("linha_50");
            Equip.Inicial(e.equip);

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
            Persistencia.Atual.Gravar(ChaveSave, JsonUtility.ToJson(this, true));
        }

        public static void Apagar()
        {
            Persistencia.Atual.Apagar(ChaveSave);
            PlayerPrefs.DeleteKey(Chave);
            PlayerPrefs.Save();
        }

        /// <summary>
        /// Save antigo (pipa/linha/rabiola por id) → equipamento novo: pipa branca nível 1 + carretel nível 1 com 50 m;
        /// pipas coloridas compradas viram skins; o carretel +10 m vira carretel nível 2 com linha; a rabiola colorida, rabiola nível 2.
        /// </summary>
        /// <summary>11/11/2026: skin de losango de 2 varetas (apagada) → pipa-modelo de 3 varetas equivalente (mesmo material, cor mais perto).</summary>
        public static readonly Dictionary<string, string> LosangoPara3Varetas = new Dictionary<string, string>
        {
            { "pipa_modelo_losango_chevron", "pipa_modelo_raia_chevron" },        // seda, chevron verde/azul → raia chevron (seda)
            { "pipa_modelo_losango_quatro", "pipa_modelo_raia_faixas_azul" },     // seda azul/laranja → raia faixas azul (seda)
            { "pipa_modelo_losango_listrado", "pipa_modelo_raia_estrela_laranja" }, // seda amarelo/vermelho → raia estrela laranja (seda)
            { "pipa_modelo_losango_arco_iris", "pipa_modelo_raia_estrela_roxa" }, // seda laranja/roxo → raia estrela roxa (seda)
            { "pipa_modelo_losango_degrade", "pipa_modelo_plastico_azul" },       // nylon azul/verde (impermeável) → plástico azul (impermeável)
        };

        /// <summary>
        /// 11/11/2026 (Eduardo: "remova as pipas simples de 2 varetas"): a clássica e a comprida (2 varetas) foram apagadas. Toda pipa
        /// construída com elas (no bag, no baú, na loja para recuperar, no poste) e a escolha da missão 2.2 em andamento viram a raia
        /// (3 varetas) — mesma vareta, mesmas cores, rabiola, imperfeições, símbolo, nível, skin e proteção (só o formato muda).
        /// As pipas de aparência padrão (formato vazio) já montam a raia sozinhas. Devolve true se mudou algo (o save é regravado).
        /// </summary>
        public static bool MigrarPipas3Varetas(EstadoDemo e)
        {
            bool mudou = false;
            // 11/11/2026 (ordem do Eduardo): os 5 losangos de 2 varetas das referências saíram da loja; quem tem a skin recebe a
            // pipa-modelo de 3 varetas equivalente (mesmo material e cores mais próximas)
            string Troca(string id) => id != null && LosangoPara3Varetas.TryGetValue(id, out var n) ? n : id;
            if (e?.equip != null)
            {
                if (e.equip.skins != null)
                    for (int i = e.equip.skins.Count - 1; i >= 0; i--)
                    {
                        var n = Troca(e.equip.skins[i]); if (n == e.equip.skins[i]) continue;
                        mudou = true;
                        if (e.equip.skins.Contains(n)) e.equip.skins.RemoveAt(i); else e.equip.skins[i] = n;
                    }
                if (e.equip.itens != null)
                    foreach (var it in e.equip.itens) if (it != null && Troca(it.skin) != it.skin) { it.skin = Troca(it.skin); mudou = true; }
            }
            if (e?.itens != null)
                for (int i = 0; i < e.itens.Count; i++) if (Troca(e.itens[i]) != e.itens[i]) { e.itens[i] = Troca(e.itens[i]); mudou = true; }
            if (e != null && Troca(e.pipaModelo) != e.pipaModelo) { e.pipaModelo = Troca(e.pipaModelo); mudou = true; }
            if (e?.equip?.itens != null)
                foreach (var it in e.equip.itens)
                    if (it != null && it.Construida && PipaRealista.NormalizarFormato(it.formato) != it.formato)
                    { it.formato = PipaRealista.NormalizarFormato(it.formato); mudou = true; }
            var c = e?.campanha;
            if (c != null)
            {
                string f = c.Escolha("cap2_pipa_formato");
                if (!string.IsNullOrEmpty(f) && PipaRealista.NormalizarFormato(f) != f) { c.Gravar("cap2_pipa_formato", PipaRealista.NormalizarFormato(f)); mudou = true; }
            }
            return mudou;
        }

        public void MigrarEquipamento()
        {
            Equip.Inicial(equip);
            foreach (var s in new[] { "pipa_verde", "pipa_sol", "pipa_ceu", "pipa_fogo" })
                if (Tem(s) && !equip.skins.Contains(s)) equip.skins.Add(s);
            if (equip.skins.Contains(pipaModelo)) Equip.PipaEquipada(equip).skin = pipaModelo;
            if (Tem("linha_60") || Tem("linha_70")) Equip.CriarCarretelComLinha(equip, 2, "colecionavel");
            if (Tem("rabiola_colorida")) Equip.CriarItem(equip, "rabiola", 2, "colecionavel");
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
        }

        /// <summary>28/10/2026: as 49 pipas-modelo aprovadas entram como skins da Reelo Pipas (preço pela complexidade de cada uma).</summary>
        static Catalogo()
        {
            try { PipasModelos.AdicionarAoCatalogo(Itens); }
            catch (System.Exception e) { Debug.LogError("[Catalogo] pipas-modelo: " + e.Message); }
        }

        /// <summary>
        /// 18/10/2026 (aprovado pelo Eduardo): pipas impermeáveis da Reelo Pipas — mesma pipa, vela de plástico liso ou de tecido de
        /// guarda-chuva, para empinar na chuva. Preço: 2× a skin de papel (<see cref="Equip.PrecoSkinBasica"/>).
        /// </summary>
        public const int PrecoPipaImpermeavel = Equip.PrecoSkinBasica * 2;
        static Item Imperm(string id, string nome, MaterialPipa m, Color c, Color? baixo = null) => new Item
        {
            id = id, nome = nome, tipo = "skin", preco = PrecoPipaImpermeavel, cor = c, corBaixo = baixo, material = m,
            descricao = m == MaterialPipa.Plastico
                ? "Vela de plástico liso com fita na borda. Impermeável: dá para empinar na chuva."
                : "Vela de tecido de guarda-chuva com bainha costurada. Impermeável: dá para empinar na chuva."
        };

        public static readonly List<Item> Itens = new List<Item>
        {
            new Item { id = "pipa_branca", nome = "Aparência padrão", tipo = "skin", preco = 0, cor = Color.white, descricao = "A pipa de todo começo." },
            new Item { id = "pipa_verde", nome = "Skin Verde", tipo = "skin", preco = Equip.PrecoSkinBasica, cor = new Color(0.35f, 0.8f, 0.45f), descricao = "Cores do Pipa Verso." },
            new Item { id = "pipa_sol", nome = "Skin Sol", tipo = "skin", preco = Equip.PrecoSkinBasica, cor = new Color(1f, 0.82f, 0.25f), descricao = "Amarela, fácil de achar no céu." },
            new Item { id = "pipa_ceu", nome = "Skin Céu", tipo = "skin", preco = Equip.PrecoSkinBasica, cor = new Color(0.45f, 0.75f, 1f), descricao = "Azul clara, estável no vento." },
            new Item { id = "pipa_fogo", nome = "Skin Fogo", tipo = "skin", preco = Equip.PrecoSkinBasica, cor = new Color(0.95f, 0.3f, 0.25f), descricao = "Vermelha, para quem gosta de disputa." },
            // 18/10/2026: pipas impermeáveis (cores aprovadas no Blender: Pipa_Impermeavel_APROVADO_2026-10-18)
            Imperm("pipa_plastico_vermelho", "Pipa de plástico vermelha", MaterialPipa.Plastico, new Color(0.80f, 0.07f, 0.06f)),
            Imperm("pipa_plastico_azul", "Pipa de plástico azul", MaterialPipa.Plastico, new Color(0.06f, 0.25f, 0.78f)),
            Imperm("pipa_plastico_amarelo", "Pipa de plástico amarela", MaterialPipa.Plastico, new Color(0.97f, 0.78f, 0.08f)),
            Imperm("pipa_plastico_fume", "Pipa de plástico fumê", MaterialPipa.Plastico, new Color(0.30f, 0.30f, 0.32f)),
            Imperm("pipa_tecido_vermelho", "Pipa de tecido vermelha", MaterialPipa.Tecido, new Color(0.80f, 0.07f, 0.06f)),
            Imperm("pipa_tecido_azul", "Pipa de tecido azul", MaterialPipa.Tecido, new Color(0.06f, 0.25f, 0.78f)),
            Imperm("pipa_tecido_verde", "Pipa de tecido verde", MaterialPipa.Tecido, new Color(0.12f, 0.58f, 0.22f)),
            Imperm("pipa_tecido_bicolor", "Pipa de tecido bicolor", MaterialPipa.Tecido, new Color(0.80f, 0.07f, 0.06f), new Color(0.97f, 0.78f, 0.08f)),
            new Item { id = "linha_50", nome = "Linha 50 m", tipo = "linha", preco = 0, metros = 50, descricao = "Carretel básico." },
            new Item { id = "linha_60", nome = "Carretel +10 m", tipo = "linha", preco = 60, metros = 60, descricao = "Linha de 60 m." },
            new Item { id = "linha_70", nome = "Carretel +20 m", tipo = "linha", preco = 110, metros = 70, descricao = "Linha de 70 m." },
            new Item { id = "rabiola_colorida", nome = "Rabiola colorida", tipo = "rabiola", preco = 40, descricao = "Laços coloridos; a pipa fica mais estável." },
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
