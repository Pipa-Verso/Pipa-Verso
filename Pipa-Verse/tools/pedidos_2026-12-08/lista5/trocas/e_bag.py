TROCAS = [
("""                CartoesCorCarretel(itens, true);   // 29/11/2026 (item 13): cores do carretel compradas, para equipar pela bag""",
"""                CartoesPipasDaColecao(itens);      // 08/12/2026 (vídeo 09.50.59): as pipas da coleção, para escolher qual empinar (InventarioPipasBag.cs)
                CartoesCorCarretel(itens, true);   // 29/11/2026 (item 13): cores do carretel compradas, para equipar pela bag"""),
("""            if (it.oferta == OfertaSkateBag) { DetalheSkateBag(it); return; }""",
"""            if (it.oferta == OfertaSkateBag) { DetalheSkateBag(it); return; }
            if (it.oferta == OfertaPipaBag) { DetalhePipaBag(it); return; }   // 08/12/2026: escolher a pipa da coleção (InventarioPipasBag.cs)"""),
]
