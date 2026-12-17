TROCAS = [
("""                    if (ka == null || kb == null || !ka.Active || !kb.Active) continue;
                    var par = (ka, kb);""","""                    if (ka == null || kb == null || !ka.Active || !kb.Active) continue;
                    if (IgnorarPar != null && IgnorarPar(ka, kb)) continue;   // 07/12/2026: par calculado em outra instância
                    var par = (ka, kb);"""),
("""        public System.Func<Pipa, Pipa, bool> ParProgramado;
""","""        public System.Func<Pipa, Pipa, bool> ParProgramado;
        /// <summary>07/12/2026: par que esta instância NÃO calcula (o corte agendado do Missao tem a instância dele; sem isto o mesmo
        /// par era gasto duas vezes por passo).</summary>
        public System.Func<Pipa, Pipa, bool> IgnorarPar;
"""),
]
