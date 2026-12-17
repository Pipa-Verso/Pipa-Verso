TROCAS = [
("""                if (contact) { c.pull = true; c.release = false; }""",
"""                // 07/12/2026 (combate, Play): a criança com ritmo próprio (Pipa.ritmoAutomatico) serra pelos puxões do ritmo dela
                // (CombateLinha.PuxoesAgora) e SEGURA a linha no cruzamento; recolhendo sem parar (como antes) a linha dela descia de
                // 48 m para 29 m em 60 s de briga, abaixo do mínimo de 30 m, e o corte nunca saía
                if (contact) { c.pull = !k.ritmoAutomatico; c.release = false; }"""),
]
