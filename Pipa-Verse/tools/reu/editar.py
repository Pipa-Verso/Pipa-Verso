# aplica trechos exatos preservando BOM e fim de linha (CRLF/LF) de cada arquivo
import sys
def edit(p, a, b):
    raw=open(p,'rb').read(); bom=raw.startswith(b'\xef\xbb\xbf')
    s=raw.decode('utf-8-sig'); crlf='\r\n' in s
    if crlf: s=s.replace('\r\n','\n')
    assert s.count(a)==1, (p, s.count(a), a[:60])
    s=s.replace(a,b)
    if crlf: s=s.replace('\n','\r\n')
    open(p,'wb').write((b'\xef\xbb\xbf' if bom else b'')+s.encode('utf-8'))
edit('Pipa.cs', """        Vector3? noFixo;
        Vector3 eixoFixo = Vector3.right, sobraDir = Vector3.forward;""",
"""        /// <summary>11/11/2026 (réu): onde a enroscada está presa (o nó no poste/cabo); nulo = não está presa.</summary>
        public Vector3? PontoPreso => Enroscada ? noFixo : null;

        /// <summary>
        /// 11/11/2026 (réu, Eduardo: "consegue resgatá-la de volta do fio"): a linha do réu enroscou e o jogador puxa: o nó sai do
        /// cabo e vem com a linha do réu até <paramref name="no"/>; a pipa continua pendurada nele (gravidade, vento e sem atravessar
        /// o cenário, PassoEmbolada), com no máximo <paramref name="cordaMax"/> m de linha até o nó.
        /// </summary>
        public void PuxarNoPreso(Vector3 no, float cordaMax)
        {
            if (!Enroscada) return;
            noFixo = no;
            cordaAlvo = Mathf.Min(cordaAlvo, cordaMax);
            chaoSob = Physics.Raycast(no + Vector3.up * 0.2f, Vector3.down, out var h, 80f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore) ? h.point.y : no.y - 8f;
        }

        Vector3? noFixo;
        Vector3 eixoFixo = Vector3.right, sobraDir = Vector3.forward;""")
edit('PipasEnroscadas.cs', """        public static int Quantas => instancia != null ? instancia.presas.Count : 0;
""", """        public static int Quantas => instancia != null ? instancia.presas.Count : 0;

        /// <summary>11/11/2026 (réu): as penduradas agora (o jogo procura para qual o jogador está olhando).</summary>
        public static IReadOnlyList<Pipa> Todas => instancia != null ? (IReadOnlyList<Pipa>)instancia.presas : System.Array.Empty<Pipa>();
""")
edit('JogoDemo.cs', """            if (EsporteControla) { hud.Prompt(DicaEsporte); return; }                              // quadra/pelada: dica do esporte (16/10)
            var perto = InterativoDoE();   // 11/11/2026 (item 9): o mais próximo; no quarto do Prólogo, o que o jogador olha""",
"""            if (EsporteControla) { hud.Prompt(DicaEsporte); return; }                              // quadra/pelada: dica do esporte (16/10)
            if (ReuEmAndamento) { hud.Prompt(""); return; }                                      // 11/11/2026: jogando o réu (JogoReu.cs)
            var perto = InterativoDoE();   // 11/11/2026 (item 9): o mais próximo; no quarto do Prólogo, o que o jogador olha""")
edit('JogoDemo.cs', """            hud.Prompt(perto != null ? $"E  {perto.rotulo}" : "");
            if (perto != null && entrada.acoes.interact) perto.aoInteragir?.Invoke();""",
"""            if (perto == null && OferecerReu()) return;                                           // 11/11/2026: "E  jogar réu" olhando a pipa no fio
            hud.Prompt(perto != null ? $"E  {perto.rotulo}" : "");
            if (perto != null && entrada.acoes.interact) perto.aoInteragir?.Invoke();""")
