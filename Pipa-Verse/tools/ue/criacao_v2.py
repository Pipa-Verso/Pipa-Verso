# 14/10/2026 — gera a versão reorganizada da tela de criação (CriacaoGenies.cs) a partir da atual.
# Uso: python criacao_v2.py <entrada.cs> <saida.cs>
import io, sys
src, dst = sys.argv[1], sys.argv[2]
s = io.open(src, encoding='utf-8').read()

def troca(a, b, n=1):
    global s
    if a not in s:
        raise SystemExit('NAO ACHOU: ' + a[:90])
    s = s.replace(a, b, n)

# ---------- estado: sub-aba ----------
troca('        Aba aba = Aba.Corpo;\n        string categoriaRoupa = "Shirt";',
      '        Aba aba = Aba.Corpo;\n        string categoriaRoupa = "Shirt";\n        /// <summary>Sub-aba atual (14/10: cada aba tem as suas, todas visíveis em até duas fileiras).</summary>\n        string sub = "tipo";\n        readonly Dictionary<Aba, string> ultimaSub = new Dictionary<Aba, string>();')

troca('["Dress"] = "Vestidos", ["Shoes"] = "Tênis", ["Earrings"] = "Brincos",',
      '["Dress"] = "Vestidos", ["Shoes"] = "Sapatos", ["Earrings"] = "Brincos",')

# sub-abas de cada aba
troca('        readonly List<(string categoria, string nome)> categoriasRoupas = new List<(string, string)>();',
      '''        readonly List<(string categoria, string nome)> categoriasRoupas = new List<(string, string)>();

        /// <summary>Sub-abas de cada aba (id, rótulo). Roupas usa as categorias do catálogo.</summary>
        List<(string id, string nome)> SubAbas(Aba a)
        {
            switch (a)
            {
                case Aba.Corpo: return new List<(string, string)> { ("tipo", "Corpo"), ("medidas", "Medidas") };
                case Aba.Pele: return new List<(string, string)> { ("tom", "Tom de pele") };
                case Aba.Cabelo: return new List<(string, string)> { ("cabelo", "Cabelo"), ("cor_cabelo", "Cor do cabelo"), ("barba", "Barba"), ("cor_barba", "Cor da barba") };
                case Aba.Rosto: return new List<(string, string)> { ("cor_olhos", "Cor dos olhos"), ("cor_sobr", "Cor sobrancelha"), ("olhos", "Olhos"), ("sobrancelhas", "Sobrancelhas"), ("nariz", "Nariz"), ("boca", "Boca"), ("queixo", "Queixo") };
                default: return categoriasRoupas.Select(c => (c.categoria, c.nome)).ToList();
            }
        }

        // traços por sub-aba (ids do catálogo, AvatarFeatureStat do Genies)
        static readonly Dictionary<string, string[]> TracosDaSub = new Dictionary<string, string[]>
        {
            ["medidas"] = new[] { "Body_NeckThickness", "Body_ShoulderBroadness", "Body_ChestBustline", "Body_ArmsThickness", "Body_WaistThickness", "Body_BellyFullness", "Body_HipsThickness", "Body_HipSize", "Body_LegsThickness" },
            ["olhos"] = new[] { "Eyes_Size", "Eyes_VerticalPosition", "Eyes_Spacing", "Eyes_Rotation" },
            ["sobrancelhas"] = new[] { "EyeBrows_Thickness", "EyeBrows_Length", "EyeBrows_VerticalPosition", "EyeBrows_Spacing" },
            ["nariz"] = new[] { "Nose_Width", "Nose_Length", "Nose_VerticalPosition", "Nose_Tilt", "Nose_Projection" },
            ["boca"] = new[] { "Lips_Width", "Lips_Fullness", "Lips_VerticalPosition" },
            ["queixo"] = new[] { "Jaw_Width", "Jaw_Length" },
        };''')

# ---------- trocar a fileira rolável de chips por um bloco fixo (até 2 fileiras) ----------
a = s.index('            var chipsGo = new GameObject("chips_scroll"')
b = s.index('            // grade de opções (rolável)')
s = s[:a] + '''            // sub-abas: bloco fixo, em até duas fileiras, sempre todas visíveis (14/10: a fileira rolável escondia Sapatos etc.)
            chipsRoupa = UIUtil.Vazio(painel, "sub_abas");
            UIUtil.Ancorar(chipsRoupa, new Vector2(0, 1), new Vector2(20, -146), new Vector2(460, 66));
            foreach (var key in OrdemCategorias)
                categoriasRoupas.Add((key, NomesCategorias.TryGetValue(key, out var nome) ? nome : key));

''' + s[b:]

# grade: posição inicial e layout guardado
troca('            var gl = grade.gameObject.AddComponent<GridLayoutGroup>();', '            var gl = layoutGrade = grade.gameObject.AddComponent<GridLayoutGroup>();')
troca('        Text okTexto;\n        RectTransform areaGrade;', '        Text okTexto;\n        RectTransform areaGrade;\n        GridLayoutGroup layoutGrade;')

# ---------- MudarAba: monta as sub-abas e posiciona a grade ----------
a = s.index('        void MudarAba(Aba a)')
b = s.index('        // ------------------------------------------------------------ opções')
s = s[:a] + '''        void MudarAba(Aba a)
        {
            aba = a;
            foreach (var kv in botoesAba)
                if (kv.Value.targetGraphic is Image face) face.color = kv.Key == a ? Pv.Amarelo : Color.white;   // amarelo = aba ativa
            var subs = SubAbas(a);
            if (!ultimaSub.TryGetValue(a, out sub) || !subs.Any(x => x.id == sub)) sub = subs.Count > 0 ? subs[0].id : "";
            if (a == Aba.Roupas) categoriaRoupa = sub;
            MontarSubAbas(subs);
            zoomAlvo = a == Aba.Cabelo || a == Aba.Rosto ? 1f : 0f;
            Preencher();
        }

        readonly Dictionary<string, Button> botoesSub = new Dictionary<string, Button>();

        /// <summary>Sub-abas em até 2 fileiras de 6; com poucas, ficam mais largas. A grade começa logo abaixo.</summary>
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
            float topo = 146f + linhas * (altura + espaco) + 4f;
            if (areaGrade != null) { areaGrade.anchoredPosition = new Vector2(20, -topo); areaGrade.sizeDelta = new Vector2(460, 536f - topo); }
        }

        void MudarSub(string id)
        {
            sub = id; ultimaSub[aba] = id;
            if (aba == Aba.Roupas) categoriaRoupa = id;
            foreach (var kv in botoesSub) if (kv.Value.targetGraphic is Image face) face.color = kv.Key == id ? Pv.Amarelo : Pv.Creme;
            Preencher();
        }

''' + s[b:]

# ---------- PreencherAsync: conteúdo por sub-aba ----------
a = s.index('                switch (a)\n                {\n                    case Aba.Corpo:')
b = s.index('                }\n            }\n            catch (Exception e)\n            {\n                statusTexto.text = "não deu para mostrar as opções";')
s = s[:a] + '''                ModoGrade(TracosDaSub.ContainsKey(sub) ? 1 : 0);
                if (TracosDaSub.TryGetValue(sub, out var tracos))
                {
                    foreach (var id in tracos) if (cat.atributos.Any(x => x.id == id)) LinhaTraco(m, id);
                }
                else switch (sub)
                {
                    case "tipo":
                        genero = m.genero; corpo = m.tamanho;
                        foreach (var (g, nome) in new[] { ("Male", "Menino"), ("Female", "Menina"), ("Androgynous", "Neutro") })
                            CelulaTexto(nome, genero == g, () => { genero = g; Aplicar(() => m.DefinirCorpo(genero, corpo), Preencher); });
                        foreach (var (t, nome) in new[] { ("Skinny", "Magro"), ("Medium", "Médio"), ("Heavy", "Forte") })
                            CelulaTexto(nome, corpo == t, () => { corpo = t; Aplicar(() => m.DefinirCorpo(genero, corpo), Preencher); });
                        break;
                    case "tom":
                        if (Cores("Skin") == 0) statusTexto.text = "Nenhum tom de pele no catálogo.";
                        break;
                    case "cabelo":
                        foreach (var h in cat.Lista(TipoPeca.Cabelo, "Hair").OrderBy(x => x.nome))
                        {
                            var id = h.id;
                            CelulaIcone(Icone(h), h.nome, m.Vestida(id), () => Aplicar(() => m.Vestir(id), Preencher));
                        }
                        break;
                    case "cor_cabelo": Cores("Hair"); break;
                    case "barba":
                        CelulaTexto("Sem barba", !cat.Lista(TipoPeca.Barba).Any(b => m.Vestida(b.id)), () => Aplicar(() => m.TirarTipo(TipoPeca.Barba), Preencher));
                        foreach (var bb in cat.Lista(TipoPeca.Barba))
                        {
                            var id = bb.id;
                            CelulaIcone(Icone(bb), bb.nome, m.Vestida(id), () => Aplicar(() => m.Vestir(id), Preencher));
                        }
                        break;
                    case "cor_barba": Cores("FacialHair"); break;
                    case "cor_olhos": Cores("Eyes"); break;
                    case "cor_sobr": Cores("Eyebrow"); break;
                    default:   // roupas: sub = categoria
                        int total = 0;
                        // 14/10: as 24 roupas próprias antigas (coleções de exemplo do Genies, RoupaGeniesDef) não encaixam no esqueleto
                        // do catálogo próprio (ficam em pose T, sem textura): fora da criação até serem convertidas em peças do catálogo
                        if (m != null)
                            foreach (var w in cat.Lista(TipoPeca.Roupa, categoriaRoupa))
                            {
                                var id = w.id;
                                CelulaIcone(Icone(w), w.nome, m.Vestida(id), () => Aplicar(() =>
                                {
                                    LimparRoupaLocalDaCategoria(categoriaRoupa);
                                    if (m.Vestida(id)) m.Tirar(id); else m.Vestir(id);
                                }, Preencher));
                                total++;
                            }
                        if (total == 0) statusTexto.text = "Nenhuma peça nesta categoria.";
                        break;
''' + s[b:]

# ---------- linha com controle deslizante (substitui as 3 células por traço) ----------
a = s.index('        /// <summary>Um traço em 3 células: menos / normal / mais.</summary>')
b = s.index('        static readonly Dictionary<Texture2D, Sprite> sprites')
s = s[:a] + '''        /// <summary>Ícone das roupas próprias antigas (gerado no editor em Resources/AvatarProprio/IconesLocais/&lt;id&gt;).</summary>
        static Sprite IconeLocal(RoupaGeniesDef r)
        {
            var t = r != null ? Resources.Load<Texture2D>("AvatarProprio/IconesLocais/" + r.id) : null;
            if (t == null) return null;
            if (!sprites.TryGetValue(t, out var sp) || sp == null) sprites[t] = sp = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f));
            return sp;
        }


        /// <summary>0 = células 80×80 (cores, peças); 1 = linhas inteiras (controles deslizantes).</summary>
        void ModoGrade(int modo)
        {
            if (layoutGrade == null) return;
            layoutGrade.cellSize = modo == 1 ? new Vector2(440, 50) : new Vector2(80, 80);
            layoutGrade.spacing = modo == 1 ? new Vector2(0, 8) : new Vector2(10, 10);
        }

        /// <summary>Um traço numa linha: nome, "−", controle deslizante de −1 a +1 e "+". Muda o corpo ao vivo enquanto arrasta.</summary>
        void LinhaTraco(AvatarMontado m, string id)
        {
            var nome = NomesTracos.TryGetValue(id, out var n) ? n : id;
            m.atributos.TryGetValue(id, out var v);
            var linha = new GameObject("traco_" + id, typeof(RectTransform), typeof(Image));
            linha.transform.SetParent(grade, false);
            var fundo = linha.GetComponent<Image>(); fundo.sprite = Pv.Redondo(); fundo.type = Image.Type.Sliced; fundo.pixelsPerUnitMultiplier = 48f / 16f; fundo.color = Color.white;
            var sombra = linha.AddComponent<Shadow>(); sombra.effectColor = Pv.Sombra; sombra.effectDistance = new Vector2(0, -3);
            var rotulo = Pv.Texto(linha.transform, "nome", nome, 15, Pv.Tinta, TextAnchor.MiddleLeft, true);
            UIUtil.Ancorar(rotulo.rectTransform, new Vector2(0, 0.5f), new Vector2(14, 0), new Vector2(150, 40));
            var menos = Pv.Texto(linha.transform, "menos", "−", 18, Pv.Mudo, TextAnchor.MiddleCenter, true);
            UIUtil.Ancorar(menos.rectTransform, new Vector2(0, 0.5f), new Vector2(166, 0), new Vector2(20, 40));
            var mais = Pv.Texto(linha.transform, "mais", "+", 18, Pv.Mudo, TextAnchor.MiddleCenter, true);
            UIUtil.Ancorar(mais.rectTransform, new Vector2(0, 0.5f), new Vector2(408, 0), new Vector2(20, 40));
            // controle deslizante no visual Pipaverso: trilho creme, preenchimento amarelo a partir do meio, botão branco
            var sgo = new GameObject("deslizante", typeof(RectTransform));
            sgo.transform.SetParent(linha.transform, false);
            UIUtil.Ancorar((RectTransform)sgo.transform, new Vector2(0, 0.5f), new Vector2(190, 0), new Vector2(214, 24));   // altura = largura do botão (redondo)
            var trilho = Pv.Arredondado(sgo.transform, "trilho", Pv.Creme, 7f);
            UIUtil.Ancorar(trilho.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(214, 12));
            var meio = UIUtil.Imagem(sgo.transform, "meio", null, Pv.Mudo);
            UIUtil.Ancorar(meio.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(2, 16));
            var areaPegador = UIUtil.Vazio(sgo.transform, "area");
            UIUtil.Esticar(areaPegador); areaPegador.offsetMin = new Vector2(11, 0); areaPegador.offsetMax = new Vector2(-11, 0);
            // o Slider estica a altura do "handleRect": o círculo fica num filho de tamanho fixo (24×24), sempre redondo
            var alca = UIUtil.Vazio(areaPegador, "alca"); alca.sizeDelta = new Vector2(24, 0);
            var pegador = UIUtil.Imagem(alca, "pegador", UIUtil.Circulo(), Color.white);
            UIUtil.Ancorar(pegador.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(24, 24));
            var sombraP = pegador.gameObject.AddComponent<Shadow>(); sombraP.effectColor = Pv.Sombra; sombraP.effectDistance = new Vector2(0, -2);
            var borda = pegador.gameObject.AddComponent<Outline>(); borda.effectColor = Pv.Amarelo; borda.effectDistance = new Vector2(2, -2);
            var sl = sgo.AddComponent<Slider>();
            sl.targetGraphic = pegador; sl.handleRect = alca; sl.direction = Slider.Direction.LeftToRight;
            sl.minValue = -1f; sl.maxValue = 1f; sl.SetValueWithoutNotify(Mathf.Clamp(v, -1f, 1f));
            sl.onValueChanged.AddListener(x =>
            {
                if (Mathf.Abs(x) < 0.06f) x = 0f;   // encaixa no normal
                Aplicar(() => m.DefinirAtributo(id, x));
            });
        }

''' + s[b:]

# Aleatório: cabelo de qualquer um da categoria Hair
troca('                var cabelo = Um(cat.Lista(TipoPeca.Cabelo).Where(EhCabelo).ToList());', '                var cabelo = Um(cat.Lista(TipoPeca.Cabelo, "Hair").ToList());')

# documentação
troca('A lógica não mudou.\n    /// </summary>',
      'A lógica não mudou.\n    /// 14/10/2026 (Eduardo: "cheio de bug e completamente desorganizado"): cada aba tem sub-abas sempre visíveis (até duas\n    /// fileiras: Roupas mostra as 12 categorias, inclusive Sapatos); traços do corpo e do rosto em controles deslizantes\n    /// por grupo (Medidas, Olhos, Sobrancelhas, Nariz, Boca, Queixo); Cabelo separado de Barba e das cores.\n    /// </summary>')

io.open(dst, 'w', encoding='utf-8').write(s)
print('ok', len(s))
