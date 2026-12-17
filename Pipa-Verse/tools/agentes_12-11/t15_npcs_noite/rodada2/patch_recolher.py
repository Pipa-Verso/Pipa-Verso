# t15 rodada 2: edição mínima no RecolherNoite.cs (uso: python patch_recolher.py <entrada> <saida>)
import io, sys
src, dst = sys.argv[1], sys.argv[2]
s = io.open(src, encoding='utf-8').read()
def rep(a, b):
    global s
    assert s.count(a) == 1, 'nao achei (ou achei 2x): ' + a[:80]
    s = s.replace(a, b)
rep("""    /// Em missão/cena (GTA4.ChuvaPopulacao.Bloqueado) ninguém sai.""",
"""    /// Em cena, Prólogo, diálogo ou fora do jogo tudo fica congelado (rodada 2: missão da campanha NÃO congela — ver Bloqueado).""")
rep("""        static bool Bloqueado => GTA4.ChuvaPopulacao.Bloqueado;""",
"""        // 12/11/2026 rodada 2 (t15, Fase B: fração 0,00 das 23h às 5h): era GTA4.ChuvaPopulacao.Bloqueado, que inclui
        // MotorHistoria.EmMissao — e a campanha fica "em missão" quase o tempo todo (save do Eduardo: cap01/1.2 "Caiu!", passo
        // "mandado", andando livre pela cidade; a missão seguinte começa direto), então à noite ninguém saía. Agora só congela em cena,
        // Prólogo, diálogo e fora do jogo: Jogo.MundoLivreParaCaes, a mesma regra dos cães de rua ("vale também durante missão").
        static global::PipaVerse.Jogo jogoAtual; static float proximaBuscaJogo;
        static bool Bloqueado
        {
            get
            {
                if (global::PipaVerse.Historia.MotorHistoria.EmCena) return true;
                if (jogoAtual == null && Time.unscaledTime >= proximaBuscaJogo) { proximaBuscaJogo = Time.unscaledTime + 2f; jogoAtual = FindFirstObjectByType<global::PipaVerse.Jogo>(); }
                return jogoAtual == null || !jogoAtual.MundoLivreParaCaes;
            }
        }
        /// <summary>Para teste: congelado agora (cena, Prólogo, diálogo, fora do jogo)? Ninguém sai nem volta enquanto true.</summary>
        public static bool Congelado => Bloqueado;""")
rep("""            return p.deveIr && !Bloqueado;""",
"""            return p.deveIr;   // rodada 2: congelado = o Orcamento não muda deveIr (quem saiu não volta no meio da cena)""")
rep("""            Fracao = !Ativo || Bloqueado ? 0f : a.FracaoFora(CicloDiaNoite.Hora);""",
"""            if (Ativo && Bloqueado) return;   // rodada 2: cena/diálogo congela (antes zerava a fração e todo mundo voltava)
            Fracao = !Ativo ? 0f : a.FracaoFora(CicloDiaNoite.Hora);""")
rep("""            bool ir = p.deveIr && !Bloqueado;""",
"""            bool ir = p.deveIr, cong = Ativo && Bloqueado;   // rodada 2: congelado = ninguém começa a sair nem volta""")
rep("""                case Estado.Ficando:
                    if (!ir) break;""",
"""                case Estado.Ficando:
                    if (!ir || cong) break;""")
rep("""                    if (agora < p.tSair) break;
                    p.pos = m.transform.position; p.yaw = m.Yaw;""",
"""                    if (agora < p.tSair || cong) break;
                    p.pos = m.transform.position; p.yaw = m.Yaw;""")
rep("""                    if (ir || agora < p.tSair) break;""",
"""                    if (ir || cong || agora < p.tSair) break;""")
io.open(dst, 'w', encoding='utf-8', newline='').write(s)
print('ok', dst)
