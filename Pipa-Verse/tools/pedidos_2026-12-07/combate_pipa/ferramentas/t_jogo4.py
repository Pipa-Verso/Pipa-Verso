TROCAS = [
("""            pipa.Update(dt, jogador.PosicaoMao(), controles);
            PM_PipaJogador.End();""","""            pipa.Update(dt, jogador.PosicaoMao(), controles);
            controles.puxoes = 0;   // 07/12/2026: puxão com a pipa fora do ar (guardada/cortada) não fica guardado para o próximo voo
            PM_PipaJogador.End();"""),
]
