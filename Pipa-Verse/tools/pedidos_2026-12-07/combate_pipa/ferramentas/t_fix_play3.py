TROCAS = [
("""            if (clipe == null && noChao && espacoPipa != null && est == EstadoPipa.Voando && empinando)""",
"""            // (Play 07/12: também com a pipa caída — o Espaço funciona nela e o carretel ia ao chão com as mãos na pinça)
            if (clipe == null && noChao && espacoPipa != null && (est == EstadoPipa.Voando || est == EstadoPipa.Caida) && empinando)"""),
]
