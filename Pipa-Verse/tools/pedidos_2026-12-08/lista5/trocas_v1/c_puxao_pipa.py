TROCAS = [
("""            if (puxando) force += nose * (mass * ajP.puxaoAcel * (0.4f + 0.6f * tautNow0));""",
"""            // 08/12/2026 (Eduardo, vídeo 09.55.06: "ela tinha que vir disparada, rapidão, como se ela estivesse desbicando ... quanto mais
            // rápido apertar, mais rápido ela acelera"): o empurrão do puxão do JOGADOR cresce com o ritmo dos toques (frequenciaPuxoes, do Espaço; criança fica como era)
            if (puxando) force += nose * (mass * ajP.puxaoAcel * (ritmoAutomatico ? 1f : 1f + ajP.puxaoGanhoRitmo * Mathf.Max(0f, frequenciaPuxoes - 1f)) * (0.4f + 0.6f * tautNow0));"""),
]
