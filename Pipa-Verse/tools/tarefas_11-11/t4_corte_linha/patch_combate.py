# 11/11/2026 tarefa 4: aplica o cruzamento-preso-até-o-corte no CombateLinha.cs de novo/ (a partir da cópia de antes/)
import io, os, sys
base = os.path.dirname(os.path.abspath(__file__))
src = sys.argv[1] if len(sys.argv) > 1 else os.path.join(base, 'antes', 'CombateLinha.cs')
dst = sys.argv[2] if len(sys.argv) > 2 else os.path.join(base, 'novo', 'CombateLinha.cs')
s = io.open(src, encoding='utf-8').read()

def rep(a, b):
    global s
    n = s.count(a)
    if n != 1:
        sys.exit('trecho achado %d vezes: %r' % (n, a[:80]))
    s = s.replace(a, b)

rep("""    /// </list>
    /// </para>
    /// </summary>
    public class CombateLinha""", """    /// </list>
    /// </para>
    /// <para>
    /// 11/11/2026 (Eduardo, tarefa 4: "as linhas se cruzam e ... elas se separam sem ninguém ser cortado"): linhas que se CRUZAM
    /// ficam presas até uma ser cortada — nunca se descruzam sozinhas. Cada par cruzado (em que pelo menos uma pode ser cortada)
    /// entra no registro de cruzados e só sai pelo corte. Quem perde é decidido pela mesma regra de sempre (<see cref="Contato"/>:
    /// cerol × serrando + vantagem de quem está por cima; quem tem canCutLines corta quem tem canBeCut); o desgaste continua valendo
    /// e, se não acabar antes, o corte acontece: em <see cref="AjustesCorteLinha.tempoMaxCruzado"/> s; na hora em que o nó escorrega
    /// para fora da ponta; na hora em que as linhas se afastam (<see cref="AjustesCorteLinha.distSeparar"/>); na hora em que um dos
    /// dois recolhe (F / chuva = serrar). No mesmo passo do corte toca o "tec" da linha arrebentando no ponto do cruzamento
    /// (<see cref="Audio.SomLinhaCortando"/>). Par em que nenhuma pode ser cortada (rodadas de missão com o corte desligado) segue
    /// como antes (encosta, engata e solta na <see cref="janelaEngate"/>).
    /// </para>
    /// </summary>
    public class CombateLinha""")

rep("""        public float janelaEngate = 3f;""", """        public float janelaEngate = 3f;
        /// <summary>11/11/2026 (tarefa 4): números do cruzamento que sempre corta e do som (nulo = <see cref="AjustesCorteLinha.Atual"/>,
        /// lido na primeira atualização; o teste em modo de edição passa os seus).</summary>
        public AjustesCorteLinha ajustes;
        AjustesCorteLinha Aj => ajustes ??= AjustesCorteLinha.Atual;""")

rep("""            public bool enganchou;
        }""", """            public bool enganchou;
            /// <summary>11/11/2026 (tarefa 4): ponto do cruzamento (onde toca o som da linha arrebentando).</summary>
            public Vector3 ponto;
            /// <summary>11/11/2026 (tarefa 4): o corte veio do cruzamento preso (tempo máximo, separação, nó na ponta, recolher), não do desgaste.</summary>
            public bool forcado;
        }

        // ------------------------------------------------ 11/11/2026 (tarefa 4): cruzamentos presos até o corte
        /// <summary>Um par de linhas cruzadas: <c>top</c> por cima, <c>baixo</c> por baixo (a que engata no nó).</summary>
        class Cruz
        {
            public Pipa top, baixo;
            public float t, fTop, fBaixo;
            public Vector3 ponto;
            public bool fim;
        }
        readonly Dictionary<(Pipa, Pipa), Cruz> cruzados = new Dictionary<(Pipa, Pipa), Cruz>();
        readonly List<Cruz> cruzLista = new List<Cruz>(), cruzDesligar = new List<Cruz>();
        readonly Vector3[] cruzA = new Vector3[AMOSTRAS], cruzB = new Vector3[AMOSTRAS];
        static (Pipa, Pipa) Chave(Pipa a, Pipa b)
        {
            int ha = System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(a), hb = System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(b);
            return ha <= hb ? (a, b) : (b, a);
        }
        /// <summary>Quantos pares estão cruzados agora (presos, esperando o corte).</summary>
        public int Cruzamentos => cruzados.Count;
        /// <summary>Esta pipa está num cruzamento preso (o Missao a mantém no combate mesmo longe/fora da tela).</summary>
        public bool Cruzada(Pipa k)
        {
            if (k == null || cruzados.Count == 0) return false;
            foreach (var c in cruzados.Values) if (c.top == k || c.baixo == k) return true;
            return false;
        }
        /// <summary>Cortes feitos por esta instância (desgaste + forçados) e quantos cruzamentos acabaram SEM corte (uma das pipas
        /// saiu do ar por fora do combate: guardada ao entrar numa loja, enroscada no poste). Diagnóstico/teste.</summary>
        public int Cortes { get; private set; }
        public int SaidasSemCorte { get; private set; }
        /// <summary>
        /// O cruzamento tem que acabar em corte quando algum corte é permitido: uma pode cortar a outra (canCutLines × canBeCut), ou as
        /// duas podem ser cortadas (molecada dos bairros entre si: ninguém tem canCutLines, perde a mais fraca). Quem não pode ser
        /// cortado nem cortar (crianças da vila no desafio, rodadas com o corte desligado) segue como antes.
        /// </summary>
        static bool Cruzavel(Pipa a, Pipa b) => (a.canCutLines && b.canBeCut) || (b.canCutLines && a.canBeCut) || (a.canBeCut && b.canBeCut);""")

rep("""                    var par = (ka, kb);
                    // engarranchadas: o nó escorrega, solta na janela/na ponta; enquanto isso as linhas se desgastam
                    if (kb.EngateEm == ka) { porCima[par] = 1; vistos.Add(par); Engatadas(dt, ka, kb); continue; }
                    if (ka.EngateEm == kb) { porCima[par] = -1; vistos.Add(par); Engatadas(dt, kb, ka); continue; }""",
"""                    var par = (ka, kb);
                    // 11/11/2026 (tarefa 4): par cruzado já foi tratado em PassoCruzados (só sai pelo corte)
                    if (cruzados.TryGetValue(Chave(ka, kb), out var cz)) { porCima[par] = cz.top == ka ? 1 : -1; vistos.Add(par); continue; }
                    // engarranchadas: o nó escorrega, solta na janela/na ponta; enquanto isso as linhas se desgastam
                    // (11/11/2026: engatadas por outro combate e cortáveis entram no cruzamento preso)
                    if (kb.EngateEm == ka) { porCima[par] = 1; vistos.Add(par); Engatadas(dt, ka, kb, Cruzavel(ka, kb) ? Registrar(ka, kb, kb.engateFracao, 0.5f, kb.NoDoEngate) : null); continue; }
                    if (ka.EngateEm == kb) { porCima[par] = -1; vistos.Add(par); Engatadas(dt, kb, ka, Cruzavel(ka, kb) ? Registrar(kb, ka, ka.engateFracao, 0.5f, ka.NoDoEngate) : null); continue; }""")

rep("""            PM_Pares.Begin();
            for (int i = 0; i < kites.Length; i++)""", """            PM_Pares.Begin();
            PassoCruzados(dt);
            for (int i = 0; i < kites.Length; i++)""")

rep("""                    float fTop = cima > 0 ? fa : fb, fBaixo = cima > 0 ? fb : fa;
                    // 03/11/2026""", """                    float fTop = cima > 0 ? fa : fb, fBaixo = cima > 0 ? fb : fa;
                    // 11/11/2026 (tarefa 4): cruzou = preso até o corte (engata no nó mesmo com a dobra grande; sem nó, fica no registro)
                    if (Cruzavel(top, baixo))
                    {
                        var cr = Registrar(top, baixo, fTop, fBaixo, (pa + pb) * 0.5f);
                        if (baixo.EngateEm == null && baixo.Engatar(top, fTop, true)) { Engatadas(dt, top, baixo, cr); continue; }
                        Contato(dt, top, baixo, fTop, fBaixo, Tangente(top, fTop), Tangente(baixo, fBaixo), 0f, cr.ponto);
                        continue;
                    }
                    // 03/11/2026""")

rep("""                    var tTop = Tangente(top, fTop); var tBaixo = Tangente(baixo, fBaixo);
                    Contato(dt, top, baixo, fTop, fBaixo, tTop, tBaixo, 0f);""", """                    var tTop = Tangente(top, fTop); var tBaixo = Tangente(baixo, fBaixo);
                    Contato(dt, top, baixo, fTop, fBaixo, tTop, tBaixo, 0f, (pa + pb) * 0.5f);""")

rep("""        void Engatadas(float dt, Pipa top, Pipa baixo)
        {
            float deslize = Deslizar(dt, top, baixo, out var tTop);
            if (baixo.engateT > janelaEngate || baixo.engateFracao <= fimDoNo || baixo.engateFracao >= 1f - fimDoNo)
            {""", """        void Engatadas(float dt, Pipa top, Pipa baixo, Cruz c = null)
        {
            float deslize = Deslizar(dt, top, baixo, out var tTop);
            bool naPonta = baixo.engateFracao <= fimDoNo || baixo.engateFracao >= 1f - fimDoNo;
            if (c != null)
            {
                // 11/11/2026 (tarefa 4): preso até o corte — o nó escorregar para fora da ponta é a linha arrebentando ali
                var noC = baixo.NoDoEngate;
                float b1 = Vector3.Distance(baixo.Ancora, noC), b2 = Vector3.Distance(noC, baixo.position);
                c.fTop = baixo.engateFracao; c.fBaixo = b1 / Mathf.Max(0.01f, b1 + b2); c.ponto = noC;
                if (naPonta) { Forcar(c); return; }
            }
            else if (baixo.engateT > janelaEngate || naPonta)
            {""")

rep("""            Contato(dt, top, baixo, baixo.engateFracao, fBaixo, tTop, tBaixo, deslize);
        }""", """            Contato(dt, top, baixo, baixo.engateFracao, fBaixo, tTop, tBaixo, deslize, no);
        }""")

rep("""        void Contato(float dt, Pipa top, Pipa baixo, float fTop, float fBaixo, Vector3 tTop, Vector3 tBaixo, float deslize)
        {""", """        void Contato(float dt, Pipa top, Pipa baixo, float fTop, float fBaixo, Vector3 tTop, Vector3 tBaixo, float deslize, Vector3 ponto)
        {""")

rep("""            if (l.lineWear >= 1f)
            {
                l.Cortar(fL);
                // 03/11/2026 (item 10): por cima corta e avoa; por baixo (quem perdeu estava em cima) às vezes engancha um tempo
                bool engancha = l == top && chanceEnganche > 0f && Random.value < chanceEnganche;
                if (engancha) l.PermitirEnganche(Random.Range(tempoEngancheMin, Mathf.Max(tempoEngancheMin, tempoEngancheMax)));
                Desligar(l);
                eventos.Add(new Evento { corte = true, loser = l, winner = w, fracaoVencedor = fW, enganchou = engancha });
            }
            else eventos.Add(new Evento { corte = false });
        }""", """            if (l.lineWear >= 1f) Arrebentar(top, baixo, topGanha, fTop, fBaixo, ponto, false);
            else eventos.Add(new Evento { corte = false });
        }

        /// <summary>
        /// 11/11/2026 (tarefa 4): a linha de quem perdeu arrebenta (desgaste ou cruzamento preso): corta, às vezes engancha (só a
        /// cortada por baixo, item 10), sai de todo contato, gera o evento e toca o "tec" no ponto do cruzamento, no mesmo passo.
        /// </summary>
        void Arrebentar(Pipa top, Pipa baixo, bool topGanha, float fTop, float fBaixo, Vector3 ponto, bool forcado)
        {
            var w = topGanha ? top : baixo; var l = topGanha ? baixo : top;
            float fW = topGanha ? fTop : fBaixo, fL = topGanha ? fBaixo : fTop;
            l.Cortar(fL);
            // 03/11/2026 (item 10): por cima corta e avoa; por baixo (quem perdeu estava em cima) às vezes engancha um tempo
            bool engancha = l == top && chanceEnganche > 0f && Random.value < chanceEnganche;
            if (engancha) l.PermitirEnganche(Random.Range(tempoEngancheMin, Mathf.Max(tempoEngancheMin, tempoEngancheMax)));
            Desligar(l);
            eventos.Add(new Evento { corte = true, loser = l, winner = w, fracaoVencedor = fW, enganchou = engancha, ponto = ponto, forcado = forcado });
            Cortes++;
            Audio.SomLinhaCortando.Tocar(ponto, !l.leve || !w.leve, Aj);
        }

        /// <summary>
        /// 11/11/2026 (tarefa 4): o cruzamento tem que acabar agora — quem perde pela regra de sempre (<see cref="Contato"/>): quem
        /// pode cortar corta quem pode ser cortado, e entre os dois vale a força (cerol × serrando + vantagem de quem está por cima;
        /// empate = por cima corta). Sem nenhum canCutLines (molecada dos bairros entre si: as duas podem ser cortadas), pela força.
        /// Aqui não se exige estar serrando (requiresActivePull): o tempo acabou, a linha cede.
        /// </summary>
        void Forcar(Cruz c)
        {
            var top = c.top; var baixo = c.baixo;
            bool topPode = top.canCutLines && baixo.canBeCut, baixoPode = baixo.canCutLines && top.canBeCut;
            float sTop = Forca(top, true), sBaixo = Forca(baixo, false);
            bool topGanha;
            if (topPode || baixoPode) topGanha = topPode && (!baixoPode || sTop >= sBaixo);
            else topGanha = sTop >= sBaixo;   // as duas podem ser cortadas e nenhuma corta: a mais forte (por cima no empate) fica
            Arrebentar(top, baixo, topGanha, c.fTop, c.fBaixo, c.ponto, true);
        }

        /// <summary>11/11/2026 (tarefa 4): põe o par no registro de cruzados (ou devolve o que já está lá).</summary>
        Cruz Registrar(Pipa top, Pipa baixo, float fTop, float fBaixo, Vector3 ponto)
        {
            var k = Chave(top, baixo);
            if (cruzados.TryGetValue(k, out var c)) return c;
            c = new Cruz { top = top, baixo = baixo, fTop = fTop, fBaixo = fBaixo, ponto = ponto };
            cruzados[k] = c;
            return c;
        }

        void TirarCruz(Cruz c) { c.fim = true; cruzados.Remove(Chave(c.top, c.baixo)); }

        /// <summary>
        /// 11/11/2026 (tarefa 4): cada passo, todo par cruzado (mesmo com uma das pipas fora da lista deste passo): o tempo corre;
        /// recolhendo, no tempo máximo ou afastadas = corte agora; engatadas = o nó escorrega e as linhas se desgastam
        /// (<see cref="Engatadas"/>); sem nó = tenta engatar de novo e se desgastam no contato.
        /// </summary>
        void PassoCruzados(float dt)
        {
            if (cruzados.Count == 0) return;
            var aj = Aj;
            cruzLista.Clear(); cruzLista.AddRange(cruzados.Values);
            foreach (var c in cruzLista)
            {
                if (c.fim) continue;
                if (c.top.EngateEm == c.baixo) { var x = c.top; c.top = c.baixo; c.baixo = x; float f = c.fTop; c.fTop = c.fBaixo; c.fBaixo = f; }
                var top = c.top; var baixo = c.baixo;
                if (!top.Active || !baixo.Active)
                {
                    // uma saiu do ar: cortada por outro combate (ok) ou guardada/enroscada por fora (conta como saída sem corte)
                    if (top.state != EstadoPipa.Cortada && baixo.state != EstadoPipa.Cortada) SaidasSemCorte++;
                    if (baixo.EngateEm == top) baixo.SoltarEngate();
                    TirarCruz(c);
                    continue;
                }
                c.t += dt;
                bool recolhendo = top.state == EstadoPipa.Recolhendo || baixo.state == EstadoPipa.Recolhendo;
                if ((aj.cortarAoRecolher && recolhendo) || c.t >= aj.tempoMaxCruzado) { Forcar(c); continue; }
                if (baixo.EngateEm == top) { Engatadas(dt, top, baixo, c); continue; }
                int nt = top.PontosLinha(cruzA), nb = baixo.PontosLinha(cruzB);
                float d = MinDistancia(cruzA, nt, cruzB, nb, out float fa, out float fb, out var pa, out var pb);
                c.fTop = fa; c.fBaixo = fb; c.ponto = (pa + pb) * 0.5f;
                // descruzaram (a pipa saiu do nó, a linha escorregou): arrebentou ali
                if (d > aj.distSeparar) { Forcar(c); continue; }
                if (baixo.EngateEm == null && baixo.Engatar(top, fa, true)) { Engatadas(dt, top, baixo, c); continue; }
                if (d <= raioContato) Contato(dt, top, baixo, fa, fb, Tangente(top, fa), Tangente(baixo, fb), 0f, c.ponto);
                else { contatos.Add(top); contatos.Add(baixo); top.emCorteT = baixo.emCorteT = 0.15f; contatoA = top; contatoB = baixo; }
            }
        }

        /// <summary>11/11/2026 (tarefa 4): ponto mais perto entre as duas linhas (corte roteirizado que cede no tempo: o som toca ali).</summary>
        public static Vector3 PontoEntre(Pipa a, Pipa b)
        {
            if (a == null || b == null) return a != null ? a.position : b != null ? b.position : Vector3.zero;
            int na = a.PontosLinha(bufEstA), nb = b.PontosLinha(bufEstB);
            if (na < 2 || nb < 2) return b.position;
            MinDistancia(bufEstA, na, bufEstB, nb, out _, out _, out var pa, out var pb);
            return (pa + pb) * 0.5f;
        }
        static readonly Vector3[] bufEstA = new Vector3[AMOSTRAS], bufEstB = new Vector3[AMOSTRAS];""")

rep("""            velhos.Clear();
            contatos.Remove(l);
        }""", """            velhos.Clear();
            contatos.Remove(l);
            // 11/11/2026 (tarefa 4): os cruzamentos da cortada acabam (os outros, entre duas pipas que seguem no ar, continuam)
            if (cruzados.Count > 0)
            {
                cruzDesligar.Clear();
                foreach (var c in cruzados.Values) if (c.top == l || c.baixo == l) cruzDesligar.Add(c);
                foreach (var c in cruzDesligar) { if (c.baixo.EngateEm == l) c.baixo.SoltarEngate(); TirarCruz(c); }
            }
        }""")

io.open(dst, 'w', encoding='utf-8', newline=chr(13) + chr(10)).write(s)
print('ok')
