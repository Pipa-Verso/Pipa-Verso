using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using PipaVerse.UI;
using UnityEngine;
using UnityEngine.UI;

namespace PipaVerse.Demo
{
    /// <summary>
    /// Reelo Bikes e Reelo Skate no menu de loja (17/10/2026, aprovado pelo Eduardo): quatro abas no topo — Manobras, Peças,
    /// Visual e Serviços. Manobras: coleção e 4 vagas (trocar é grátis). Peças: 3 níveis por peça (300 Coins, 600 Coins,
    /// 100 Rubis; +5/10/15% no atributo). Visual: prévia grátis na vitrine 3D, cada troca confirmada é cobrada. Serviços:
    /// retirar de graça a bike/o skate largado pela cidade. Regras em Bike (Bicicletaria.cs) e SkateLoja (LojaSkate.cs).
    /// </summary>
    public partial class Inventario
    {
        static readonly string[] Abas = { "manobras", "pecas", "visual", "servicos" };
        static readonly string[] NomesAbas = { "Manobras", "Peças", "Visual", "Serviços" };
        /// <summary>
        /// 17/10/2026: a Reelo Pipas também vende manobras. 18/11/2026 (T5, Eduardo: "essa loja deveria estar tudo separada, baú na
        /// opção baú, carretel na opção carretel"): uma aba por categoria em vez de "Pipas e peças" com tudo misturado.
        /// </summary>
        static readonly string[] AbasPipas = { "pipas", "baus", "carreteis", "linhas", "pecas", "rabiolas", "manobras" };   // 11/12/2026 (item 3): aba Rabiolas
        static readonly string[] NomesAbasPipas = { "Pipas", "Baús", "Carretéis", "Linhas", "Peças", "Rabiolas", "Manobras" };
        /// <summary>18/11/2026 (T5): abas na largura do painel da cena (580 px úteis), 8 px entre elas. 11/12/2026 (CQ do item 3): são
        /// sete com a Rabiolas: 76 px cada (7 × 76 + 6 × 8 = 580), texto 13 — antes 88/96 levava a Manobras para fora do painel.</summary>
        // 08/12/2026 (pente fino de design): vão 7 → 8, o mesmo das abas da Reelo Wear, Reelo Bikes/Skate, bag e baú
        const float LarguraAbaPipas = 76f, PassoAbaPipas = 84f;
        /// <summary>
        /// 31/10/2026 (Eduardo: "uma aba masculino e feminino para separar as roupas"): a Reelo Wear separa as roupas em
        /// Masculino e Feminino (peças unissex aparecem nas duas). Abre na aba do corpo do jogador (<see cref="jogadorMasculino"/>).
        /// </summary>
        // 18/11/2026 (T5, Eduardo: "essa loja deveria estar tudo separada"): bonés e mochilas saem das abas de roupa e ganham aba própria
        static readonly string[] AbasRoupas = { "masc", "fem", "bones", "bags" };
        static readonly string[] NomesAbasRoupas = { "Masculino", "Feminino", "Bonés", "Mochilas" };
        /// <summary>18/11/2026 (T5): o item está na aba atual da Reelo Wear (roupas por corpo; bonés/chapéus e mochilas à parte).</summary>
        bool NaCategoriaRoupas(Catalogo.Item it)
        {
            bool chapeu = it.tipo == "bone" || (it.tipo == "peca" && it.parte == "Hat");
            if (aba == "bones") return chapeu;
            if (aba == "bags") return it.tipo == "bag";
            return (it.tipo == "roupa" || it.tipo == "peca") && !chapeu && NaAbaRoupas(it);
        }
        readonly List<Button> botoesAbaRoupas = new List<Button>();
        /// <summary>31/10/2026: o corpo do jogador é masculino (o Jogo responde); decide a aba que abre primeiro na Reelo Wear.</summary>
        public System.Func<bool> jogadorMasculino;
        /// <summary>Aba da Reelo Wear para o corpo atual do jogador.</summary>
        string AbaRoupasInicial => jogadorMasculino == null || jogadorMasculino() ? "masc" : "fem";
        /// <summary>A roupa/boné/bag aparece na aba Masculino/Feminino atual da Reelo Wear.</summary>
        bool NaAbaRoupas(Catalogo.Item it) => PipaVerse.AvatarProprio.Publico.NaAba(it.publico, aba != "fem");
        string aba = "manobras";
        readonly List<Button> botoesAba = new List<Button>();
        readonly List<Button> botoesAbaPipas = new List<Button>();
        /// <summary>Loja de skate: retirar o skate largado pela cidade (grátis) e se ele está longe (o Jogo responde).</summary>
        public System.Func<(bool ok, string msg)> retirarSkate;
        public System.Func<bool> skateLargado;
        EstadoSkate Sk => estado.skate;

        bool LojaRodas => modoLoja == "bicicletaria" || modoLoja == "skate";

        /// <summary>Cria os botões das abas (uma vez, no Configurar).</summary>
        void CriarAbas()
        {
            for (int i = 0; i < Abas.Length; i++)
            {
                string a = Abas[i];
                var b = Pv.Botao(painel, "aba_" + a, NomesAbas[i], Pv.Papel, () => { aba = a; selecionado = null; ultimaMsg = null; Redesenhar(); rolar.verticalNormalizedPosition = 1f; }, 128, 34, 15);
                b.gameObject.SetActive(false);
                botoesAba.Add(b);
            }
            for (int i = 0; i < AbasPipas.Length; i++)
            {
                string a = AbasPipas[i];
                var b = Pv.Botao(painel, "abaPipas_" + a, NomesAbasPipas[i], Pv.Papel, () => { aba = a; selecionado = null; ultimaMsg = null; Redesenhar(); rolar.verticalNormalizedPosition = 1f; }, (int)LarguraAbaPipas, 34, 13);
                b.gameObject.SetActive(false);
                botoesAbaPipas.Add(b);
            }
            for (int i = 0; i < AbasRoupas.Length; i++)   // 31/10/2026: Masculino / Feminino da Reelo Wear
            {
                string a = AbasRoupas[i];
                var b = Pv.Botao(painel, "abaRoupas_" + a, NomesAbasRoupas[i], Pv.Papel, () => { aba = a; selecionado = null; ultimaMsg = null; Redesenhar(); rolar.verticalNormalizedPosition = 1f; }, 132, 34, 15);
                b.gameObject.SetActive(false);
                botoesAbaRoupas.Add(b);
            }
            CriarAbasBag();   // 20/10/2026: abas Itens / Manobras bike / skate / pipa da bag (InventarioManobrasBag.cs)
            CriarAbasBau();   // 02/12/2026 (item 4): abas do baú do quarto (InventarioBau.cs)
        }

        /// <summary>Abas logo abaixo do título; devolve quanto a lista desce para dar lugar a elas.</summary>
        float PosicionarAbas(float topo)
        {
            bool mostrar = LojaRodas;
            for (int i = 0; i < botoesAba.Count; i++)
            {
                var b = botoesAba[i];
                b.gameObject.SetActive(mostrar);
                if (!mostrar) continue;
                UIUtil.Ancorar((RectTransform)b.transform, new Vector2(0, 1), new Vector2(20 + i * 136, topo - 2), new Vector2(128, 34));
                bool ativa = Abas[i] == aba;
                ((Image)b.targetGraphic).color = ativa ? Pv.Amarelo : Pv.Papel;
            }
            bool pipas = modoLoja == "pipas";
            for (int i = 0; i < botoesAbaPipas.Count; i++)
            {
                var b = botoesAbaPipas[i];
                b.gameObject.SetActive(pipas);
                if (!pipas) continue;
                UIUtil.Ancorar((RectTransform)b.transform, new Vector2(0, 1), new Vector2(20 + i * PassoAbaPipas, topo - 2), new Vector2(LarguraAbaPipas, 34));
                ((Image)b.targetGraphic).color = AbasPipas[i] == aba ? Pv.Amarelo : Pv.Papel;
            }
            bool roupas = modoLoja == "roupas";   // 31/10/2026: Masculino / Feminino
            for (int i = 0; i < botoesAbaRoupas.Count; i++)
            {
                var b = botoesAbaRoupas[i];
                b.gameObject.SetActive(roupas);
                if (!roupas) continue;
                UIUtil.Ancorar((RectTransform)b.transform, new Vector2(0, 1), new Vector2(20 + i * 140, topo - 2), new Vector2(132, 34));   // 18/11 (T5): 4 abas
                ((Image)b.targetGraphic).color = AbasRoupas[i] == aba ? Pv.Amarelo : Pv.Papel;
            }
            bool bag = PosicionarAbasBag(topo);   // 20/10/2026
            bag |= PosicionarAbasBau(topo);   // 02/12/2026 (item 4)
            return mostrar || pipas || roupas || bag ? 42f : 0f;
        }

        void AtualizarAbas()
        {
            for (int i = 0; i < botoesAba.Count; i++) ((Image)botoesAba[i].targetGraphic).color = Abas[i] == aba ? Pv.Amarelo : Pv.Papel;
            for (int i = 0; i < botoesAbaPipas.Count; i++) ((Image)botoesAbaPipas[i].targetGraphic).color = AbasPipas[i] == aba ? Pv.Amarelo : Pv.Papel;
            for (int i = 0; i < botoesAbaRoupas.Count; i++) ((Image)botoesAbaRoupas[i].targetGraphic).color = AbasRoupas[i] == aba ? Pv.Amarelo : Pv.Papel;
            AtualizarAbasBag();   // 20/10/2026
            AtualizarAbasBau();   // 02/12/2026 (item 4)
        }

        /// <summary>
        /// 03/11/2026: abre direto numa aba da Reelo Bikes/Reelo Skate (as bikes expostas abrem na "visual"); com
        /// <paramref name="cartao"/>, já deixa aquele cartão escolhido (pelo id). Fora destas lojas não faz nada.
        /// </summary>
        public void IrParaAba(string a, string cartao = null)
        {
            if (!LojaRodas || System.Array.IndexOf(Abas, a) < 0) return;
            aba = a; ultimaMsg = null;
            selecionado = cartao == null ? null : new Catalogo.Item { id = cartao };   // o Redesenhar troca pelo cartão de mesmo id
            Redesenhar();
            rolar.verticalNormalizedPosition = 1f;
        }

        // ================================================================ BICICLETARIA
        string Vagas()
        {
            var sb = new System.Text.StringBuilder("Vagas: ");
            for (int i = 0; i < Bike.VAGAS; i++) sb.Append(i > 0 ? "  ·  " : "").Append(IdentificadorVaga(i)).Append(' ')   // 20/10/2026: letra da tecla (J I K L)
               .Append(string.IsNullOrEmpty(Bk.equipadas[i]) ? "vazia" : Bike.De(Bk.equipadas[i]).nome);
            return sb.ToString() + "   (trocar é grátis)";
        }

        /// <summary>Visual da bike para a prévia: quadro|pneu|guidão|selim|manoplas|pegs (pegs "1" = com pegs).</summary>
        // 19/10/2026: o último campo é o nível de cada peça (acabamento grafite/cromado/dourado); peca/nivel = o cartão de peça à venda
        string VisualBike(string quadro = null, string pneu = null, string guidao = null, string selim = null, string manoplas = null, bool? pegs = null, string peca = null, int nivel = 0) =>
            $"{quadro ?? Bk.corQuadro}|{pneu ?? Bk.corPneu}|{guidao ?? Bk.corGuidao}|{selim ?? Bk.corSelim}|{manoplas ?? Bk.corManoplas}|{((pegs ?? Bike.TemPegs(Bk)) ? "1" : "0")}|{Jogo.Niveis(Bk.pecas, peca == null ? -1 : Bike.Pecas.FindIndex(p => p.id == peca), nivel)}";

        List<Catalogo.Item> OfertasBike()
        {
            Bike.Normalizar(Bk);
            var l = new List<Catalogo.Item>();
            switch (aba)
            {
                case "servicos":
                    if (bikeLargada != null && bikeLargada())
                        l.Add(new Catalogo.Item { id = "bk_retirar", oferta = "retirar", tipo = "bike", eqTipo = VisualBike(), nome = "Retirar minha bike",
                            descricao = "Sua bike ficou largada pela cidade. A bicicletaria traz ela para cá de graça, com as mesmas cores e peças." });
                    break;
                case "manobras":
                    foreach (var m in Bike.Catalogo)
                    {
                        int p = Bike.Preco(Bk, m, out bool r);
                        l.Add(new Catalogo.Item { id = $"bk_m_{m.id}_{VisualBike()}", oferta = "manobra", tipo = "bike", eqTipo = VisualBike(), nome = m.nome,
                            nivel = System.Array.IndexOf(new[] { "gratuita", "basica", "avancada", "lendaria" }, m.categoria), preco = r ? 0 : p, precoRubis = r ? p : 0,
                            uid = m.id, descricao = $"{m.apelido} · {m.terreno} · {Bike.NomeCategoria(m.categoria)}. {m.descricao}" });
                    }
                    break;
                case "pecas":
                    foreach (var pc in Bike.Pecas)
                        for (int n = 1; n <= 3; n++)
                        {
                            int p = Bike.PrecoPeca(n, out bool r);
                            l.Add(new Catalogo.Item { id = $"bk_pc_{pc.id}_{n}", oferta = "peca", tipo = "bike", eqTipo = pc.id == "pegs" ? VisualBike(pegs: true, peca: pc.id, nivel: n) : VisualBike(peca: pc.id, nivel: n),
                                uid = pc.id, nivel = n, nome = $"{pc.nome} {pc.niveis[n]}", preco = r ? 0 : p, precoRubis = r ? p : 0,
                                descricao = pc.id == "pegs" ? $"{pc.melhora}. Os níveis acima do aço só mudam o acabamento."
                                    : $"{pc.melhora}: {Bike.Valor(pc.id, Bike.NivelPeca(Bk, pc.id))} agora → {Bike.Valor(pc.id, n)} com esta peça." });
                        }
                    break;
                case "visual":
                    foreach (var c in Bike.CoresQuadro)
                        l.Add(new Catalogo.Item { id = $"bk_q_{c.id}_{VisualBike()}", oferta = "cor_quadro", tipo = "bike", eqTipo = VisualBike(quadro: c.id), uid = c.id, cor = c.cor,
                            nome = "Quadro " + c.nome, preco = Bike.PRECO_COR_QUADRO, descricao = "Pinta o quadro. A prévia é grátis; cada troca confirmada custa 50 Reelo Coins, mesmo voltando a uma cor de antes." });
                    foreach (var c in Bike.CoresPneu)
                        l.Add(new Catalogo.Item { id = $"bk_p_{c.id}_{VisualBike()}", oferta = "cor_pneu", tipo = "bike", eqTipo = VisualBike(pneu: c.id), uid = c.id, cor = c.cor,
                            nome = "Pneus " + c.nome, preco = Bike.PRECO_COR_PNEU, descricao = "Troca a cor dos dois pneus. A prévia é grátis; cada troca confirmada custa 50 Reelo Coins." });
                    foreach (var (tipo, nome) in new[] { ("guidao", "Guidão"), ("selim", "Selim"), ("manoplas", "Manoplas") })
                        foreach (var c in Bike.CoresQuadro)
                            l.Add(new Catalogo.Item { id = $"bk_{tipo}_{c.id}_{VisualBike()}", oferta = "cor_" + tipo, tipo = "bike", uid = c.id, cor = c.cor,
                                eqTipo = tipo == "guidao" ? VisualBike(guidao: c.id) : tipo == "selim" ? VisualBike(selim: c.id) : VisualBike(manoplas: c.id),
                                nome = $"{nome} {c.nome}", preco = Bike.PRECO_COR_QUADRO, descricao = $"Muda a cor: {nome.ToLower()}. A prévia é grátis; cada troca confirmada custa 50 Reelo Coins." });
                    break;
            }
            return l;
        }

        /// <summary>Resposta da última ação (a loja mostra junto das vagas; some ao escolher outro cartão).</summary>
        string ultimaMsg;

        void DetalheBike(Catalogo.Item it)
        {
            mensagem.text = (string.IsNullOrEmpty(ultimaMsg) ? "" : ultimaMsg + "   ·   ") + Vagas();
            if (it.oferta == "retirar")
            {
                // 03/11/2026 (Eduardo: "pago uma taxinha e retira a bike"): JogoRecuperarBike cobra ParametrosBikeQueda.taxaRecuperar
                int taxa = Mathf.Max(0, PipaVerse.ParametrosBikeQueda.Padrao.taxaRecuperar);
                estadoSel.text = taxa > 0 ? $"Taxa: {taxa} RC" : "Grátis"; estadoSel.color = Pv.VerdeTexto;
                Botao1(taxa > 0 ? $"Recuperar por {taxa} RC" : "Retirar de graça", Pv.Verde, true, () => Fazer(() => retirarBike != null ? retirarBike() : (false, "Indisponível.")));
                return;
            }
            if (it.oferta != null && it.oferta.StartsWith("cor_"))
            {
                string tipo = it.oferta.Substring(4);
                bool atual = Equipado(it);
                estadoSel.text = atual ? "É assim na sua bike" : $"{it.preco} Reelo Coins"; estadoSel.color = atual ? Pv.VerdeTexto : estado.reeloCoins >= it.preco ? Pv.Laranja : Pv.Vermelho;
                Botao1(atual ? "Já está assim" : $"Confirmar por {it.preco} RC", atual ? Pv.Papel : Pv.Laranja, !atual && estado.reeloCoins >= it.preco, () => Fazer(() =>
                {
                    int c = estado.reeloCoins;
                    if (!Bike.Servico(Bk, tipo, it.uid, ref c, out var m)) return (false, m);
                    estado.reeloCoins = c; PipaVerse.Audio.SonsCidade.Moedas();
                    return (true, m);
                }, "rodas_visual", () => ComId(new JObject { ["loja"] = "bike", ["tipo"] = tipo, ["valor"] = it.uid }), $"{it.nome}: pronto.", "bike"));
                return;
            }
            if (it.oferta == "peca")
            {
                int atual = Bike.NivelPeca(Bk, it.uid);
                if (it.nivel <= atual)
                {
                    estadoSel.text = it.nivel == atual ? "Instalada na sua bike" : "Sua bike já tem uma melhor"; estadoSel.color = Pv.VerdeTexto;
                    Botao1(it.nivel == atual ? "Instalada" : "Já superada", Pv.Papel, false, null);
                    return;
                }
                bool pode = Bike.PodeComprarPeca(Bk, it.uid, it.nivel, estado.reeloCoins, estado.reeloRubis, out var porque);
                int p = Bike.PrecoPeca(it.nivel, out bool r);
                estadoSel.text = pode ? (r ? $"{p} Reelo Rubi" : $"{p} Reelo Coins") : porque; estadoSel.color = pode ? Pv.Laranja : Pv.Vermelho;
                Botao1(r ? $"Comprar por {p} Rubis" : $"Comprar por {p} RC", r ? Pv.Azul : Pv.Laranja, pode, () => Fazer(() =>
                {
                    int c = estado.reeloCoins, rb = estado.reeloRubis;
                    if (!Bike.ComprarPeca(Bk, it.uid, it.nivel, ref c, ref rb, out var m)) return (false, m);
                    estado.reeloCoins = c; estado.reeloRubis = rb; PipaVerse.Audio.SonsCidade.Moedas();
                    return (true, m);
                }, "rodas_peca_comprar", () => ComId(new JObject { ["loja"] = "bike", ["peca"] = it.uid, ["nivel"] = it.nivel }), $"{it.nome} instalada.", "bike"));
                return;
            }
            var mb = Bike.De(it.uid);
            bool tem = Bike.Tem(Bk, mb.id);
            string anim = Bike.Executaveis.Contains(mb.id) ? (!Entrada.ModoToque && mb.id == "wheelie" ? " Na bike: segure C ou Ctrl." : "") : " Animação em produção: por enquanto fica na coleção.";
            string pegs = Bike.DePegs.Contains(mb.id) && !Bike.TemPegs(Bk) ? " Precisa de pegs (aba Peças) para ir para uma vaga." : "";
            descSel.text = it.descricao + anim + pegs;
            if (!tem)
            {
                int p = Bike.Preco(Bk, mb, out bool r);
                bool pode = Bike.PodeComprar(Bk, mb, estado.reeloCoins, estado.reeloRubis, out var porque);
                estadoSel.text = pode ? (p == 0 ? "Grátis" : r ? $"{p} Reelo Rubi" : $"{p} Reelo Coins") : porque; estadoSel.color = pode ? (p == 0 ? Pv.VerdeTexto : Pv.Laranja) : Pv.Vermelho;
                Botao1(p == 0 ? "Pegar grátis" : r ? $"Comprar por {p} Rubis" : $"Comprar por {p} RC", p == 0 ? Pv.Verde : r ? Pv.Azul : Pv.Laranja, pode, () => Fazer(() =>
                {
                    int c = estado.reeloCoins, rb = estado.reeloRubis;
                    if (!Bike.Comprar(Bk, mb, ref c, ref rb, out var m)) return (false, m);
                    estado.reeloCoins = c; estado.reeloRubis = rb; if (p > 0) PipaVerse.Audio.SonsCidade.Moedas();
                    return (true, m);
                }, "manobra_comprar", () => ComId(new JObject { ["loja"] = "bike", ["manobra"] = mb.id }), $"{mb.nome} é sua.", "bike"));
                return;
            }
            int vaga = Bk.equipadas.IndexOf(mb.id);
            if (vaga >= 0)
            {
                estadoSel.text = $"Equipada na {NomeVaga} {IdentificadorVaga(vaga)}"; estadoSel.color = Pv.VerdeTexto;
                Botao1("Tirar da vaga", Pv.Papel, true, () => Fazer(() => Bike.Desequipar(Bk, mb.id, out var m) ? (true, m) : (false, m),
                    "manobra_desequipar", () => new JObject { ["loja"] = "bike", ["manobra"] = mb.id }, $"{mb.nome} saiu da vaga (continua na coleção).", "bike"));
                return;
            }
            estadoSel.text = "Na sua coleção"; estadoSel.color = Pv.Tinta;
            int livre = Bk.equipadas.IndexOf("");
            // 03/11/2026 (Eduardo, vídeo "Loja_bike": "está na coleção, já comprei, mas não deixa equipar" — Peg Wheelie):
            // a regra do catálogo continua (manobra "Chão + pegs" só vai para a vaga com pegs), mas o botão verde "Equipar"
            // aparecia e só falhava com uma mensagem no rodapé. Agora o botão diz o que falta e resolve num clique:
            // instala os pegs de aço (preço da peça nível 1) e já equipa; o segundo botão leva ao cartão dos pegs.
            if (Bike.DePegs.Contains(mb.id) && !Bike.TemPegs(Bk))
            {
                int alvo = livre >= 0 ? livre : vagaTroca;
                int pp = Bike.PrecoPeca(1, out bool pr);
                bool podePegs = Bike.PodeComprarPeca(Bk, "pegs", 1, estado.reeloCoins, estado.reeloRubis, out var faltaPegs);
                estadoSel.text = "Na sua coleção · precisa de pegs"; estadoSel.color = Pv.Laranja;
                Botao1(podePegs ? $"Pegs ({pp} {(pr ? "Rubis" : "RC")}) e equipar ({IdentificadorVaga(alvo)})" : faltaPegs, Pv.Verde, podePegs, () => Fazer(() =>
                {
                    int c = estado.reeloCoins, rb = estado.reeloRubis;
                    if (!Bike.ComprarPeca(Bk, "pegs", 1, ref c, ref rb, out var m1)) return (false, m1);
                    estado.reeloCoins = c; estado.reeloRubis = rb; PipaVerse.Audio.SonsCidade.Moedas();
                    if (Bk.equipadas.Contains(mb.id)) return (true, m1);   // os pegs já puseram a manobra numa vaga livre
                    return Bike.Equipar(Bk, mb.id, alvo, out var m2) ? (true, $"Pegs instalados. {m2}") : (true, m1 + " " + m2);
                }, "rodas_peca_comprar", () => ComId(new JObject { ["loja"] = "bike", ["peca"] = "pegs", ["nivel"] = 1, ["equipar"] = new JObject { ["manobra"] = mb.id, ["vaga"] = alvo } }),
                    $"Pegs instalados. {mb.nome} na {NomeVaga} {IdentificadorVaga(alvo)}.", "bike"));
                Botao2("Ver pegs ▸", Pv.Papel, true, () => IrParaAba("pecas", "bk_pc_pegs_1"));
                return;
            }
            if (livre >= 0) { Botao1($"Equipar ({NomeVaga} {IdentificadorVaga(livre)})", Pv.Verde, true, () => Fazer(() => Bike.Equipar(Bk, mb.id, livre, out var m) ? (true, m) : (false, m),
                "manobra_equipar", () => new JObject { ["loja"] = "bike", ["manobra"] = mb.id, ["vaga"] = livre }, $"{mb.nome} na {NomeVaga} {IdentificadorVaga(livre)}.", "bike")); return; }
            var sai = Bike.De(Bk.equipadas[vagaTroca]);
            int vt = vagaTroca;
            Botao1($"Trocar por {sai?.nome}", Pv.Verde, true, () => Fazer(() => Bike.Equipar(Bk, mb.id, vagaTroca, out var m) ? (true, m) : (false, m),
                "manobra_equipar", () => new JObject { ["loja"] = "bike", ["manobra"] = mb.id, ["vaga"] = vt }, $"{mb.nome} na {NomeVaga} {IdentificadorVaga(vt)}.", "bike"));
            Botao2($"{TituloVaga} {IdentificadorVaga(vagaTroca)} ▸", Pv.Papel, true, () => { vagaTroca = (vagaTroca + 1) % Bike.VAGAS; AtualizarDetalhe(); });
        }

        // ================================================================ LOJA DE SKATE
        string VagasSkate()
        {
            var sb = new System.Text.StringBuilder("Vagas: ");
            for (int i = 0; i < SkateLoja.VAGAS; i++) sb.Append(i > 0 ? "  ·  " : "").Append(IdentificadorVaga(i)).Append(' ')   // 20/10/2026: letra da tecla
               .Append(string.IsNullOrEmpty(Sk.equipadas[i]) ? "vazia" : SkateLoja.De(Sk.equipadas[i]).nome);
            return sb.ToString() + "   (trocar é grátis · Ollie é o pulo, sempre seu)";
        }

        /// <summary>Visual do skate para a prévia: estampa|rodas|trucks|lixa.</summary>
        string VisualSkate(int? estampa = null, string rodas = null, string trucks = null, string lixa = null, string peca = null, int nivel = 0) =>
            $"{estampa ?? Sk.estampa}|{rodas ?? Sk.corRodas}|{trucks ?? Sk.corTrucks}|{lixa ?? Sk.corLixa}|{Jogo.Niveis(Sk.pecas, peca == null ? -1 : SkateLoja.Pecas.FindIndex(p => p.id == peca), nivel)}";

        List<Catalogo.Item> OfertasSkate()
        {
            SkateLoja.Normalizar(Sk);
            var l = new List<Catalogo.Item>();
            switch (aba)
            {
                case "servicos":
                    if (skateLargado != null && skateLargado())
                        l.Add(new Catalogo.Item { id = "sk_retirar", oferta = "sk_retirar", tipo = "skate", eqTipo = VisualSkate(), nome = "Retirar meu skate",
                            descricao = "Seu skate ficou largado pela cidade. A loja traz ele para cá de graça, com a mesma estampa, cores e peças." });
                    break;
                case "manobras":
                    foreach (var m in SkateLoja.Catalogo)
                    {
                        int p = SkateLoja.Preco(Sk, m, out bool r);
                        l.Add(new Catalogo.Item { id = $"sk_m_{m.id}_{VisualSkate()}", oferta = "sk_manobra", tipo = "skate", eqTipo = VisualSkate(), nome = m.nome,
                            nivel = System.Array.IndexOf(new[] { "gratuita", "basica", "avancada", "lendaria" }, m.categoria), preco = r ? 0 : p, precoRubis = r ? p : 0,
                            uid = m.id, descricao = $"{m.apelido} · {m.terreno} · {Bike.NomeCategoria(m.categoria)}. {m.descricao}" });
                    }
                    break;
                case "pecas":
                    foreach (var pc in SkateLoja.Pecas)
                        for (int n = 1; n <= 3; n++)
                        {
                            int p = Bike.PrecoPeca(n, out bool r);
                            l.Add(new Catalogo.Item { id = $"sk_pc_{pc.id}_{n}", oferta = "sk_peca", tipo = "skate", eqTipo = VisualSkate(peca: pc.id, nivel: n), uid = pc.id, nivel = n,
                                nome = $"{pc.nome} {pc.niveis[n]}", preco = r ? 0 : p, precoRubis = r ? p : 0,
                                descricao = $"{pc.melhora}: {SkateLoja.Valor(pc.id, SkateLoja.NivelPeca(Sk, pc.id))} agora → {SkateLoja.Valor(pc.id, n)} com esta peça." });
                        }
                    break;
                case "visual":
                    for (int e = 0; e < SkateLoja.ESTAMPAS; e++)
                        l.Add(new Catalogo.Item { id = $"sk_est_{e}_{VisualSkate()}", oferta = "sk_estampa", tipo = "skate", eqTipo = VisualSkate(estampa: e), uid = e.ToString(),
                            nome = SkateLoja.NomeEstampa(e), preco = SkateLoja.PRECO_ESTAMPA, descricao = "Estampa embaixo do shape. A prévia é grátis; cada troca confirmada custa 100 Reelo Coins." });
                    foreach (var c in Bike.CoresPneu)
                        l.Add(new Catalogo.Item { id = $"sk_rod_{c.id}_{VisualSkate()}", oferta = "sk_rodas", tipo = "skate", eqTipo = VisualSkate(rodas: c.id), uid = c.id, cor = c.cor,
                            nome = "Rodas " + c.nome, preco = SkateLoja.PRECO_COR, descricao = "Troca a cor das quatro rodas. A prévia é grátis; cada troca confirmada custa 50 Reelo Coins." });
                    foreach (var c in SkateLoja.CoresTrucks)
                        l.Add(new Catalogo.Item { id = $"sk_tru_{c.id}_{VisualSkate()}", oferta = "sk_trucks", tipo = "skate", eqTipo = VisualSkate(trucks: c.id), uid = c.id, cor = c.cor,
                            nome = "Trucks " + c.nome, preco = SkateLoja.PRECO_COR, descricao = "Pinta os dois trucks. A prévia é grátis; cada troca confirmada custa 50 Reelo Coins." });
                    foreach (var c in SkateLoja.CoresLixa)
                        l.Add(new Catalogo.Item { id = $"sk_lix_{c.id}_{VisualSkate()}", oferta = "sk_lixa", tipo = "skate", eqTipo = VisualSkate(lixa: c.id), uid = c.id, cor = c.cor,
                            nome = "Lixa " + c.nome, preco = SkateLoja.PRECO_COR, descricao = "Troca a lixa de cima do shape. A prévia é grátis; cada troca confirmada custa 50 Reelo Coins." });
                    break;
            }
            return l;
        }

        void DetalheSkate(Catalogo.Item it)
        {
            mensagem.text = (string.IsNullOrEmpty(ultimaMsg) ? "" : ultimaMsg + "   ·   ") + VagasSkate();
            if (it.oferta == "sk_retirar")
            {
                estadoSel.text = "Grátis"; estadoSel.color = Pv.VerdeTexto;
                Botao1("Retirar de graça", Pv.Verde, true, () => Fazer(() => retirarSkate != null ? retirarSkate() : (false, "Indisponível.")));
                return;
            }
            if (it.oferta == "sk_estampa" || it.oferta == "sk_rodas" || it.oferta == "sk_trucks" || it.oferta == "sk_lixa")
            {
                string tipo = it.oferta.Substring(3);
                bool atual = Equipado(it);
                estadoSel.text = atual ? "É assim no seu skate" : $"{it.preco} Reelo Coins"; estadoSel.color = atual ? Pv.VerdeTexto : estado.reeloCoins >= it.preco ? Pv.Laranja : Pv.Vermelho;
                Botao1(atual ? "Já está assim" : $"Confirmar por {it.preco} RC", atual ? Pv.Papel : Pv.Laranja, !atual && estado.reeloCoins >= it.preco, () => Fazer(() =>
                {
                    int c = estado.reeloCoins;
                    if (!SkateLoja.Servico(Sk, tipo, it.uid, ref c, out var m)) return (false, m);
                    estado.reeloCoins = c; PipaVerse.Audio.SonsCidade.Moedas();
                    return (true, m);
                }, "rodas_visual", () => ComId(new JObject { ["loja"] = "skate", ["tipo"] = tipo, ["valor"] = it.uid }), $"{it.nome}: pronto.", "skate"));
                return;
            }
            if (it.oferta == "sk_peca")
            {
                int atual = SkateLoja.NivelPeca(Sk, it.uid);
                if (it.nivel <= atual)
                {
                    estadoSel.text = it.nivel == atual ? "Instalada no seu skate" : "Seu skate já tem uma melhor"; estadoSel.color = Pv.VerdeTexto;
                    Botao1(it.nivel == atual ? "Instalada" : "Já superada", Pv.Papel, false, null);
                    return;
                }
                bool pode = SkateLoja.PodeComprarPeca(Sk, it.uid, it.nivel, estado.reeloCoins, estado.reeloRubis, out var porque);
                int p = Bike.PrecoPeca(it.nivel, out bool r);
                estadoSel.text = pode ? (r ? $"{p} Reelo Rubi" : $"{p} Reelo Coins") : porque; estadoSel.color = pode ? Pv.Laranja : Pv.Vermelho;
                Botao1(r ? $"Comprar por {p} Rubis" : $"Comprar por {p} RC", r ? Pv.Azul : Pv.Laranja, pode, () => Fazer(() =>
                {
                    int c = estado.reeloCoins, rb = estado.reeloRubis;
                    if (!SkateLoja.ComprarPeca(Sk, it.uid, it.nivel, ref c, ref rb, out var m)) return (false, m);
                    estado.reeloCoins = c; estado.reeloRubis = rb; PipaVerse.Audio.SonsCidade.Moedas();
                    return (true, m);
                }, "rodas_peca_comprar", () => ComId(new JObject { ["loja"] = "skate", ["peca"] = it.uid, ["nivel"] = it.nivel }), $"{it.nome} instalada.", "skate"));
                return;
            }
            var mb = SkateLoja.De(it.uid);
            bool tem = SkateLoja.Tem(Sk, mb.id);
            descSel.text = it.descricao + (SkateLoja.Executaveis.Contains(mb.id) ? "" : " Animação em produção: por enquanto fica na coleção.");
            if (!tem)
            {
                int p = SkateLoja.Preco(Sk, mb, out bool r);
                bool pode = SkateLoja.PodeComprar(Sk, mb, estado.reeloCoins, estado.reeloRubis, out var porque);
                estadoSel.text = pode ? (p == 0 ? "Grátis" : r ? $"{p} Reelo Rubi" : $"{p} Reelo Coins") : porque; estadoSel.color = pode ? (p == 0 ? Pv.VerdeTexto : Pv.Laranja) : Pv.Vermelho;
                Botao1(p == 0 ? "Pegar grátis" : r ? $"Comprar por {p} Rubis" : $"Comprar por {p} RC", p == 0 ? Pv.Verde : r ? Pv.Azul : Pv.Laranja, pode, () => Fazer(() =>
                {
                    int c = estado.reeloCoins, rb = estado.reeloRubis;
                    if (!SkateLoja.Comprar(Sk, mb, ref c, ref rb, out var m)) return (false, m);
                    estado.reeloCoins = c; estado.reeloRubis = rb; if (p > 0) PipaVerse.Audio.SonsCidade.Moedas();
                    return (true, m);
                }, "manobra_comprar", () => ComId(new JObject { ["loja"] = "skate", ["manobra"] = mb.id }), $"{mb.nome} é sua.", "skate"));
                return;
            }
            int vaga = Sk.equipadas.IndexOf(mb.id);
            if (vaga >= 0)
            {
                estadoSel.text = $"Equipada na {NomeVaga} {IdentificadorVaga(vaga)}"; estadoSel.color = Pv.VerdeTexto;
                Botao1("Tirar da vaga", Pv.Papel, true, () => Fazer(() => SkateLoja.Desequipar(Sk, mb.id, out var m) ? (true, m) : (false, m),
                    "manobra_desequipar", () => new JObject { ["loja"] = "skate", ["manobra"] = mb.id }, $"{mb.nome} saiu da vaga (continua na coleção).", "skate"));
                return;
            }
            estadoSel.text = "Na sua coleção"; estadoSel.color = Pv.Tinta;
            int livre = Sk.equipadas.IndexOf("");
            if (livre >= 0) { Botao1($"Equipar ({NomeVaga} {IdentificadorVaga(livre)})", Pv.Verde, true, () => Fazer(() => SkateLoja.Equipar(Sk, mb.id, livre, out var m) ? (true, m) : (false, m),
                "manobra_equipar", () => new JObject { ["loja"] = "skate", ["manobra"] = mb.id, ["vaga"] = livre }, $"{mb.nome} na {NomeVaga} {IdentificadorVaga(livre)}.", "skate")); return; }
            var sai = SkateLoja.De(Sk.equipadas[vagaTroca]);
            int vt = vagaTroca;
            Botao1($"Trocar por {sai?.nome}", Pv.Verde, true, () => Fazer(() => SkateLoja.Equipar(Sk, mb.id, vagaTroca, out var m) ? (true, m) : (false, m),
                "manobra_equipar", () => new JObject { ["loja"] = "skate", ["manobra"] = mb.id, ["vaga"] = vt }, $"{mb.nome} na {NomeVaga} {IdentificadorVaga(vt)}.", "skate"));
            Botao2($"{TituloVaga} {IdentificadorVaga(vagaTroca)} ▸", Pv.Papel, true, () => { vagaTroca = (vagaTroca + 1) % SkateLoja.VAGAS; AtualizarDetalhe(); });
        }

        // ================================================================ estado dos cartões das duas lojas
        /// <summary>Equipado/atual para os cartões da bicicletaria e da loja de skate (null = não é cartão destas lojas).</summary>
        bool? EquipadoRodas(Catalogo.Item it)
        {
            switch (it.oferta)
            {
                case "manobra": return Bike.Equipada(Bk, it.uid);
                case "cor_quadro": return Bk.corQuadro == it.uid || (Bk.corQuadro == "" && it.uid == "azul");
                case "cor_pneu": return Bk.corPneu == it.uid || (Bk.corPneu == "" && it.uid == "preto");
                case "cor_guidao": return Bk.corGuidao == it.uid;
                case "cor_selim": return Bk.corSelim == it.uid;
                case "cor_manoplas": return Bk.corManoplas == it.uid;
                case "peca": return Bike.NivelPeca(Bk, it.uid) == it.nivel;
                case "sk_manobra": return SkateLoja.Equipada(Sk, it.uid);
                case "pp_manobra": return PipaManobras.Equipada(Pm, it.uid);
                case "sk_peca": return SkateLoja.NivelPeca(Sk, it.uid) == it.nivel;
                case "sk_estampa": return Sk.estampa.ToString() == it.uid;
                case "sk_rodas": return Sk.corRodas == it.uid;
                case "sk_trucks": return Sk.corTrucks == it.uid;
                case "sk_lixa": return Sk.corLixa == it.uid;
            }
            return null;
        }

        /// <summary>Etiqueta do cartão nas duas lojas (null = não é cartão destas lojas).</summary>
        string EtiquetaRodas(Catalogo.Item it, bool equipado)
        {
            switch (it.oferta)
            {
                case "retirar": case "sk_retirar": return "grátis";
                case "manobra":
                {
                    int v = Bk.equipadas.IndexOf(it.uid);
                    if (v >= 0) return $"{NomeVaga} {IdentificadorVaga(v)}";
                    if (Bike.Tem(Bk, it.uid)) return "na coleção";
                    if (it.nivel >= 2 && !Bike.AvancadasLiberadas(Bk)) return "bloqueada";
                    break;
                }
                case "sk_manobra":
                {
                    int v = Sk.equipadas.IndexOf(it.uid);
                    if (v >= 0) return $"{NomeVaga} {IdentificadorVaga(v)}";
                    if (SkateLoja.Tem(Sk, it.uid)) return "na coleção";
                    if (it.nivel >= 2 && !SkateLoja.AvancadasLiberadas(Sk)) return "bloqueada";
                    break;
                }
                case "peca":
                    if (Bike.NivelPeca(Bk, it.uid) >= it.nivel) return equipado ? "instalada" : "superada";
                    break;
                case "sk_peca":
                    if (SkateLoja.NivelPeca(Sk, it.uid) >= it.nivel) return equipado ? "instalada" : "superada";
                    break;
                default:
                    if (it.oferta == null || !(it.oferta.StartsWith("cor_") || it.oferta.StartsWith("sk_"))) return null;
                    if (equipado) return "atual";
                    break;
            }
            if (it.preco == 0 && it.precoRubis > 0) return $"{it.precoRubis} Rubis";
            if (it.preco == 0) return "grátis";
            return $"{it.preco} RC";
        }
    }
}
