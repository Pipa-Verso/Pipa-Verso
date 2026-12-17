TROCAS = [
("""            if (desceu) { apertado = true; apertouEm = agora; }""",
"""            if (desceu) { apertado = true; apertouEm = agora; }
            // 07/12/2026 (Play): tecla já apertada quando a pipa ficou no ar (sem a descida neste controle) também conta como segurar
            else if (segurado && !apertado) { apertado = true; apertouEm = agora; }"""),
]
