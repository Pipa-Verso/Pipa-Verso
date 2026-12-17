using System.Collections.Generic;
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
    public class Inventario : MonoBehaviour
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
        Text titulo, saldo, mensagem, nomeSel, descSel, estadoSel;
        RawImage previa;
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
        public System.Action aoFechar;
        readonly List<GameObject> linhas = new List<GameObject>();
        readonly Dictionary<string, Image> fundosCartao = new Dictionary<string, Image>();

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
            saldo = Pv.Texto(painel, "saldo", "", 15, Pv.Tinta, TextAnchor.MiddleRight);
            UIUtil.Ancorar(saldo.rectTransform, new Vector2(1, 1), new Vector2(-150, -16), new Vector2(330, 30));
            var fechar = Pv.Botao(painel, "fechar", "Fechar (I)", Pv.Papel, Fechar, 120, 38, 16);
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
            var pgo = new GameObject("previa", typeof(RectTransform), typeof(RawImage));
            pgo.transform.SetParent(direita, false);
            previa = pgo.GetComponent<RawImage>();
            previa.texture = vitrine.Grande;
            previa.raycastTarget = false;
            UIUtil.Ancorar(previa.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -10), new Vector2(300, 262));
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

            mensagem = Pv.Texto(painel, "msg", "", 13, Pv.Mudo);
            UIUtil.Ancorar(mensagem.rectTransform, new Vector2(0, 0), new Vector2(22, 12), new Vector2(880, 24));
            raiz.gameObject.SetActive(false);
        }

        public void Abrir(string loja = null)
        {
            modoLoja = loja;
            titulo.text = loja == null ? "Bag · inventário" : loja == "bau" ? "Baú da casa + bag" : loja == "pipas" ? "Reelo Pipas · loja de pipas" : loja == "roupas" ? "Reelo Wear · roupas e bags" : loja == "bicicletaria" ? "Bicicletaria · manobras e visual" : "Barbearia da Quebrada";
            mensagem.text = loja == null ? "Escolha um item para ver e equipar. Itens recolhidos pela cidade aparecem aqui."
                : loja == "bau" ? "Passe itens entre a bag e o baú da casa."
                : loja == "pipas" ? "Peças, linhas e carretéis níveis 1–4 (comércio da Vila). Compra com Reelo Coins ou Reelo Rubi."
                : loja == "bicicletaria" ? Vagas()
                : "Escolha um item para ver de perto. Compras com Reelo Coins.";
            AplicarLayout(loja != null && loja != "bau" && modoCena);
            raiz.gameObject.SetActive(true);
            selecionado = null;
            Redesenhar();
            rolar.verticalNormalizedPosition = 1f; // abre no topo da lista
        }

        public void Fechar()
        {
            raiz.gameObject.SetActive(false);
            vitrine.Ativa(false);
            aoFechar?.Invoke();
        }

        public void Alternar()
        {
            if (Aberto) Fechar(); else Abrir();
        }

        List<Catalogo.Item> Itens()
        {
            var itens = new List<Catalogo.Item>();
            // 16/10/2026: equipamento de pipa por instância (nível, metros, origem) — Bíblia Mestra P1/P2
            if (modoLoja == null || modoLoja == "bau")
            {
                foreach (var e in OrdenarEq(Equip.Soltos(Eq, "bag"))) itens.Add(CartaoEq(e));
                if (modoLoja == "bau") foreach (var e in OrdenarEq(Equip.Soltos(Eq, "bau"))) itens.Add(CartaoEq(e));
            }
            if (modoLoja == "pipas") itens.AddRange(OfertasPipas());
            if (modoLoja == "bicicletaria") { itens.AddRange(OfertasBike()); return itens; }
            foreach (var it in Catalogo.Itens)
            {
                bool tem = estado.Tem(it.id);
                if (modoLoja == null) { if (tem && it.tipo != "pipa" && it.tipo != "linha" && it.tipo != "rabiola" && it.tipo != "skin") itens.Add(it); }
                else if (modoLoja == "roupas" && (it.tipo == "bone" || it.tipo == "bag" || it.tipo == "roupa")) itens.Add(it);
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
            string nome = e.tipo == "linha" ? $"Linha nível {e.nivel} · {e.metros:0} m" : e.tipo == "carretel" ? $"Carretel nível {e.nivel}" : e.nome;
            return new Catalogo.Item { id = $"eq_{e.uid}_{e.skin}", uid = e.uid, eqTipo = e.tipo, tipo = visual, nome = nome, nivel = e.nivel, cor = cor, descricao = DescricaoEq(e) };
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
                    break;
                case "carretel":
                    var l = Equip.LinhaNoCarretel(Eq, e);
                    sb.Append($"Capacidade {Equip.Capacidade(e.nivel)} m. ");
                    sb.Append(l != null ? $"Linha nível {l.nivel} com {l.metros:0} de {Equip.Capacidade(l.nivel)} m." : "Sem linha instalada.");
                    if (l != null && l.metros <= Equip.MetrosMinimos) sb.Append(" Linha curta demais para soltar pipa (30 m ou menos).");
                    break;
                case "linha":
                    sb.Append($"Linha solta: {e.metros:0} de {Equip.Capacidade(e.nivel)} m. Instale num carretel de nível {e.nivel} ou maior.");
                    break;
                default:
                    sb.Append($"{Equip.NomeTipo(e.tipo)} solta, nível {e.nivel}. Com as 5 peças dá para montar uma pipa.");
                    if (e.protegido) sb.Append(" Protegida.");
                    break;
            }
            return sb.ToString();
        }

        /// <summary>Reelo Pipas da Vila do Alto (Bíblia P3: comércio de entrada, níveis 1–4) + skins + serviços.</summary>
        List<Catalogo.Item> OfertasPipas()
        {
            var l = new List<Catalogo.Item>();
            foreach (var p in Eq.itens)
                if (p.tipo == "pipa" && p.local == "loja")
                    l.Add(new Catalogo.Item { id = "rec_" + p.uid, uid = p.uid, oferta = "recuperar", tipo = "pipa", cor = CorSkin(p.skin), nome = "Recuperar: " + p.nome,
                        preco = Equip.PrecoRecuperacao(Eq.maiorNivel), descricao = "Sua pipa está aqui na loja, com as peças e o desgaste de antes." });
            var linhaEq = Equip.LinhaNoCarretel(Eq, Equip.CarretelEquipado(Eq));
            if (linhaEq != null && linhaEq.metros < Equip.Capacidade(linhaEq.nivel))
                l.Add(new Catalogo.Item { id = "completar", uid = linhaEq.uid, oferta = "completar", tipo = "linha", nivel = linhaEq.nivel, nome = $"Completar linha ({linhaEq.metros:0}/{Equip.Capacidade(linhaEq.nivel)} m)",
                    preco = Equip.PrecoCompletarCoins(linhaEq.nivel), precoRubis = linhaEq.nivel >= 10 ? Equip.PrecoCompletarRubisNivel10 : 0,
                    descricao = "Volta a linha equipada aos metros originais. Preço fixo, não por metro." });
            // 16/10/2026: baús de equipamentos (comum, níveis 1–4, como o comércio da Vila) e venda do que está na bag
            if (ofertasBau == null) ofertasBau = Equip.GerarOfertas("comum", sorteio);
            for (int k = 0; k < ofertasBau.Count; k++)
            {
                var o = ofertasBau[k];
                var conteudo = new System.Text.StringBuilder();
                for (int i = 0; i < o.tipos.Count; i++) conteudo.Append(i > 0 ? ", " : "").Append(Equip.NomeTipo(o.tipos[i])).Append(' ').Append(o.niveis[i]);
                l.Add(new Catalogo.Item { id = $"bau_{k}_{conteudo}", oferta = "bau", nivel = k, tipo = "componente", cor = new Color(0.78f, 0.55f, 0.3f),
                    nome = $"Baú comum {k + 1}", precoRubis = o.precoRubis,
                    descricao = $"Vem: {conteudo}. Preço: soma em Rubis −15%." });
            }
            foreach (var e in Equip.Soltos(Eq, "bag"))
                if (e.tipo != "pipa" && !Equip.Equipado(Eq, e))
                {
                    bool pode = Equip.PodeVender(Eq, e, out int valor, out _);
                    var c = CartaoEq(e);
                    l.Add(new Catalogo.Item { id = "vender_" + c.id, uid = e.uid, oferta = "vender", tipo = c.tipo, cor = c.cor, nivel = e.nivel,
                        nome = "Vender: " + c.nome, preco = valor, descricao = pode ? $"A loja recompra por 35% do valor de referência: {valor} Reelo Coins." : c.descricao });
                }
            for (int n = 1; n <= 4; n++)
                foreach (var t in new[] { "linha", "carretel", "armacao", "vela", "cabresto", "rabiola", "reforcos" })
                {
                    string visual = t == "carretel" || t == "linha" ? "linha" : t == "rabiola" ? "rabiola" : "componente";
                    string desc = t == "linha" ? $"Linha nova de {Equip.Capacidade(n)} m; instalar é grátis."
                        : t == "carretel" ? $"Carretel de {Equip.Capacidade(n)} m (vem sem linha)."
                        : "Peça da pipa; no conjunto, até 1 nível de diferença.";
                    l.Add(new Catalogo.Item { id = $"of_{t}_{n}", oferta = "comprar", eqTipo = t, tipo = visual, nivel = n, cor = CorPeca.TryGetValue(t, out var c) ? c : Color.white,
                        nome = $"{Equip.NomeTipo(t)} nível {n}", preco = Equip.PrecoCoins(n), precoRubis = Equip.PrecoRubis(n),
                        descricao = desc + " Com Rubis fica protegido." });
                }
            foreach (var s in Catalogo.Itens)
                if (s.tipo == "skin" && s.preco > 0) l.Add(s);
            return l;
        }

        // ------------------------------------------------------------ bicicletaria (16/10/2026, Bíblia P1)
        string Vagas()
        {
            var sb = new System.Text.StringBuilder("Vagas: ");
            for (int i = 0; i < Bike.VAGAS; i++) sb.Append(i > 0 ? "  ·  " : "").Append(i + 1).Append(' ').Append(string.IsNullOrEmpty(Bk.equipadas[i]) ? "vazia" : Bike.De(Bk.equipadas[i]).nome);
            return sb.ToString() + "   (trocar é grátis)";
        }

        List<Catalogo.Item> OfertasBike()
        {
            var l = new List<Catalogo.Item>();
            if (bikeLargada != null && bikeLargada())
                l.Add(new Catalogo.Item { id = "bk_retirar", oferta = "retirar", tipo = "bike", eqTipo = $"{Bk.corQuadro}|{Bk.corPneu}", nome = "Retirar minha bike",
                    descricao = "Sua bike ficou largada pela cidade. A bicicletaria traz ela para cá de graça, com as mesmas cores." });
            foreach (var m in Bike.Catalogo)
            {
                int p = Bike.Preco(Bk, m, out bool r);
                l.Add(new Catalogo.Item { id = $"bk_m_{m.id}_{Bk.corQuadro}_{Bk.corPneu}", oferta = "manobra", tipo = "bike", eqTipo = $"{Bk.corQuadro}|{Bk.corPneu}", nome = m.nome,
                    nivel = System.Array.IndexOf(new[] { "gratuita", "basica", "avancada", "lendaria" }, m.categoria), preco = r ? 0 : p, precoRubis = r ? p : 0,
                    uid = m.id, descricao = $"{m.apelido} · {m.terreno} · {Bike.NomeCategoria(m.categoria)}. {m.descricao}" });
            }
            foreach (var c in Bike.CoresQuadro)
                l.Add(new Catalogo.Item { id = $"bk_q_{c.id}_{Bk.corPneu}", oferta = "cor_quadro", tipo = "bike", eqTipo = $"{c.id}|{Bk.corPneu}", uid = c.id, cor = c.cor,
                    nome = "Quadro " + c.nome, preco = Bike.PRECO_COR_QUADRO, descricao = "Pinta o quadro. A prévia é grátis; cada troca confirmada custa 50 Reelo Coins, mesmo voltando a uma cor de antes." });
            foreach (var c in Bike.CoresPneu)
                l.Add(new Catalogo.Item { id = $"bk_p_{c.id}_{Bk.corQuadro}", oferta = "cor_pneu", tipo = "bike", eqTipo = $"{Bk.corQuadro}|{c.id}", uid = c.id, cor = c.cor,
                    nome = "Pneus " + c.nome, preco = Bike.PRECO_COR_PNEU, descricao = "Troca a cor dos dois pneus. A prévia é grátis; cada troca confirmada custa 50 Reelo Coins." });
            return l;
        }

        /// <summary>Resposta da última ação (a bicicletaria mostra junto das vagas; some ao escolher outro cartão).</summary>
        string ultimaMsg;

        void DetalheBike(Catalogo.Item it)
        {
            mensagem.text = (string.IsNullOrEmpty(ultimaMsg) ? "" : ultimaMsg + "   ·   ") + Vagas();
            if (it.oferta == "retirar")
            {
                estadoSel.text = "Grátis"; estadoSel.color = Pv.VerdeTexto;
                Botao1("Retirar de graça", Pv.Verde, true, () => Fazer(() => retirarBike != null ? retirarBike() : (false, "Indisponível.")));
                return;
            }
            if (it.oferta == "cor_quadro" || it.oferta == "cor_pneu")
            {
                string tipo = it.oferta == "cor_quadro" ? "quadro" : "pneu";
                bool atual = Equipado(it);
                estadoSel.text = atual ? "É a cor da sua bike" : $"{it.preco} Reelo Coins"; estadoSel.color = atual ? Pv.VerdeTexto : estado.reeloCoins >= it.preco ? Pv.Laranja : Pv.Vermelho;
                Botao1(atual ? "Já está assim" : $"Confirmar por {it.preco} RC", atual ? Pv.Papel : Pv.Laranja, !atual && estado.reeloCoins >= it.preco, () => Fazer(() =>
                {
                    int c = estado.reeloCoins;
                    if (!Bike.Servico(Bk, tipo, it.uid, ref c, out var m)) return (false, m);
                    estado.reeloCoins = c; PipaVerse.Audio.SonsCidade.Moedas();
                    return (true, m);
                }));
                return;
            }
            var mb = Bike.De(it.uid);
            bool tem = Bike.Tem(Bk, mb.id);
            string anim = Bike.Executaveis.Contains(mb.id) ? (mb.id == "wheelie" ? " Na bike: segure C ou Ctrl." : "") : " Animação em produção: por enquanto fica na coleção.";
            descSel.text = it.descricao + anim;
            if (!tem)
            {
                int p = Bike.Preco(Bk, mb, out bool r);
                bool pode = Bike.PodeComprar(Bk, mb, estado.reeloCoins, estado.reeloRubis, out var porque);
                estadoSel.text = pode ? (r ? $"{p} Reelo Rubi" : $"{p} Reelo Coins") : porque; estadoSel.color = pode ? Pv.Laranja : Pv.Vermelho;
                Botao1(r ? $"Comprar por {p} Rubis" : $"Comprar por {p} RC", r ? Pv.Azul : Pv.Laranja, pode, () => Fazer(() =>
                {
                    int c = estado.reeloCoins, rb = estado.reeloRubis;
                    if (!Bike.Comprar(Bk, mb, ref c, ref rb, out var m)) return (false, m);
                    estado.reeloCoins = c; estado.reeloRubis = rb; PipaVerse.Audio.SonsCidade.Moedas();
                    return (true, m);
                }));
                return;
            }
            int vaga = Bk.equipadas.IndexOf(mb.id);
            if (vaga >= 0)
            {
                estadoSel.text = $"Equipada na vaga {vaga + 1}"; estadoSel.color = Pv.VerdeTexto;
                Botao1("Tirar da vaga", Pv.Papel, true, () => Fazer(() => Bike.Desequipar(Bk, mb.id, out var m) ? (true, m) : (false, m)));
                return;
            }
            estadoSel.text = "Na sua coleção"; estadoSel.color = Pv.Tinta;
            int livre = Bk.equipadas.IndexOf("");
            if (livre >= 0) { Botao1($"Equipar (vaga {livre + 1})", Pv.Verde, true, () => Fazer(() => Bike.Equipar(Bk, mb.id, livre, out var m) ? (true, m) : (false, m))); return; }
            var sai = Bike.De(Bk.equipadas[vagaTroca]);
            Botao1($"Trocar por {sai?.nome}", Pv.Verde, true, () => Fazer(() => Bike.Equipar(Bk, mb.id, vagaTroca, out var m) ? (true, m) : (false, m)));
            Botao2($"Vaga {vagaTroca + 1} ▸", Pv.Papel, true, () => { vagaTroca = (vagaTroca + 1) % Bike.VAGAS; AtualizarDetalhe(); });
        }

        List<Equip.OfertaBau> ofertasBau;
        readonly System.Random sorteio = new System.Random();

        void Redesenhar()
        {
            foreach (var l in linhas) Destroy(l);
            linhas.Clear();
            fundosCartao.Clear();
            saldo.text = $"<color=#ed7e2e>●</color> {estado.reeloCoins} Reelo Coins    <color=#5a93ea>◆</color> {estado.reeloRubis} Reelo Rubi";
            if (modoLoja == "bau") saldo.text += $"    Baú {Equip.EspacosBau(Eq)}/{Equip.CapacidadeBau(Eq.nivelBau)}";
            var itens = Itens();
            // a lista é refeita a cada compra: continua no mesmo cartão (pelo id) em vez de pular para o primeiro
            if (selecionado != null && !itens.Contains(selecionado)) { var id0 = selecionado.id; selecionado = itens.Find(x => x.id == id0); }
            if (selecionado == null || !itens.Contains(selecionado)) selecionado = itens.Count > 0 ? itens[0] : null;

            // na cena da loja o painel é mais estreito e baixo: cartões menores para caber sem rolar
            float W = 180f, H = modoCena && modoLoja != null ? 78f : 104f, G = modoCena && modoLoja != null ? 8f : 10f;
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
                float lado = H - 18f;
                UIUtil.Ancorar(moldura, new Vector2(0, 0.5f), new Vector2(8, 0), new Vector2(lado, lado));
                var igo = new GameObject("icone", typeof(RectTransform), typeof(RawImage));
                igo.transform.SetParent(moldura, false);
                var icone = igo.GetComponent<RawImage>();
                icone.raycastTarget = false;
                UIUtil.Esticar(icone.rectTransform);
                var tex = vitrine.Icone(it, t => { if (icone != null) { icone.texture = t; icone.color = Color.white; } });
                icone.texture = tex;
                icone.color = tex != null ? Color.white : new Color(1, 1, 1, 0);
                // nome e preço/estado
                var n = Pv.Texto(rt, "n", it.nome, 15, Pv.Tinta, TextAnchor.UpperLeft, true);
                n.resizeTextForBestFit = true; n.resizeTextMinSize = 11; n.resizeTextMaxSize = 15;   // nome longo encolhe em vez de quebrar a palavra
                UIUtil.Ancorar(n.rectTransform, new Vector2(0, 1), new Vector2(lado + 16, -8), new Vector2(W - lado - 22, Mathf.Min(H - 30, 40f)));
                bool equipado = Equipado(it);
                bool seu = Possui(it);
                string tag = Etiqueta(it, equipado, seu);
                var t2 = Pv.Texto(rt, "tag", tag, 12, equipado ? Pv.VerdeTexto : seu ? Pv.Mudo : Pv.Laranja, TextAnchor.LowerLeft);
                UIUtil.Ancorar(t2.rectTransform, new Vector2(0, 0), new Vector2(lado + 16, 8), new Vector2(W - lado - 22, 20));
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
            raiz.GetComponent<Image>().color = cena ? new Color(0, 0, 0, 0) : VeuEscuro;
            colunas = cena ? 2 : 3;
            float larg = cena ? 610f : 940f, dl = cena ? 200f : 320f, ll = cena ? 370f : 560f;
            var ancora = cena ? new Vector2(1f, 0.5f) : new Vector2(0.5f, 0.5f);
            UIUtil.Ancorar(painel, ancora, cena ? new Vector2(-20f, 0f) : Vector2.zero, new Vector2(larg, 560f));
            faixa.sizeDelta = new Vector2(larg, 3f);
            // título e saldo: na cena o saldo desce para baixo do título (não cabe ao lado)
            UIUtil.Ancorar(titulo.rectTransform, new Vector2(0, 1), new Vector2(24, -12), new Vector2(cena ? 440 : 460, 38));
            titulo.resizeTextForBestFit = true; titulo.resizeTextMinSize = 16; titulo.resizeTextMaxSize = 28;
            if (cena)
            {
                UIUtil.Ancorar(saldo.rectTransform, new Vector2(0, 1), new Vector2(24, -48), new Vector2(360, 20));
                saldo.alignment = TextAnchor.MiddleLeft;
            }
            else
            {
                UIUtil.Ancorar(saldo.rectTransform, new Vector2(1, 1), new Vector2(-150, -16), new Vector2(330, 30));
                saldo.alignment = TextAnchor.MiddleRight;
            }
            float topoLista = cena ? -76f : -66f;
            rolagem.offsetMin = new Vector2(20, 44);
            rolagem.offsetMax = new Vector2(20 + ll, topoLista);
            direita.offsetMin = new Vector2(-20 - dl, 44);
            direita.offsetMax = new Vector2(-20, topoLista);
            previa.gameObject.SetActive(!cena);
            float w = dl - 28f, y0 = cena ? -12f : -282f;
            UIUtil.Ancorar(nomeSel.rectTransform, new Vector2(0, 1), new Vector2(14, y0), new Vector2(w, cena ? 52 : 28));
            UIUtil.Ancorar(descSel.rectTransform, new Vector2(0, 1), new Vector2(14, y0 - (cena ? 58 : 32)), new Vector2(w, cena ? 90 : 44));
            UIUtil.Ancorar(estadoSel.rectTransform, new Vector2(0, 1), new Vector2(14, y0 - (cena ? 154 : 80)), new Vector2(w, 24));
            nomeSel.horizontalOverflow = HorizontalWrapMode.Wrap;
            larguraBotoes = w;
            PosicionarBotoes(acao2 != null && acao2.gameObject.activeSelf);
            UIUtil.Ancorar(mensagem.rectTransform, new Vector2(0, 0), new Vector2(22, 12), new Vector2(larg - 44, 24));
        }

        float larguraBotoes = 292f;

        /// <summary>Um botão ocupa a largura toda; com o segundo, os dois dividem a linha de baixo.</summary>
        void PosicionarBotoes(bool dois)
        {
            float w = larguraBotoes;
            if (!dois) { UIUtil.Ancorar((RectTransform)acao.transform, new Vector2(0.5f, 0), new Vector2(0, 16), new Vector2(w, 46)); return; }
            float m = (w - 8f) * 0.5f;
            UIUtil.Ancorar((RectTransform)acao.transform, new Vector2(0.5f, 0), new Vector2(-(m + 8f) * 0.5f, 16), new Vector2(m, 46));
            UIUtil.Ancorar((RectTransform)acao2.transform, new Vector2(0.5f, 0), new Vector2((m + 8f) * 0.5f, 16), new Vector2(m, 46));
        }

        void Selecionar(Catalogo.Item it)
        {
            selecionado = it;
            ultimaMsg = null;
            AtualizarDetalhe();
        }

        void AtualizarDetalhe()
        {
            foreach (var kv in fundosCartao) kv.Value.color = selecionado != null && kv.Key == selecionado.id ? CorCartaoSel : CorCartao;
            var it = selecionado;
            aoSelecionar?.Invoke(it);
            bool comPrevia = previa.gameObject.activeSelf;
            vitrine.Mostrar(comPrevia ? it : null);
            vitrine.Ativa(it != null && comPrevia);
            previa.color = it != null ? Color.white : new Color(1, 1, 1, 0);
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
            if (EhEquipamento(it))
            {
                DetalheEq(it);
                PosicionarBotoes(acao2.gameObject.activeSelf);
                return;
            }
            PosicionarBotoes(false);
            bool tem = estado.Tem(it.id);
            bool equipado = Equipado(it);
            bool tiravel = it.tipo == "bone" || it.tipo == "rabiola" || it.tipo == "roupa";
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
            if (!string.IsNullOrEmpty(it.oferta)) return false;
            if (it.tipo == "skin") return Eq.skins.Contains(it.id);
            if (!string.IsNullOrEmpty(it.uid)) return true;
            return estado.Tem(it.id);
        }

        string Etiqueta(Catalogo.Item it, bool equipado, bool seu)
        {
            if (!string.IsNullOrEmpty(it.uid) && string.IsNullOrEmpty(it.oferta))
            {
                var e = Equip.De(Eq, it.uid);
                if (equipado) return "equipado";
                return e != null && e.local == "bau" ? "no baú" : "na bag";
            }
            if (modoLoja == null || modoLoja == "bau") return equipado ? "equipado" : "na bag";
            if (seu) return equipado ? "equipado" : "seu";
            if (it.oferta == "vender") return it.preco > 0 ? $"vende {it.preco} RC" : "não vende";
            if (it.oferta == "retirar") return "grátis";
            if (it.oferta == "manobra")
            {
                int v = Bk.equipadas.IndexOf(it.uid);
                if (v >= 0) return $"vaga {v + 1}";
                if (Bike.Tem(Bk, it.uid)) return "na coleção";
                if (it.nivel >= 2 && !Bike.AvancadasLiberadas(Bk)) return "bloqueada";
            }
            if ((it.oferta == "cor_quadro" || it.oferta == "cor_pneu") && equipado) return "atual";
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

        void DetalheEq(Catalogo.Item it)
        {
            if (modoLoja == "bicicletaria") { DetalheBike(it); return; }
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
                        if (pipaEq != null) pipaEq.skin = it.id;
                        return (true, $"Skin {it.nome} comprada" + (pipaEq != null ? " e aplicada na pipa equipada." : "."));
                    }));
                }
                else
                {
                    bool aplicada = pipaEq != null && pipaEq.skin == it.id;
                    estadoSel.text = aplicada ? "Na pipa equipada" : "Sua skin"; estadoSel.color = aplicada ? Pv.VerdeTexto : Pv.Tinta;
                    Botao1(aplicada ? "Tirar da pipa" : "Aplicar na pipa", aplicada ? Pv.Papel : Pv.Verde, pipaEq != null, () => Fazer(() =>
                    {
                        pipaEq.skin = aplicada ? "" : it.id;
                        return (true, aplicada ? "A pipa voltou à aparência padrão." : $"Skin {it.nome} aplicada.");
                    }));
                }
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
                    return (true, $"{p.nome} recuperada e de volta na bag.");
                }));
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
                }));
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
                }));
                Botao2("Outras ofertas", Pv.Papel, true, () => Fazer(() => { ofertasBau = null; return (true, "A loja montou três baús novos (gerar é grátis)."); }));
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
                }));
                return;
            }
            if (it.oferta == "comprar")
            {
                int n = it.nivel; string t = it.eqTipo;
                estadoSel.text = $"{it.preco} Reelo Coins ou {it.precoRubis} Rubis"; estadoSel.color = Pv.Laranja;
                bool cabe = Equip.CabeNaBag(Eq, t);
                Botao1($"{it.preco} RC", Pv.Laranja, estado.reeloCoins >= it.preco && cabe, () => Fazer(() => Comprar(t, n, false, it.preco)));
                Botao2($"{it.precoRubis} Rubis", Pv.Azul, estado.reeloRubis >= it.precoRubis && cabe, () => Fazer(() => Comprar(t, n, true, it.precoRubis)));
                return;
            }

            // ---------------- itens do jogador (bag / baú)
            var e = Equip.De(Eq, it.uid);
            if (e == null) { acao.gameObject.SetActive(false); return; }
            bool equipado = Equip.Equipado(Eq, e);
            bool noBau = e.local == "bau";
            estadoSel.text = equipado ? "Equipado" : noBau ? "No baú da casa" : "Na sua bag";
            estadoSel.color = equipado ? Pv.VerdeTexto : Pv.Tinta;
            if (modoLoja == "bau" && !equipado)
            {
                Botao1(noBau ? "Para a bag" : "Para o baú", Pv.Verde, true, () => Fazer(() =>
                    Equip.Mover(Eq, e, noBau ? "bag" : "bau", out var m) ? (true, noBau ? $"{it.nome} foi para a bag." : $"{it.nome} guardado no baú.") : (false, m)));
                if (e.tipo == "pipa" && Equip.Desmontavel(e))
                    Botao2("Desmontar", Pv.Papel, true, () => Fazer(() => Equip.Desmontar(Eq, e, out var m) ? (true, "Pipa desmontada: as cinco peças ficaram separadas.") : (false, m)));
                return;
            }
            switch (e.tipo)
            {
                case "pipa":
                    if (equipado) Botao1("Equipada", Pv.Papel, false, null);
                    else Botao1("Equipar", Pv.Verde, true, () => Fazer(() =>
                    {
                        if (Travado()) return (false, mensagem.text);
                        return Equip.EquiparPipa(Eq, e, out var m) ? (true, $"{e.nome} equipada.") : (false, m);
                    }));
                    if (!equipado && Equip.Desmontavel(e))
                        Botao2("Desmontar", Pv.Papel, true, () => Fazer(() => Equip.Desmontar(Eq, e, out var m) ? (true, "Pipa desmontada: as cinco peças ficaram separadas na bag.") : (false, m)));
                    break;
                case "carretel":
                    if (equipado) Botao1("Equipado", Pv.Papel, false, null);
                    else Botao1("Equipar", Pv.Verde, true, () => Fazer(() =>
                    {
                        if (Travado()) return (false, mensagem.text);
                        return Equip.EquiparCarretel(Eq, e, out var m) ? (true, "Carretel equipado.") : (false, m);
                    }));
                    break;
                case "linha":
                    var car = Equip.CarretelEquipado(Eq);
                    Botao1("Instalar no carretel", Pv.Verde, car != null, () => Fazer(() =>
                    {
                        if (Travado()) return (false, mensagem.text);
                        return Equip.InstalarLinha(Eq, e, car, out var m) ? (true, "Linha instalada; a linha anterior voltou para a bag.") : (false, m);
                    }));
                    break;
                default:
                    Botao1("Montar pipa", Pv.Verde, true, () => Fazer(() => MontarCom(e)));
                    break;
            }
        }

        (bool, string) Comprar(string tipo, int nivel, bool rubis, int preco)
        {
            if (rubis ? estado.reeloRubis < preco : estado.reeloCoins < preco)
                return (false, rubis ? "Rubis insuficientes." : $"Faltam {preco - estado.reeloCoins} Reelo Coins.");
            if (!Equip.CabeNaBag(Eq, tipo)) return (false, "Não cabe na bag.");
            if (rubis) estado.reeloRubis -= preco; else estado.reeloCoins -= preco;
            PipaVerse.Audio.SonsCidade.Moedas();
            Equip.CriarItem(Eq, tipo, nivel, rubis ? "loja_rubis" : "loja_coins");
            return (true, $"{Equip.NomeTipo(tipo)} nível {nivel} comprado — está na sua bag." + (rubis ? " Protegido contra captura." : ""));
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
            if (!string.IsNullOrEmpty(it.uid) && string.IsNullOrEmpty(it.oferta)) return Equip.Equipado(Eq, Equip.De(Eq, it.uid));
            if (it.oferta == "manobra") return Bike.Equipada(Bk, it.uid);
            if (it.oferta == "cor_quadro") return Bk.corQuadro == it.uid || (Bk.corQuadro == "" && it.uid == "azul");
            if (it.oferta == "cor_pneu") return Bk.corPneu == it.uid || (Bk.corPneu == "" && it.uid == "preto");
            if (it.tipo == "skin") { var p = Equip.PipaEquipada(Eq); return p != null && p.skin == it.id; }
            switch (it.tipo)
            {
                case "pipa": return estado.pipaModelo == it.id;
                case "linha": return estado.linha == it.id;
                case "rabiola": return estado.rabiola == it.id;
                case "bone": return estado.bone == it.id;
                case "bag": return estado.bag == it.id;
                case "roupa": return estado.roupaCima == it.id || estado.roupaBaixo == it.id;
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

        void Clicar(Catalogo.Item it)
        {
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
                case "visual": estado.modelo = int.Parse(it.id.Substring(7)); break;
            }
            estado.Salvar();
            aoMudarEquipamento?.Invoke();
            Redesenhar();
        }
    }
}
