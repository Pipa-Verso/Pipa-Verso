TROCAS = [
("""            bool noAr = empinando && !fBike && (pipa.state == EstadoPipa.Voando || (pipa.state == EstadoPipa.Recolhendo && recolhendoPeloEspaco));""","""            bool noAr = empinando && !fBike && (pipa.state == EstadoPipa.Voando || pipa.state == EstadoPipa.Caida || (pipa.state == EstadoPipa.Recolhendo && recolhendoPeloEspaco));"""),
("""            if (espacoPipa.Recolher && pipa.state == EstadoPipa.Voando) { pipa.Recolher(); recolhendoPeloEspaco = true; }""","""            if (espacoPipa.Recolher && (pipa.state == EstadoPipa.Voando || pipa.state == EstadoPipa.Caida)) { pipa.Recolher(); recolhendoPeloEspaco = true; }"""),
]
