TROCAS = [
("""                    engateSobra = Mathf.MoveTowards(engateSobra, 0f, SOBRA_RECOLHE * dt);""","""                    // 07/12/2026 (reformulação do combate, item 7: "a pipa é puxada para o centro da disputa"): a sobra da dobra era
                    // recolhida a 1 m/s — com o cruzamento preso (forcar, dobra de até dezenas de metros) isso arrastava a pipa até o nó.
                    // Agora a dobra fica do tamanho que tinha ao enganchar: a pipa só chega mais perto se o dono recolher."""),
]
