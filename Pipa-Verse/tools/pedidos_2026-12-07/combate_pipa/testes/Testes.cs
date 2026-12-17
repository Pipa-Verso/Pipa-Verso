using System;
using PipaVerse;

static class Testes
{
    static int falhas, ok;
    static void Checar(bool c, string nome) { if (c) ok++; else { falhas++; Console.WriteLine("FALHOU: " + nome); } }
    const float DT = 1f / 60f;

    // simula o teclado: lista de (início, fim) dos apertos em segundos
    static ControleEspacoPipa Rodar(float dur, (float a, float b)[] apertos, Action<float, ControleEspacoPipa> cada = null, bool repeticaoSO = false)
    {
        var c = new ControleEspacoPipa();
        bool antes = false;
        for (float t = 0; t < dur; t += DT)
        {
            bool seg = false; foreach (var x in apertos) if (t >= x.a && t < x.b) seg = true;
            bool desceu = seg && !antes;
            // a repetição automática do Windows NÃO gera descida no Input System; aqui só para provar que não muda nada
            c.Atualizar(DT, desceu, seg);
            antes = seg;
            cada?.Invoke(t, c);
        }
        return c;
    }

    static void TestesEspaco()
    {
        // 1. segurar 1 s = recolher a partir de 0,25 s, para ao soltar
        bool recolheu = false, recolheuCedo = false, puxou = false;
        var c = Rodar(2f, new[] { (0.1f, 1.1f) }, (t, k) => { if (k.Recolher) { recolheu = true; if (t < 0.34f) recolheuCedo = true; } if (k.CarretelNoChao) puxou = true; });
        Checar(recolheu && !recolheuCedo && !puxou && c.Estado == ControleEspacoPipa.Modo.Livre, "segurar = recolher, para ao soltar, nunca puxada");
        // 2. um toque só não faz nada
        puxou = false; recolheu = false;
        c = Rodar(2f, new[] { (0.1f, 0.18f) }, (t, k) => { if (k.CarretelNoChao) puxou = true; if (k.Recolher) recolheu = true; });
        Checar(!puxou && !recolheu, "um toque só: nada");
        // 3. toques a 2/s entram na puxada; contam os puxões
        var ap = new (float, float)[8]; for (int i = 0; i < 8; i++) ap[i] = (0.1f + i * 0.5f, 0.1f + i * 0.5f + 0.08f);
        c = Rodar(4.2f, ap);
        Checar(c.CarretelNoChao && c.Puxoes == 7, $"toques a 2/s: puxada com 7 puxões (deu {c.Puxoes}, {c.Estado})");
        // 4. toques a 20/s: teto de 10/s (08/12/2026: era 5/s — ele quer que tocar mais rápido conte)
        ap = new (float, float)[60]; for (int i = 0; i < 60; i++) ap[i] = (0.1f + i * 0.05f, 0.1f + i * 0.05f + 0.025f);
        float fmax = 0; c = Rodar(3.2f, ap, (t, k) => fmax = Math.Max(fmax, k.Frequencia));
        Checar(fmax <= 10.01f + 1f / 1.5f && c.Puxoes <= 31, $"autoclicker 20/s limitado a 10/s (puxões {c.Puxoes}, freq máx {fmax:0.00})");
        // 4b. toques a 7/s (mão rápida): todos contam, frequência perto de 7
        ap = new (float, float)[21]; for (int i = 0; i < 21; i++) ap[i] = (0.1f + i / 7f, 0.1f + i / 7f + 0.05f);
        fmax = 0; c = Rodar(3.2f, ap, (t, k) => fmax = Math.Max(fmax, k.Frequencia));
        Checar(c.Puxoes == 20 && fmax >= 6f, $"toques a 7/s: 20 puxões contam (deu {c.Puxoes}, freq máx {fmax:0.00})");
        // 5. puxada -> segurar = pega o carretel -> recolhe
        bool pegou = false; recolheu = false;
        c = Rodar(4f, new[] { (0.1f, 0.18f), (0.4f, 0.48f), (0.8f, 0.88f), (1.3f, 3.5f) }, (t, k) => { if (k.Estado == ControleEspacoPipa.Modo.PegandoCarretel) pegou = true; if (pegou && k.Recolher) recolheu = true; });
        Checar(pegou && recolheu, "puxada + segurar: pega o carretel e volta a enrolar");
        // 6. puxada parada: segura a linha e depois volta sozinho
        bool segurando = false;
        c = Rodar(6f, new[] { (0.1f, 0.18f), (0.4f, 0.48f) }, (t, k) => { if (k.Estado == ControleEspacoPipa.Modo.SegurandoLinha) segurando = true; });
        Checar(segurando && c.Estado == ControleEspacoPipa.Modo.Livre, "sem toque: segura a linha e depois pega o carretel sozinho");
        // 7. ritmo do vídeo (1,1–1,4 por s) mantém a puxada sem cair para segurando
        ap = new (float, float)[10]; for (int i = 0; i < 10; i++) ap[i] = (0.1f + i * 0.75f, 0.1f + i * 0.75f + 0.1f);
        bool caiu = false; c = Rodar(7.4f, ap, (t, k) => { if (t > 1f && t < 7f && k.Estado == ControleEspacoPipa.Modo.SegurandoLinha) caiu = true; });
        Checar(!caiu && c.Puxoes == 9, $"ritmo 1,33/s mantém a puxada (puxões {c.Puxoes})");
        // 8. não troca sozinho: segurar longo nunca liga a puxada
        int trocas = 0; var ant = ControleEspacoPipa.Modo.Livre;
        Rodar(10f, new[] { (0.1f, 9.9f) }, (t, k) => { if (k.Estado != ant) { trocas++; ant = k.Estado; } });
        Checar(trocas == 2, $"segurar 10 s: só recolher e voltar (deu {trocas} trocas)");
        // 9. (Play 07/12) tecla já apertada quando a pipa ficou no ar (sem a descida): segurar continua valendo = recolhe após 0,25 s
        var c9 = new ControleEspacoPipa(); bool r9 = false, cedo9 = false;
        for (float t = 0; t < 1f; t += DT) { c9.Atualizar(DT, false, true); if (c9.Recolher) { r9 = true; if (t < 0.24f) cedo9 = true; } }
        for (float t = 0; t < 0.2f; t += DT) c9.Atualizar(DT, false, false);
        Checar(r9 && !cedo9 && c9.Estado == ControleEspacoPipa.Modo.Livre && !c9.CarretelNoChao, "segurado sem descida: recolhe após 0,25 s e para ao soltar");
    }

    static void TestesCorte()
    {
        var p = new CorteLinhaCalculo.Parametros();
        // matriz 10x10: puxões perfeitos para A cortar B
        Console.WriteLine("Puxões perfeitos para a linha da LINHA cortar a da COLUNA (– = impossível):");
        Console.Write("     "); for (int b = 1; b <= 10; b++) Console.Write($"{b,5}"); Console.WriteLine();
        for (int a = 1; a <= 10; a++)
        {
            Console.Write($"{a,4} ");
            for (int b = 1; b <= 10; b++)
            {
                int n = CorteLinhaCalculo.PuxoesParaCortar(a, b, p);
                Console.Write(n == int.MaxValue ? "    –" : $"{n,5}");
                bool deveri = b - a <= 2;
                Checar(CorteLinhaCalculo.PodeCortar(a, b, p) == deveri, $"hierarquia {a}x{b}");
                if (deveri && b < 10 && a < 10) Checar(CorteLinhaCalculo.PuxoesParaCortar(a, b, p) <= CorteLinhaCalculo.PuxoesParaCortar(a, b + 1, p) || b + 1 - a > 2, $"monótono {a}x{b}");
            }
            Console.WriteLine();
        }
        Checar(CorteLinhaCalculo.PuxoesParaCortar(1, 1, p) == CorteLinhaCalculo.PuxoesParaCortar(10, 10, p), "mesmo nível = equilibrado (1x1 = 10x10)");
        Checar(CorteLinhaCalculo.PuxoesParaCortar(1, 2, p) > CorteLinhaCalculo.PuxoesParaCortar(2, 1, p), "1x2 mais difícil que 2x1");
        Checar(CorteLinhaCalculo.PuxoesParaCortar(1, 3, p) > CorteLinhaCalculo.PuxoesParaCortar(1, 2, p), "1x3 mais difícil que 1x2");
        Checar(!CorteLinhaCalculo.PodeCortar(1, 4, p), "1 não corta 4");
        Checar(CorteLinhaCalculo.PodeCortar(8, 10, p) && CorteLinhaCalculo.PodeCortar(9, 10, p) && !CorteLinhaCalculo.PodeCortar(7, 10, p), "8 e 9 cortam 10; 7 não");
        // perda: exemplo obrigatório e tabela
        float[,] tab = { { 5, 3 }, { 10, 6 }, { 20, 12 }, { 30, 18 }, { 40, 24 }, { 50, 30 }, { 100, 60 }, { 150, 90 } };
        for (int i = 0; i < tab.GetLength(0); i++) Checar(Math.Abs(CorteLinhaCalculo.Perda(tab[i, 0], p) - tab[i, 1]) < 1e-4, $"perda {tab[i, 0]} m -> {tab[i, 1]} m");
        Checar(CorteLinhaCalculo.Perda(-3, p) == 0 && CorteLinhaCalculo.Perda(float.NaN, p) == 0, "perda nunca negativa/NaN");
        // cruzar sem puxar: tempo para cortar no mesmo nível
        float d = 0; int seg = 0; while (d < 1 && seg < 600) { d += CorteLinhaCalculo.DesgastePassivo(1f, 3, 3, 1f, 1f, p); seg++; }
        Console.WriteLine($"Cruzado sem puxar (nível igual, contato perfeito): corta em {seg} s");
        Checar(seg >= 25, "sem puxar quase não corta (>= 25 s)");
        // duelo mesmo nível: quem começa antes ganha; quem puxa mais rápido ganha
        Checar(Duelo(5, 5, 2f, 0f, 2f, 0.3f) == 'A', "mesmo nível, mesma frequência: quem começa antes ganha");
        Checar(Duelo(5, 5, 1.2f, 0f, 2.5f, 0.6f) == 'B', "mesmo nível: quem puxa mais rápido ganha mesmo começando depois");
        Checar(Duelo(1, 3, 5f, 0f, 1.0f, 0.5f) == 'A', "1x3: o 1 começando antes e puxando muito mais rápido corta");
        Checar(Duelo(3, 1, 2.7f, 0f, 2.7f, 0f) == 'A' && DueloTempo(3, 1, 2.7f) < 1.6f, "3x1: uma puxada curta (4 puxões) corta o 1");
        Checar(Duelo(1, 3, 1.5f, 0f, 1.5f, 0f) == 'B', "1x3 com a mesma habilidade: o 3 ganha");
        Checar(Duelo(1, 4, 5f, 0f, 0.5f, 0f) == 'B', "1x4: impossível mesmo puxando no máximo");
        Checar(Duelo(4, 4, 0f, 0f, 0f, 0f) == '-', "cruzado sem puxar 10 s: ninguém corta");
    }

    // A e B puxando a fa/fb por segundo a partir de ta/tb s; 10 s de contato perfeito. Devolve quem cortou.
    static char Duelo(int na, int nb, float fa, float ta, float fb, float tb)
    {
        var p = new CorteLinhaCalculo.Parametros();
        float wa = 0, wb = 0, proxA = ta, proxB = tb;
        for (float t = 0; t < 10f; t += DT)
        {
            wb += CorteLinhaCalculo.DesgastePassivo(DT, na, nb, 1, 1, p);
            wa += CorteLinhaCalculo.DesgastePassivo(DT, nb, na, 1, 1, p);
            if (fa > 0 && t >= proxA) { wb += CorteLinhaCalculo.DesgastePuxao(na, nb, 1, 1, p.vRef, p); proxA += 1f / fa; }
            if (fb > 0 && t >= proxB) { wa += CorteLinhaCalculo.DesgastePuxao(nb, na, 1, 1, p.vRef, p); proxB += 1f / fb; }
            if (wb >= 1) return 'A';
            if (wa >= 1) return 'B';
        }
        return '-';
    }

    static float DueloTempo(int na, int nb, float fa)
    {
        var p = new CorteLinhaCalculo.Parametros(); float wb = 0, prox = 0;
        for (float t = 0; t < 10f; t += DT) { if (t >= prox) { wb += CorteLinhaCalculo.DesgastePuxao(na, nb, 1, 1, p.vRef, p); prox += 1f / fa; } if (wb >= 1) return t; }
        return 99f;
    }

    static int Main()
    {
        TestesEspaco();
        TestesCorte();
        Console.WriteLine($"\n{ok} ok, {falhas} falhas");
        return falhas == 0 ? 0 : 1;
    }
}
