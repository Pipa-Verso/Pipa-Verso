# T1 (18/11/2026, pipas longe): edições pontuais (relê o disco na hora; falha se o trecho âncora não existir ou já aplicado).
import sys, io
S = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts/"

def troca(arq, velho, novo):
    p = S + arq
    t = io.open(p, encoding="utf-8-sig").read()
    if novo in t: print("já aplicado:", arq, velho[:50].strip()); return
    n = t.count(velho)
    if n != 1: sys.exit(f"ÂNCORA {n}x em {arq}: {velho[:80]!r}")
    crlf = "\r\n" in t
    t = t.replace(velho, novo)
    io.open(p, "w", encoding="utf-8-sig", newline="").write(t)
    print("ok:", arq, velho[:50].strip())

def nl(s, arq):
    t = io.open(S + arq, encoding="utf-8-sig").read()
    return s.replace("\n", "\r\n") if "\r\n" in t else s

# ---------------------------------------------------------------- Pipa.cs: descarregar/recarregar a pipa inteira
A = "Pipa.cs"
troca(A, nl("""        /// <summary>O corpo da pipa está montado (diagnóstico/censo).</summary>
        public bool ComCorpo => !vazia;
""", A), nl("""        /// <summary>O corpo da pipa está montado (diagnóstico/censo).</summary>
        public bool ComCorpo => !vazia;

        /// <summary>18/11/2026 (T1): a pipa está fora do mundo (longe da vista): <see cref="Descarregar"/>.</summary>
        public bool Descarregada { get; private set; }

        /// <summary>
        /// 18/11/2026 (T1, Eduardo: "olha o tanto de pipa carregando do outro lado da cidade, isso vai pesar o jogo"): pipa de NPC
        /// longe da vista sai do mundo — o corpo volta para o disco (sob demanda: <see cref="PipasModelos.Devolver"/>), e a linha, a
        /// rabiola e a cauda saem do desenho (o objeto da pipa fica inativo: nada é desenhado, testado na câmera ou animado). Quem
        /// descarrega não chama mais <see cref="Update"/> até recarregar. Recarregar volta tudo na mesma pose (o corpo monta de novo
        /// em segundo plano no próximo passo, como no <see cref="MalhaSobDemanda"/>). A pipa do jogador nunca é descarregada.
        /// </summary>
        public void Descarregar(bool sim)
        {
            if (sim == Descarregada || raiz == null) return;
            Descarregada = sim;
            if (sim) { if (sobDemanda) Desmaterializar(); raiz.SetActive(false); }
            else { raiz.SetActive(true); proximaConferencia = 0; }
        }
""", A))

# ---------------------------------------------------------------- PipasEnroscadas.cs: as penduradas longe também saem
B = "PipasEnroscadas.cs"
troca(B, nl("""                if (cam != null && (cam.transform.position - p.position).sqrMagnitude > LONGE * LONGE) continue;
""", B), nl("""                float d2 = cam != null ? (cam.transform.position - p.position).sqrMagnitude : 0f;
                // 18/11/2026 (T1): longe da vista a pendurada sai do mundo (linha e corpo fora do desenho); volta ao chegar a LONGE m
                if (!PipaVerse.Demo.Missao.DescarregarLonge) p.Descarregar(false);
                else if (p.Descarregada) { if (d2 < LONGE * LONGE) p.Descarregar(false); }
                else if (d2 > (LONGE + PipaVerse.Demo.Missao.HISTERESE_PIPAS) * (LONGE + PipaVerse.Demo.Missao.HISTERESE_PIPAS)) p.Descarregar(true);
                if (d2 > LONGE * LONGE) continue;
""", B))

# ---------------------------------------------------------------- Missao.cs
C = "Demo/Missao.cs"
troca(C, nl("""                bool vitimaAgora = corte != null && !corte.feito && corte.vitima == e;
                e.parada = false;
""", C), nl("""                bool vitimaAgora = corte != null && !corte.feito && corte.vitima == e;
                e.parada = false;
                // 18/11/2026 (T1): longe da vista a pipa não existe no mundo (nem física, nem IA, nem desenho): CuidarDescarga
                if (CuidarDescarga(e, cacando || vitimaAgora)) { e.acumulado = 0f; e.parada = true; continue; }
""", C))

troca(C, nl("""        /// <summary>Teste de desempenho: falso = toda pipa calculada mesmo fora da tela (como antes de 04/11/2026).</summary>
        public static bool PararForaDaTela = true;
""", C), nl("""        /// <summary>Teste de desempenho: falso = toda pipa calculada mesmo fora da tela (como antes de 04/11/2026).</summary>
        public static bool PararForaDaTela = true;

        // ------------------------------------------------------------ 18/11/2026 (T1): pipas longe descarregadas
        // Eduardo: "Olha o tanto de pipa carregando do outro lado da cidade, isso vai pesar o jogo" / "está aparecendo as pipas lá do
        // outro lado da cidade… vai sobrecarregar". Antes, as ~120 pipas da molecada (Praça do Vento, Pracinha da Vila, Arena, Laje
        // Nova e soltos) ficavam no mundo a cidade inteira: o corpo saía longe (MalhaSobDemanda), mas a linha (largura mínima de
        // 1,2 px na tela, Pipa.LINHA_PX) era desenhada a qualquer distância — o leque de linhas do outro lado no vídeo dele.
        // Agora cada pipa só existe perto da vista: distância da câmera (ou do jogador, a menor) até a LINHA dela (da mão à pipa).
        //  - até PipasRaioEntra = anel médio do cenário (StreamingSetores.Medio: 110/150/170 m) + FOLGA_PIPAS: carregada;
        //  - além de PipasRaioEntra + HISTERESE_PIPAS: descarregada (Pipa.Descarregar: corpo devolvido, linha/rabiola/cauda fora do
        //    desenho, sem física, IA nem combate); entre os dois fica como está (não fica pisca-pisca na borda);
        //  - sem pipocar: a linha nasce invisível na borda e engrossa até a largura normal nos FAIXA_LINHA_PIPAS m seguintes; o corpo
        //    monta já a ≥ PipasRaioEntra m (a 1,3 m de pipa dá ~6 px na tela a 200 m).
        // Quem está num corte, é vítima, corre atrás da pipa, está engatado/embolado ou cruzado nunca é descarregado.
        /// <summary>18/11/2026 (T1): falso = como antes (toda pipa no mundo a cidade inteira) — só para a medição antes/depois.</summary>
        public static bool DescarregarLonge = true;
        /// <summary>18/11/2026 (T1): folga (m) além do anel médio do cenário até onde a pipa existe.</summary>
        public const float FOLGA_PIPAS = 30f;
        /// <summary>18/11/2026 (T1): a pipa só sai quando passa disto (m) além do raio em que entra.</summary>
        public const float HISTERESE_PIPAS = 30f;
        /// <summary>18/11/2026 (T1): faixa (m) da borda para dentro em que a linha vai de invisível à largura normal.</summary>
        public const float FAIXA_LINHA_PIPAS = 40f;
        /// <summary>18/11/2026 (T1): até esta distância (m, da vista até a linha) a pipa de NPC existe.</summary>
        public static float PipasRaioEntra => Mundo.StreamingSetores.Medio + FOLGA_PIPAS;

        /// <summary>Distância (m) da câmera ou do jogador (a menor) até a linha da criança (da mão do posto até a pipa).</summary>
        float DistanciaVista(Empinador e)
        {
            var mao = e.posto + Vector3.up * 1.3f;
            var ponta = e.kite.InWorld ? e.kite.position : mao;
            float d = jogador != null ? EspacoPipas.DistPontoSeg(jogador.Posicao, mao, ponta) : float.MaxValue;
            if (camPassos != null) d = Mathf.Min(d, EspacoPipas.DistPontoSeg(camPassos.transform.position, mao, ponta));
            return d;
        }

        /// <summary>18/11/2026 (T1): carrega/descarrega a pipa pela distância e ajusta a largura da linha na borda. Devolve
        /// verdadeiro se ela está descarregada neste passo (não é calculada).</summary>
        bool CuidarDescarga(Empinador e, bool emCorte)
        {
            var k = e.kite;
            if (!DescarregarLonge) { if (k.Descarregada) k.Descarregar(false); k.LinhaPx = Pipa.LINHA_PX; return false; }
            bool presa = emCorte || e.correndo || e.pegandoDur > 0f || k.EngateEm != null || k.Embolada
                         || (pipaJogador != null && pipaJogador.EngateEm == k) || combate.Cruzada(k);
            float d = DistanciaVista(e), entra = PipasRaioEntra;
            if (k.Descarregada)
            {
                if (!presa && d >= entra) return true;
                k.Descarregar(false);
            }
            else if (!presa && d > entra + HISTERESE_PIPAS) { k.Descarregar(true); return true; }
            k.LinhaPx = presa ? Pipa.LINHA_PX : Pipa.LINHA_PX * Mathf.Max(0.02f, Mathf.Clamp01((entra - d) / FAIXA_LINHA_PIPAS));
            return false;
        }

        /// <summary>18/11/2026 (T1): pipas da molecada no mundo agora e descarregadas (medição).</summary>
        public int PipasCarregadas => praca_.FindAll(e => !e.kite.Descarregada).Count;
""", C))

troca(C, nl("""            var livres = praca_.FindAll(e => e.kite.Active && !e.correndo && e.kite.lineLength > 15f && e.chuva == 0);
""", C), nl("""            var livres = praca_.FindAll(e => e.kite.Active && !e.kite.Descarregada && !e.correndo && e.kite.lineLength > 15f && e.chuva == 0);   // 18/11 (T1)
""", C))
print("FIM")
