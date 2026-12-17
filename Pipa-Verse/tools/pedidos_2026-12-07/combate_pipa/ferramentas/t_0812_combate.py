TROCAS = [
("""                        if (l == null || l == k || !l.Active || l.taut < tautCortaRabiola || j >= nFino.Length || nFino[j] < 2 || !caixas[j].Intersects(px)) continue;""",
"""                        if (l == null || l == k || !l.Active || l.taut < tautCortaRabiola || !TentandoCortarRabiola(l, k) || j >= nFino.Length || nFino[j] < 2 || !caixas[j].Intersects(px)) continue;"""),
("""                    if (l == null || l == k || !l.Active || l.taut < tautCortaRabiola || j >= nFino.Length || nFino[j] < 2 || !caixas[j].Intersects(cx)) continue;""",
"""                    if (l == null || l == k || !l.Active || l.taut < tautCortaRabiola || !TentandoCortarRabiola(l, k) || j >= nFino.Length || nFino[j] < 2 || !caixas[j].Intersects(cx)) continue;"""),
("""        void CortarRabiolas(Pipa[] kites)""",
"""        /// <summary>08/12/2026 (Eduardo, vídeo: "a rabiola não pode encostar em nada que já corta ... se alguém realmente tentar cortar"):
        /// linha que só encosta na rabiola passa por ela; corta só quem está tentando — o jogador dando puxões (<see cref="Pipa.Puxando"/>)
        /// ou a criança caçando esta pipa (<see cref="Pipa.cacando"/>) e puxando a linha (<see cref="Serrando"/>).</summary>
        bool TentandoCortarRabiola(Pipa l, Pipa k) => l.Puxando || (l.cacando == k && Serrando(l));

        void CortarRabiolas(Pipa[] kites)"""),
]
