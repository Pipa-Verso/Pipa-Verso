TROCAS = [
("""            var carEq = Equip.CarretelEquipado(eq);
            jogador?.personagem?.carretel?.UsarCarretel(carEq != null ? carEq.nivel : 1, Equip.LinhaNoCarretel(eq, carEq)?.nivel ?? 1);""","""            var carEq = Equip.CarretelEquipado(eq);
            // 07/12/2026 (reformulação do combate, item 6): o nível da linha no carretel entra na conta do corte
            pipa.nivelLinha = Mathf.Clamp(Equip.LinhaNoCarretel(eq, carEq)?.nivel ?? 1, 1, 10);
            jogador?.personagem?.carretel?.UsarCarretel(carEq != null ? carEq.nivel : 1, Equip.LinhaNoCarretel(eq, carEq)?.nivel ?? 1);"""),
]
