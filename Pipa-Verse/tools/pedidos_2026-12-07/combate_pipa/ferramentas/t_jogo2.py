TROCAS = [
("""            bool noAr = empinando && !fBike && (pipa.state == EstadoPipa.Voando || (pipa.state == EstadoPipa.Recolhendo && recolhendoPeloEspaco));""","""            // 07/12/2026 (item 17): chiado do carretel girando enquanto a linha enrola (Espaço, Z ou chuva)
            PipaVerse.Audio.SomCarretel.Giro(empinando && (pipa.state == EstadoPipa.Recolhendo || controles.pull) ? VoltasPorSegundoLinha() : 0f, jogador.PosicaoMao());
            bool noAr = empinando && !fBike && (pipa.state == EstadoPipa.Voando || (pipa.state == EstadoPipa.Recolhendo && recolhendoPeloEspaco));"""),
("""            if (espacoPipa.PuxaoAgora) puxoesEspaco++;""","""            if (espacoPipa.PuxaoAgora) { puxoesEspaco++; PipaVerse.Audio.SomCarretel.Puxao(jogador.PosicaoMao()); }"""),
]
