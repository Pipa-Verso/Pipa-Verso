using System;
using System.Linq;
using PipaVerse.Demo;
using PipaVerse.Diarias;

// Mesmos cenários do teste do servidor (integracao.js, "Dona Cida (Bíblia Parte 2)"), agora com as regras do jogo.
static class Programa
{
    static int total, falhas;
    static void Conferir(string nome, bool ok, object extra = null)
    {
        total++;
        if (ok) Console.WriteLine("  ok   " + nome);
        else { falhas++; Console.WriteLine("  FALHA " + nome + (extra != null ? "  -> " + extra : "")); }
    }

    static EstadoEquipamento NovoEquip() { var e = new EstadoEquipamento(); Equip.Inicial(e); return e; }

    static RegrasDiarias.Entrega Fazer(EstadoDiarias d, EstadoEquipamento e, int dia)
    {
        RegrasDiarias.Virar(d, dia);
        if (RegrasDiarias.PodeAceitar(d)) d.aceita = true;
        d.feita = true;
        return RegrasDiarias.Entregar(d, e);
    }

    static int Main()
    {
        Console.WriteLine("== calendário");
        int hoje = RegrasDiarias.DiaDe(new DateTime(2026, 10, 26, 15, 0, 0, DateTimeKind.Utc));   // 26/10/2026 = segunda
        Conferir("26/10/2026 é segunda-feira", RegrasDiarias.DiaDaSemana(hoje) == 0, RegrasDiarias.DiaDaSemana(hoje));
        Conferir("01h UTC de terça ainda é segunda em Brasília", RegrasDiarias.DiaDe(new DateTime(2026, 10, 27, 1, 0, 0, DateTimeKind.Utc)) == hoje);
        Conferir("03h UTC de terça já é terça em Brasília", RegrasDiarias.DiaDe(new DateTime(2026, 10, 27, 3, 0, 0, DateTimeKind.Utc)) == hoje + 1);
        Conferir("domingo 01/11 é da mesma semana", RegrasDiarias.SemanaDe(hoje + 6) == RegrasDiarias.SemanaDe(hoje) && RegrasDiarias.SemanaDe(hoje + 7) == RegrasDiarias.SemanaDe(hoje) + 1);

        Console.WriteLine("== cortes");
        var c = new EstadoDiarias(); RegrasDiarias.Virar(c, hoje, new Random(1));
        int bonus = 0; for (int i = 0; i < 10; i++) bonus += RegrasDiarias.ContarCorte(c, true);
        Conferir("10 cortes no mundo aberto dão +100 uma vez", bonus == 100 && RegrasDiarias.ContarCorte(c, true) == 0);
        Conferir("corte em sala não conta", RegrasDiarias.ContarCorte(c, false) == 0 && c.cortes == 11);
        RegrasDiarias.Virar(c, hoje + 1);
        Conferir("na virada a contagem volta a zero", c.cortes == 0 && !c.bonusPago);

        Console.WriteLine("== Dona Cida");
        var d = new EstadoDiarias(); var e = NovoEquip();
        RegrasDiarias.Virar(d, hoje, new Random(7));
        Conferir("segunda: roupa, prévia armação nível 1", RegrasDiarias.TarefaDe(d.dia).id == "roupa" && RegrasDiarias.TarefaDe(d.dia).peca == "armacao" && RegrasDiarias.NivelPeca(d) == 1);
        Conferir("não entrega sem aceitar", !RegrasDiarias.Entregar(d, e).pago);
        d.aceita = true;
        Conferir("não entrega antes de fazer", !RegrasDiarias.Entregar(d, e).pago);
        d.feita = true;
        var r = RegrasDiarias.Entregar(d, e);
        Conferir("entrega dá armação nível 1", r.pago && r.recebidos.Count == 1 && r.recebidos[0].tipo == "armacao" && r.recebidos[0].nivel == 1);
        Conferir("entrega repetida não dá de novo", !RegrasDiarias.Entregar(d, e).pago);
        Conferir("só uma por dia", !RegrasDiarias.PodeAceitar(d));
        RegrasDiarias.Entrega dom = null;
        for (int k = 1; k < 7; k++) { var x = Fazer(d, e, hoje + k); if (k == 6) dom = x; }
        Conferir("domingo da semana completa: carretel + pipa nível 1 juntos", dom.pago && dom.pipaSemanal && dom.recebidos.Count == 2
            && dom.recebidos[0].tipo == "carretel" && dom.recebidos[1].tipo == "pipa" && dom.recebidos[1].nivel == 1 && dom.recebidos[1].nome == "Pipa da Dona Cida");
        Conferir("a pipa semanal vem montada com as 5 peças", e.itens.Count(i => i.dentro == dom.recebidos[1].uid) == 5);
        RegrasDiarias.Virar(d, hoje + 7);
        Conferir("semana 2: estágio 2", d.estagio == 2 && RegrasDiarias.NivelPeca(d) == 2);
        d.aceita = true;
        Conferir("tarefa aceita e não feita expira na virada", RegrasDiarias.Virar(d, hoje + 8) && !d.aceita && RegrasDiarias.TarefaDe(d.dia).id == "gato");
        for (int k = 1; k < 6; k++) Fazer(d, e, hoje + 7 + k);
        r = Fazer(d, e, hoje + 13);
        Conferir("domingo com segunda perdida: só o carretel nível 2", r.pago && !r.pipaSemanal && r.recebidos.Count == 1 && r.recebidos[0].nivel == 2);
        RegrasDiarias.Virar(d, hoje + 14);
        Conferir("sem pipa semanal o estágio não sobe", d.estagio == 2);
        for (int k = 0; k < 6; k++) Fazer(d, e, hoje + 14 + k);
        r = Fazer(d, e, hoje + 20);
        Conferir("bag com a pipa extra: sem espaço, nada entregue e a fala aprovada", !r.pago && r.semEspaco && r.fala == "Libere espaço na bag e volte para pegar seu presente.");
        var extra = e.itens.First(i => i.tipo == "pipa" && i.uid != e.pipa && i.local == "bag");
        Conferir("guarda a pipa extra no baú", Equip.Mover(e, extra, "bau", out _));
        r = RegrasDiarias.Entregar(d, e);
        Conferir("voltando com espaço no mesmo dia, recebe tudo de uma vez", r.pago && r.pipaSemanal && r.recebidos.Count == 2 && r.recebidos[1].nivel == 2);
        RegrasDiarias.Virar(d, hoje + 21);
        Conferir("recebeu a pipa: estágio 3", d.estagio == 3);

        Console.WriteLine("== fase sorteada");
        var h = new EstadoDiarias(); var eh = NovoEquip();
        RegrasDiarias.Virar(h, hoje, new Random(99));
        bool certos = true;
        for (int sem = 0; sem < 5; sem++)
            for (int k = 0; k < 7; k++)
            {
                var x = Fazer(h, eh, hoje + sem * 7 + k);
                if (!x.pago || x.recebidos.Any(i => i.nivel != sem + 1)) certos = false;
                if (k == 6) { var p = x.recebidos.FirstOrDefault(i => i.tipo == "pipa"); if (p == null) certos = false; else Equip.Mover(eh, p, "bau", out _); }
            }
        Conferir("5 semanas completas: níveis 1 a 5", certos);
        RegrasDiarias.Virar(h, hoje + 35);
        int n1 = RegrasDiarias.NivelPeca(h);
        Conferir("depois do estágio 5: sorteado e fixo", RegrasDiarias.FaseSorteada(h) && n1 >= 1 && n1 <= 5 && RegrasDiarias.NivelPeca(h) == n1);
        var cont = new int[6];
        for (int k = 0; k < 700; k++) { h.dia = hoje + 35 + k; cont[RegrasDiarias.NivelPeca(h)]++; }
        Conferir("o sorteio dá os 5 níveis perto de 20% cada", Enumerable.Range(1, 5).All(n => cont[n] > 100 && cont[n] < 180), string.Join(",", cont.Skip(1)));

        Console.WriteLine($"\n{total - falhas} de {total} conferências passaram" + (falhas > 0 ? $" — {falhas} FALHARAM" : ""));
        return falhas == 0 ? 0 : 1;
    }
}
