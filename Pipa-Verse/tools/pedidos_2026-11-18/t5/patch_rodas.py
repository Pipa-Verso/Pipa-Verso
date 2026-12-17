import sys
p = sys.argv[1]; s = open(p, encoding="utf-8").read()
def rep(a, b, n=1):
    global s
    assert s.count(a) == n, (a[:90], s.count(a)); s = s.replace(a, b)
rep('''        /// <summary>17/10/2026: a Reelo Pipas também vende manobras (abas "Pipas e peças" e "Manobras").</summary>
        static readonly string[] AbasPipas = { "loja", "manobras" };
        static readonly string[] NomesAbasPipas = { "Pipas e peças", "Manobras" };''',
'''        /// <summary>
        /// 17/10/2026: a Reelo Pipas também vende manobras. 18/11/2026 (T5, Eduardo: "essa loja deveria estar tudo separada, baú na
        /// opção baú, carretel na opção carretel"): uma aba por categoria em vez de "Pipas e peças" com tudo misturado.
        /// </summary>
        static readonly string[] AbasPipas = { "pipas", "baus", "carreteis", "linhas", "pecas", "manobras" };
        static readonly string[] NomesAbasPipas = { "Pipas", "Baús", "Carretéis", "Linhas", "Peças", "Manobras" };
        /// <summary>18/11/2026 (T5): seis abas na largura do painel da cena (570 px úteis): 88 px cada, 7 px entre elas.</summary>
        const float LarguraAbaPipas = 88f, PassoAbaPipas = 95f;''')
rep('''                var b = Pv.Botao(painel, "abaPipas_" + a, NomesAbasPipas[i], Pv.Papel, () => { aba = a; selecionado = null; ultimaMsg = null; Redesenhar(); rolar.verticalNormalizedPosition = 1f; }, 150, 34, 15);''',
'''                var b = Pv.Botao(painel, "abaPipas_" + a, NomesAbasPipas[i], Pv.Papel, () => { aba = a; selecionado = null; ultimaMsg = null; Redesenhar(); rolar.verticalNormalizedPosition = 1f; }, (int)LarguraAbaPipas, 34, 14);''')
rep('''                UIUtil.Ancorar((RectTransform)b.transform, new Vector2(0, 1), new Vector2(20 + i * 158, topo - 2), new Vector2(150, 34));
                ((Image)b.targetGraphic).color = AbasPipas[i] == aba ? Pv.Amarelo : Pv.Papel;''',
'''                UIUtil.Ancorar((RectTransform)b.transform, new Vector2(0, 1), new Vector2(20 + i * PassoAbaPipas, topo - 2), new Vector2(LarguraAbaPipas, 34));
                ((Image)b.targetGraphic).color = AbasPipas[i] == aba ? Pv.Amarelo : Pv.Papel;''')
open(p, "w", encoding="utf-8").write(s); print("ok")
