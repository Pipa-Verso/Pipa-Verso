TROCAS = [
("""            if (quem == null || quem != pipaJogador) return;
            var dono = praca_.Find(e => e.kite == aparada);
            if (dono == null) return;
            dono.bot.AoCortar(true);   // a criança solta outra pipa daqui a 7 s
            aoJogadorAparar?.Invoke(dono.nome);""","""            if (quem == null || quem != pipaJogador) return;
            var dono = praca_.Find(e => e.kite == aparada);
            // 07/12/2026 (reformulação do combate, item 13): QUALQUER cortada que chega na mão entra no inventário uma vez (antes só as
            // crianças da praça_: a do desafio, do rival ou de outro dono sumia sem entrar)
            if (dono == null) { aoJogadorAparar?.Invoke(string.IsNullOrEmpty(aparada?.owner) ? "morador" : aparada.owner); return; }
            dono.bot.AoCortar(true);   // a criança solta outra pipa daqui a 7 s
            aoJogadorAparar?.Invoke(dono.nome);"""),
]
