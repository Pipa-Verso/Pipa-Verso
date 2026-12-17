# 31/10/2026 — abas Masculino/Feminino no guarda-roupa (CriacaoGenies.cs), editando a cópia em cs/novo.
import os
os.chdir(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'novo'))


def ed(p, pares, bom):
    t = open(p, 'rb').read().decode('utf-8-sig'); crlf = '\r\n' in t; t = t.replace('\r\n', '\n')
    for a, b in pares:
        assert t.count(a) == 1, (p, a[:70]); t = t.replace(a, b)
    if crlf: t = t.replace('\n', '\r\n')
    open(p, 'wb').write((b'\xef\xbb\xbf' if bom else b'') + t.encode('utf-8')); print(p, 'ok')


ed('CriacaoGenies.cs', [
('''        static readonly string[] OrdemCategorias = { "Shirt", "Hoodie", "Jacket", "Pants", "Shorts", "Skirt", "Dress", "Shoes", "Earrings", "Glasses", "Hat", "Mask" };''',
'''        // 31/10/2026: + Luvas (luvas e munhequeiras), Meias (meião e polainas) e Cinto, das roupas das meninas
        static readonly string[] OrdemCategorias = { "Shirt", "Hoodie", "Jacket", "Pants", "Shorts", "Skirt", "Dress", "Shoes", "Meias", "Luvas", "Cinto", "Earrings", "Glasses", "Hat", "Mask" };'''),
('''            ["Glasses"] = "Óculos", ["Hat"] = "Chapéus", ["Mask"] = "Máscaras",
        };''', '''            ["Glasses"] = "Óculos", ["Hat"] = "Chapéus", ["Mask"] = "Máscaras",
            ["Luvas"] = "Luvas", ["Meias"] = "Meias", ["Cinto"] = "Cintos",
        };

        // 31/10/2026 (Eduardo: "uma aba masculino e feminino para separar as roupas", loja e guarda-roupa): na aba Roupas, uma
        // fileira Masculino | Feminino acima das categorias. Abre na do corpo do avatar; depois que o jogador escolhe uma, ela fica
        // até fechar. Peças unissex aparecem nas duas; só aparecem as categorias que têm peça na aba escolhida.
        bool? abaPublicoEscolhida;
        readonly Dictionary<bool, Button> botoesPublico = new Dictionary<bool, Button>();
        bool AbaMasculina
        {
            get
            {
                if (abaPublicoEscolhida.HasValue) return abaPublicoEscolhida.Value;
                var m = avatar != null ? avatar.Montado : null;
                return m != null ? m.Masculino : genero == "Male";
            }
        }
        bool NaAbaPublico(EntradaCatalogo e) => Publico.NaAba(e.publico, AbaMasculina);'''),
('''                default: return categoriasRoupas.Select(c => (c.categoria, c.nome)).ToList();''',
'''                default:
                    // 31/10/2026: só as categorias com peça na aba Masculino/Feminino atual (todas, se o catálogo não responder)
                    var cat = CatalogoAvatar.Instancia;
                    var com = cat == null ? categoriasRoupas : categoriasRoupas.Where(c => cat.Lista(TipoPeca.Roupa, c.categoria).Any(NaAbaPublico)).ToList();
                    return (com.Count > 0 ? com : categoriasRoupas).Select(c => (c.categoria, c.nome)).ToList();'''),
('''            catalogoNaCima = catalogoNaBaixo = false;
            if (!barbearia) SincronizarVagasDeFora();''', '''            catalogoNaCima = catalogoNaBaixo = false;
            abaPublicoEscolhida = null;   // 31/10/2026: a aba Masculino/Feminino volta a seguir o corpo do avatar
            if (!barbearia) SincronizarVagasDeFora();'''),
('''        /// <summary>Sub-abas em até 2 fileiras de 6; com poucas, ficam mais largas. A grade começa logo abaixo.</summary>
        void MontarSubAbas(List<(string id, string nome)> subs)
        {
            for (int i = chipsRoupa.childCount - 1; i >= 0; i--) Destroy(chipsRoupa.GetChild(i).gameObject);
            botoesSub.Clear();
            int porLinha = subs.Count <= 4 ? Mathf.Max(1, subs.Count) : (subs.Count + 1) / 2;
            int linhas = subs.Count == 0 ? 0 : (subs.Count + porLinha - 1) / porLinha;
            const float largura = 460f, espaco = 6f, altura = 30f;
            float w = Mathf.Min(150f, (largura - espaco * (porLinha - 1)) / porLinha);
            for (int i = 0; i < subs.Count; i++)
            {
                var (id, nome) = subs[i];
                // sempre criado em creme (texto escuro); a escolhida só troca o fundo para amarelo, como as abas principais
                var b = Pv.Botao(chipsRoupa, "sub_" + id, nome, Pv.Creme, () => MudarSub(id), w, altura, 13);
                if (id == sub && b.targetGraphic is Image fc) fc.color = Pv.Amarelo;
                UIUtil.Ancorar((RectTransform)b.transform, new Vector2(0, 1), new Vector2((i % porLinha) * (w + espaco), -(i / porLinha) * (altura + espaco)), new Vector2(w, altura));
                botoesSub[id] = b;
            }
            float topo = 146f + linhas * (altura + espaco) + 4f;''', '''        /// <summary>
        /// Sub-abas em até 2 fileiras de 6; com poucas, ficam mais largas. A grade começa logo abaixo.
        /// 31/10/2026: na aba Roupas, a 1ª fileira é Masculino | Feminino, e as categorias (até 15) vão em fileiras de no máximo 6.
        /// </summary>
        void MontarSubAbas(List<(string id, string nome)> subs)
        {
            for (int i = chipsRoupa.childCount - 1; i >= 0; i--) Destroy(chipsRoupa.GetChild(i).gameObject);
            botoesSub.Clear(); botoesPublico.Clear();
            const float largura = 460f, espaco = 6f, altura = 30f;
            int linha0 = 0;
            if (aba == Aba.Roupas)
            {
                linha0 = 1;
                float wp = (largura - espaco) / 2f;
                foreach (var (masc, nome) in new[] { (true, "Masculino"), (false, "Feminino") })
                {
                    var b = Pv.Botao(chipsRoupa, "publico_" + nome, nome, Color.white, () => MudarPublico(masc), wp, altura, 15);
                    if (masc == AbaMasculina && b.targetGraphic is Image fp) fp.color = Pv.Amarelo;   // amarelo = aba ativa, como as abas principais
                    UIUtil.Ancorar((RectTransform)b.transform, new Vector2(0, 1), new Vector2(masc ? 0f : wp + espaco, 0f), new Vector2(wp, altura));
                    botoesPublico[masc] = b;
                }
            }
            int porLinha = subs.Count <= 4 ? Mathf.Max(1, subs.Count) : (subs.Count + 1) / 2;
            if (aba == Aba.Roupas && porLinha > 6) { int nl = (subs.Count + 5) / 6; porLinha = (subs.Count + nl - 1) / nl; }
            int linhas = subs.Count == 0 ? 0 : (subs.Count + porLinha - 1) / porLinha;
            float w = Mathf.Min(150f, (largura - espaco * (porLinha - 1)) / porLinha);
            for (int i = 0; i < subs.Count; i++)
            {
                var (id, nome) = subs[i];
                // sempre criado em creme (texto escuro); a escolhida só troca o fundo para amarelo, como as abas principais
                var b = Pv.Botao(chipsRoupa, "sub_" + id, nome, Pv.Creme, () => MudarSub(id), w, altura, 13);
                if (id == sub && b.targetGraphic is Image fc) fc.color = Pv.Amarelo;
                UIUtil.Ancorar((RectTransform)b.transform, new Vector2(0, 1), new Vector2((i % porLinha) * (w + espaco), -(linha0 + i / porLinha) * (altura + espaco)), new Vector2(w, altura));
                botoesSub[id] = b;
            }
            float topo = 146f + (linha0 + linhas) * (altura + espaco) + 4f;'''),
('''        void MudarSub(string id)
        {''', '''        /// <summary>31/10/2026: troca a aba Masculino/Feminino das roupas (as categorias sem peça na aba somem).</summary>
        void MudarPublico(bool masculina)
        {
            abaPublicoEscolhida = masculina;
            MudarAba(Aba.Roupas);
        }

        void MudarSub(string id)
        {'''),
('''                            foreach (var w in cat.Lista(TipoPeca.Roupa, categoriaRoupa))
                            {''', '''                            foreach (var w in cat.Lista(TipoPeca.Roupa, categoriaRoupa))
                            {
                                if (!NaAbaPublico(w)) continue;   // 31/10/2026: aba Masculino/Feminino'''),
('''                    var w = Um(cat.Lista(TipoPeca.Roupa, c).ToList());''',
'''                    var w = Um(cat.Lista(TipoPeca.Roupa, c).Where(x => Publico.NaAba(x.publico, m.Masculino)).ToList());   // 31/10/2026: roupa do corpo sorteado'''),
], False)
