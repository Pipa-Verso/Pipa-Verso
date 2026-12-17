import os
os.chdir(os.path.join(os.path.dirname(os.path.abspath(__file__)), "novo"))
s = ""


def rep(a, b, n=1):
    global s
    assert s.count(a) == n, (s.count(a), a[:70])
    s = s.replace(a, b)


p = 'Inventario.cs'; s = open(p, encoding='utf-8-sig').read()
rep('''        public System.Func<bool> emBatalha;''', '''        public System.Func<bool> emBatalha;
        /// <summary>Bicicletaria: retirar a bike largada pela cidade (grátis) e se ela está longe (o Jogo responde).</summary>
        public System.Func<(bool ok, string msg)> retirarBike;
        public System.Func<bool> bikeLargada;
        EstadoBike Bk => estado.bike;
        /// <summary>Vaga escolhida para trocar quando as quatro estão ocupadas.</summary>
        int vagaTroca = 3;''')
rep('''loja == "roupas" ? "Reelo Wear · roupas e bags" : "Barbearia da Quebrada";''', '''loja == "roupas" ? "Reelo Wear · roupas e bags" : loja == "bicicletaria" ? "Bicicletaria · manobras e visual" : "Barbearia da Quebrada";''')
rep('''                : loja == "pipas" ? "Peças, linhas e carretéis níveis 1–4 (comércio da Vila). Compra com Reelo Coins ou Reelo Rubi."''', '''                : loja == "pipas" ? "Peças, linhas e carretéis níveis 1–4 (comércio da Vila). Compra com Reelo Coins ou Reelo Rubi."
                : loja == "bicicletaria" ? Vagas()''')
rep('''            if (modoLoja == "pipas") itens.AddRange(OfertasPipas());''', '''            if (modoLoja == "pipas") itens.AddRange(OfertasPipas());
            if (modoLoja == "bicicletaria") { itens.AddRange(OfertasBike()); return itens; }''')
rep('''        List<Equip.OfertaBau> ofertasBau;''', '''        // ------------------------------------------------------------ bicicletaria (16/10/2026, Bíblia P1)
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
                l.Add(new Catalogo.Item { id = "bk_m_" + m.id, oferta = "manobra", tipo = "bike", eqTipo = $"{Bk.corQuadro}|{Bk.corPneu}", nome = m.nome,
                    nivel = System.Array.IndexOf(new[] { "gratuita", "basica", "avancada", "lendaria" }, m.categoria), preco = r ? 0 : p, precoRubis = r ? p : 0,
                    uid = m.id, descricao = $"{m.apelido} · {m.terreno} · {Bike.NomeCategoria(m.categoria)}. {m.descricao}" });
            }
            foreach (var c in Bike.CoresQuadro)
                l.Add(new Catalogo.Item { id = "bk_q_" + c.id, oferta = "cor_quadro", tipo = "bike", eqTipo = $"{c.id}|{Bk.corPneu}", uid = c.id, cor = c.cor,
                    nome = "Quadro " + c.nome, preco = Bike.PRECO_COR_QUADRO, descricao = "Pinta o quadro. A prévia é grátis; cada troca confirmada custa 50 Reelo Coins, mesmo voltando a uma cor de antes." });
            foreach (var c in Bike.CoresPneu)
                l.Add(new Catalogo.Item { id = "bk_p_" + c.id, oferta = "cor_pneu", tipo = "bike", eqTipo = $"{Bk.corQuadro}|{c.id}", uid = c.id, cor = c.cor,
                    nome = "Pneus " + c.nome, preco = Bike.PRECO_COR_PNEU, descricao = "Troca a cor dos dois pneus. A prévia é grátis; cada troca confirmada custa 50 Reelo Coins." });
            return l;
        }

        void DetalheBike(Catalogo.Item it)
        {
            mensagem.text = Vagas();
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

        List<Equip.OfertaBau> ofertasBau;''')
rep('''        void DetalheEq(Catalogo.Item it)
        {''', '''        void DetalheEq(Catalogo.Item it)
        {
            if (modoLoja == "bicicletaria") { DetalheBike(it); return; }''')
rep('''            if (it.oferta == "vender") return it.preco > 0 ? $"vende {it.preco} RC" : "não vende";''', '''            if (it.oferta == "vender") return it.preco > 0 ? $"vende {it.preco} RC" : "não vende";
            if (it.oferta == "retirar") return "grátis";
            if (it.oferta == "manobra")
            {
                int v = Bk.equipadas.IndexOf(it.uid);
                if (v >= 0) return $"vaga {v + 1}";
                if (Bike.Tem(Bk, it.uid)) return "na coleção";
                if (it.nivel >= 2 && !Bike.AvancadasLiberadas(Bk)) return "bloqueada";
            }
            if ((it.oferta == "cor_quadro" || it.oferta == "cor_pneu") && equipado) return "atual";''')
rep('''            if (!string.IsNullOrEmpty(it.uid) && string.IsNullOrEmpty(it.oferta)) return Equip.Equipado(Eq, Equip.De(Eq, it.uid));
            if (it.tipo == "skin")''', '''            if (!string.IsNullOrEmpty(it.uid) && string.IsNullOrEmpty(it.oferta)) return Equip.Equipado(Eq, Equip.De(Eq, it.uid));
            if (it.oferta == "manobra") return Bike.Equipada(Bk, it.uid);
            if (it.oferta == "cor_quadro") return Bk.corQuadro == it.uid || (Bk.corQuadro == "" && it.uid == "azul");
            if (it.oferta == "cor_pneu") return Bk.corPneu == it.uid || (Bk.corPneu == "" && it.uid == "preto");
            if (it.tipo == "skin")''')
open(p, 'w', encoding='utf-8-sig').write(s)

p = 'VitrinePrevia.cs'; s = open(p, encoding='utf-8-sig').read()
rep('''                case "visual":
                    g = CriarPersonagem(it);
                    break;''', '''                case "visual":
                    g = CriarPersonagem(it);
                    break;
                case "bike":
                    g = CriarBike(it);
                    break;''')
rep('''        GameObject CriarPersonagem(Catalogo.Item it)''', '''        /// <summary>Bicicletaria: cópia da bike do jogador com as cores do cartão (prévia grátis; eqTipo = "quadro|pneu").</summary>
        static GameObject CriarBike(Catalogo.Item it)
        {
            var orig = GameObject.Find(PipaVerse.Jogo.NOME_BIKE_JOGADOR) ?? GameObject.Find("BMX_Azul_inicio");
            if (orig == null) return null;
            var g = Instantiate(orig);
            g.SetActive(false);
            foreach (var c in g.GetComponentsInChildren<Collider>(true)) DestroyImmediate(c);
            foreach (var b in g.GetComponentsInChildren<MonoBehaviour>(true)) DestroyImmediate(b);
            g.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            g.SetActive(true);
            var cores = (it.eqTipo ?? "").Split('|');
            PipaVerse.Jogo.AplicarVisualBike(g, cores.Length > 0 ? cores[0] : "", cores.Length > 1 ? cores[1] : "");
            return g;
        }

        GameObject CriarPersonagem(Catalogo.Item it)''')
open(p, 'w', encoding='utf-8-sig').write(s)
print('ok')
