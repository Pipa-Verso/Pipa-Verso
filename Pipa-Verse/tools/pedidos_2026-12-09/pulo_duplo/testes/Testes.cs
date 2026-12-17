// 09/12/2026: testes da regra do Espaço no ar (PuloDuplo). dotnet run
using System;
using PipaVerse;
static class Testes
{
    static int ok, falhas;
    static void Checar(bool c, string nome) { if (c) ok++; else { falhas++; Console.WriteLine("FALHOU: " + nome); } }
    const float DT = 1f / 60f;
    // simula o ar: apertos (início, fim) em s a partir do 1º pulo; alturaOk depois de 0,1 s; devolve (t do pulo duplo, t do planador)
    static (float duplo, float planador, int duplos) Ar(float dur, (float a, float b)[] apertos, bool podeAbrir = true, float alturaDesde = 0.1f, PuloDuplo p = null)
    {
        p ??= new PuloDuplo(); float tDuplo = -1, tPlan = -1; int n = 0; bool antes = true;   // o 1º aperto (do chão) já estava em baixo
        for (float t = 0; t < dur; t += DT)
        {
            bool apertado = false; foreach (var (a, b) in apertos) if (t >= a && t < b) apertado = true;
            bool desceu = apertado && !antes; antes = apertado;
            var r = p.PassoNoAr(desceu, apertado, t >= alturaDesde, podeAbrir, DT);
            if (r == PuloDuplo.Acao.PuloDuplo) { n++; if (tDuplo < 0) tDuplo = t; }
            if (r == PuloDuplo.Acao.Planador && tPlan < 0) tPlan = t;
        }
        return (tDuplo, tPlan, n);
    }
    static void Main()
    {
        // 1º pulo (0–0,1 s) e 2º toque rápido (0,3–0,4 s): só o pulo duplo
        var r = Ar(1.5f, new[] { (0f, 0.1f), (0.3f, 0.4f) });
        Checar(r.duplos == 1 && Math.Abs(r.duplo - 0.3f) < 0.02f, "toque-toque = pulo duplo no 2º toque");
        Checar(r.planador < 0, "toque-toque não abre o planador");
        // 2º toque segurado: pulo duplo na hora + planador 0,25 s depois
        r = Ar(1.5f, new[] { (0f, 0.1f), (0.3f, 1.2f) });
        Checar(r.duplos == 1 && Math.Abs(r.duplo - 0.3f) < 0.02f, "toque-segura = pulo duplo no 2º toque");
        Checar(r.planador > 0 && Math.Abs(r.planador - 0.55f) < 0.03f, $"toque-segura = planador 0,25 s depois (t={r.planador:0.000})");
        // soltou com 0,2 s (antes de 0,25): sem planador
        r = Ar(1.5f, new[] { (0f, 0.1f), (0.3f, 0.5f) });
        Checar(r.planador < 0, "soltou antes de 0,25 s = sem planador");
        // segurar o 1º pulo (do chão) nunca abre nada
        r = Ar(1.5f, new[] { (0f, 1.4f) });
        Checar(r.duplos == 0 && r.planador < 0, "segurar o 1º pulo não dá pulo duplo nem planador");
        // 3º toque no ar: nada (um pulo duplo por pulo)
        r = Ar(1.5f, new[] { (0f, 0.1f), (0.3f, 0.4f), (0.6f, 0.7f), (0.9f, 1.3f) });
        Checar(r.duplos == 1 && r.planador < 0, "3º e 4º toque no ar não dão outro pulo nem planador");
        // perto do chão (altura não deixa): o toque não conta e não gasta o pulo duplo
        r = Ar(1.5f, new[] { (0f, 0.1f), (0.12f, 0.14f), (0.5f, 0.6f) }, alturaDesde: 0.3f);
        Checar(r.duplos == 1 && Math.Abs(r.duplo - 0.5f) < 0.02f, "toque colado no chão não gasta o pulo duplo");
        // planador proibido (sem poses): pulo duplo sim, planador não
        r = Ar(1.5f, new[] { (0f, 0.1f), (0.3f, 1.2f) }, podeAbrir: false);
        Checar(r.duplos == 1 && r.planador < 0, "sem planador: só o pulo duplo");
        // chão devolve o pulo duplo
        var p = new PuloDuplo();
        Ar(1f, new[] { (0f, 0.1f), (0.3f, 0.4f) }, p: p); Checar(p.Usado, "gastou no ar");
        p.NoChao(); Checar(!p.Usado, "no chão volta a valer");
        r = Ar(1f, new[] { (0f, 0.1f), (0.3f, 0.4f) }, p: p); Checar(r.duplos == 1, "2º pulo depois do chão dá pulo duplo de novo");
        // Cancelar (fala do Digo) no meio do segurar: não abre o planador, e o pulo continua gasto
        p = new PuloDuplo(); bool ab = false;
        Checar(p.PassoNoAr(true, true, true, true, DT) == PuloDuplo.Acao.PuloDuplo, "toque = pulo duplo");
        p.Cancelar();
        for (int i = 0; i < 40; i++) ab |= p.PassoNoAr(false, true, true, true, DT) == PuloDuplo.Acao.Planador;
        Checar(!ab && p.Usado, "cancelado (fala) não abre o planador e o pulo continua gasto");
        // a espera é ajustável
        p = new PuloDuplo { esperaPlanador = 0.5f }; r = Ar(1.5f, new[] { (0f, 0.1f), (0.3f, 1.2f) }, p: p);
        Checar(Math.Abs(r.planador - 0.8f) < 0.03f, "esperaPlanador 0,5 s respeitada");
        Console.WriteLine($"{ok} ok, {falhas} falhas");
        Environment.Exit(falhas == 0 ? 0 : 1);
    }
}
