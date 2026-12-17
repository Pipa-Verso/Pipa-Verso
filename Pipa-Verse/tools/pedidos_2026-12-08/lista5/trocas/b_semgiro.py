TROCAS = [
("""            // dando linha: roda no próprio eixo (no sentido da última curva), sem o bico voltar para cima
            heading += spinDir * GIRO_SOLTAR * giroSoltar * dt;""",
"""            // 08/12/2026 (Eduardo, vídeo 09.50.59: "quando eu começo a dar linha a pipa começa a rodar, não é pra deixar assim ... ela
            // tinha que simplesmente ir afastando de boa sem ela rodar"): dar linha não gira mais a pipa no próprio eixo (era
            // GIRO_SOLTAR × giroSoltar) — a linha fica frouxa e ela vai com o vento, de bico para cima."""),
("""                heading -= Tri.Wrap(heading) * EstabilidadeEf * (0.3f + 0.7f * tautNow) * (1f - giroSoltar) * dt;""",
"""                heading -= Tri.Wrap(heading) * EstabilidadeEf * (0.3f + 0.7f * tautNow) * dt;   // 08/12/2026: segura o bico também dando linha"""),
("""                heading += GiroComInercia(controls.steer * steerSpeed * multResposta * aFavor * (1f - 0.7f * giroSoltar) * RespostaPelaTensao(tautNow), dt) * dt;
                heading += ventoLado * VENTO_BICO * tautNow * (1f - giroSoltar) * dt;""",
"""                heading += GiroComInercia(controls.steer * steerSpeed * multResposta * aFavor * RespostaPelaTensao(tautNow), dt) * dt;   // 08/12: o mouse manda também dando linha
                heading += ventoLado * VENTO_BICO * tautNow * dt;"""),
]
