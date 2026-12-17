    static string Rodar(string nome, PipaVerse.Pipa[] ks, float seg, System.Action<PipaVerse.CombateLinha, int> passo = null)
    {
        var c = NOVO_COMBATE;
        const float dt = 0.02f;
        int n = Mathf.RoundToInt(seg / dt), cortes = 0; float primeiro = -1f; string quem = "";
        int pedidos0 = PEDIDOS;
        for (int i = 0; i < n; i++)
        {
            passo?.Invoke(c, i);
            foreach (var ev in c.Update(dt, ks))
            {
                if (!ev.corte || ev.loser == null) continue;
                cortes++;
                if (primeiro < 0f) primeiro = (i + 1) * dt;
                quem += $" [{(i + 1) * dt:F2}s cortada={ev.loser.owner} por={ev.winner.owner}{EXTRA}]";
            }
        }
        int vivas = 0; foreach (var k in ks) if (k.Active) vivas++;
        int engatadas = 0; foreach (var k in ks) if (k.EngateEm != null) engatadas++;
        return $"{nome}: cortes={cortes} 1o_corte={(primeiro < 0 ? "NUNCA" : primeiro.ToString("F2") + "s")} vivas={vivas}/{ks.Length} engatadas_no_fim={engatadas}{SONS}{quem}\n";
    }
    public static string Run()
    {
        if (UnityEditor.EditorApplication.isPlaying) return "play=True: nao roda";
        var s = "";
        try
        {
            // 1. molecada dos bairros entre si (ninguém tem canCutLines; as duas podem ser cortadas) — o caso da Luna
            s += Rodar("1 bairro x bairro", new[] { K("Luna", A0, A1, false, true, true), K("Gui", B0, B1, false, true, true) }, 20f);
            // 2. jogador (só corta puxando) x criança do bairro (não corta), jogador SEM puxar
            s += Rodar("2 jogador(parado) x bairro", new[] { K("Voce", A0, A1, true, true, false), K("Luna", B0, B1, false, true, true) }, 20f);
            // 3. molecada da praça (as duas cortam)
            s += Rodar("3 praca x praca", new[] { K("Leo", A0, A1, true, true, true), K("Bia", B0, B1, true, true, true) }, 20f);
            // 4. cruzou e a linha de baixo sai (desengata e vai 6 m para longe) no passo 50 (1 s)
            {
                var a = K("Kaua", A0, A1, false, true, true); var b = K("Nina", B0, B1, false, true, true);
                s += Rodar("4 descruzou em 1s", new[] { a, b }, 20f, (c, i) => { if (i == 50) { b.SoltarEngate(); a.SoltarEngate(); Linha(b, B0 + Vector3.up * 6f, B1 + Vector3.up * 6f); } });
            }
            // 5. cruzou e um recolhe (F / chuva) no passo 50
            {
                var a = K("Rafa", A0, A1, false, true, true); var b = K("Duda", B0, B1, false, true, true);
                s += Rodar("5 recolheu em 1s", new[] { a, b }, 20f, (c, i) => { if (i == 50) { a.Recolher(); b.Recolher(); } });
            }
            // 6. tres linhas no mesmo ponto
            s += Rodar("6 tres linhas", new[] { K("Theo", A0, A1, false, true, true), K("Lara", B0, B1, false, true, true), K("Davi", C0, C1, false, true, true) }, 20f);
            // 7. missao com corte desligado (ninguem corta nem pode ser cortado): fica como antes, sem corte
            s += Rodar("7 corte desligado", new[] { K("Voce", A0, A1, false, false, false), K("Bruninho", B0, B1, false, false, true) }, 20f);
            // 8. desafio: jogador (pode ser cortado) x criança da vila (nao corta nem e cortavel): ninguém pode cortar ninguém
            s += Rodar("8 jogador x vila", new[] { K("Voce", A0, A1, true, true, false), K("Vila", B0, B1, false, false, true) }, 20f);
        }
        finally { Limpar(); }
        return s;
    }
