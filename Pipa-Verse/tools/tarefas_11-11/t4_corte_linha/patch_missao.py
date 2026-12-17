# 11/11/2026 tarefa 4: Missao.cs (antes/ -> novo/)
import io, os, sys
base = os.path.dirname(os.path.abspath(__file__))
src = sys.argv[1] if len(sys.argv) > 1 else os.path.join(base, 'antes', 'Missao.cs')
dst = sys.argv[2] if len(sys.argv) > 2 else os.path.join(base, 'novo', 'Missao.cs')
s = io.open(src, encoding='utf-8').read()
def rep(a, b):
    global s
    n = s.count(a)
    if n != 1: sys.exit('trecho achado %d vezes: %r' % (n, a[:80]))
    s = s.replace(a, b)

rep("""            if (!cortou && corte.t > 14f) { pv.Cortar(); cortou = true; }""",
"""            // 11/11/2026 (tarefa 4): a linha cedeu no tempo do roteiro: o "tec" da linha arrebentando no ponto mais perto das duas
            if (!cortou && corte.t > 14f) { var onde = CombateLinha.PontoEntre(pc, pv); pv.Cortar(); cortou = true; PipaVerse.Audio.SomLinhaCortando.Tocar(onde, false); }""")

rep("""                if ((pousou && d < 1.8f) || v.pegandoDur > 0f || v.perseguindo > 45f || k.state == EstadoPipa.Guardada)
                {""", """                if ((pousou && d < 1.8f) || v.pegandoDur > 0f || v.perseguindo > 45f || k.state == EstadoPipa.Guardada)
                {
                    // 11/11/2026 (tarefa 4): "pegou a pipa de volta" só quando pegou mesmo (pousou perto / animação de pegar). Saía
                    // também quando ela desistia (45 s) e quando a pipa já estava guardada (o jogador aparou), parecendo que as linhas
                    // tinham se soltado sem corte
                    bool pegou = (pousou && d < 1.8f) || v.pegandoDur > 0f;""")
rep("""                    if (Vector3.Distance(jogador.Posicao, v.go.transform.position) < 50f) hud.Toast($"{v.nome} pegou a pipa de volta!", "neutro", 2f);""",
"""                    if (pegou && Vector3.Distance(jogador.Posicao, v.go.transform.position) < 50f) hud.Toast($"{v.nome} pegou a pipa de volta!", "neutro", 2f);""")

rep("""                bool engate = k.EngateEm != null || (pipaJogador != null && pipaJogador.EngateEm == k);""",
"""                // 11/11/2026 (tarefa 4): cruzada (presa até o corte) fica no combate mesmo longe/fora da tela
                bool engate = k.EngateEm != null || (pipaJogador != null && pipaJogador.EngateEm == k) || combate.Cruzada(k);""")

rep("""                    ev.loser.Embolar(ev.winner, ev.fracaoVencedor);   // fica na linha do jogador até ele recolher (aparar)
                }""", """                    ev.loser.Embolar(ev.winner, ev.fracaoVencedor);   // fica na linha do jogador até ele recolher (aparar)
                }
                // 11/11/2026 (tarefa 4): corte entre a molecada perto do jogador também é avisado (como no corte roteirizado)
                else if (Vector3.Distance(jogador.Posicao, ev.loser.position) < 70f)
                    hud.Toast($"{Primeira(Dono(ev.winner))} cortou a pipa do {Dono(ev.loser)}!", "bom", 2.6f);""")

io.open(dst, 'w', encoding='utf-8', newline=chr(13) + chr(10)).write(s)
print('ok')
