using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using PipaVerse.Online;
using PipaVerse.UI;
using UnityEngine;
using UnityEngine.UI;

namespace PipaVerse.Demo
{
    /// <summary>
    /// Inventário (a bag do personagem) e as lojas, numa tela só: à esquerda a grade de
    /// itens (cartões com ícone 3D, nome e preço), à direita a prévia 3D do item escolhido
    /// girando (VitrinePrevia), com descrição e o botão da ação — comprar com Reelo Coins,
    /// equipar ou tirar. Na bag só aparecem os itens que o jogador tem. Saldos de Reelo
    /// Coins e Reelo Rubi aparecem no topo (valores fictícios de teste). Visual Pipaverso (papel creme, Lilita One).
    /// </summary>
    public partial class Inventario : MonoBehaviour
    {
        // visual Pipaverso (08/10): papel creme, cartões brancos, escolhido em amarelo, ícone em fundo creme
        static readonly Color CorCartao = Color.white;
        static readonly Color CorCartaoSel = Pv.Amarelo;
        static readonly Color CorIcone = Pv.Creme;

        RectTransform raiz, lista, rolagem, painel, faixa, direita;
        ScrollRect rolar;
        int colunas = 3;
        /// <summary>
        /// Dentro de uma loja com cena (pipa na mão, provador, cadeira do barbeiro): o painel
        /// encosta na direita, sem escurecer a tela, e a cena à esquerda faz o papel da prévia.
        /// </summary>
        public bool modoCena;
        /// <summary>Item escolhido na lista mudou (a cena da loja mostra ele no personagem).</summary>
        public System.Action<Catalogo.Item> aoSelecionar;
        Text titulo, mensagem, nomeSel, descSel, estadoSel;
        RectTransform saldo; HorizontalLayoutGroup saldoFila; Text saldoCoins, saldoRubis, saldoBau;   // saldo: símbolo + valor de cada moeda
        RawImage previa;
        RectTransform caixaPrevia;   // moldura arredondada da prévia (é ela que liga/desliga e se posiciona)
        const float RAIO_PREVIA = 14f;
        Button acao;
        Text acaoTexto;
        Image acaoFace;
        // 16/10/2026: segundo botão (desmontar, guardar no baú, comprar com Rubis…) ao lado do principal
        Button acao2;
        Text acao2Texto;
        Image acao2Face;
        System.Action fazer1, fazer2;
        /// <summary>Em batalha o conjunto fica travado (Bíblia P1): nada de trocar pipa, linha ou carretel.</summary>
        public System.Func<bool> emBatalha;
        /// <summary>Bicicletaria: retirar a bike largada pela cidade (grátis) e se ela está longe (o Jogo responde).</summary>
        public System.Func<(bool ok, string msg)> retirarBike;
        public System.Func<bool> bikeLargada;
        EstadoBike Bk => estado.bike;
        /// <summary>Vaga escolhida para trocar quando as quatro estão ocupadas.</summary>
        int vagaTroca = 3;
        EstadoEquipamento Eq => estado.equip;
        static readonly Color VeuEscuro = new Color(Pv.Tinta.r, Pv.Tinta.g, Pv.Tinta.b, 0.55f);
        EstadoDemo estado;
        VitrinePrevia vitrine;
        string modoLoja; // null = inventário; "pipas", "roupas", "barbearia"
        Catalogo.Item selecionado;
        public System.Action aoMudarEquipamento;
        /// <summary>30/10/2026: peças do catálogo do avatar vendidas na Reelo Wear (itens "peca"): o jogo veste/tira e diz se está vestida.</summary>
        public System.Action<string> vestirPeca;
        public System.Func<string, bool> pecaVestida;
        public System.Action aoFechar;
        readonly List<GameObject> linhas = new List<GameObject>();
        readonly Dictionary<string, Image> fundosCartao = new Dictionary<string, Image>();

        Text rotuloFechar;
        bool modoToque;
        public bool Aberto => raiz.gameObject.activeSelf;

        public void Configurar(Canvas canvas, EstadoDemo estado)
        {
            this.estado = estado;
            var vgo = new GameObject("Vitrine");
            vgo.transform.SetParent(transform, false);
            vitrine = vgo.AddComponent<VitrinePrevia>();
            vitrine.Configurar();

            raiz = UIUtil.Painel(canvas.transform, "inventario", VeuEscuro);
            UIUtil.Esticar(raiz);
            raiz.GetComponent<Image>().raycastTarget = true;
            painel = Pv.CartaoEm(raiz, "painel", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(940, 560), null, 28f, 8f);
            faixa = Pv.Arredondado(painel, "faixa", Pv.Laranja, 2f).rectTransform;
            UIUtil.Ancorar(faixa, new Vector2(0, 1), new Vector2(0, -58), new Vector2(940, 2));
            faixa.gameObject.SetActive(false);   // o visual novo separa por espaço, não por faixa

            titulo = Pv.Texto(painel, "titulo", "Bag", 28, Pv.Tinta, TextAnchor.MiddleLeft, true);
            UIUtil.Ancorar(titulo.rectTransform, new Vector2(0, 1), new Vector2(24, -12), new Vector2(460, 38));
            // 19/10/2026: o saldo com o símbolo de cada moeda (o disco com a pipa do HUD: amarela = Reelo Coin, vermelha = Reelo Rubi)
            saldo = UIUtil.Vazio(painel, "saldo");
            saldoFila = saldo.gameObject.AddComponent<HorizontalLayoutGroup>();
            saldoFila.spacing = 6f; saldoFila.childAlignment = TextAnchor.MiddleRight;
            saldoFila.childControlWidth = saldoFila.childControlHeight = true;
            saldoFila.childForceExpandWidth = saldoFila.childForceExpandHeight = false;
            SimboloMoeda(saldo, "hud_coin");
            saldoCoins = Pv.Texto(saldo, "coins", "", 15, Pv.Tinta);
            SaldoVao(saldo);
            SimboloMoeda(saldo, "hud_rubi");
            saldoRubis = Pv.Texto(saldo, "rubis", "", 15, Pv.Tinta);
            saldoBau = Pv.Texto(saldo, "bau", "", 15, Pv.Tinta);
            // 08/12/2026 (pente fino de design): o saldo nunca quebra em duas linhas (com saldo grande ou o "No baú: N" o grupo apertava
            // os textos abaixo da largura deles); a caixa acompanha o conteúdo em LayoutCabecalho
            saldoCoins.horizontalOverflow = saldoRubis.horizontalOverflow = saldoBau.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIUtil.Ancorar(saldo, new Vector2(1, 1), new Vector2(-150, -16), new Vector2(330, 30));
            var fechar = Pv.Botao(painel, "fechar", $"Fechar ({Entrada.NomeTeclaInventario})", Pv.Papel, Fechar, 120, 38, 16);   // 20/10/2026: a bag saiu do I
            rotuloFechar = fechar.GetComponentInChildren<Text>();
            UIUtil.Ancorar((RectTransform)fechar.transform, new Vector2(1, 1), new Vector2(-20, -14), new Vector2(120, 38));

            // grade de itens (esquerda)
            // grade com rolagem (roda do mouse / arrastar): a loja de roupas tem mais itens do que cabem
            rolagem = UIUtil.Vazio(painel, "rolagem");
            rolagem.anchorMin = new Vector2(0, 0);
            rolagem.anchorMax = new Vector2(0, 1);
            rolagem.pivot = new Vector2(0, 1);
            rolagem.offsetMin = new Vector2(20, 44);
            rolagem.offsetMax = new Vector2(20 + 560, -62);
            var fundoRol = rolagem.gameObject.AddComponent<Image>();
            fundoRol.color = new Color(0, 0, 0, 0);
            fundoRol.raycastTarget = true;
            rolagem.gameObject.AddComponent<RectMask2D>();
            lista = UIUtil.Vazio(rolagem, "lista");
            lista.anchorMin = new Vector2(0, 1);
            lista.anchorMax = new Vector2(1, 1);
            lista.pivot = new Vector2(0, 1);
            lista.anchoredPosition = Vector2.zero;
            lista.sizeDelta = new Vector2(0, 0);
            rolar = rolagem.gameObject.AddComponent<ScrollRect>();
            rolar.content = lista;
            rolar.viewport = rolagem;
            rolar.horizontal = false;
            rolar.vertical = true;
            rolar.movementType = ScrollRect.MovementType.Clamped;
            rolar.scrollSensitivity = 30f;
            rolar.inertia = true;

            // prévia e detalhes (direita)
            direita = Pv.Arredondado(painel, "detalhe", Color.white, 22f).rectTransform;
            direita.anchorMin = new Vector2(1, 0);
            direita.anchorMax = new Vector2(1, 1);
            direita.pivot = new Vector2(1, 1);
            direita.offsetMin = new Vector2(-340, 44);
            direita.offsetMax = new Vector2(-20, -62);
            // 19/10/2026: a prévia dentro de uma moldura arredondada (máscara) com o mesmo desenho de canto do cartão
            var moldura = Pv.Arredondado(direita, "moldura_previa", Color.white, RAIO_PREVIA);
            moldura.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            caixaPrevia = moldura.rectTransform;
            var pgo = new GameObject("previa", typeof(RectTransform), typeof(RawImage));
            pgo.transform.SetParent(caixaPrevia, false);
            previa = pgo.GetComponent<RawImage>();
            previa.texture = vitrine.Grande;
            vitrine.Destino = previa;   // 06/11/2026 (agente RR): a RT da prévia nasce ao mostrar e é destruída ao fechar
            previa.raycastTarget = false;
            UIUtil.Esticar(previa.rectTransform);
            UIUtil.Ancorar(caixaPrevia, new Vector2(0.5f, 1), new Vector2(0, -14), new Vector2(292, 255));
            nomeSel = Pv.Texto(direita, "nome", "", 22, Pv.Tinta, TextAnchor.MiddleLeft, true);
            UIUtil.Ancorar(nomeSel.rectTransform, new Vector2(0, 1), new Vector2(14, -282), new Vector2(292, 28));
            descSel = Pv.Texto(direita, "desc", "", 13, Pv.Mudo, TextAnchor.UpperLeft);
            descSel.fontStyle = FontStyle.Normal;
            UIUtil.Ancorar(descSel.rectTransform, new Vector2(0, 1), new Vector2(14, -314), new Vector2(292, 44));
            estadoSel = Pv.Texto(direita, "estado", "", 16, Pv.Laranja, TextAnchor.MiddleLeft, true);
            UIUtil.Ancorar(estadoSel.rectTransform, new Vector2(0, 1), new Vector2(14, -362), new Vector2(292, 24));
            acao = Pv.Botao(direita, "acao", "Comprar", Pv.Laranja, Acao, 292, 46, 20);
            UIUtil.Ancorar((RectTransform)acao.transform, new Vector2(0.5f, 0), new Vector2(0, 16), new Vector2(292, 46));
            acaoTexto = acao.GetComponentInChildren<Text>();
            acaoFace = acao.targetGraphic as Image;
            acao2 = Pv.Botao(direita, "acao2", "", Pv.Papel, Acao2, 140, 46, 16);
            acao2Texto = acao2.GetComponentInChildren<Text>();
            acao2Face = acao2.targetGraphic as Image;
            acaoTexto.resizeTextForBestFit = true; acaoTexto.resizeTextMinSize = 11; acaoTexto.resizeTextMaxSize = 20;
            acao2Texto.resizeTextForBestFit = true; acao2Texto.resizeTextMinSize = 11; acao2Texto.resizeTextMaxSize = 16;
            acao2.gameObject.SetActive(false);

            CriarAbas();   // 17/10/2026: abas da bicicletaria e da loja de skate (InventarioRodas.cs)
            mensagem = Pv.Texto(painel, "msg", "", 13, Pv.Mudo);
            // 08/12/2026 (pente fino de design): o rodapé cabe em até duas linhas entre a grade e a borda do painel (com as vagas e a
            // resposta da última compra passava de 3 linhas na cena e vazava por cima da grade e para fora do papel); a letra desce até 11
            Pv.Caber(mensagem, 11, 13);
            UIUtil.Ancorar(mensagem.rectTransform, new Vector2(0, 0), new Vector2(24, 8), new Vector2(892, 32));
            raiz.gameObject.SetActive(false);
        }

        public void Abrir(string loja = null)
        {
            if (loja != modoLoja || (loja == null && System.Array.IndexOf(AbasBag, aba) < 0)) aba = loja == "pipas" ? "pipas" : loja == null ? "itens" : "manobras";   // Reelo Pipas abre na aba da loja; a bag nos itens (20/10/2026)
            if (loja == "roupas") aba = AbaRoupasInicial;   // 31/10/2026: a Reelo Wear abre na aba Masculino/Feminino do corpo do jogador
            if (loja == "bau" && System.Array.IndexOf(AbasBau, aba) < 0) aba = AbasBau[0];   // 02/12/2026 (item 4): abas do baú do quarto
            modoLoja = loja;
            titulo.text = loja == null ? "Bag · inventário" : loja == "bau" ? TituloBau : loja == "pipas" ? "Reelo Pipas · loja de pipas" : loja == "roupas" ? "Reelo Wear · roupas e bags" : loja == "bicicletaria" ? "Reelo Bikes · manobras, peças e visual" : loja == "skate" ? "Reelo Skate · manobras, peças e visual" : "Barbearia da Quebrada";
            mensagem.text = loja == null ? MensagemBag()
                : loja == "bau" ? MensagemBau
                : loja == "pipas" ? "Pipas, baús, carretéis, linhas e peças níveis 1–4 (comércio da Vila). Compra com Reelo Coins ou Reelo Rubi."
                : loja == "bicicletaria" ? Vagas()
                : loja == "skate" ? VagasSkate()
                : "Escolha um item para ver de perto. Compras com Reelo Coins.";
            // 18/11/2026 (T4): save antigo tinha skins apagadas; o valor voltou em Reelo Coins (EstadoDemo.LimparPipasRemovidas) — avisa uma vez
            if ((loja == null || loja == "pipas") && !string.IsNullOrEmpty(EstadoDemo.AvisoPipasRemovidas)) { mensagem.text = EstadoDemo.AvisoPipasRemovidas; EstadoDemo.AvisoPipasRemovidas = ""; }
            AplicarLayout(loja != null && loja != "bau" && modoCena);
            raiz.gameObject.SetActive(true);
            AtualizarModoToque();
            selecionado = null;
            Redesenhar();
            rolar.verticalNormalizedPosition = 1f; // abre no topo da lista
        }

        void AtualizarModoToque()
        {
            modoToque = Entrada.ModoToque;
            rotuloFechar.text = modoToque ? "Fechar" : $"Fechar ({Entrada.NomeTeclaInventario})";
            CamadaToque.Elevar(raiz, 14);
        }

        void Update()
        {
            if (raiz == null || !Aberto || modoToque == Entrada.ModoToque) return;
            AtualizarModoToque();
            if (modoLoja == null && AbaManobrasBag) mensagem.text = MensagemBag();
            Redesenhar();
        }

        public void Fechar()
        {
            raiz.gameObject.SetActive(false);
            vitrine.Ativa(false);
            PipaVerse.AvatarProprio.CatalogoAvatar.SoltarNaoUsadas();   // 05/11/2026 (agente T): peças da Reelo Wear vistas e não compradas saem da RAM
            aoFechar?.Invoke();
        }

        public void Alternar()
        {
            if (Aberto) Fechar(); else Abrir();
        }

        List<Catalogo.Item> Itens()
        {
            var itens = new List<Catalogo.Item>();
            Catalogo.AdicionarPecasAvatar();   // 30/10/2026: roupas do catálogo do avatar à venda na Reelo Wear
            // 16/10/2026: equipamento de pipa por instância (nível, metros, origem) — Bíblia Mestra P1/P2
            if (modoLoja == null && AbaManobrasBag) { itens.AddRange(ManobrasDaBag()); return itens; }   // 20/10/2026: abas de manobras da bag (InventarioManobrasBag.cs)
            if (modoLoja == "bau") { itens.AddRange(ItensDoBau()); return itens; }   // 02/12/2026 (item 4): o baú do quarto, por aba (InventarioBau.cs)
            if (modoLoja == null)
            {
                foreach (var e in OrdenarEq(Equip.Soltos(Eq, "bag"))) itens.Add(CartaoEq(e));
                CartoesPipasDaColecao(itens);      // 08/12/2026 (vídeo 09.50.59): as pipas da coleção, para escolher qual empinar (InventarioPipasBag.cs)
                CartoesCorCarretel(itens, true);   // 29/11/2026 (item 13): cores do carretel compradas, para equipar pela bag
                CartaoSkateNaBag(itens);           // 02/12/2026 (item 14): o skate pego (Z) fica na bag para equipar (InventarioSkateBag.cs)
            }
            if (modoLoja == "pipas") { itens.AddRange(aba == "manobras" ? OfertasManobrasPipa() : OfertasPipas()); return itens; }   // 17/10: aba Manobras
            if (modoLoja == "bicicletaria") { itens.AddRange(OfertasBike()); return itens; }
            if (modoLoja == "skate") { itens.AddRange(OfertasSkate()); return itens; }
            foreach (var it in Catalogo.Itens)
            {
                bool tem = estado.Tem(it.id);
                // 02/12/2026 (item 4): o que está guardado no baú do quarto não aparece na bag
                if (modoLoja == null) { if (tem && it.tipo != "pipa" && it.tipo != "linha" && it.tipo != "rabiola" && it.tipo != "skin" && !Equip.ObjetoNoBau(Eq, it.id)) itens.Add(it); }
                else if (modoLoja == "roupas" && NaCategoriaRoupas(it)) itens.Add(it);   // 18/11 (T5): Masculino · Feminino · Bonés · Mochilas   // 31/10: aba Masculino/Feminino
                else if (modoLoja == "barbearia" && it.tipo == "visual") itens.Add(it);
            }
            return itens;
        }

        // ------------------------------------------------------------ equipamento de pipa (16/10/2026)
        static readonly string[] OrdemTipos = { "pipa", "carretel", "linha", "armacao", "vela", "cabresto", "rabiola", "reforcos" };

        IEnumerable<ItemEq> OrdenarEq(IEnumerable<ItemEq> itens)
        {
            var l = new List<ItemEq>(itens);
            l.Sort((a, b) =>
            {
                int ea = Equip.Equipado(Eq, a) ? 0 : 1, eb = Equip.Equipado(Eq, b) ? 0 : 1;
                if (ea != eb) return ea - eb;
                int ta = System.Array.IndexOf(OrdemTipos, a.tipo), tb = System.Array.IndexOf(OrdemTipos, b.tipo);
                if (ta != tb) return ta - tb;
                return b.nivel - a.nivel;
            });
            return l;
        }

        static Color CorSkin(string skin)
        {
            var s = string.IsNullOrEmpty(skin) ? null : Catalogo.De(skin);
            return s != null ? s.cor : Color.white;
        }

        static readonly Dictionary<string, Color> CorPeca = new Dictionary<string, Color>
        {
            { "armacao", new Color(0.78f, 0.62f, 0.42f) }, { "vela", Color.white }, { "cabresto", new Color(0.95f, 0.9f, 0.75f) },
            { "reforcos", new Color(0.85f, 0.85f, 0.9f) },
        };

        /// <summary>Cartão da grade para um item de equipamento (o tipo visual diz à vitrine que modelo montar).</summary>
        Catalogo.Item CartaoEq(ItemEq e)
        {
            string visual = e.tipo == "pipa" ? "pipa" : e.tipo == "carretel" || e.tipo == "linha" ? "linha" : e.tipo == "rabiola" ? "rabiola" : "componente";
            var cor = e.tipo == "pipa" ? CorSkin(e.skin) : CorPeca.TryGetValue(e.tipo, out var c) ? c : Color.white;
            string nome = e.tipo == "linha" ? $"Linha nível {e.nivel} · {e.metros:0} m" : e.tipo == "carretel" ? $"{CarreteisQuebrada.Nome(e.nivel)} nível {e.nivel}" : e.nome;   // 18/11 (T5): latinha, PET, lata, carretilha
            if (e.tipo == "pipa" && e.rasgada) nome += " (rasgada)";   // 03/11/2026 (item 16)
            var sk = e.tipo == "pipa" && !string.IsNullOrEmpty(e.skin) ? Catalogo.De(e.skin) : null;   // 18/10: plástico/tecido no ícone
            int linhaNivel = e.tipo == "carretel" ? Equip.LinhaNoCarretel(Eq, e)?.nivel ?? 0 : 0;   // 21/10/2026 (T19): carretel com a linha instalada
            // 08/12/2026 (Eduardo, vídeo 08/12: "quando eu as compro elas não aparecem em lugar algum"): a skin de pipa-modelo (as 49 e o
            // lote 2) troca a pipa inteira — o cartão, a vitrine grande e a pipa na mão da bag mostram o modelo dela, com o nome dela
            // (antes ficava a pipa branca de sempre e só a descrição dizia "Skin: ...")
            string modeloRef = sk != null && !string.IsNullOrEmpty(sk.modeloRef) ? sk.modeloRef : null;
            if (modeloRef != null && !e.rasgada) nome = sk.nome;
            else if (modeloRef != null) nome = sk.nome + " (rasgada)";
            return new Catalogo.Item { id = $"eq_{e.uid}_{e.skin}", uid = e.uid, eqTipo = e.tipo, tipo = visual, nome = nome, nivel = e.nivel, cor = cor, descricao = DescricaoEq(e),
                material = sk != null ? sk.material : MaterialPipa.Papel, corBaixo = sk != null ? sk.corBaixo : null, linhaNivel = linhaNivel, modeloRef = modeloRef ?? "" };
        }

        string DescricaoEq(ItemEq e)
        {
            var sb = new System.Text.StringBuilder();
            switch (e.tipo)
            {
                case "pipa":
                    sb.Append("Peças: ");
                    var comps = Equip.ComponentesDe(Eq, e);
                    for (int i = 0; i < comps.Count; i++) sb.Append(i > 0 ? ", " : "").Append(Equip.NomeTipo(comps[i].tipo)).Append(' ').Append(comps[i].nivel);
                    sb.Append('.');
                    if (!string.IsNullOrEmpty(e.skin)) sb.Append($" Skin: {Catalogo.De(e.skin)?.nome}.");
                    if (Equip.Protegida(Eq, e)) sb.Append(" Protegida contra captura.");
                    if (!Equip.Desmontavel(e)) sb.Append(" Não pode ser desmontada.");
                    if (e.rasgada) sb.Append($" RASGADA (resgatada do poste): restaure por {Equip.PrecoRestaurar(Eq, e)} Reelo Coins para soltar de novo.");
                    break;
                case "carretel":
                    var l = Equip.LinhaNoCarretel(Eq, e);
                    sb.Append($"{CarreteisQuebrada.Nome(e.nivel)}. ");   // 18/11 (T5); 11/12/2026 (item 17b): sem limite de metros por nível
                    sb.Append(l != null ? $"Linha nível {l.nivel} com {l.metros:0} m." : "Sem linha instalada.");
                    if (l != null && l.metros <= Equip.MetrosMinimos) sb.Append(" Linha curta demais para soltar pipa (30 m ou menos).");
                    break;
                case "linha":
                    sb.Append($"Linha solta: {e.metros:0} m. Instale no carretel: se já tiver linha, os metros somam.");
                    break;
                default:
                    sb.Append($"{Equip.NomeTipo(e.tipo)} solta, nível {e.nivel}. Com as 5 peças dá para montar uma pipa.");
                    if (e.protegido) sb.Append(" Protegida.");
                    break;
            }
            return sb.ToString();
        }

        /// <summary>
        /// Reelo Pipas da Vila do Alto (Bíblia P3: comércio de entrada, níveis 1–4) + skins + serviços. 18/11/2026 (T5, Eduardo: "essa
        /// loja deveria estar tudo separada, baú na opção baú, carretel na opção carretel"): cada aba mostra só a sua categoria —
        /// Pipas (a básica grátis no topo, recuperar e as skins do mais barato ao mais caro), Baús, Carretéis, Linhas e Peças
        /// (armação, vela, cabresto, rabiola, reforços). O "vender" de cada item fica na aba do tipo dele.
        /// </summary>
        List<Catalogo.Item> OfertasPipas()
        {
            var l = new List<Catalogo.Item>();
            switch (aba)
            {
                case "pipas":
                    l.Add(new Catalogo.Item { id = "gratis_pipa", oferta = "gratis", tipo = "pipa", eqTipo = "pipa", cor = Color.white, nome = Equip.NomePipaGratis, preco = 0,
                        descricao = "A quadrada de seda, montada e com rabiola. Grátis para quem ficou sem pipa: perdeu, caiu no poste ou rasgou." });
                    foreach (var p in Eq.itens)
                        if (p.tipo == "pipa" && p.local == "loja" && p.origem != Equip.OrigemGratis)   // a grátis perdida não se recupera: pega outra
                            l.Add(new Catalogo.Item { id = "rec_" + p.uid, uid = p.uid, oferta = "recuperar", tipo = "pipa", cor = CorSkin(p.skin), nome = "Recuperar: " + p.nome,
                                preco = Equip.PrecoRecuperacao(Eq.maiorNivel), descricao = "Sua pipa está aqui na loja, com as peças e o desgaste de antes." });
                    var skins = new List<Catalogo.Item>();
                    foreach (var s in Catalogo.Itens)
                        if (s.tipo == "skin" && s.preco > 0) skins.Add(s);
                    skins.Sort((x, y) => x.preco != y.preco ? x.preco - y.preco : string.CompareOrdinal(x.nome, y.nome));
                    l.AddRange(skins);
                    break;
                case "baus":
                    // 16/10/2026: baús de equipamentos (comum, níveis 1–4, como o comércio da Vila)
                    if (ofertasBau == null && ModoJogo.Online) { PedirOfertasBau(); break; }   // 01/12/2026: no online, as do servidor
                    if (ofertasBau == null) ofertasBau = Equip.GerarOfertas("comum", sorteio);
                    for (int k = 0; k < ofertasBau.Count; k++)
                    {
                        var o = ofertasBau[k];
                        var conteudo = new System.Text.StringBuilder();
                        for (int i = 0; i < o.tipos.Count; i++)
                            conteudo.Append(i > 0 ? ", " : "").Append(o.tipos[i] == "carretel" ? CarreteisQuebrada.Nome(o.niveis[i]) : Equip.NomeTipo(o.tipos[i])).Append(' ').Append(o.niveis[i]);
                        l.Add(new Catalogo.Item { id = $"bau_{k}_{conteudo}", oferta = "bau", nivel = k, tipo = "componente", cor = new Color(0.78f, 0.55f, 0.3f),
                            nome = $"Baú comum {k + 1}", precoRubis = o.precoRubis,
                            descricao = $"Vem: {conteudo}. Preço: soma em Rubis −15%." });
                    }
                    break;
                case "carreteis":
                    Vendas(l, t => t == "carretel");
                    Novos(l, "carretel");
                    CartoesCorCarretel(l, false);   // 29/11/2026 (item 13): o carretel novo em 8 cores
                    break;
                case "linhas":
                    var linhaEq = Equip.LinhaNoCarretel(Eq, Equip.CarretelEquipado(Eq));
                    // 11/12/2026 (item 17b): sem teto por nível: completa até a soma dos rolinhos que foram para a linha (Equip.Cheio)
                    if (linhaEq != null && linhaEq.metros < Equip.Cheio(linhaEq) - 0.01f)
                        l.Add(new Catalogo.Item { id = "completar", uid = linhaEq.uid, oferta = "completar", tipo = "linha", nivel = linhaEq.nivel, nome = $"Completar linha ({linhaEq.metros:0}/{Equip.Cheio(linhaEq):0} m)",
                            preco = Equip.PrecoCompletarCoins(linhaEq.nivel), precoRubis = linhaEq.nivel >= 10 ? Equip.PrecoCompletarRubisNivel10 : 0,
                            descricao = "Volta a linha equipada aos metros originais. Preço fixo, não por metro." });
                    Vendas(l, t => t == "linha");
                    Novos(l, "linha");
                    break;
                case "rabiolas":
                    // 11/12/2026 (Eduardo, item 3: "colocar na loja a opção de comprar a rabiola, e também a opção de aumentar o tamanho dela")
                    var pipaRab = Equip.PipaEquipada(Eq);
                    string prox = pipaRab != null ? Equip.RabiolaMaior(pipaRab.rabiola) : null;
                    // 11/12/2026 (CQ do item 3): já longa = cartão "no tamanho máximo" (antes o cartão sumia sem aviso)
                    if (pipaRab != null && prox == null)
                        l.Add(new Catalogo.Item { id = "rabiola_maxima", uid = pipaRab.uid, oferta = "rabiola_maxima", tipo = "rabiola", eqTipo = "rabiola", nivel = 1,
                            cor = CorPeca.TryGetValue("rabiola", out var crm) ? crm : Color.white, nome = "Rabiola já no tamanho máximo", preco = 0,
                            descricao = "A rabiola da pipa equipada já está longa, o maior tamanho." });
                    if (pipaRab != null && prox != null)
                        l.Add(new Catalogo.Item { id = "aumentar_rabiola", uid = pipaRab.uid, oferta = "aumentar_rabiola", tipo = "rabiola", eqTipo = "rabiola", nivel = 1,
                            cor = CorPeca.TryGetValue("rabiola", out var cr) ? cr : Color.white,
                            nome = $"Aumentar a rabiola ({Equip.NomeTamanhoRabiola(pipaRab.rabiola)} → {Equip.NomeTamanhoRabiola(prox)})", preco = Equip.PrecoAumentarRabiola,
                            descricao = $"A rabiola da pipa equipada fica {Equip.NomeTamanhoRabiola(prox)}: a pipa fica mais firme no vento (vale em toda pipa; nas de fita, a rabiola também fica mais comprida)." });
                    Vendas(l, t => t == "rabiola");
                    Novos(l, "rabiola");
                    break;
                case "pecas":
                    Vendas(l, t => System.Array.IndexOf(Equip.Componentes, t) >= 0);
                    foreach (var t in Equip.Componentes) Novos(l, t);
                    break;
            }
            return l;
        }

        /// <summary>18/11/2026 (T5): o que está solto na bag e é do tipo da aba, para vender à loja.</summary>
        void Vendas(List<Catalogo.Item> l, System.Func<string, bool> doTipo)
        {
            foreach (var e in Equip.Soltos(Eq, "bag"))
                if (e.tipo != "pipa" && doTipo(e.tipo) && !Equip.Equipado(Eq, e))
                {
                    bool pode = Equip.PodeVender(Eq, e, out int valor, out _);
                    var c = CartaoEq(e);
                    l.Add(new Catalogo.Item { id = "vender_" + c.id, uid = e.uid, oferta = "vender", tipo = c.tipo, eqTipo = c.eqTipo, cor = c.cor, nivel = e.nivel, linhaNivel = c.linhaNivel,
                        nome = "Vender: " + c.nome, preco = valor, descricao = pode ? $"A loja recompra por 35% do valor de referência: {valor} Reelo Coins." : c.descricao });
                }
        }

        /// <summary>18/11/2026 (T5): o item novo do tipo nos níveis 1–4 da Vila (carretel: latinha, garrafa PET, lata de leite, carretilha).</summary>
        void Novos(List<Catalogo.Item> l, string t)
        {
            for (int n = 1; n <= 4; n++)
            {
                string visual = t == "carretel" || t == "linha" ? "linha" : t == "rabiola" ? "rabiola" : "componente";
                string desc = t == "linha" ? $"Rolinho com {Equip.Capacidade(n)} m de linha; instalar é grátis e soma com a linha do carretel."
                    : t == "carretel" ? $"{CarreteisQuebrada.Texto(n)} Vem sem linha; cabe quanta linha você puser."
                    : "Peça da pipa; no conjunto, até 1 nível de diferença.";
                string nome = t == "carretel" ? $"{CarreteisQuebrada.Nome(n)} nível {n}" : $"{Equip.NomeTipo(t)} nível {n}";
                l.Add(new Catalogo.Item { id = $"of_{t}_{n}", oferta = "comprar", eqTipo = t, tipo = visual, nivel = n, cor = CorPeca.TryGetValue(t, out var c) ? c : Color.white,
                    nome = nome, preco = Equip.PrecoCoins(n), precoRubis = Equip.PrecoRubis(n),
                    descricao = desc + " Com Rubis fica protegido." });
            }
        }

        /// <summary>
        /// 29/11/2026 (item 13, Eduardo: "O carretel que criamos precisa estar na loja e precisa ter variações de cores dele"): um cartão
        /// por cor do carretel novo (<see cref="CoresCarretel"/>). Loja: todas, com o preço ou "sua"/"equipado"; bag (<paramref name="soDoJogador"/>):
        /// só as que o jogador tem, e só depois de comprar a primeira. O cartão é o carretel novo vazio (nível 4 = carretilha, a mesma
        /// vitrine e a mesma pose aprovada "carretel_novo" da loja) pintado na cor.
        /// </summary>
        void CartoesCorCarretel(List<Catalogo.Item> l, bool soDoJogador)
        {
            if (soDoJogador && !CoresCarretel.TemAlguma(Eq)) return;
            foreach (var c in CoresCarretel.Todas)
            {
                if (soDoJogador && !CoresCarretel.Tem(Eq, c.id)) continue;
                l.Add(new Catalogo.Item { id = CoresCarretel.Oferta + "_" + c.id, oferta = CoresCarretel.Oferta, corCarretel = c.id, tipo = "linha", eqTipo = "carretel",
                    nivel = CoresCarretel.NivelCartao, cor = c.cor, nome = "Carretel " + c.nome.ToLower(),
                    preco = c.id == CoresCarretel.Original ? 0 : CoresCarretel.Preco,
                    descricao = c.id == CoresCarretel.Original ? "O carretel de fábrica, branco. É seu desde o começo."
                        : $"O carretel do jogo em {c.nome.ToLower()}. Compra uma vez e troca de cor quando quiser; é a cor do carretel na sua mão." });
            }
        }

        /// <summary>29/11/2026 (item 13): comprar ou equipar a cor do carretel (loja e bag).</summary>
        void DetalheCorCarretel(Catalogo.Item it)
        {
            string id = it.corCarretel;
            bool tem = CoresCarretel.Tem(Eq, id), equipada = CoresCarretel.Equipada(Eq) == id;
            if (!tem)
            {
                estadoSel.text = $"{it.preco} Reelo Coins"; estadoSel.color = estado.reeloCoins >= it.preco ? Pv.Laranja : Pv.Vermelho;
                Botao1($"Comprar por {it.preco} RC", Pv.Laranja, estado.reeloCoins >= it.preco, () => Fazer(() =>
                {
                    int coins = estado.reeloCoins;
                    if (!CoresCarretel.Comprar(Eq, id, ref coins, out var m)) return (false, m);
                    estado.reeloCoins = coins; PipaVerse.Audio.SonsCidade.Moedas();
                    return (true, m);
                }, "carretel_cor_comprar", () => ComId(new JObject { ["cor"] = id }), $"{it.nome} comprado e equipado: é ele que vai na sua mão."));
                return;
            }
            estadoSel.text = equipada ? "Equipado" : "Sua cor"; estadoSel.color = equipada ? Pv.VerdeTexto : Pv.Tinta;
            if (equipada) Botao1("Equipado", Pv.Papel, false, null);
            else Botao1("Equipar", Pv.Verde, true, () => Fazer(() => CoresCarretel.Equipar(Eq, id, out var m) ? (true, m) : (false, m),
                "carretel_cor_equipar", () => new JObject { ["cor"] = id }, $"{it.nome} equipado."));
        }

        // bicicletaria e loja de skate: InventarioRodas.cs (17/10/2026)

        List<Equip.OfertaBau> ofertasBau;
        bool pedindoOfertas;

        /// <summary>01/12/2026 (Modo Online): as três ofertas do baú comum vêm do servidor (bau_ofertas; sorteadas e guardadas lá).</summary>
        void PedirOfertasBau()
        {
            if (pedindoOfertas) return;
            pedindoOfertas = true;
            mensagem.text = LojaServidor.Esperando;
            LojaServidor.Chamar("bau_ofertas", new JObject { ["categoria"] = "comum" }, r =>
            {
                pedindoOfertas = false;
                if (this == null) return;
                var l = new List<Equip.OfertaBau>();
                if (r["ofertas"] is JArray a)
                    foreach (JObject o in a) l.Add(new Equip.OfertaBau { categoria = (string)o["categoria"], tipos = o["tipos"].ToObject<List<string>>(), niveis = o["niveis"].ToObject<List<int>>(), precoRubis = (int)o["precoRubis"] });
                ofertasBau = l;
                mensagem.text = l.Count == 0 ? "Você já comprou o baú de hoje. Novas ofertas à meia-noite." : "";
                if (Aberto) Redesenhar();
            }, erro => { pedindoOfertas = false; if (this != null) mensagem.text = erro; }, true);
        }
        readonly System.Random sorteio = new System.Random();

        void Redesenhar()
        {
            foreach (var l in linhas) Destroy(l);
            linhas.Clear();
            fundosCartao.Clear();
            AtualizarAbas();
            saldoCoins.text = $"{estado.reeloCoins} Reelo Coins";
            saldoRubis.text = $"{estado.reeloRubis} Reelo Rubi";
            saldoBau.text = modoLoja == "bau" ? $"   No baú: {Equip.ItensNoBau(Eq)}" : "";   // 02/12/2026: o baú do quarto não tem limite
            saldoBau.gameObject.SetActive(modoLoja == "bau");
            LayoutCabecalho();   // 08/12/2026 (pente fino de design): saldo na largura do conteúdo e título até antes dele
            var itens = Itens();
            // a lista é refeita a cada compra: continua no mesmo cartão (pelo id) em vez de pular para o primeiro
            if (selecionado != null && !itens.Contains(selecionado)) { var id0 = selecionado.id; selecionado = itens.Find(x => x.id == id0); }
            if (selecionado == null || !itens.Contains(selecionado)) selecionado = itens.Count > 0 ? itens[0] : null;

            // na cena da loja o painel é mais estreito e baixo: cartões menores para caber sem rolar
            // 08/12/2026 (pente fino de design, prints da Reelo Pipas: "Charuto Geométrica Azul, Branca e Laranja" por cima do "500 RC",
            // "Plástico Amarela e Preta" encostado no "290 RC"): margem 8 em volta, ícone à esquerda, nome em cima e etiqueta (preço/estado)
            // embaixo com 4 un. de respiro entre os dois. O nome cabe na própria caixa (NomeNoCartao: a letra desce até 11 sem partir
            // palavra): 96 × 46 na cena (cartão 180 × 82, ícone 60; era 78 de altura e os nomes longos ficavam no 12) e 84 × 68 no normal
            // (180 × 104, ícone 72; com o ícone de 86 sobravam 72 un. e os nomes do lote 2 e da Reelo Wear partiam no meio da palavra).
            // Conferido com os 281 nomes de pipa do catálogo, as 213 peças da Reelo Wear e as pipas "(rasgada)" da bag.
            // O modo vem do AplicarLayout (antes o baú aberto depois de uma loja com cena herdava os cartões de 78 no layout normal).
            bool cena = layoutCena;
            float W = 180f, H = cena ? 82f : 104f, G = cena ? 8f : 10f, lado = cena ? 60f : 72f;
            const float MARGEM = 8f, ALT_TAG = 16f, RESPIRO = 4f;
            float xTexto = MARGEM + lado + MARGEM, largTexto = W - xTexto - MARGEM, altNome = H - 2f * MARGEM - ALT_TAG - RESPIRO;
            int col = 0; float y = 0f;
            foreach (var it in itens)
            {
                var rt = Pv.Arredondado(lista, it.id, CorCartao, 16f).rectTransform;
                UIUtil.Ancorar(rt, new Vector2(0, 1), new Vector2(col * (W + G), -y), new Vector2(W, H));
                var fundo = rt.GetComponent<Image>();
                fundo.raycastTarget = true;
                fundosCartao[it.id] = fundo;
                var b = rt.gameObject.AddComponent<Button>();
                var item = it;
                b.onClick.AddListener(() => Selecionar(item));
                // ícone 3D
                var moldura = Pv.Arredondado(rt, "moldura", CorIcone, 12f).rectTransform;
                UIUtil.Ancorar(moldura, new Vector2(0, 0.5f), new Vector2(MARGEM, 0), new Vector2(lado, lado));
                var igo = new GameObject("icone", typeof(RectTransform), typeof(RawImage));
                igo.transform.SetParent(moldura, false);
                var icone = igo.GetComponent<RawImage>();
                icone.raycastTarget = false;
                UIUtil.Esticar(icone.rectTransform);
                if (PreviaManobra.EhManobra(it) || EhProvocacaoBag(it))   // 02/12/2026 (item 08): provocação a pé = ícone da roda (ape_<id>)
                {
                    // manobra (pipa, bike, skate): o ícone branco da manobra (o mesmo do botão em cima do minimapa) no disco azul-marinho
                    moldura.GetComponent<Image>().color = new Color(0.09f, 0.13f, 0.33f);
                    UIUtil.Ancorar(icone.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(lado * 0.72f, lado * 0.72f));
                    icone.texture = BarraManobras.Icone(it.oferta == "pp_manobra" ? "pipa" : EhProvocacaoBag(it) ? "ape" : it.tipo == "bike" ? "bike" : "skate", it.uid); icone.color = Color.white;
                }
                else
                {
                    var caminho = it.tipo == "peca" ? PipaVerse.AvatarProprio.CatalogoAvatar.Instancia?.Entrada(it.id)?.miniaturaAndroid : null;
                    if (!string.IsNullOrEmpty(caminho))
                        MiniaturaRoupa.Ligar(icone,caminho);
                    else
                    {
                    var tex = vitrine.Icone(it, t => { if (icone != null) { icone.texture = t; icone.color = Color.white; } });
                    icone.texture = tex;
                    icone.color = tex != null ? Color.white : new Color(1, 1, 1, 0);
                    }
                }
                // nome e preço/estado
                var n = Pv.Texto(rt, "n", "", 15, Pv.Tinta, TextAnchor.UpperLeft, true);
                UIUtil.Ancorar(n.rectTransform, new Vector2(0, 1), new Vector2(xTexto, -MARGEM), new Vector2(largTexto, altNome));
                NomeNoCartao(n, it.nome, largTexto, altNome, 15);   // 08/12/2026: nome longo encolhe e quebra dentro da caixa, sem passar por cima do preço
                bool equipado = Equipado(it);
                bool seu = Possui(it);
                string tag = Etiqueta(it, equipado, seu);
                var t2 = Pv.Texto(rt, "tag", tag, 12, equipado ? Pv.VerdeTexto : seu ? Pv.Mudo : Pv.Laranja, TextAnchor.LowerLeft);
                UIUtil.Ancorar(t2.rectTransform, new Vector2(0, 0), new Vector2(xTexto, MARGEM), new Vector2(largTexto, ALT_TAG));
                Pv.Caber(t2, 11, 12);   // 08/12/2026: "300 RC · 15 Rubis" (102 un. a 12) quebrava em 2 linhas e subia por cima do nome
                linhas.Add(rt.gameObject);
                col++;
                if (col == colunas) { col = 0; y += H + G; }
            }
            // altura do conteúdo rolável: linhas completas de cartões
            int linhasGrade = (itens.Count + colunas - 1) / colunas;
            lista.sizeDelta = new Vector2(0, itens.Count == 0 ? 200f : linhasGrade * (H + G));
            if (itens.Count == 0)
            {
                var t = Pv.Texto(lista, "vazio", "Nada por aqui ainda.", 18, Pv.Mudo, TextAnchor.MiddleCenter, true);
                UIUtil.Esticar(t.rectTransform);
                linhas.Add(t.gameObject);
            }
            AtualizarDetalhe();
        }

        /// <summary>Layout normal (centro, com prévia 3D) ou de cena (à direita, sem prévia).</summary>
        void AplicarLayout(bool cena)
        {
            layoutCena = cena;
            raiz.GetComponent<Image>().color = cena ? new Color(0, 0, 0, 0) : VeuEscuro;
            colunas = cena ? 2 : 3;
            // 08/12/2026 (pente fino de design): na cena a grade (2 × 180 + 8 = 368 de cartões numa faixa de 370) ficava a 2 un. da coluna
            // do detalhe (cartão branco encostado no cartão branco); o painel ganha 10 un. e o vão fica 12: 20 + 368 + 12 + 200 + 20 = 620
            // (no normal: 20 + 560 + 20 + 320 + 20 = 940)
            float larg = cena ? 620f : 940f, dl = cena ? 200f : 320f, ll = cena ? 368f : 560f;
            var ancora = cena ? new Vector2(1f, 0.5f) : new Vector2(0.5f, 0.5f);
            // 22/10/2026 (Eduardo: "abaixe um pouco o menu pro quadro onde é exibido a hora não ficar em cima do menu", em todas as
            // lojas): o cartão da hora (CicloDiaNoite, canto de cima, até 81 px do topo em 1280×720) cobria o topo do painel (80 px).
            UIUtil.Ancorar(painel, ancora, cena ? new Vector2(-20f, -24f) : new Vector2(0f, -24f), new Vector2(larg, 560f));
            faixa.sizeDelta = new Vector2(larg, 3f);
            // título e saldo: na cena o saldo desce para baixo do título (não cabe ao lado)
            UIUtil.Ancorar(titulo.rectTransform, new Vector2(0, 1), new Vector2(24, -12), new Vector2(cena ? 440 : 460, 38));
            // 08/12/2026 (pente fino de design): com sobra vertical o melhor-encaixe não encolhia o título comprido (quebrava em 2 linhas
            // por cima das abas); agora ele desce de 28 até 16 numa linha só (a largura sai do LayoutCabecalho)
            Pv.Caber(titulo, 16, 28);
            if (cena)
            {
                // 08/12/2026: 4 un. mais baixo (era -46): as pernas do "p"/"j" de "Reelo Pipas · loja de pipas" encostavam nas moedas
                UIUtil.Ancorar(saldo, new Vector2(0, 1), new Vector2(24, -50), new Vector2(360, 24));
                saldoFila.childAlignment = TextAnchor.MiddleLeft;
            }
            else
            {
                UIUtil.Ancorar(saldo, new Vector2(1, 1), new Vector2(-150, -16), new Vector2(330, 30));
                saldoFila.childAlignment = TextAnchor.MiddleRight;
            }
            float topoLista = cena ? -80f : -66f;   // 08/12/2026: cena -76 → -80 (o saldo desceu 4; abas a 8 un. dele)
            topoLista -= PosicionarAbas(topoLista);   // abas das lojas de bike/skate entre o título e a grade
            rolagem.offsetMin = new Vector2(20, 44);
            rolagem.offsetMax = new Vector2(20 + ll, topoLista);
            direita.offsetMin = new Vector2(-20 - dl, 44);
            direita.offsetMax = new Vector2(-20, topoLista);
            caixaPrevia.gameObject.SetActive(!cena);
            alturaDireita = 560f - 44f + topoLista;
            nomeSel.horizontalOverflow = HorizontalWrapMode.Wrap;
            nomeSel.alignment = TextAnchor.UpperLeft; estadoSel.alignment = TextAnchor.UpperLeft;
            // 08/12/2026 (pente fino de design): a descrição encolhe (13 → 11, não mais 10) e trunca dentro da própria caixa: com sobra
            // vertical o melhor-encaixe não olhava a altura e a descrição longa descia por cima do preço e dos botões
            Pv.Caber(descSel, 11, 13);
            descSel.lineSpacing = 1.1f;
            larguraBotoes = dl - 28f;
            LayoutDetalhe();
            PosicionarBotoes(acao2 != null && acao2.gameObject.activeSelf);
            // 08/12/2026: rodapé alinhado à borda do título e do saldo (24) e com altura para duas linhas (8 até 40, a grade começa em 44)
            UIUtil.Ancorar(mensagem.rectTransform, new Vector2(0, 0), new Vector2(24, 8), new Vector2(larg - 48, 32));
        }

        float larguraBotoes = 292f, alturaDireita = 400f;
        /// <summary>08/12/2026 (pente fino de design): layout da cena aplicado agora (os cartões seguem ele, não o <see cref="modoCena"/> solto).</summary>
        bool layoutCena;

        /// <summary>
        /// 08/12/2026 (pente fino de design): o saldo do topo na largura do próprio conteúdo (com saldo grande, ou com o "No baú: N" do
        /// baú, a caixa fixa de 330 un. apertava os textos) e o título só até 16 un. antes dele — no layout normal os dois dividem a
        /// linha e "Reelo Bikes · manobras, peças e visual" a 28 chegava a 2 un. das moedas (com 5 dígitos no saldo passava por cima);
        /// na cena o título vai até 12 un. antes do botão Fechar. O título encolhe sozinho (Pv.Caber, 28 → 16).
        /// </summary>
        void LayoutCabecalho()
        {
            float ws = 0f; int n = 0;
            foreach (RectTransform c in saldo)
            {
                if (!c.gameObject.activeSelf) continue;
                var tx = c.GetComponent<Text>(); var le = c.GetComponent<LayoutElement>();
                ws += tx != null ? Mathf.Ceil(tx.preferredWidth) : le != null ? le.preferredWidth : 0f;
                n++;
            }
            ws += saldoFila.spacing * Mathf.Max(0, n - 1) + 2f;
            saldo.sizeDelta = new Vector2(ws, saldo.sizeDelta.y);
            float larg = painel.sizeDelta.x;
            float fim = layoutCena ? larg - 20f - 120f - 12f : larg - 150f - ws - 16f;   // Fechar: 120 un. a 20 da borda; saldo: a 150 da borda
            titulo.rectTransform.sizeDelta = new Vector2(Mathf.Max(120f, fim - 24f), titulo.rectTransform.sizeDelta.y);
        }

        /// <summary>Símbolo da moeda: o disco com a pipa recortado da ponta esquerda do sprite do HUD (Resources/Hud/hud_coin|hud_rubi).</summary>
        static void SimboloMoeda(RectTransform pai, string nome)
        {
            var tex = Resources.Load<Texture2D>("Hud/" + nome);
            var img = new GameObject("simbolo_" + nome, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            img.transform.SetParent(pai, false);
            img.raycastTarget = false; img.preserveAspect = true;
            if (tex != null) img.sprite = Sprite.Create(tex, new Rect(0, 0, tex.height, tex.height), new Vector2(0.5f, 0.5f), 100f);
            var le = img.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = le.preferredHeight = le.minWidth = le.minHeight = 24f;
        }

        /// <summary>Vão entre as duas moedas no saldo.</summary>
        static void SaldoVao(RectTransform pai)
        {
            var le = UIUtil.Vazio(pai, "vao").gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = le.minWidth = 10f;
        }

        // 19/10/2026: espaçamento da coluna do detalhe numa escala de 4/8 (margem 14 = a do texto nos cartões)
        const float PAD = 14f, GAP_PREVIA = 16f, GAP_NOME = 4f, GAP_PRECO = 12f, GAP_BOTAO = 16f, BASE_BOTAO = 16f + 46f;

        /// <summary>
        /// 19/10/2026: a coluna do detalhe de cima para baixo com distâncias fixas: prévia, nome, descrição (na altura do próprio
        /// texto), preço logo abaixo dela, e o botão preso no pé. Se o texto não couber, a prévia encolhe primeiro e depois a fonte
        /// da descrição; o botão nunca cobre o texto. Chamada depois de o texto mudar (a altura vem do texto).
        /// </summary>
        void LayoutDetalhe()
        {
            float w = larguraBotoes, H = alturaDireita;
            bool comPrevia = caixaPrevia.gameObject.activeSelf;
            float Altura(Text t, float min) { t.rectTransform.sizeDelta = new Vector2(w, t.rectTransform.sizeDelta.y); return Mathf.Max(min, Mathf.Ceil(t.preferredHeight)); }
            // 08/12/2026 (pente fino de design): o nome grande não parte palavra no meio na coluna estreita da cena (172 un.;
            // "Besouro-rinoceronte" a 22 mede ~198): a letra desce até 16 para a palavra mais larga caber na linha
            nomeSel.fontSize = 22;
            while (nomeSel.fontSize > 16 && PalavraMaisLarga(nomeSel) > w) nomeSel.fontSize--;
            float nomeH = Altura(nomeSel, 24f), estadoH = string.IsNullOrEmpty(estadoSel.text) ? 0f : Altura(estadoSel, 20f);
            descSel.resizeTextForBestFit = false;
            float descH = string.IsNullOrEmpty(descSel.text) ? 0f : Altura(descSel, 16f);
            descSel.resizeTextForBestFit = true;
            float texto = nomeH + GAP_NOME + descH + (estadoH > 0 ? GAP_PRECO + estadoH : 0f);
            float livre = H - PAD - BASE_BOTAO - GAP_BOTAO;   // do topo da coluna até a margem acima do botão
            float topo = PAD;
            if (comPrevia)
            {
                float pw = w, ph = Mathf.Round(w * 560f / 640f);   // a textura da vitrine é 640×560
                float cabe = livre - GAP_PREVIA - texto;
                if (ph > cabe) { ph = Mathf.Max(96f, cabe); pw = Mathf.Min(w, Mathf.Round(ph * 640f / 560f)); }
                UIUtil.Ancorar(caixaPrevia, new Vector2(0.5f, 1), new Vector2(0, -PAD), new Vector2(pw, ph));
                topo += ph + GAP_PREVIA;
            }
            // o que sobrar abaixo do nome é o máximo da descrição (a fonte encolhe se passar)
            float descMax = H - BASE_BOTAO - GAP_BOTAO - (estadoH > 0 ? GAP_PRECO + estadoH : 0f) - (topo + nomeH + GAP_NOME);
            descH = Mathf.Clamp(descH, 0f, Mathf.Max(16f, descMax));
            UIUtil.Ancorar(nomeSel.rectTransform, new Vector2(0, 1), new Vector2(PAD, -topo), new Vector2(w, nomeH));
            topo += nomeH + GAP_NOME;
            UIUtil.Ancorar(descSel.rectTransform, new Vector2(0, 1), new Vector2(PAD, -topo), new Vector2(w, descH));
            topo += descH + GAP_PRECO;
            UIUtil.Ancorar(estadoSel.rectTransform, new Vector2(0, 1), new Vector2(PAD, -topo), new Vector2(w, Mathf.Max(estadoH, 20f)));
        }

        /// <summary>
        /// 18/10/2026: na cena da loja (Reelo Pipas) a prévia some para o jogador aparecer na sala; com uma MANOBRA selecionada ela
        /// volta no alto da coluna, com o avatar fazendo a manobra (<see cref="PreviaManobra"/>), e o texto desce.
        /// </summary>
        void LayoutPreviaManobra(bool manobra)
        {
            bool cena = modoLoja != null && modoLoja != "bau" && modoCena;
            if (!cena) return;
            caixaPrevia.gameObject.SetActive(manobra);
        }

        /// <summary>Um botão ocupa a largura toda; com o segundo, os dois dividem a linha de baixo.</summary>
        void PosicionarBotoes(bool dois)
        {
            float w = larguraBotoes;
            if (!dois) { UIUtil.Ancorar((RectTransform)acao.transform, new Vector2(0.5f, 0), new Vector2(0, 16), new Vector2(w, 46)); NumaLinha(acao, acaoTexto, 20); return; }
            float m = (w - 8f) * 0.5f;
            UIUtil.Ancorar((RectTransform)acao.transform, new Vector2(0.5f, 0), new Vector2(-(m + 8f) * 0.5f, 16), new Vector2(m, 46));
            UIUtil.Ancorar((RectTransform)acao2.transform, new Vector2(0.5f, 0), new Vector2((m + 8f) * 0.5f, 16), new Vector2(m, 46));
            // 03/11/2026: a medida do rótulo era feita com a largura de antes (o botão estreitava depois) e o texto vazava
            NumaLinha(acao, acaoTexto, 20); NumaLinha(acao2, acao2Texto, 16);
        }

        void Selecionar(Catalogo.Item it)
        {
            selecionado = it;
            ultimaMsg = null;
            AtualizarDetalhe();
        }

        void AtualizarDetalhe()
        {
            PreencherDetalhe();
            LayoutDetalhe();   // 19/10/2026: a coluna se arruma pela altura do texto que acabou de entrar
            Apagado(acao, acaoFace, acaoTexto);
            Apagado(acao2, acao2Face, acao2Texto);
            NumaLinha(acao, acaoTexto, 20);
            NumaLinha(acao2, acao2Texto, 16);
        }

        /// <summary>19/10/2026: o rótulo do botão sempre numa linha só: a letra desce (até 11) até a largura caber no botão.</summary>
        static void NumaLinha(Button b, Text t, int maximo)
        {
            if (b == null || t == null || !b.gameObject.activeSelf) return;
            float largura = ((RectTransform)b.transform).sizeDelta.x - 20f;
            t.resizeTextForBestFit = false; t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.rectTransform.offsetMin = new Vector2(10, 4); t.rectTransform.offsetMax = new Vector2(-10, -4);   // as margens do Pv.Botao
            for (int tam = maximo; tam >= 11; tam--) { t.fontSize = tam; if (t.preferredWidth <= largura) break; }
            // 03/11/2026 ("Comprar por 17 Rubis" saía do botão): nem com 11 cabe numa linha -> quebra em duas, dentro do botão
            if (t.preferredWidth > largura)
            {
                t.horizontalOverflow = HorizontalWrapMode.Wrap;
                // 08/12/2026 (pente fino de design): a letra desce até as linhas caberem na altura do rótulo; com o 14 fixo, nos botões
                // estreitos da cena (82 un.) "Comprar por 120 Rubis" dava 3 linhas e a última sumia no truncamento. Quebrado, o rótulo
                // usa 2 un. de margem em cima e embaixo (42 de 46): "Trocar por Cabeçada Dupla" pede 3 linhas a 11 (~38 un.)
                t.rectTransform.offsetMin = new Vector2(10, 2); t.rectTransform.offsetMax = new Vector2(-10, -2);
                float altura = ((RectTransform)b.transform).sizeDelta.y - 4f;
                for (int tam = Mathf.Max(11, maximo - 6); tam >= 11; tam--) { t.fontSize = tam; if (t.preferredHeight <= altura) break; }
            }
        }

        /// <summary>08/12/2026 (pente fino de design): largura (un.) da palavra mais larga do texto, no tamanho atual da letra.</summary>
        static float PalavraMaisLarga(Text t)
        {
            if (string.IsNullOrEmpty(t.text)) return 0f;
            var g = t.GetGenerationSettings(Vector2.zero);
            float ppu = t.pixelsPerUnit > 0f ? t.pixelsPerUnit : 1f, max = 0f;
            foreach (var p in t.text.Split(' ', '\n')) max = Mathf.Max(max, t.cachedTextGeneratorForLayout.GetPreferredWidth(p, g) / ppu);
            return max;
        }

        /// <summary>
        /// 08/12/2026 (pente fino de design): o nome do cartão cabe na própria caixa (<paramref name="larg"/> × <paramref name="alt"/>):
        /// a letra desce de <paramref name="maximo"/> até 11 até as linhas caberem na altura sem partir palavra no meio; a palavra com
        /// hífen que não cabe nem sozinha numa linha ("Besouro-rinoceronte") quebra depois do hífen. O truncamento é só a garantia de
        /// nunca passar por cima da etiqueta (o melhor-encaixe do Unity com sobra vertical não olhava a altura e partia palavras).
        /// </summary>
        static void NomeNoCartao(Text t, string nome, float larg, float alt, int maximo)
        {
            nome ??= "";
            t.resizeTextForBestFit = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Truncate;
            var gerador = t.cachedTextGeneratorForLayout;
            float ppu = t.pixelsPerUnit > 0f ? t.pixelsPerUnit : 1f;
            t.fontSize = maximo;
            if (gerador.GetPreferredWidth(nome, t.GetGenerationSettings(new Vector2(larg, 0f))) / ppu <= larg) { t.text = nome; return; }   // numa linha
            string[] palavras = nome.Split(' ');
            string texto = nome;
            for (int tam = maximo; tam >= 11; tam--)
            {
                t.fontSize = tam;
                var g = t.GetGenerationSettings(new Vector2(larg, 0f));
                var sb = new System.Text.StringBuilder(nome.Length + 4);
                bool partida = false;
                for (int i = 0; i < palavras.Length; i++)
                {
                    string p = palavras[i];
                    if (gerador.GetPreferredWidth(p, g) / ppu > larg)
                    {
                        // corta no último hífen em que a primeira parte ainda cabe; sem hífen o Unity parte a palavra (só aceito no 11)
                        int corte = -1;
                        for (int k = p.Length - 2; k > 0 && corte < 0; k--)
                            if (p[k] == '-' && gerador.GetPreferredWidth(p.Substring(0, k + 1), g) / ppu <= larg) corte = k;
                        if (corte > 0)
                        {
                            string resto = p.Substring(corte + 1);
                            if (gerador.GetPreferredWidth(resto, g) / ppu > larg) partida = true;
                            p = p.Substring(0, corte + 1) + "\n" + resto;
                        }
                        else partida = true;
                    }
                    if (i > 0) sb.Append(' ');
                    sb.Append(p);
                }
                texto = sb.ToString();
                if (!partida && gerador.GetPreferredHeight(texto, g) / ppu <= alt) break;
            }
            t.text = texto;
        }

        /// <summary>19/10/2026: botão bloqueado = face cinza-clara e rótulo apagado (opaco), para não parecer clicável.</summary>
        static void Apagado(Button b, Image face, Text rotulo)
        {
            if (b == null || b.interactable) return;
            face.color = Pv.Trilho; rotulo.color = Pv.Rotulo;
        }

        void PreencherDetalhe()
        {
            foreach (var kv in fundosCartao) kv.Value.color = selecionado != null && kv.Key == selecionado.id ? CorCartaoSel : CorCartao;
            var it = selecionado;
            aoSelecionar?.Invoke(it);
            // 26/11/2026 (t06): rolinho de linha / carretel novo sem pose de mão aprovada aparecem na prévia (o avatar não os segura)
            LayoutPreviaManobra(PreviaManobra.EhManobra(it) || PipaVerse.Jogo.SoNaPrevia(it));
            // 02/12/2026 (item 08): provocação não tem modelo na vitrine — a prévia fica vazia (sem a foto do item anterior)
            bool comPrevia = caixaPrevia.gameObject.activeSelf && !EhProvocacaoBag(it);
            vitrine.Mostrar(comPrevia ? it : null);
            vitrine.Ativa(it != null && comPrevia);
            previa.color = it != null && !EhProvocacaoBag(it) ? Color.white : new Color(1, 1, 1, 0);
            if (it == null)
            {
                nomeSel.text = descSel.text = estadoSel.text = "";
                acao.gameObject.SetActive(false);
                acao2.gameObject.SetActive(false);
                return;
            }
            nomeSel.text = it.nome;
            descSel.text = it.descricao;
            acao2.gameObject.SetActive(false);
            fazer1 = fazer2 = null;
            if (modoLoja == "bau" && !EhEquipamento(it)) { DetalheObjetoBau(it); PosicionarBotoes(false); return; }   // 02/12/2026 (item 4)
            if (EhEquipamento(it))
            {
                DetalheEq(it);
                PosicionarBotoes(acao2.gameObject.activeSelf);
                return;
            }
            PosicionarBotoes(false);
            if (it.tipo == "missao")   // 28/10/2026: roupa/chave da Dona Cida (JogoDiarias): só se entrega
            {
                estadoSel.text = "Item de missão"; estadoSel.color = Pv.Tinta;
                acao.gameObject.SetActive(false);
                return;
            }
            bool tem = estado.Tem(it.id);
            bool equipado = Equipado(it);
            bool tiravel = it.tipo == "bone" || it.tipo == "rabiola" || it.tipo == "roupa" || it.tipo == "peca";
            acao.gameObject.SetActive(true);
            acao.interactable = true;
            if (!tem)
            {
                estadoSel.text = it.preco == 0 ? "Grátis" : $"{it.preco} Reelo Coins";
                estadoSel.color = estado.reeloCoins >= it.preco ? Pv.Laranja : Pv.Vermelho;
                acaoTexto.text = it.preco == 0 ? "Pegar" : $"Comprar por {it.preco} RC";
                acao.interactable = estado.reeloCoins >= it.preco;
                acaoFace.color = Pv.Laranja; acaoTexto.color = Color.white;
            }
            else if (equipado)
            {
                estadoSel.text = "Equipado";
                estadoSel.color = Pv.VerdeTexto;
                acaoTexto.text = tiravel ? "Tirar" : "Equipado";
                acao.interactable = tiravel;
                acaoFace.color = Pv.Papel; acaoTexto.color = Pv.Tinta;
            }
            else
            {
                estadoSel.text = "Na sua bag";
                estadoSel.color = Pv.Tinta;
                acaoTexto.text = "Equipar";
                acaoFace.color = Pv.Verde; acaoTexto.color = Color.white;
            }
        }

        void Acao()
        {
            if (fazer1 != null) { fazer1(); return; }
            if (selecionado != null) Clicar(selecionado);
        }

        void Acao2() => fazer2?.Invoke();

        static bool EhEquipamento(Catalogo.Item it) => !string.IsNullOrEmpty(it.uid) || !string.IsNullOrEmpty(it.oferta) || it.tipo == "skin";

        bool Possui(Catalogo.Item it)
        {
            if (it.oferta == CoresCarretel.Oferta) return CoresCarretel.Tem(Eq, it.corCarretel);   // 29/11/2026 (item 13)
            if (!string.IsNullOrEmpty(it.oferta)) return false;
            if (it.tipo == "skin") return Eq.skins.Contains(it.id);
            if (!string.IsNullOrEmpty(it.uid)) return true;
            return estado.Tem(it.id);
        }

        string Etiqueta(Catalogo.Item it, bool equipado, bool seu)
        {
            if (it.oferta == CoresCarretel.Oferta) return equipado ? "equipado" : seu ? (modoLoja == null ? "na bag" : "sua") : $"{it.preco} RC";   // 29/11/2026 (item 13)
            if (!string.IsNullOrEmpty(it.uid) && string.IsNullOrEmpty(it.oferta))
            {
                var e = Equip.De(Eq, it.uid);
                if (equipado) return "equipado";
                return e != null && e.local == "bau" ? "no baú" : "na bag";
            }
            if (modoLoja == null && (PreviaManobra.EhManobra(it) || EhProvocacaoBag(it))) return EtiquetaManobraBag(it);   // "tecla Q" / "na coleção" (22/11/2026: vagas Q E R T)
            if (modoLoja == "bau") return equipado ? "vestido" : Equip.ObjetoNoBau(Eq, it.id) ? "no baú" : "na bag";   // 02/12/2026 (item 4)
            if (modoLoja == null) return equipado ? "equipado" : "na bag";
            if (it.oferta == "rabiola_maxima") return "";   // 12/12/2026 (CQ do item 3): no tamanho máximo o cartão não mostra preço nem "grátis"
            if (seu) return equipado ? "equipado" : "seu";
            if (it.oferta == "vender") return it.preco > 0 ? $"vende {it.preco} RC" : "não vende";
            var etRodas = it.oferta == "pp_manobra" ? EtiquetaManobraPipa(it) : LojaRodas ? EtiquetaRodas(it, equipado) : null;   // bicicletaria e loja de skate
            if (etRodas != null) return etRodas;
            if (it.preco == 0 && it.precoRubis > 0) return $"{it.precoRubis} Rubis";
            if (it.preco == 0) return "grátis";
            return it.precoRubis > 0 && it.oferta == "comprar" ? $"{it.preco} RC · {it.precoRubis} Rubis" : $"{it.preco} RC";
        }

        void Botao1(string texto, Color cor, bool ativo, System.Action f)
        {
            acao.gameObject.SetActive(true);
            acaoTexto.text = texto;
            acaoFace.color = cor;
            acaoTexto.color = cor == Pv.Papel ? Pv.Tinta : Color.white;
            acao.interactable = ativo;
            fazer1 = f ?? (() => { });
        }

        void Botao2(string texto, Color cor, bool ativo, System.Action f)
        {
            acao2.gameObject.SetActive(true);
            acao2Texto.text = texto;
            acao2Face.color = cor;
            acao2Texto.color = cor == Pv.Papel ? Pv.Tinta : Color.white;
            acao2.interactable = ativo;
            fazer2 = f;
        }

        bool Travado()
        {
            if (emBatalha != null && emBatalha()) { mensagem.text = "Em batalha o conjunto fica travado até o fim da disputa."; return true; }
            return false;
        }

        /// <summary>Executa uma ação de equipamento; se der certo, grava, reaplica na pipa e redesenha.</summary>
        void Fazer(System.Func<(bool ok, string msg)> f)
        {
            var (ok, msg) = f();
            mensagem.text = msg;
            ultimaMsg = msg;
            if (!ok) return;
            estado.Salvar();
            aoMudarEquipamento?.Invoke();
            Redesenhar();
        }

        /// <summary>
        /// 01/12/2026 (Modo Online, decisão 8): no online a ação vai para a <paramref name="rota"/> do servidor (o <paramref name="f"/> local
        /// não roda); na história (ou sem rota), exatamente como antes.
        /// </summary>
        void Fazer(System.Func<(bool ok, string msg)> f, string rota, System.Func<JObject> pedido, string msgOk = null, string loja = null)
        {
            if (ModoJogo.Online && rota != null) { Servidor(rota, pedido != null ? pedido() : new JObject(), msgOk, loja); return; }
            Fazer(f);
        }

        /// <summary>
        /// 01/12/2026 (Modo Online): chama a rota, espera ("Falando com o servidor...", sem clique duplo) e copia a resposta para o estado
        /// (saldo, itens, equipamento, visual, loja). <paramref name="depois"/> roda com a resposta, antes de redesenhar.
        /// </summary>
        void Servidor(string rota, JObject pedido, string msgOk, string loja = null, System.Action<JToken> depois = null)
        {
            if (LojaServidor.Ocupado) { mensagem.text = LojaServidor.Esperando; return; }
            mensagem.text = LojaServidor.Esperando;
            if (acao != null) acao.interactable = false;
            if (acao2 != null) acao2.interactable = false;
            LojaServidor.Chamar(rota, pedido, r =>
            {
                if (this == null) return;
                LojaServidor.Aplicar(estado, r, loja);
                if (rota == "bau_comprar") ofertasBau = null;   // comprou: o servidor encerra as ofertas do dia
                if (LojaServidor.Pagou(r)) PipaVerse.Audio.SonsCidade.Moedas();
                depois?.Invoke(r);
                string msg = LojaServidor.Repetido(r) ? "Esse pedido já tinha sido feito: nada foi cobrado de novo." : (string)r["mensagem"] ?? msgOk ?? "Pronto.";
                mensagem.text = msg; ultimaMsg = msg;
                estado.Salvar();
                aoMudarEquipamento?.Invoke();
                if (Aberto) Redesenhar();
            }, erro =>
            {
                if (this == null) return;
                mensagem.text = erro; ultimaMsg = erro;
                if (Aberto) AtualizarDetalhe();
            });
        }

        /// <summary>Pedido com pedidoId (o LojaServidor põe o id; repetir depois de erro de rede manda o mesmo).</summary>
        static JObject ComId(JObject j) { j["pedidoId"] = ""; return j; }

        void DetalheEq(Catalogo.Item it)
        {
            if (modoLoja == null && (PreviaManobra.EhManobra(it) || EhProvocacaoBag(it))) { DetalheManobraBag(it); return; }   // 02/12/2026 (item 08): provocações   // 20/10/2026: trocar manobra pela bag
            if (modoLoja == "bicicletaria") { DetalheBike(it); return; }
            if (modoLoja == "skate") { DetalheSkate(it); return; }
            if (it.oferta == "pp_manobra") { DetalheManobraPipa(it); return; }   // Reelo Pipas, aba Manobras (InventarioManobrasPipa.cs)
            if (it.oferta == CoresCarretel.Oferta) { DetalheCorCarretel(it); return; }   // 29/11/2026 (item 13): cores do carretel
            if (it.oferta == OfertaSkateBag) { DetalheSkateBag(it); return; }
            if (it.oferta == OfertaPipaBag) { DetalhePipaBag(it); return; }   // 08/12/2026: escolher a pipa da coleção (InventarioPipasBag.cs)             // 02/12/2026 (item 14): equipar o skate da bag
            // ---------------- loja: ofertas e serviços
            if (it.tipo == "skin")
            {
                bool tem = Eq.skins.Contains(it.id);
                var pipaEq = Equip.PipaEquipada(Eq);
                if (!tem)
                {
                    estadoSel.text = $"{it.preco} Reelo Coins"; estadoSel.color = estado.reeloCoins >= it.preco ? Pv.Laranja : Pv.Vermelho;
                    Botao1($"Comprar por {it.preco} RC", Pv.Laranja, estado.reeloCoins >= it.preco, () => Fazer(() =>
                    {
                        if (estado.reeloCoins < it.preco) return (false, $"Faltam {it.preco - estado.reeloCoins} Reelo Coins.");
                        estado.reeloCoins -= it.preco; PipaVerse.Audio.SonsCidade.Moedas();
                        Eq.skins.Add(it.id);
                        if (pipaEq != null) { pipaEq.skin = it.id; pipaEq.material = it.material; }   // 18/10: papel · plástico · tecido
                        string oque = it.material == MaterialPipa.Papel ? "Skin " + it.nome : it.nome;
                        return (true, oque + " comprada" + (pipaEq != null ? " e aplicada na pipa equipada." : "."));
                    }, "pipa_skin_comprar", () => ComId(new JObject { ["skin"] = it.id }), it.nome + " comprada" + (pipaEq != null ? " e aplicada na pipa equipada." : ".")));
                }
                else
                {
                    bool aplicada = pipaEq != null && pipaEq.skin == it.id;
                    estadoSel.text = aplicada ? "Na pipa equipada" : "Sua skin"; estadoSel.color = aplicada ? Pv.VerdeTexto : Pv.Tinta;
                    Botao1(aplicada ? "Tirar da pipa" : "Aplicar na pipa", aplicada ? Pv.Papel : Pv.Verde, pipaEq != null, () => Fazer(() =>
                    {
                        pipaEq.skin = aplicada ? "" : it.id;
                        pipaEq.material = aplicada ? MaterialPipa.Papel : it.material;   // 18/10: o material vai junto com a skin
                        return (true, aplicada ? "A pipa voltou à aparência padrão." : $"{(it.material == MaterialPipa.Papel ? "Skin " : "")}{it.nome} aplicada.");
                    }, "pipa_skin_aplicar", () => new JObject { ["skin"] = aplicada ? "" : it.id }, aplicada ? "A pipa voltou à aparência padrão." : it.nome + " aplicada."));
                }
                return;
            }
            if (it.oferta == "gratis")   // 18/11/2026 (T5): pipa básica grátis para quem ficou sem pipa
            {
                bool pode = Equip.SemPipaParaSoltar(Eq);
                estadoSel.text = pode ? "Grátis" : "Você já tem pipa na bag"; estadoSel.color = pode ? Pv.VerdeTexto : Pv.Mudo;
                Botao1(pode ? "Pegar grátis" : "Já tem pipa na bag", pode ? Pv.Verde : Pv.Papel, pode, () => Fazer(() =>
                {
                    var p = Equip.PegarPipaGratis(Eq, out var m);
                    return (p != null, m);
                }, "equip_pipa_gratis", () => ComId(new JObject()), Equip.NomePipaGratis + " é sua."));
                return;
            }
            if (it.oferta == "recuperar")
            {
                var p = Equip.De(Eq, it.uid);
                estadoSel.text = $"{it.preco} Reelo Coins"; estadoSel.color = estado.reeloCoins >= it.preco ? Pv.Laranja : Pv.Vermelho;
                Botao1($"Recuperar por {it.preco} RC", Pv.Laranja, estado.reeloCoins >= it.preco, () => Fazer(() =>
                {
                    if (estado.reeloCoins < it.preco) return (false, $"Faltam {it.preco - estado.reeloCoins} Reelo Coins.");
                    if (!Equip.Recuperar(Eq, p, out var m)) return (false, m);
                    estado.reeloCoins -= it.preco; PipaVerse.Audio.SonsCidade.Moedas();
                    return (true, p.local == "bau" ? $"{p.nome} recuperada. {m}" : $"{p.nome} recuperada e de volta na bag.");   // 02/12/2026 (item 4): bag cheia = baú do quarto
                }, "equip_recuperar", () => ComId(new JObject { ["uid"] = it.uid }), $"{p?.nome} recuperada e de volta na bag."));
                return;
            }
            if (it.oferta == "completar")
            {
                var l = Equip.De(Eq, it.uid);
                bool rubi = it.precoRubis > 0;
                int custo = rubi ? it.precoRubis : it.preco;
                int saldoAtual = rubi ? estado.reeloRubis : estado.reeloCoins;
                estadoSel.text = rubi ? $"{custo} Reelo Rubi" : $"{custo} Reelo Coins"; estadoSel.color = saldoAtual >= custo ? Pv.Laranja : Pv.Vermelho;
                Botao1(rubi ? $"Completar por {custo} Rubis" : $"Completar por {custo} RC", Pv.Laranja, saldoAtual >= custo && !(emBatalha?.Invoke() ?? false), () => Fazer(() =>
                {
                    if (Travado()) return (false, mensagem.text);
                    if (rubi) { if (estado.reeloRubis < custo) return (false, "Rubis insuficientes."); estado.reeloRubis -= custo; }
                    else { if (estado.reeloCoins < custo) return (false, $"Faltam {custo - estado.reeloCoins} Reelo Coins."); estado.reeloCoins -= custo; }
                    PipaVerse.Audio.SonsCidade.Moedas();
                    Equip.CompletarLinha(l);
                    return (true, $"Linha completa: {l.metros:0} m.");
                }, "equip_completar_linha", () => ComId(new JObject()), "Linha completa."));
                return;
            }
            if (it.oferta == "aumentar_rabiola")
            {
                // 11/12/2026 (item 3): aumenta a rabiola da pipa equipada um tamanho (curta → média → longa)
                var pr = Equip.De(Eq, it.uid);
                estadoSel.text = $"{it.preco} Reelo Coins"; estadoSel.color = estado.reeloCoins >= it.preco ? Pv.Laranja : Pv.Vermelho;
                Botao1($"Aumentar por {it.preco} RC", Pv.Laranja, estado.reeloCoins >= it.preco && !(emBatalha?.Invoke() ?? false), () => Fazer(() =>
                {
                    if (Travado()) return (false, mensagem.text);
                    string maior = pr != null ? Equip.RabiolaMaior(pr.rabiola) : null;
                    if (maior == null) return (false, "A rabiola já está no tamanho máximo.");
                    if (estado.reeloCoins < it.preco) return (false, $"Faltam {it.preco - estado.reeloCoins} Reelo Coins.");
                    estado.reeloCoins -= it.preco; PipaVerse.Audio.SonsCidade.Moedas();
                    pr.rabiola = maior;
                    return (true, $"Rabiola aumentada: agora está {Equip.NomeTamanhoRabiola(maior)}.");
                }, "equip_aumentar_rabiola", () => ComId(new JObject { ["uid"] = it.uid }), "Rabiola aumentada."));   // 11/12/2026 (CQ do item 3): no online fica salvo no servidor
                return;
            }
            if (it.oferta == "rabiola_maxima")
            {
                estadoSel.text = ""; estadoSel.color = Pv.Mudo;   // 12/12/2026 (CQ do item 3): sem preço; botão desativado "Tamanho máximo"
                Botao1("Tamanho máximo", Pv.Papel, false, null);
                return;
            }
            if (it.oferta == "bau")
            {
                var o = ofertasBau[it.nivel];
                estadoSel.text = $"{o.precoRubis} Reelo Rubi"; estadoSel.color = estado.reeloRubis >= o.precoRubis ? Pv.Laranja : Pv.Vermelho;
                Botao1($"Comprar por {o.precoRubis} Rubis", Pv.Azul, estado.reeloRubis >= o.precoRubis, () => Fazer(() =>
                {
                    if (estado.reeloRubis < o.precoRubis) return (false, "Rubis insuficientes.");
                    estado.reeloRubis -= o.precoRubis; PipaVerse.Audio.SonsCidade.Moedas();
                    Equip.AbrirBau(Eq, o);
                    ofertasBau = null;   // comprou: a loja monta outras três
                    return (true, $"Baú aberto: {it.descricao.Split('.')[0].Replace("Vem: ", "")} — tudo na sua bag.");
                }, "bau_comprar", () => ComId(new JObject { ["categoria"] = "comum", ["oferta"] = it.nivel }), $"Baú aberto: {it.descricao.Split('.')[0].Replace("Vem: ", "")} — tudo na sua bag."));
                // 01/12/2026 (Modo Online): as três ofertas são do servidor (guardadas até comprar ou virar o dia): não há "outras ofertas"
                if (!ModoJogo.Online) Botao2("Outras ofertas", Pv.Papel, true, () => Fazer(() => { ofertasBau = null; return (true, "A loja montou três baús novos (gerar é grátis)."); }));
                return;
            }
            if (it.oferta == "vender")
            {
                var ev = Equip.De(Eq, it.uid);
                bool pode = Equip.PodeVender(Eq, ev, out int valor, out string porque);
                estadoSel.text = pode ? $"+{valor} Reelo Coins" : porque; estadoSel.color = pode ? Pv.VerdeTexto : Pv.Mudo;
                Botao1(pode ? $"Vender por {valor} RC" : "Não dá para vender", pode ? Pv.Laranja : Pv.Papel, pode, () => Fazer(() =>
                {
                    if (!Equip.Vender(Eq, ev, out int v, out string m)) return (false, m);
                    estado.reeloCoins += v; PipaVerse.Audio.SonsCidade.Moedas();
                    return (true, $"Vendido por {v} Reelo Coins.");
                }, "equip_vender", () => ComId(new JObject { ["uid"] = it.uid }), $"Vendido por {valor} Reelo Coins."));
                return;
            }
            if (it.oferta == "comprar")
            {
                int n = it.nivel; string t = it.eqTipo;
                estadoSel.text = $"{it.preco} Reelo Coins ou {it.precoRubis} Rubis"; estadoSel.color = Pv.Laranja;
                string oqueEq = t == "carretel" ? CarreteisQuebrada.Nome(n) : Equip.NomeTipo(t);
                string ondeVai = t == "rabiola" ? "foi para a sua pipa (se combinar com ela) ou para a bag" : "está na sua bag";   // 11/12/2026 (item 3)
                Botao1($"{it.preco} RC", Pv.Laranja, estado.reeloCoins >= it.preco, () => Fazer(() => Comprar(t, n, false, it.preco),
                    "loja_comprar_equip", () => ComId(new JObject { ["tipo"] = t, ["nivel"] = n, ["moeda"] = "coins" }), $"{oqueEq} nível {n} comprado — {ondeVai}."));
                Botao2($"{it.precoRubis} Rubis", Pv.Azul, estado.reeloRubis >= it.precoRubis, () => Fazer(() => Comprar(t, n, true, it.precoRubis),
                    "loja_comprar_equip", () => ComId(new JObject { ["tipo"] = t, ["nivel"] = n, ["moeda"] = "rubis" }), $"{oqueEq} nível {n} comprado — {ondeVai}. Protegido contra captura."));
                return;
            }

            // ---------------- itens do jogador (bag / baú)
            var e = Equip.De(Eq, it.uid);
            if (e == null) { acao.gameObject.SetActive(false); return; }
            bool equipado = Equip.Equipado(Eq, e);
            bool noBau = e.local == "bau";
            estadoSel.text = equipado ? "Equipado" : noBau ? "No baú do quarto" : "Na sua bag";
            estadoSel.color = equipado ? Pv.VerdeTexto : Pv.Tinta;
            if (modoLoja == "bau" && !equipado)
            {
                Botao1(noBau ? "Para a bag" : "Para o baú", Pv.Verde, true, () => Fazer(() =>
                    Equip.Mover(Eq, e, noBau ? "bag" : "bau", out var m) ? (true, noBau ? $"{it.nome} foi para a bag." : $"{it.nome} guardado no baú.") : (false, m),
                    "equip_mover", () => new JObject { ["uid"] = e.uid, ["destino"] = noBau ? "bag" : "bau" }, noBau ? $"{it.nome} foi para a bag." : $"{it.nome} guardado no baú."));
                if (e.tipo == "pipa" && Equip.Desmontavel(e))
                    Botao2("Desmontar", Pv.Papel, true, () => Fazer(() => Equip.Desmontar(Eq, e, out var m) ? (true, "Pipa desmontada: as cinco peças ficaram separadas.") : (false, m),
                        "equip_desmontar", () => new JObject { ["uid"] = e.uid }, "Pipa desmontada: as cinco peças ficaram separadas."));
                return;
            }
            switch (e.tipo)
            {
                case "pipa":
                    // 03/11/2026 (item 16): pipa resgatada do poste volta rasgada: o botão principal é Restaurar (Reelo Coins, na hora)
                    if (e.rasgada)
                    {
                        int custo = Equip.PrecoRestaurar(Eq, e);
                        estadoSel.text = $"Rasgada · restaurar: {custo} Reelo Coins"; estadoSel.color = estado.reeloCoins >= custo ? Pv.Laranja : Pv.Vermelho;
                        Botao1($"Restaurar por {custo} RC", Pv.Laranja, estado.reeloCoins >= custo, () => Fazer(() =>
                        {
                            if (estado.reeloCoins < custo) return (false, $"Faltam {custo - estado.reeloCoins} Reelo Coins.");
                            if (!Equip.Restaurar(Eq, e, out var m)) return (false, m);
                            estado.reeloCoins -= custo; PipaVerse.Audio.SonsCidade.Moedas();
                            return (true, $"{e.nome} restaurada: pronta para soltar de novo.");
                        }, "equip_restaurar", () => ComId(new JObject { ["uid"] = e.uid }), $"{e.nome} restaurada: pronta para soltar de novo."));
                        if (!equipado) Botao2("Equipar", Pv.Papel, true, () => Fazer(() =>
                        {
                            if (Travado()) return (false, mensagem.text);
                            return Equip.EquiparPipa(Eq, e, out var m) ? (true, $"{e.nome} equipada (restaure para soltar).") : (false, m);
                        }, emBatalha?.Invoke() == true ? null : "equip_equipar_pipa", () => new JObject { ["uid"] = e.uid }, $"{e.nome} equipada (restaure para soltar)."));
                        break;
                    }
                    if (equipado) Botao1("Equipada", Pv.Papel, false, null);
                    else Botao1("Equipar", Pv.Verde, true, () => Fazer(() =>
                    {
                        if (Travado()) return (false, mensagem.text);
                        return Equip.EquiparPipa(Eq, e, out var m) ? (true, $"{e.nome} equipada.") : (false, m);
                    }, emBatalha?.Invoke() == true ? null : "equip_equipar_pipa", () => new JObject { ["uid"] = e.uid }, $"{e.nome} equipada."));
                    if (!equipado && Equip.Desmontavel(e))
                        Botao2("Desmontar", Pv.Papel, true, () => Fazer(() => Equip.Desmontar(Eq, e, out var m) ? (true, "Pipa desmontada: as cinco peças ficaram separadas na bag.") : (false, m),
                            "equip_desmontar", () => new JObject { ["uid"] = e.uid }, "Pipa desmontada: as cinco peças ficaram separadas na bag."));
                    break;
                case "carretel":
                    if (equipado) Botao1("Equipado", Pv.Papel, false, null);
                    else Botao1("Equipar", Pv.Verde, true, () => Fazer(() =>
                    {
                        if (Travado()) return (false, mensagem.text);
                        return Equip.EquiparCarretel(Eq, e, out var m) ? (true, "Carretel equipado.") : (false, m);
                    }, emBatalha?.Invoke() == true ? null : "equip_equipar_carretel", () => new JObject { ["uid"] = e.uid }, "Carretel equipado."));
                    break;
                case "linha":
                    var car = Equip.CarretelEquipado(Eq);
                    Botao1("Instalar no carretel", Pv.Verde, car != null, () => Fazer(() =>
                    {
                        if (Travado()) return (false, mensagem.text);
                        var naCar = Equip.LinhaNoCarretel(Eq, car);   // 11/12/2026 (item 17b): com linha no carretel, os metros somam
                        return Equip.InstalarLinha(Eq, e, car, out var m) ? (true, naCar != null ? $"Linha somada no carretel: {naCar.metros:0} m." : "Linha instalada no carretel.") : (false, m);
                    }, emBatalha?.Invoke() == true ? null : "equip_instalar_linha", () => new JObject { ["linha"] = e.uid, ["carretel"] = car?.uid ?? "" }, "Linha instalada no carretel."));
                    break;
                default:
                    Botao1("Montar pipa", Pv.Verde, true, () => Fazer(() => MontarCom(e), "equip_montar", () => new JObject { ["base"] = e.uid }, "Pipa montada!"));
                    break;
            }
        }

        (bool, string) Comprar(string tipo, int nivel, bool rubis, int preco)
        {
            if (rubis ? estado.reeloRubis < preco : estado.reeloCoins < preco)
                return (false, rubis ? "Rubis insuficientes." : $"Faltam {preco - estado.reeloCoins} Reelo Coins.");
            if (rubis) estado.reeloRubis -= preco; else estado.reeloCoins -= preco;
            PipaVerse.Audio.SonsCidade.Moedas();
            // 02/12/2026 (item 4): o que não cabe na bag vai para o baú do quarto (o baú não tem limite) — antes a compra era recusada
            string local = Equip.LocalParaNovo(Eq, tipo);
            var novo = Equip.CriarItem(Eq, tipo, nivel, rubis ? "loja_rubis" : "loja_coins", local);
            string oque = tipo == "carretel" ? CarreteisQuebrada.Nome(nivel) : Equip.NomeTipo(tipo);   // 18/11 (T5)
            // 11/12/2026 (item 3): a rabiola comprada já vai para a pipa equipada (a mesma pipa: skin e tamanho ficam)
            if (tipo == "rabiola")
                return (true, Equip.PorRabiolaNaPipa(Eq, novo, out var mr)
                    ? $"Rabiola nível {nivel} comprada e posta na sua pipa." + (rubis ? " Protegida contra captura." : "")
                    : $"Rabiola nível {nivel} comprada. {mr}");
            return (true, $"{oque} nível {nivel} comprado — " + (local == "bag" ? "está na sua bag." : Equip.MsgMochilaCheia) + (rubis ? " Protegido contra captura." : ""));
        }

        /// <summary>Monta uma pipa com esta peça e uma de cada outro tipo, no nível mais próximo dela.</summary>
        (bool, string) MontarCom(ItemEq base_)
        {
            var pecas = new List<ItemEq> { base_ };
            foreach (var t in Equip.Componentes)
            {
                if (t == base_.tipo) continue;
                ItemEq melhor = null;
                foreach (var c in Equip.Soltos(Eq, base_.local))
                    if (c.tipo == t && (melhor == null || Mathf.Abs(c.nivel - base_.nivel) < Mathf.Abs(melhor.nivel - base_.nivel))) melhor = c;
                if (melhor == null) return (false, $"Falta {Equip.NomeTipo(t).ToLower()} para montar a pipa.");
                pecas.Add(melhor);
            }
            return Equip.Montar(Eq, pecas, out var p, out var m) ? (true, $"{p.nome} montada!") : (false, m);
        }

        bool Equipado(Catalogo.Item it)
        {
            if (it.oferta == CoresCarretel.Oferta) return CoresCarretel.Equipada(Eq) == it.corCarretel;   // 29/11/2026 (item 13)
            if (!string.IsNullOrEmpty(it.uid) && string.IsNullOrEmpty(it.oferta)) return Equip.Equipado(Eq, Equip.De(Eq, it.uid));
            var er = EquipadoRodas(it); if (er.HasValue) return er.Value;   // bicicletaria e loja de skate
            if (it.tipo == "skin") { var p = Equip.PipaEquipada(Eq); return p != null && p.skin == it.id; }
            switch (it.tipo)
            {
                case "pipa": return estado.pipaModelo == it.id;
                case "linha": return estado.linha == it.id;
                case "rabiola": return estado.rabiola == it.id;
                case "bone": return estado.bone == it.id;
                case "bag": return estado.bag == it.id;
                case "roupa": return estado.roupaCima == it.id || estado.roupaBaixo == it.id;
                case "peca": return pecaVestida != null && pecaVestida(it.id);
                case "visual": return "visual_" + estado.modelo == it.id;
            }
            return false;
        }

        /// <summary>Veste ou tira a roupa Genies; vestido ocupa cima e baixo.</summary>
        void VestirRoupa(string id)
        {
            if (estado.roupaCima == id) { estado.roupaCima = ""; return; }
            if (estado.roupaBaixo == id) { estado.roupaBaixo = ""; return; }
            string parte = Catalogo.De(id)?.parte ?? "cima";
            if (parte == "baixo")
            {
                estado.roupaBaixo = id;
                if (EhVestido(estado.roupaCima)) estado.roupaCima = "";
            }
            else
            {
                estado.roupaCima = id;
                if (parte == "inteira") estado.roupaBaixo = "";
            }
        }

        static bool EhVestido(string id) => Catalogo.De(id)?.parte == "inteira";

        /// <summary>
        /// 01/12/2026 (Modo Online): itens do catálogo (bonés, mochilas, roupas, peças do avatar). Comprar/pegar é loja_comprar (o
        /// servidor cobra e já veste o que vai no visual); vestir/tirar é a rota equipar. Peças do avatar (ficha) e o visual da barbearia
        /// sem Genies são vestidos só no jogo, como hoje (a compra da peça é do servidor).
        /// </summary>
        void ClicarOnline(Catalogo.Item it)
        {
            string campo = LojaServidor.CampoVisual(it.tipo, it.parte);
            if (!estado.Tem(it.id))
            {
                if (modoLoja == null) return;
                if (it.tipo == "visual") { mensagem.text = "Este visual não está no Modo Online."; return; }
                bool vesteNoServidor = campo != "" && it.tipo != "roupa";
                Servidor("loja_comprar", ComId(new JObject { ["item"] = it.id, ["moeda"] = "coins", ["equipar"] = vesteNoServidor }),
                    it.preco == 0 ? $"{it.nome} é seu! Já está equipado." : $"{it.nome} comprado! Já está equipado.", null, r =>
                    {
                        if (it.tipo == "peca") vestirPeca?.Invoke(it.id);
                        else if (it.tipo == "roupa") { VestirRoupa(it.id); EquiparRoupasOnline(); }
                    });
                return;
            }
            switch (it.tipo)
            {
                case "peca": vestirPeca?.Invoke(it.id); estado.Salvar(); aoMudarEquipamento?.Invoke(); Redesenhar(); return;
                case "visual": estado.modelo = int.Parse(it.id.Substring(7)); estado.Salvar(); aoMudarEquipamento?.Invoke(); Redesenhar(); return;
                case "roupa": VestirRoupa(it.id); EquiparRoupasOnline(); return;
            }
            if (campo == "") return;
            string atual = campo == "rabiola" ? estado.rabiola : campo == "bone" ? estado.bone : null;
            string valor = (campo == "rabiola" || campo == "bone") && atual == it.id ? "" : it.id;
            Servidor("equipar", new JObject { [campo] = valor }, valor == "" ? $"{it.nome} guardado na bag." : $"{it.nome} equipado.");
        }

        /// <summary>Manda a roupa de cima e a de baixo (já trocadas no estado) para o visual do servidor.</summary>
        void EquiparRoupasOnline()
        {
            var cima = estado.roupaCima ?? ""; var baixo = estado.roupaBaixo ?? "";
            estado.Salvar(); aoMudarEquipamento?.Invoke(); if (Aberto) Redesenhar();
            // o visual do servidor só aceita roupa que a conta tem (pegar é de graça); a da criação do personagem pode não estar lá
            var pedido = new JObject();
            if (cima == "" || estado.Tem(cima)) pedido["roupaCima"] = cima;
            if (baixo == "" || estado.Tem(baixo)) pedido["roupaBaixo"] = baixo;
            if (pedido.Count == 0) return;
            if (LojaServidor.Ocupado) return;
            Servidor("equipar", pedido, "Roupa trocada.", null, r => { estado.roupaCima = cima; estado.roupaBaixo = baixo; });
        }

        void Clicar(Catalogo.Item it)
        {
            if (ModoJogo.Online) { ClicarOnline(it); return; }   // 01/12/2026: compra e equipamento pelo servidor
            if (!estado.Tem(it.id))
            {
                if (modoLoja == null) return;
                if (estado.reeloCoins < it.preco) { mensagem.text = $"Faltam {it.preco - estado.reeloCoins} Reelo Coins para {it.nome}."; return; }
                estado.reeloCoins -= it.preco;
                PipaVerse.Audio.SonsCidade.Moedas();
                estado.Adicionar(it.id);
                mensagem.text = $"{it.nome} comprado! Já está equipado.";
            }
            switch (it.tipo)
            {
                case "pipa": estado.pipaModelo = it.id; break;
                case "linha": estado.linha = it.id; break;
                case "rabiola": estado.rabiola = estado.rabiola == it.id ? "" : it.id; break;
                case "bone": estado.bone = estado.bone == it.id ? "" : it.id; break;
                case "bag": estado.bag = it.id; break;
                case "roupa": VestirRoupa(it.id); break;
                case "peca": vestirPeca?.Invoke(it.id); break;
                case "visual": estado.modelo = int.Parse(it.id.Substring(7)); break;
            }
            estado.Salvar();
            aoMudarEquipamento?.Invoke();
            Redesenhar();
        }
    }
}
