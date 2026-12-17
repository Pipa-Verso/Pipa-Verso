TROCAS = [
("""        [System.NonSerialized] public Pipa desgasteRecebidoDe;
""","""        [System.NonSerialized] public Pipa desgasteRecebidoDe;
        /// <summary>07/12/2026: NPC — na disputa puxa sozinho no ritmo <see cref="frequenciaPuxoes"/> (o jogador puxa no Espaço).</summary>
        public bool ritmoAutomatico;
        /// <summary>07/12/2026 (item 6): nível e ritmo fixos de um NPC pelo nome (mesmo nome = mesmos números, nada sorteado na hora).</summary>
        public void NivelERitmoDoNome(string nome, int nMin, int nMax, float fMin, float fMax)
        {
            uint h = 2166136261u; if (nome != null) foreach (char ch in nome) h = (h ^ ch) * 16777619u;
            nivelLinha = Mathf.Clamp(nMin + (int)(h % (uint)Mathf.Max(1, nMax - nMin + 1)), 1, 10);
            frequenciaPuxoes = Mathf.Lerp(fMin, fMax, ((h >> 8) & 1023u) / 1023f);
            ritmoAutomatico = true;
        }
"""),
]
