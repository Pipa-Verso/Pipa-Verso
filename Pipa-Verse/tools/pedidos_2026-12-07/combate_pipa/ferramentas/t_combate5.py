TROCAS = [
("""                var k = kites[i];
                if (k == null) continue;
                int nr = k.PontosRabiola(rabBuf);
                if (nr < 3) continue;""","""                var k = kites[i];
                if (k == null) continue;
                int nr = k.PontosRabiola(rabBuf);
                if (nr < 3)
                {
                    // 07/12/2026: pipa-modelo — a cauda com física (CaudaFisica) é conferida contra cada linha esticada perto dela
                    if (k.tail || !(k.Active || k.state == EstadoPipa.Cortada) || k.CaudaModelo == null) continue;
                    var px = new Bounds(k.position, Vector3.one * 8f);
                    for (int j = 0; j < kites.Length; j++)
                    {
                        var l = kites[j];
                        if (l == null || l == k || !l.Active || l.taut < tautCortaRabiola || j >= nFino.Length || nFino[j] < 2 || !caixas[j].Intersects(px)) continue;
                        if (k.CortarCaudaModelo(finos[j], nFino[j], raioRabiola)) { RabiolasCortadas++; Debug.Log($"[Rabiola] linha de {l.owner} cortou a cauda do modelo de {k.owner} (sobrou {k.CaudaModelo.FracaoRestante:P0})"); break; }
                    }
                    continue;
                }"""),
]
