TROCAS = [
("""            else if (controls.pull) lineLength -= pullSpeed * dt;""","""            else if (controls.pull) lineLength -= pullSpeed * dt;
            // 07/12/2026: carretel de volta na mão e ainda há linha solta no chão — ela é enrolada no carretel (a pipa não vem: só a sobra
            // do chão; com o carretel no chão ela fica lá, à mostra no monte, até recolher)
            if (!controls.maosNaLinha && linhaSolta > 0f && state != EstadoPipa.Recolhendo) linhaSolta = Mathf.Max(0f, linhaSolta - VelRecolher * dt);"""),
]
