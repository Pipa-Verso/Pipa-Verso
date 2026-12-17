TROCAS = [
("""        /// <summary>Cortaram a pipa do jogador: fim da disputa (desgaste único de 10%) e começa a contar a queda.</summary>
        void AoCortaremMinhaPipa()
        {
            Equip.DesgastarLinhaFimBatalha(estado.equip);
            estado.Salvar();""","""        /// <summary>Cortaram a pipa do jogador: perde a linha do corte (60% do trecho até a pipa) e começa a contar a queda.</summary>
        void AoCortaremMinhaPipa()
        {
            CobrarPerdaDoCorte();
            estado.Salvar();"""),
("""            if (pipa.state == EstadoPipa.Cortada && caidaEstadoAntes != EstadoPipa.Cortada && caidaNaMao == null) RegistrarPipaCaida();""","""            if (pipa.state == EstadoPipa.Cortada && caidaEstadoAntes != EstadoPipa.Cortada) { if (CobrarPerdaDoCorte()) estado.Salvar(); if (caidaNaMao == null) RegistrarPipaCaida(); }"""),
("""        /// <summary>A pipa caída que o ladrão levou (PipaLevadaPeloLadrao): o item dela, e ela sai da lista.</summary>""","""        int perdaCobradaId;
        /// <summary>
        /// 07/12/2026 (reformulação do combate, item 8): cobra da linha instalada a perda do último corte da pipa do jogador UMA vez
        /// (pelo <see cref="Pipa.corteId"/>), venha o corte de onde vier (rival, molecada do Missao, desafio). Devolve se cobrou agora.
        /// </summary>
        bool CobrarPerdaDoCorte()
        {
            if (pipa == null || estado == null || pipa.corteId == 0 || pipa.corteId == perdaCobradaId) return false;
            perdaCobradaId = pipa.corteId;
            float saiu = Equip.PerderLinha(estado.equip, pipa.PerdaCorte);
            Debug.Log($"[PerdaLinha] corte={pipa.corteId} trecho={pipa.TrechoCortado:0.0} m perda={pipa.PerdaCorte:0.0} m saiu={saiu:0.0} m");
            return true;
        }

        /// <summary>A pipa caída que o ladrão levou (PipaLevadaPeloLadrao): o item dela, e ela sai da lista.</summary>"""),
]
