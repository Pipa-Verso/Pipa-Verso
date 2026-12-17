TROCAS = [
("""                if (naPonta) { Forcar(c); return; }""",
"""                // 07/12/2026 (Play, reformulação item 5: "o contato sozinho não garante a vitória"): o nó saiu pela ponta = as linhas
                // se soltam; só arrebenta quem já está gasta até o fim (antes cortava na marra, com o ponto do corte na pipa: perda 0)
                if (naPonta) { Desfazer(c); return; }"""),
("""                if (d > aj.distSeparar) { Forcar(c); continue; }""",
"""                // 07/12/2026 (Play): descruzaram = as linhas se soltam sem corte (o desgaste recupera fora do contato), menos a gasta até o fim
                if (d > aj.distSeparar) { Desfazer(c); continue; }"""),
("""        /// <summary>11/11/2026 (tarefa 4): põe o par no registro de cruzados (ou devolve o que já está lá).</summary>""",
"""        /// <summary>07/12/2026 (Play): o cruzamento acabou sem a trava de tempo (nó saiu pela ponta / linhas separaram): se alguma linha
        /// já chegou ao desgaste máximo, arrebenta pela regra de sempre (<see cref="Forcar"/>); senão solta sem corte.</summary>
        void Desfazer(Cruz c)
        {
            var top = c.top; var baixo = c.baixo;
            if ((top.lineWear >= 1f && Corta(baixo, top)) || (baixo.lineWear >= 1f && Corta(top, baixo))) { Forcar(c); return; }
            if (baixo.EngateEm == top) baixo.SoltarEngate();
            if (top.EngateEm == baixo) top.SoltarEngate();
            TirarCruz(c);
            SaidasSemCorte++;
        }

        /// <summary>11/11/2026 (tarefa 4): põe o par no registro de cruzados (ou devolve o que já está lá).</summary>"""),
]
