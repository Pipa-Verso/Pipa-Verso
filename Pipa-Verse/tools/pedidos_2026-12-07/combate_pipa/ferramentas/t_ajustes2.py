TROCAS = [
("""        public float puxadaCriancaMin = 1f, puxadaCriancaMax = 2.5f;
""","""        public float puxadaCriancaMin = 1f, puxadaCriancaMax = 2.5f;
        /// <summary>Recolhendo com as linhas cruzadas: a linha correndo no carretel desgasta como estes puxões por segundo.</summary>
        public float recolherPuxoesPorSeg = 2f;
        /// <summary>Trava de segurança (s): cruzamento que dure isto sem ninguém cortar acaba pelo desgaste (perde a mais gasta).
        /// Não é mais o corte de 4 s: o atrito sozinho corta em ~34 s (CorteLinhaCalculo.atritoPassivo).</summary>
        public float tempoMaxSeguranca = 45f;
"""),
]
