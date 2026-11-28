// [UNITY] Gerado por tools/futebol_pes_unity/portar.py a partir de C:\tools\pes\work_movimento\MovimentoPES.cs (versão de 15/10 10:21). NÃO editar aqui:
//         mude o original e rode o portar.py de novo.
// versão 2026-10-15 regras PES
// MovimentoPES.cs — locomoção, condução por toques e domínio do PES 2013 (PC), transcritos do executável.
// Usa BolaPES.cs (C:\tools\pes\work_bola\BolaPES.cs): EstadoBola, FisicaBola, MundoBola, PesMat.
// Relatório: C:\tools\pes\relatorios\movimento_drible.md (seção "Pendências fechadas"). Simulação de referência: sim_conducao.py.
//
// UNIDADES INTERNAS (iguais às da bola): 1 u = 1/256 m; velocidade inteira v -> v/256 u por quadro = v/1092,27 m/s;
// ângulo u16 (65536 = 360°), dx = cos(a), dz = -sin(a); passo fixo 60 Hz. Unity: pos = (x/256, -y/256, z/256).
// Marcação: [O] lido no código; [I] inferido (nome ou condição não confirmados). Endereços = pes2013_dec.exe, base 0x400000.
using System;
using UnityEngine;
using Random = System.Random;

namespace PipaVerse.FutebolPES
{

// ------------------------------------------------------------------------------------------------
// Ficha (player+0x5a8) — nomes oficiais (relatorios/atributos.md). Valores 0..99.
// ------------------------------------------------------------------------------------------------
[Serializable]
public sealed class FichaPES
{
    public int PePreferido;          // +0x00 bit0 (0/1)
    public int Equilibrio = 75;      // +0x04  Equilíbrio
    public int VelocidadeMaxima = 80;// +0x06  Velocidade máxima
    public int Resposta = 75;        // +0x08  Resposta
    public int Explosao = 75;        // +0x09  Explosão
    public int DriblePrecisao = 75;  // +0x0A  Drible (precisão)
    public int DribleVelocidade = 80;// +0x0B  Drible (veloc.)
    public int DominioDeBola = 80;   // +0x18  Domínio de bola
    public int PiorPePrecisao = 4;   // +0x1D bits 3–5 (0..7)
    public int AlturaCm = 180;       // +0x30 = altura - 148
    public bool HabilidadeExplosao;  // +0x2A bit0 (sobe uma faixa na aceleração) [I nome]
    public int Fadiga;               // player+0x261, 0..20 (só abaixo de 50% de estamina) [O]

    static int C(int v) { return v > 99 ? 99 : v; }
    /// Sprint (player+0x208) [O] bloco 0x105a5xx
    public int Sprint()
    {
        int s = C(VelocidadeMaxima), f = Fadiga;
        int k = s >= 95 ? s * 50 + 0xe2a : s * 25 + (s >= 90 ? 0x1752 : s >= 80 ? 0x174f : s >= 70 ? 0x17c9 : 0x1843);
        return k - 32 * f;
    }
    /// Corrida sem sprint (FUN_010094d0) [O]
    public int Corrida() { return 4 * (C(VelocidadeMaxima) - 3 * Fadiga) + 0x1670; }
    /// Velocidade máxima com bola (player+0x204, FUN_0105b650) [O]
    public int VDrib()
    {
        int d = C(DribleVelocidade); int b = 4 * (d - 3 * Fadiga);
        return b + (d >= 90 ? 0x1670 : d >= 80 ? 0x1570 : d >= 70 ? 0x1470 : 0x1370);
    }
    /// Sprint com bola (FUN_01009500) [O]
    public int SprintComBola()
    {
        int d = C(DribleVelocidade), sp = Sprint();
        if (d >= 95) return sp - 0xc6 + 2 * d;
        if (d >= 90) return sp + 3 * d - 0x129;
        if (d >= 80) return sp + (3 * d - 0x129) * 2;
        if (d >= 70) return sp - 0x418 + 8 * d;
        return sp - 0x5de + 10 * d;
    }
    /// Limite de altura proporcional (y negativo = para cima): -(H·k)/180, H em cm [O]
    public int Lim(int k) { return -(AlturaCm * k) / 180; }
    public static int Faixa(int v) { v = C(v); return v >= 95 ? 5 : v >= 90 ? 4 : v >= 80 ? 3 : v >= 70 ? 2 : 1; }  // FUN_010119c0 [O]
}

public static class Ang
{
    public static int U(int a) { return a & 0xffff; }
    public static int Dif(int a, int b) { int d = Math.Abs(U(a) - U(b)); return d > 0x8000 ? 0x10000 - d : d; }   // FUN_00481500
    public static int Girar(int alvo, int atual, int passo)                                                     // FUN_010113c0
    {
        int d = (U(alvo) - U(atual)) & 0xffff; if (d > 0x8000) d -= 0x10000;
        if (Math.Abs(d) <= passo) return U(alvo);
        return U(atual + (d > 0 ? passo : -passo));
    }
    public static int Pts(double ax, double az, double bx, double bz) { return PesMat.AngF(-(bz - az), bx - ax); } // FUN_00d8b110
    public static double Ms(int v) { return v * 60.0 / 65536.0; }
    public static int DeMs(double ms) { return (int)Math.Round(ms * 65536.0 / 60.0); }
}

// ------------------------------------------------------------------------------------------------
// LOCOMOÇÃO
// ------------------------------------------------------------------------------------------------
public static class LocomocaoPES
{
    /// Quadros para ganhar 0x1800 (FUN_01012060) [O]. Nome histórico: é a tabela com a bola (Explosão + Drible precisão),
    /// usada na condução de TODOS (humano e CPU, FUN_00f4bbe0) e na locomoção do usuário.
    public static int NHumano(FichaPES f, int v)
    {
        int A = Math.Min(f.Explosao, 99), B = Math.Min(f.DriblePrecisao, 99);
        int d = (198 - A - B) / 2, m = (A + B) / 2;
        int fx = FichaPES.Faixa(m); bool esp = f.HabilidadeExplosao; if (esp) fx = Math.Min(fx + 1, 5);
        int i = v < 0x400 ? 0 : v < 0x1100 ? 1 : v < 0x1800 ? 2 : 3; int n;
        if (fx == 5 && !esp) n = new[] { d / 2 + 18, d / 2 + 12, d / 3 + 20, d / 3 + 28 }[i];
        else if (fx == 5) n = new[] { d / 2 + 14, d / 2 + 10, d / 3 + 16, d / 3 + 22 }[i];
        else if (fx == 4) { d -= 5; n = new[] { d / 3 + 20, d / 3 + 14, d / 2 + 24, d / 2 + 32 }[i]; }
        else if (fx == 3) { d -= 10; n = new[] { d / 3 + 24, d / 3 + 18, d / 2 + 30, d / 2 + 38 }[i]; }
        else if (fx == 2) { d -= 20; n = new[] { d / 3 + 28, d / 3 + 22, d / 2 + 36, d + 48 }[i]; }
        else { d -= 30; n = new[] { d / 2 + 34, d / 2 + 30, d / 2 + 44, d + 64 }[i]; }
        return Math.Max(1, n + f.Fadiga * v / 0x1800);
    }
    /// Quadros para a CPU (FUN_01012370) [O]: só Explosão (ficha+0x09); usada na locomoção da CPU sem bola (FUN_00e70630, FUN_00f30ce0).
    public static int NCpu(FichaPES f, int v)
    {
        int A = Math.Min(f.Explosao, 99), d = Math.Min(99 - A, 60), fx = FichaPES.Faixa(A);
        int i = v < 0x400 ? 0 : v < 0x1100 ? 1 : v < 0x1800 ? 2 : 3; int n;
        if (fx == 5) n = new[] { d / 2 + 14, d / 2 + 10, d / 3 + 16, d / 3 + 22 }[i];
        else if (fx == 4) { d -= 5; n = new[] { d / 2 + 18, d / 2 + 12, d / 3 + 20, d / 3 + 28 }[i]; }
        else if (fx == 3) { d -= 10; n = new[] { d / 3 + 22, d / 3 + 16, d / 2 + 26, d / 2 + 34 }[i]; }
        else if (fx == 2) { d -= 20; n = new[] { d / 3 + 26, d / 3 + 20, d / 2 + 32, d / 2 + 40 }[i]; }
        else { d -= 30; n = new[] { d / 3 + 30, d / 3 + 24, d / 2 + 38, d + 50 }[i]; }
        return Math.Max(1, n + f.Fadiga * v / 0x1800);
    }
    /// Um quadro de aceleração/freada (FUN_0103b190) [O]
    public static int Acelera(int v, int alvo, int N, int clipe = 0)
    {
        if (v <= alvo) return Math.Min(v + 0x1800 / N, alvo);
        int Nd = (clipe == 0x25e || clipe == 0x12 || clipe == 0x1de || clipe == 0x3c3) ? N * 4 * 2 / 10
               : (clipe == 0x32 || clipe == 0x281) ? N * 3 * 2 / 10 : N * 3 / 2;
        int dec = 0x1800 / Math.Max(Nd, 1);
        return v > dec ? Math.Max(v - dec, alvo) : 0;
    }
    /// Teto pedido pelo comando: com sprint (bit 0x8000 de player+0xac, "ordem" FUN_00fef7c0) até +0x208;
    /// sem sprint (FUN_00fedfe0) limitado a FUN_010094d0. [O] Ordens limitam a velocidade a 0x400..0x2400.
    public static int AlvoComando(FichaPES f, bool sprint) { return sprint ? f.Sprint() : f.Corrida(); }

    /// Jogador do usuário SEM bola (estado 1, subestado 1, FUN_00f531a0 @0xf5457b..0xf55000) [O].
    /// Analógico (+0xb8, ajustado às linhas por FUN_00f3d600) -> ponto-alvo a 0x800 u (8 m), ou 0x3000 u (48 m) com R1.
    /// Tipo de ordem (+0x1d8): R1 -> 0 (FUN_00ff2160, aponta para o ponto) [ou 4 em casos de passe]; sem botão: contador +0x1c9
    /// sobe 1 por quadro: < 24 q (DAT_01a2aa8c) -> 4 (FUN_00fedfe0, teto = corrida); depois -> 2 (FUN_00fef7c0) ou 1; R2 zera o contador (4).
    /// Velocidade: R1 -> +0x208; sem R1 -> FUN_0103f640(FUN_010094d0) (corrida, reduzida perto de adversário). Perto do ponto
    /// (< 0x400 u): -(v_alvo_rel - 0x1100/0x1800), piso 0xA00; limitada a 0x400..+0x208.
    public struct OrdemCorrida { public double alvoX, alvoZ; public int tipo, velocidade, contador; }
    public static OrdemCorrida UsuarioSemBola(FichaPES f, double x, double z, int analogico, bool ativo, bool r1, bool r2, int contador)
    {
        var o = new OrdemCorrida();
        int dist = r1 ? 0x3000 : 0x800;
        if (ativo) { o.alvoX = x + PesMat.CosT(analogico, dist); o.alvoZ = z + PesMat.SinT(analogico, dist); }
        else { o.alvoX = x; o.alvoZ = z; }
        if (Math.Abs(o.alvoX) > 13401) o.alvoX = Math.Sign(o.alvoX) * 13401;
        if (r1) { o.tipo = 0; contador = 0; }
        else if (r2) { o.tipo = 4; contador = 0; }
        else { contador = Math.Min(contador + 1, 0x41); o.tipo = contador < 24 ? 4 : 2; }
        o.contador = contador;
        int v = r1 ? f.Sprint() : f.Corrida();
        if (o.tipo == 4) v = Math.Min(v, f.Corrida());                                  // FUN_00fedfe0
        o.velocidade = Math.Max(0x400, Math.Min(v, f.Sprint()));
        return o;
    }

    /// Corrida livre (FUN_00fee100): giro do corpo e do movimento e teto em curva [O]. modo = player+0x1cb (2 = jogo).
    public static void PassoLivre(FichaPES f, ref int v, ref int corpo, ref int mov, int analogico, int alvo, int modo, bool humano, bool janela214, int quadrosSegurando)
    {
        int vCorr = f.Corrida();
        int passo = (!janela214 && v <= vCorr) ? (v > 0x67f ? 0x200 : 0x400) : 0x100;
        if (modo == 2) passo = passo * 90 / 100; else if (modo == 3 || modo == 4) passo = passo * 70 / 100;
        if (v < 0x401 || Ang.Dif(mov, analogico) >= 0x800) corpo = Ang.Girar(analogico, corpo, passo);
        else corpo = Ang.Girar(Ang.Dif(mov, corpo) < Ang.Dif(analogico, corpo) ? mov : analogico, corpo, 0x400);
        if (v < 0x680) mov = analogico;
        else
        {
            int pm = passo;
            if (!janela214 && v < 0x1100 && quadrosSegurando > 16) pm = 0x2000;      // DAT_01a2aa84 = 16 quadros
            mov = Ang.Girar(analogico, mov, pm);
        }
        int a = Ang.Dif(mov, analogico);
        if (!janela214) alvo = a <= 0x3000 ? Math.Min(alvo, vCorr) : Math.Min(alvo, 0x1100 - (a >> 3));
        alvo = Math.Max(alvo, 0x200);
        v = Acelera(v, alvo, humano ? NHumano(f, v) : NCpu(f, v));
    }

    /// Clipe por faixa de velocidade-alvo (FUN_00fee100, modo 2) [O]
    public static int ClipePorFaixa(int alvo, int v, int modo = 2)
    {
        if (alvo <= 0x680)
        {   // frear vindo rápido
            if (v > 0x1bff) return 0x25e; if (v > 0x19ff) return modo == 4 ? 0x3f5 : 0x217;
            if (v > 0x1480) return 0x74a; if (v > 0xd80) return 0x1e7;
            return modo <= 1 ? 0x165 : modo == 2 ? 0x6ab : modo == 3 ? 0x6de : 0x6c9;
        }
        if (alvo <= 0xd80) return modo == 4 ? 0x6cb : 0x60f;
        if (alvo <= 0x1480) return modo == 4 && v < 0xa00 ? 0x95d : 0x6a5;
        return 0x606;   // sprint (0x77a usuário/curva; variantes por físico em FUN_00fde5a0)
    }
}

/// Controlador de animação com "foot sync" (FUN_00e19de0 / FUN_00e19d30) [O]: fase normalizada 0..1;
/// mesmo pé -> mantém o tempo; troca de pé (espelho) com v > 0x2ff -> avança meio ciclo da janela de laço; mistura 8 quadros.
public sealed class MotionPES
{
    public int Clipe, Quadro; public bool Espelho; public int LoopIni, LoopFim; public float Mistura;
    public void Troca(int novo, int loopIni, int loopFim, bool espelho, int v)
    {
        int ciclo = Math.Max(1, LoopFim - LoopIni);
        double fase = (LoopFim > LoopIni && Quadro >= LoopIni) ? (Quadro - LoopIni) / (double)ciclo : 0;
        if (espelho != Espelho) { Espelho = espelho; fase = v > 0x2ff ? (fase + 0.5) % 1.0 : 0; }
        Clipe = novo; LoopIni = loopIni; LoopFim = loopFim;
        Quadro = loopFim > loopIni ? loopIni + (int)(fase * (loopFim - loopIni)) : 0;
        Mistura = 8;
    }
    public void Avanca() { Quadro++; if (LoopFim > LoopIni && Quadro >= LoopFim) Quadro = LoopIni; if (Mistura > 0) Mistura--; }
}

// ------------------------------------------------------------------------------------------------
// CONDUÇÃO
// ------------------------------------------------------------------------------------------------
public enum ModoConducao { Normal, LentoR2, SprintComBola }

public sealed class CondutorPES
{
    public FichaPES F = new FichaPES();
    public double X, Z;           // posição (u)
    public int V;                 // player+0x94
    public int Corpo, Mov;        // +0x9c, +0x9e
    public int Clipe = 0x19, QClipe;
    public bool UltimoToqueMeu = true;
    public bool AdversarioPerto, Pressionado, LivreLongeDoGol = true;   // entradas de contexto (ver relatório)
    public Random Rnd = new Random(1);                                  // [I] gerador; o jogo usa FUN_004806f0
    public int ToquesDados;

    static void Prever(EstadoBola b, int quadros, out double x, out double z)
    {
        var c = b.Copia(); var r = new RngPes(0x5a);
        for (int i = 0; i < quadros; i++) FisicaBola.Passo(c, r);
        x = c.x; z = c.z;
    }
    /// Altura prevista (y, negativo = cima) daqui a 'quadros' — tabela DAT_019eace0 (FUN_00e1fa60), mesma física [O]
    public static float PreverY(EstadoBola b, int quadros)
    {
        var c = b.Copia(); var r = new RngPes(0x5a);
        for (int i = 0; i < quadros; i++) FisicaBola.Passo(c, r);
        return c.y;
    }

    /// Velocidade do toque (FUN_00e253b0 0xe26496..0xe26ea2) [O]
    public int VelToque(int clipe, int d, int vBola)
    {
        int vd = F.VDrib(), DS = Math.Min(F.DribleVelocidade, 99), B = Math.Min(F.DriblePrecisao, 99), v = V, b;
        if (clipe == 0x73d && v < 0xa00) b = vd + 0x180;
        else if (clipe == 0x73d || clipe == 0x1de)
        {
            if (v <= 0x1100 || Pressionado) b = vd + 0x280;
            else { b = vd + 8 * (0x100 - DS); if (d <= 0x40) b += 0x500; else if (d <= 0x60) b += 0x200; }
        }
        else if (clipe == 0x51a || clipe == 0x77f)
        {
            if (v <= 0x1100 || Pressionado) b = vd + 0x280;
            else { b = vd + 8 * (0xe8 - DS); if (d <= 0x80) b += 10 * (0xb0 - d); else if (d >= 0x94 && d <= 0xb0) b += 16 * (0x90 - d); }
        }
        else if (clipe == 0x876)
        {
            if (v <= 0x1100 || Pressionado) b = vd + 0x280; else { b = vd + 8 * (0xe0 - DS); if (d <= 0x80) b += 12 * (0xc0 - d); }
        }
        else if (clipe == 0x33 || clipe == 0x3c3 || clipe == 0x514 || clipe == 0x51c)
            b = v <= 0xd80 ? v * 120 / 100 + 0x200 : Pressionado ? 0x1300 : (vd + v) / 2 + 4 * (0x200 - B);
        else
        {
            b = v < 0xa00 ? v + 0x200 : v < 0x1100 ? v + 0x400 : (vd + v) / 2 + 4 * (0x200 - B);
            if (d <= 0x40) b += 0x500; else if (d <= 0x60) b += 0x200;
        }
        if (v < vBola) b += (vBola - b) / 2 + 0x100;
        int x = b + 0xc0;
        if (AdversarioPerto) x = ((99 - Math.Min(F.Equilibrio, 99)) / 20 + 100) * x / 100 + 0x200;   // FUN_0103d1d0 [I condição]
        if (clipe == 0x33 || clipe == 0x514 || clipe == 0x3c3 || clipe == 0x51c || clipe == 0x6a5 || clipe == 0x30e)
        { if (d <= 0x40 && v >= 0x1100) x = x * 92 / 100 + (d <= 0x50 ? 0x200 : 0); else x = x * 80 / 100 + (d <= 0x50 ? 0x400 : 0); }
        else if (clipe == 0x27 || clipe == 0x1f2) x = x * 110 / 100;
        else if (clipe == 0xe8 || clipe == 0x750 || clipe == 0x7bf) x = x * 120 / 100;
        else if (clipe == 0x63c || clipe == 0x7f4) x = x * 80 / 100;
        x = x * 96 / 100;
        if (LivreLongeDoGol && clipe != 0x3c3) x += 0x180;
        return x;
    }

    /// Um quadro de condução (estado 0x13/0x20 do usuário). analogico = player+0xb8; mundo = bola (BolaPES).
    /// Devolve true se houve toque neste quadro.
    /// avancarMundo (15/10): false = não chama mundo.Quadro() no fim (quem integra vários jogadores avança a bola uma vez só).
    /// aceleracaoCpu (15/10): true = usa a tabela da CPU FUN_01012370 (LocomocaoPES.NCpu) em vez de FUN_01012060.
    ///   ATENÇÃO [O]: no PES a condução (FUN_00f4bbe0, chamadas em 0xf4bbe0+ linhas do 0x210 e do freio 0xd80) usa
    ///   SEMPRE FUN_01012060, também para a CPU; FUN_01012370 aparece na locomoção sem bola (FUN_00e70630/00f30ce0).
    ///   Por isso o padrão fiel ao PES é aceleracaoCpu = false; a opção existe só para testes.
    public bool Quadro(MundoBola mundo, int analogico, ModoConducao modo, bool avancarMundo = true, bool aceleracaoCpu = false)
    {
        var b = mundo.b; int vd = F.VDrib();
        if (TempoMorto > 0) TempoMorto--;                                 // bola+0x225 decrementa no início do quadro
        double p2x, p2z, p8x, p8z, p16x, p16z;
        Prever(b, 2, out p2x, out p2z); Prever(b, 8, out p8x, out p8z); Prever(b, 16, out p16x, out p16z);
        int d = (int)Math.Sqrt((p2x - X) * (p2x - X) + (p2z - Z) * (p2z - Z));          // +0xc4
        int dirBola = Ang.Pts(X, Z, p2x, p2z);                                          // +0xbe
        // ponto-alvo: bola 16 q à frente (ou ponto de interceptação) + 0x20 u de lado (FUN_00f3d020) [O]; lado [I]
        double px = p16x, pz = p16z;
        if (!(b.vel > 0 && Ang.Dif(dirBola, b.ang) <= 0x1800)) { px = p2x; pz = p2z; }
        int a0 = Ang.Pts(X, Z, px, pz), off = Ang.U(a0 + (F.PePreferido == 0 ? 0x4000 : -0x4000));
        px += PesMat.CosT(off, 0x20); pz += PesMat.SinT(off, 0x20);
        int alvoDir = Ang.Pts(X, Z, px, pz);
        // clipe
        int novo = modo == ModoConducao.LentoR2 ? (V > 0x680 ? 0x33 : 0x19)
                 : modo == ModoConducao.SprintComBola && V > 0x1c00 ? (F.AlturaCm < 171 ? 0x76d : 0x774)     // FUN_010095e0 [O]
                 : V > 0x680 ? 0x73d : 0x19;
        if (novo != Clipe) { Clipe = novo; QClipe = novo == 0x73d ? 40 : 0; }
        // giro (f4bbe0 LAB_00f4e94a) [O]
        Corpo = Ang.Girar(alvoDir, Corpo, V > 0x9ff ? 0x180 : 0x300);
        Mov = Ang.Girar(alvoDir, Mov, 0x300);
        if (Ang.Dif(alvoDir, Mov) > 0x1800 && V < 0x800) Mov = alvoDir;
        // velocidade-alvo [O]
        int alvo = -1;
        if (modo == ModoConducao.LentoR2 && Clipe == 0x33) alvo = Math.Max(8 * Math.Min(F.DribleVelocidade, 99) + 0xde0, vd * 70 / 100);
        else if (Clipe == 0x774 || Clipe == 0x76d) alvo = F.SprintComBola();
        else if (Ang.Dif(alvoDir, Mov) <= 0x2000) alvo = modo == ModoConducao.SprintComBola ? F.SprintComBola() : vd;   // sprint: [I]
        if (alvo >= 0 && Clipe != 0x774 && Clipe != 0x76d)
        {
            double d8 = (p8x - X) * (p8x - X) + (p8z - Z) * (p8z - Z);
            if (b.vel < alvo && d8 <= 0xc400 && FichaPES.Faixa(F.DribleVelocidade) < 4 && FichaPES.Faixa(F.DriblePrecisao) < 4)
                alvo = Math.Max(Math.Max(b.vel, vd * 96 / 100), 0x1300);
        }
        if (alvo >= 0) V = LocomocaoPES.Acelera(V, alvo, aceleracaoCpu ? LocomocaoPES.NCpu(F, V) : LocomocaoPES.NHumano(F, V), Clipe);
        // integrador (vfunc 0x105a930) [O]
        X += PesMat.CosT(Mov, V) / 256.0; Z += PesMat.SinT(Mov, V) / 256.0;
        // contato (FUN_00e29060 -> FUN_00e253b0) [O]
        bool toque = false;
        int dx = PesMat.Trunc(b.x) - PesMat.Trunc(X), dz = PesMat.Trunc(b.z) - PesMat.Trunc(Z);
        int d2 = dx * dx + dz * dz;
        // FIX 2026-10-15: bola alta não é conduzida [O]
        //  (a) FUN_00f4bbe0 0xf4be4x: com a bola acima de 0x48 u (y <= -72) ou |vy| >= 3008, e (vy > 4512, ou bola acima de lim(0x90),
        //      ou vy > 1504 sem analógico) -> FUN_00fa1010 (recepção/domínio) e sai da condução;
        //  (b) FUN_00e253b0 início: bola acima de lim(0x1D0) (1,81 m p/ 1,80) -> sem contato (só cabeceio 0x6B6/0x6C4).
        //  (c) 15/10: a bola PREVISTA 6 quadros à frente (DAT_019eace0+0xe0) acima de lim(0x90) também tira da condução [O];
        //      exceções: clipes 0x1DE/0x343/0x2D1 (toques que já levantam a bola) [O]
        PedeDominio = Clipe != 0x1de && Clipe != 0x343 && Clipe != 0x2d1 &&
                      (b.y <= -72f || Math.Abs(b.vy) >= 3008) &&
                      (b.vy > 4512 || PreverY(b, 6) < F.Lim(0x90) || b.y < F.Lim(0x90) || (b.vy > 1504 && !AnalogicoAtivo));
        bool alcancavel = b.y >= F.Lim(0x1d0) && !PedeDominio;
        bool baixa = b.y >= F.Lim(0x40);
        int R2 = baixa ? ((UltimoToqueMeu && Ang.Dif(Corpo, dirBola) <= 0x2000) ? 0x3100 : 0xc40)
                       : (b.y < F.Lim(0x180) ? 0x1440 : (b.vel >= 0x6000 ? 0x4000 : 0x3100));
        if (alcancavel && TempoMorto == 0 && d < 0x281 && d2 <= R2 && b.vel <= 0x4800)
        {
            int x = VelToque(Clipe, d, b.vel);
            int dirT = (Ang.Girar(analogico, Corpo, 0x800) + 0x20) & 0xffc0;
            int r = Rnd.Next(0x180); dirT = Ang.U(dirT + (Rnd.Next(100) < 50 ? r : -r));
            // altura do toque (0xe26a34..0xe26ab8) [O] — FIX 2026-10-15: divisor 16 - Domínio/12 (era /6) e bola no chão = 3:
            //  bola abaixo de lim(0x30): alt = 3 se y >= -32 (no chão, sobe 0,52 m/s), 0 se y < -32;
            //  bola acima de lim(0x30):  alt = y/(16 - Domínio/12) - 2 (negativo: empurra a bola para baixo).
            int alt;
            if (b.y < F.Lim(0x30)) alt = PesMat.Trunc(b.y / (double)(16 - Math.Min(F.DominioDeBola, 99) / 12) - 2.0);
            else alt = b.y < -32f ? 0 : 3;
            b.vel = x; b.ang = dirT; b.vy = alt * -0xbc; b.cont = 0; b.estado = 4;
            b.spin = -0x20 - Rnd.Next(0x40);                               // bola+0x234 = -32 - rnd(64) [O]
            TempoMorto = x * 6 / 0x1800;                                   // bola+0x225 [O]
            UltimoToqueMeu = true; toque = true; ToquesDados++;
        }
        QClipe++;
        if (Clipe == 0x73d && QClipe >= 72) QClipe = 40;                  // laço 0x2A ×2
        else if ((Clipe == 0x33 || Clipe == 0x3c3) && QClipe >= 28) QClipe = 0;
        else if (Clipe == 0x774 && QClipe >= 26) QClipe = 0;
        else if (Clipe == 0x76d && QClipe >= 24) QClipe = 0;
        if (avancarMundo) mundo.Quadro();
        return toque;
    }
    public bool PedeDominio;      // FIX 2026-10-15: bola alta -> o motor deve sair da condução e chamar o domínio (FUN_00fa1010)
    public bool EmRecepcao;       // 15/10: FUN_00fa1010 aceitou -> estado 0xE (recepção) até o domínio
    public int ClipeRecepcao;     // 15/10: clipe aéreo em corrida (FUN_00f975a0) ou 0 = escolha pela altura (FUN_00f8d740)
    public bool AnalogicoAtivo = true;   // player+0xbb
    public int TempoMorto;   // bola+0x225 (decrementa 1 por quadro, 0xd9cf73)

    // ---- condução com R1 (estado 0x19, FUN_00f51c80) [O salvo indicação] ----
    // Caminho: R1 (+0xac & 0x8000) -> FUN_01024650 = comando 1 -> FUN_01025390(0x10) caso 1 -> pedido +0x200 = 0x8A
    // -> fim de FUN_00f4bbe0: se |dirMov - direção da bola 16 q à frente| < 0x1000 -> estado (0x19, 1).
    public int TapsR1;   // player+0x1d2: toques novos de R1 com analógico alinhado (máx. 4) [O]; cada um = +1 sondagem de espaço [I]
    public int VelArrancada(int n)                                                   // 0xe273be..0xe2768f [O]
    {
        int SB = F.SprintComBola(), DP = Math.Min(F.DriblePrecisao, 99);
        int vs = V >= SB - 0x100 ? SB : Math.Max(V, 0x1480);
        int x = vs * (0x128 + (99 - DP) * 70 / 100) / 256 + 0x480 * n + 0x300;
        int fx = FichaPES.Faixa(DP); x += fx == 1 ? 0x300 : fx == 2 ? 0x180 : fx == 3 ? 0xc0 : fx == 4 ? 0x80 : 0;
        return x + Rnd.Next(Math.Max(1, 2 * (99 - DP)));
    }
    public bool QuadroSprint(MundoBola mundo, int analogico, bool avancarMundo = true, bool aceleracaoCpu = false)
    {
        var b = mundo.b; int SB = F.SprintComBola();
        if (TempoMorto > 0) TempoMorto--;
        double p2x, p2z, p6x, p6z, p8x, p8z, p16x, p16z;
        Prever(b, 2, out p2x, out p2z); Prever(b, 6, out p6x, out p6z); Prever(b, 8, out p8x, out p8z); Prever(b, 16, out p16x, out p16z);
        int d = (int)Math.Sqrt((p2x - X) * (p2x - X) + (p2z - Z) * (p2z - Z));
        int dirBola = Ang.Pts(X, Z, p2x, p2z);
        double px = p16x, pz = p16z; if (Ang.Dif(dirBola, b.ang) > 0x1800) { px = p2x; pz = p2z; }
        int off = Ang.U(Ang.Pts(X, Z, px, pz) + 0x4000);
        px += PesMat.CosT(off, 0x14); pz += PesMat.SinT(off, 0x14);                  // 0x14 no estado 0x19 (FUN_00f3d020)
        int alvoDir = Ang.Pts(X, Z, px, pz);
        int lat = Math.Abs(PesMat.SinT(Ang.Dif(dirBola, b.ang), d));
        if (lat < 0xc1 && Ang.Dif(alvoDir, b.ang) <= 0x2800 && Ang.Dif(dirBola, b.ang) <= 0x2800) alvoDir = b.ang;
        // velocidade-alvo (LAB_00f52aad) [O]
        double d8 = (p8x - X) * (p8x - X) + (p8z - Z) * (p8z - Z); int alvo;
        int fDS = FichaPES.Faixa(F.DribleVelocidade), fDP = FichaPES.Faixa(F.DriblePrecisao);
        if ((fDS < 3 || fDP < 3) && b.vel + 0x200 <= V)
            alvo = (fDS < 2 && fDP < 2) ? SB * 95 / 100 : d8 < 0x2a401 ? Math.Min(SB * 97 / 100, b.vel * 105 / 100) : SB;
        else if (d8 < 0x51000)
        {
            if (d8 > 0x2a400) alvo = SB;
            else { int k = fDS == 2 ? 95 : fDS == 3 ? 97 : fDS == 4 ? 99 : fDS == 5 ? 100 : 92; alvo = Math.Max(Math.Min(SB, b.vel * 110 / 100), SB * k / 100); }
        }
        else alvo = F.Sprint();
        alvo = Math.Max(alvo, SB * (F.HabilidadeExplosao ? 98 : 96) / 100);
        int passo = V > F.Corrida() ? 0x100 : 0x200;                                     // FUN_00fee100 (ordem com sprint)
        Corpo = Ang.Girar(alvoDir, Corpo, passo); Mov = Ang.Girar(alvoDir, Mov, passo);
        V = LocomocaoPES.Acelera(V, alvo, aceleracaoCpu ? LocomocaoPES.NCpu(F, V) : LocomocaoPES.NHumano(F, V));
        X += PesMat.CosT(Mov, V) / 256.0; Z += PesMat.SinT(Mov, V) / 256.0;
        // clipe: laço de sprint 0x76D/0x774 (FUN_010095e0) e toque 0x1DD (FUN_01009260) pela fase do laço [O]
        int laco = F.AlturaCm < 171 ? 0x76d : 0x774, nl = laco == 0x76d ? 24 : 26;
        if (Clipe != laco && Clipe != 0x1dd) { Clipe = laco; QClipe = 0; }
        if (Clipe == laco)
        {
            int fase = QClipe * 10000 / nl;
            double qx = X + PesMat.CosT(Mov, V) * 6 / 256.0, qz = Z + PesMat.SinT(Mov, V) * 6 / 256.0;
            int d6 = (int)Math.Sqrt((p6x - qx) * (p6x - qx) + (p6z - qz) * (p6z - qz));
            bool ok = false; int thr = 0xb0, ini = 0;
            if (fase < 3000)
            {
                ok = true;
                if (fase > 2000) { thr = 0x90; ini = 6; } else if (fase > 1750) { thr = 0x98; ini = 4; }
                else if (fase > 500) { thr = 0xa0; ini = d6 <= 0x40 ? 4 : 2; } else ini = d6 <= 0x30 ? 2 : 0;
            }
            if (fase > 8500) { ok = true; if (d6 <= 0x30) ini = 2; }
            if (fase > 5500 && d6 <= 0x70) { ok = true; ini = d6 <= 0x50 ? 4 : d6 <= 0x60 ? 2 : ini; }
            if (ok && Ang.Dif(analogico, dirBola) <= 0x2800 && b.vel < V && d6 <= thr && Ang.Dif(alvoDir, Mov) <= 0x2000)
            { Clipe = 0x1dd; QClipe = ini; TempoMorto = 0; }
        }
        // toque (ramo 0xe26f4d)
        bool toque = false;
        int dx = PesMat.Trunc(b.x) - PesMat.Trunc(X), dz = PesMat.Trunc(b.z) - PesMat.Trunc(Z);
        int R2 = Ang.Dif(Corpo, dirBola) <= 0x2000 ? 0x3100 : 0xc40;
        // FIX 2026-10-15: no estado 0x19 a bola alta (y <= -160 ou |vy| >= 3760) vai para FUN_00fa1010 (FUN_00f51c80 0xf51e..) [O]
        PedeDominio = b.y <= -160f || Math.Abs(b.vy) >= 3760;
        if (!PedeDominio && b.y >= F.Lim(0x1d0) && TempoMorto == 0 && d < 0x281 && dx * dx + dz * dz <= R2 && b.vel <= 0x4800)
        {
            int x = VelArrancada(Math.Min(TapsR1, 4));
            int dirT = (Ang.Girar(analogico, Corpo, 0xc00) + 0x20) & 0xffc0;
            int r = Rnd.Next(4 * (0xe3 - Math.Min(F.DriblePrecisao, 99))); dirT = Ang.U(dirT + (Rnd.Next(100) < 50 ? r : -r));
            // altura (0xe27029..0xe27061) [O] — FIX 2026-10-15: bola baixa -> alt 4 (y = -28, sobe 0,69 m/s); alta -> alt = y/12
            int altS; if (b.y >= F.Lim(0x30)) { altS = 4; b.y = -28f; } else altS = PesMat.Trunc(b.y / 12.0);
            b.vel = x; b.ang = dirT; b.vy = altS * -0xbc; b.spin = -0x600 - x / 10; b.cont = 0; b.estado = 4;
            TempoMorto = 8; TapsR1 = 0; toque = true; ToquesDados++;
        }
        QClipe++;
        if (Clipe == 0x1dd && QClipe >= 32) { Clipe = laco; QClipe = 0; }                 // 0x1DD -> próximo clipe 0x76D
        else if (Clipe == laco && QClipe >= nl) QClipe = 0;
        if (avancarMundo) mundo.Quadro();
        return toque;
    }

    // ---- drible de corte (FUN_00f214d0 subtipo 8 -> 10) [O] ----
    /// Escolha do clipe: desvio pequeno (<0x6000 da direção de referência ou <0x3000 do corpo) -> 0x6FC (lento) / 0x70D (rápido, ficha+0x24&0x800) / 0x587;
    /// desvio grande -> 0x84D (lento) / 0x587 (rápido). "Lento" = jogador ou bola abaixo de 0xA00.
    public static int ClipeCorte(bool desvioPequeno, int v, int vBola, bool flagEspecial)
    {
        bool lento = v < 0xa00 || vBola < 0xa00;
        if (desvioPequeno) return lento ? 0x6fc : (flagEspecial ? 0x70d : 0x587);
        return lento ? 0x84d : 0x587;
    }
    /// Toque do corte, no quadro u16 0x24 ×2 do clipe (0x84D/0x6FC q16; 0x70D/0x587 q24).
    public void ToqueCorte(EstadoBola b, int clipe, int lado /* ±1 = FUN_00481bc0 */, int corpoInicial)
    {
        int ang = clipe == 0x84d ? 0x4000 : clipe == 0x70d ? 0x3000 : 0x2800;
        int alt = (clipe == 0x70d ? 0x10 : 4) + Rnd.Next(2);
        b.ang = Ang.U(corpoInicial + lado * ang); b.vel = 0x1c00 + Rnd.Next(0x200); b.vy = -alt * 0xbc;
        b.spin = -(10 * Math.Min(F.DriblePrecisao, 99) + 0x600); b.cont = 0; b.estado = 4;
        TempoMorto = 4;                                                    // DAT_01a2aa78
    }
}

// ------------------------------------------------------------------------------------------------
// DOMÍNIO (recepção)
// ------------------------------------------------------------------------------------------------
public static class DominioPES
{
    public enum Parte { Pe, Coxa, Peito, Cabeca, Nenhuma }
    /// Faixa de altura da bola -> parte do corpo [O] (limites H·k/180; y = centro da bola, negativo = cima)
    public static Parte ParteDoCorpo(FichaPES f, float yBola)
    {
        if (yBola < f.Lim(0x210)) return Parte.Nenhuma;     // > 2,06 m (1,80 m de altura)
        if (yBola < f.Lim(0x1d0)) return Parte.Cabeca;      // > 1,81 m: só 0x6B6/0x6C4
        if (yBola < f.Lim(0x180)) return Parte.Peito;       // 1,50–1,81 m
        if (yBola <= -56) return Parte.Coxa;                // > 0,22 m: lista de FUN_00f8d740 (escolhe pela altura de contato)
        return Parte.Pe;                                    // rasteiro: FUN_01019c60
    }
    /// Lista de FUN_00f8d740 com altura de contato do clipe (m, esqueleto de 1,80 m; medida nos clipes) [O lista / I alturas]
    public static readonly (int clipe, float alturaContato, string nome)[] Aereos =
    {
        (0x6C4, 1.68f, "peito com salto"), (0x6BF, 1.30f, "peito em pé"), (0x422, 0.97f, "peito agachando"),
        (0x69B, 0.75f, "coxa"), (0x671, 0.35f, "pé, meia altura"),
    };
    public static int EscolheAereo(float alturaBolaM)
    {
        int best = 0x671; float e = float.MaxValue;
        foreach (var a in Aereos) { float d = Math.Abs(a.alturaContato - alturaBolaM); if (d < e) { e = d; best = a.clipe; } }
        return best;
    }

    /// Erro (FUN_0103c470) [O]
    public static int Erro(FichaPES f, int x, Random r)
    {
        int c = Math.Min(f.DominioDeBola, 99); int u = c > 40 ? (c - 40) * 100 / 60 : 1;
        int e = (99 - u) * x / 100 * 5 / 10; return r.Next(256) * e / 256 + e;
    }
    /// Excesso de velocidade não amortecida (FUN_01048530) [O]; t = quadros até a bola [I]
    public static int Excesso(FichaPES f, int vJog, int vBola, float vyBola, int t, bool pePior, Random r)
    {
        int c = Math.Min(f.DominioDeBola, 99), fx = FichaPES.Faixa(c);
        int cap = fx == 5 ? 0x5800 : fx == 4 ? 0x4c00 : fx == 3 ? 0x4800 - vJog / 2 : fx == 2 ? 0x4800 - vJog : 0x4000 - vJog;
        if (vJog > 0x10ff) { if (t < 0x11) cap -= 0x1200; else if (t < 0x21) cap -= 0xa00; }
        int exc = vBola > 0x7000 ? (vBola - 0x7000) / 2 + 0x200 : vBola < cap ? r.Next(Math.Max(1, 4 * (99 - c))) : (vBola - cap) / 4;
        exc = exc * 12 / 10;
        if (cap * 8 / 10 < vBola && t < 0x31) exc += (48 - t) * vBola / (r.Next(100) < c ? 256 : 128);
        if (Math.Abs(vyBola) > 4512f) exc += 0x20 + r.Next(Math.Max(1, 3 * (99 - c)));
        int pen = 0;
        if (pePior)
        {   // FUN_010093d0: ×1,30/1,20/1,15/1,08/1,05 pela precisão do pior pé
            int p = f.PiorPePrecisao; int k = p >= 7 ? 105 : p >= 6 ? 108 : p >= 5 ? 115 : p >= 4 ? 120 : 130;
            exc = exc * k / 100; pen = 100 * k / 100 - 100;
        }
        if (c - pen <= r.Next(256) * 100 / 256 || (t < 0x21 && vJog > 0x1100)) exc *= 2;
        return Erro(f, exc, r);
    }

    public struct Saida { public int vel, ang, alt, spin, tempoMorto; }
    /// Velocidade de saída da bola no domínio (FUN_00e253b0, ramo de posse) [O]
    public static Saida Domina(FichaPES f, int clipe, int vJog, EstadoBola b, int direcao, int t, bool adversarioA2m, bool pePior, Random r)
    {
        int c = Math.Min(f.DominioDeBola, 99);
        int exc = Excesso(f, vJog, b.vel, b.vy, t, pePior, r);
        var s = new Saida { ang = direcao, spin = -0x800 - r.Next(0x100), tempoMorto = 5 };
        if (adversarioA2m)
        {   // toque sob pressão: 1,4·v + 0x800 + Erro + 1,7·exc
            s.vel = vJog * 14 / 10 + 0x800 + Erro(f, b.vel / 16, r) + exc * 17 / 10;   // argumento do Erro [I]
            s.alt = r.Next(5) + Math.Max(0, b.vy) / 0xbc / 4;                           // [I] FUN_0103b7b0
            return s;
        }
        int v;
        if (clipe == 0x671) v = 2 * exc + 0x280;
        else if (clipe == 0x672) v = 2 * exc + 0xc00;
        else v = Erro(f, r.Next(Math.Max(1, (99 - c) * 10)) + (b.vel >> 4) + vJog, r) + exc;
        v += Erro(f, 0, r);
        if (v > 0x2800) v = 0x2800;
        int alt = 2;
        if (Math.Abs(b.vy) > (32 - (99 - c) / 8) * 0xbc) alt = Math.Min(Math.Abs(b.vy) / 0xbc, 0x30) / 2;  // [I] FUN_0103bdf0
        alt += b.vel / 0x2c0 + r.Next(Math.Max(1, (99 - c) / 10));                                         // [I] parte aleatória
        if (alt < 2) alt = 2; else if (alt > 0x20) { v += (alt - 0x20) * 0x100; alt = 0x20; }
        if (b.vel > 0x3800 && t <= 40) v = v * 14 / 10;
        s.vel = v; s.alt = alt; return s;
    }

    public enum Recepcao { Rejeita, Domina, DominioAereo, DominioAereoEmCorrida }

    /// Tipo do último toque, bola+0x244, gravado por FUN_00e1d440(tipo) [O valores e quem grava; I nomes de alguns]:
    ///   0 neutro (FUN_00e1ffb0 / reinícios) · 1 passe e lançamento (FUN_00fcd3a0; reposição do goleiro FUN_00f161f0)
    ///   2 lançamento longo (FUN_00ffa3d0, FUN_00f3afa0) · 3 cruzamento (FUN_00fc44c0) · 4 chute (FUN_00fb7a90)
    ///   5 domínio/posse/condução (FUN_00e253b0, FUN_00e205f0) · 0xA goleiro espalmando/socando (FUN_00f62e10, FUN_00f65f50)
    ///   0xB desvio, rebote, bloqueio, interceptação, carrinho (FUN_00e21ce0, FUN_00e24be0, FUN_00fd9a50) · 0xD trave (FUN_00e601d0)
    ///   6/7/8/9/0xC/0xF/0x10 bolas paradas e lances especiais (FUN_0108dd70, FUN_00f19d30, FUN_00f3b6e0, FUN_01088930, FUN_012a9e80, FUN_00e205f0, FUN_00f17590)
    public const int ToqueNeutro = 0, ToquePasse = 1, ToqueLancamento = 2, ToqueCruzamento = 3, ToqueChute = 4, ToquePosse = 5,
                     ToqueAfastamento = 8, ToqueGoleiro = 10, ToqueDesvio = 0xb, ToqueTrave = 0xd;   // 8 = afastamento sem alvo (FUN_00f87cc0) [O]

    /// FUN_01045f40 [O]: "a bola não é do meu time" — verdadeiro se ninguém tem a posse (DAT_01a2ac54 == 0xFF) ou se o dono é do outro lado (+0xa1).
    public static bool BolaNaoEMinha(int ladoDono /* -1 = ninguém */, int meuLado) { return ladoDono < 0 || ladoDono != meuLado; }

    /// Ator para FUN_00f92a60: posição (u), velocidade (u/quadro, +0x1e0/+0x1e8), v (+0x94), corpo (+0x9c), mov (+0x9e),
    /// distBola (+0xc4), recebendo (estado 0xE ou 2 antes do quadro de contato do clipe).
    public struct Ator { public bool valido; public double x, z, vx, vz; public int v, corpo, mov, distBola; public bool recebendo; }
    static double Hyp(double a, double b) { return Math.Sqrt(a * a + b * b); }

    /// FUN_00f92a60 [O]: "outro jogador chega antes na bola" (true -> FUN_00fa1010 recusa). Tudo projetado 4 quadros à frente
    /// (pos + 4·vel); bola = previsão de 4 quadros (DAT_019eace0+0x94/+0x9c). comp = companheiro mais perto (FUN_00e01cd0, meu lado),
    /// adv = adversário mais perto (FUN_00e01cd0, outro lado). y5 = altura prevista em 5 q; b10 = posição prevista em 10 q.
    /// Atalho inicial (0xf92ac0) [O]: se FUN_0105aac0 (o jogador está na máscara de controle do time, ficha+0x5a4 com +0x38 ligado e
    /// +0x08/+0xB5 zerados — jogador controlado pelo usuário [I nome]) e o GOLEIRO ADVERSÁRIO (jogador 12 ou 1), projetado 4 q, está no
    /// cone de ±0x1800 do meu caminho e mais perto do que a bola -> "chega antes" (resultado guardado em +0x278 bit 0x20000).
    public static bool OutroChegaAntes(Ator eu, Ator comp, Ator adv, EstadoBola b, double b4x, double b4z, float y5, double b10x, double b10z,
                                       bool controleUsuario = false, Ator gkAdv = default)
    {
        double px = eu.x + eu.vx * 4, pz = eu.z + eu.vz * 4;
        int aB = Ang.Pts(px, pz, b4x, b4z); int dB = (int)Hyp(b4x - px, b4z - pz);
        if (controleUsuario && gkAdv.valido)
        {
            double gx = gkAdv.x + gkAdv.vx * 4, gz = gkAdv.z + gkAdv.vz * 4;
            if (Ang.Dif(Ang.Pts(px, pz, gx, gz), aB) < 0x1801 && (int)Hyp(gx - px, gz - pz) < dB) return true;
        }
        if (b.y < -384f && b.vel > 0x1000 && eu.distBola < 0x100) return false;
        if (b.y < -544f && y5 < -384f && (b10x - eu.x) * (b10x - eu.x) + (b10z - eu.z) * (b10z - eu.z) < 0x10001) return false;
        if (comp.valido)
        {
            double qx = comp.x + comp.vx * 4, qz = comp.z + comp.vz * 4;
            int aQ = Ang.Pts(px, pz, qx, qz), dQ = (int)Hyp(qx - px, qz - pz);
            double d2 = (comp.x - eu.x) * (comp.x - eu.x) + (comp.z - eu.z) * (comp.z - eu.z);
            if (Ang.Dif(aB, aQ) <= 0x2000 && Ang.Dif(Ang.Pts(qx, qz, b4x, b4z), comp.corpo) <= 0x3000 && dQ < dB + 0x80 && d2 < 6553600.0 && dB < 2560)
                return true;
        }
        if (!adv.valido) return false;
        double ox = adv.x + adv.vx * 4, oz = adv.z + adv.vz * 4;
        int aO = Ang.Pts(px, pz, ox, oz), dO = (int)Hyp(ox - px, oz - pz);
        int dOB = (int)Hyp(b4x - ox, b4z - oz), aOB = Ang.Pts(ox, oz, b4x, b4z);
        double dEuAdv2 = (adv.x - eu.x) * (adv.x - eu.x) + (adv.z - eu.z) * (adv.z - eu.z);
        bool forte = dOB < dB && Ang.Dif(aB, aO) <= 0x2000 && Ang.Dif(adv.corpo, aOB) <= 0x3000 && dO < dB && dEuAdv2 < 6553600.0 && dB < 2560;
        bool recebendo = eu.distBola > adv.distBola && adv.recebendo;
        if (forte || recebendo) return true;
        int dm = Ang.Dif(eu.mov, adv.mov);
        if (adv.v > 0x10ff && dm >= 0x2000 && dm <= 0x6000) return false;
        int u8 = Ang.Dif(aB, aO);
        if (u8 > 0xfff && !adv.recebendo) return false;
        if ((adv.v < 0x401 || dOB > 0xdf || Ang.Dif(adv.corpo, aOB) > 0x2000) &&
            (u8 > 0xc00 || Ang.Dif(b.ang, aB) < 0x6000 || dB <= dOB + 0x40 || Ang.Dif(aB, aOB) > 0x3000))
        {
            if (u8 < 0x2001 && Ang.Dif(b.ang, aB) > 0x5fff && dB < dO && dOB > 0xe0) return false;
            if (u8 > 0x2800) return false;
            if (dB <= dOB && dB <= dO) return false;
        }
        return true;
    }

    /// Altura de contato de cada clipe de recepção (m, esqueleto de 1,80 m), usada por FUN_01011590 nas escolhas por "altura mais próxima"
    /// (FUN_00f8d560 / FUN_00f8d600). Medida no quadro do evento (u16 0x24): parte de contato da tabela 0x38 (pé D) ou, sem tabela, o peito
    /// (média dos ossos 6 e 9). [I: FUN_01011590 lê a altura do contato do clipe; os valores são as nossas medições do dt0e]
    public static float AlturaContato(int clipe)
    {
        switch (clipe)
        {
            case 0x6b9: return 1.33f; case 0x686: return 1.23f; case 0x6bd: return 1.20f; case 0x6b1: return 1.22f; case 0x222: return 1.44f;
            case 0x6f7: return 0.55f; case 0x6fa: return 0.61f; case 0x836: return 0.60f; case 0x1ed: return 0.51f; case 0x1ee: return 0.95f; case 0x1f1: return 0.93f;
            default: return 1.0f;
        }
    }
    static int MaisPerto(float hBola, float escala, params int[] clipes)
    {
        int melhor = clipes[0]; float e = float.MaxValue;
        foreach (var c in clipes) { float d = Math.Abs(AlturaContato(c) * escala - hBola); if (d < e) { e = d; melhor = c; } }
        return melhor;
    }

    /// FUN_00f975a0 [O]: clipe do domínio aéreo em corrida. yk = altura prevista no índice k (≈10 q); dk = distância (u) até a bola em k;
    /// lado = ângulo entre a direção da bola e o analógico/corpo maior que 0x1000.
    public static int ClipeAereoEmCorrida(FichaPES f, float yk, int dk, bool lado)
    {
        float h = (-yk - 28f) / 256f, esc = f.AlturaCm / 180f;
        int c = MaisPerto(h, esc, 0x6b9, 0x6f7);                       // FUN_00f8d560(y, 0x6b9) com EDI = 0x6F7
        c = MaisPerto(h, esc, c, 0x6fa);                                // FUN_00f8d560(y, c) com EDI = 0x6FA
        if (dk > 0x100 && yk < f.Lim(0x150) && c == 0x6b9) c = 0x6fa;   // bola longe e acima de lim(0x150) [O]
        if (c == 0x6b9)
        {   // caso "default": FUN_00f8d600 entre {0x686, 0x6B9, 0x6BD, 0x6B1} pela altura de contato [O]
            c = MaisPerto(h, esc, 0x686, 0x6b9, 0x6bd, 0x6b1);
            if (c == 0x686 && lado) c = 0x687;
            else if (c == 0x6b9 && lado) c = 0x6ba;
        }
        return c;                                                       // 0x6F7/0x6FA com bola cruzada vão a FUN_00f92830 (0x689..0x691) [não transcrita]
    }

    /// Tabela 0x014F2BC8 (15 linhas × 17 colunas) de FUN_00f964f0 [O]: linha = 14 − índice de altura, coluna = 16 − índice de distância.
    static readonly byte[] TabRecepcaoAlta = {
        255,255,255,255,255,255,255,255,255,3,7,7,7,7,7,7,7,  255,255,255,255,255,255,255,255,255,3,7,7,7,7,7,7,7,
        0,0,0,0,3,3,3,3,3,3,7,7,7,7,7,7,7,  0,0,0,0,3,3,3,3,3,3,7,7,7,7,7,7,7,  0,0,0,0,3,3,3,3,3,3,7,7,7,7,7,7,7,
        0,0,0,0,3,3,3,3,3,3,12,12,12,12,12,12,12,  1,1,1,1,4,4,4,4,4,4,12,12,12,12,12,12,12,  1,1,1,1,4,4,4,4,4,4,8,8,8,8,8,8,8,
        1,1,1,1,4,4,4,4,4,4,8,8,8,8,8,8,8,  1,1,1,1,4,4,4,4,4,4,9,9,9,9,9,9,9,  1,1,1,1,5,5,5,5,5,5,9,9,9,9,9,9,9,
        2,2,2,2,6,6,6,6,6,6,9,9,9,9,9,9,9,  2,2,2,2,6,6,6,6,6,6,10,10,10,10,10,10,10,  2,2,2,2,6,6,6,6,6,6,10,10,10,10,10,10,10,
        2,2,2,2,6,6,6,6,6,6,10,10,10,10,10,10,10 };
    /// FUN_00f964f0 [O]: clipe da recepção alta (estado 0xE, 0). k = índice da previsão (FUN_01011b80(10 − 2·tentativa)); yk = altura prevista;
    /// distK = distância (u) até a bola prevista em k; vBola = vel da bola; anguloBola = |dir. da bola − dir. até a bola| >> 8 (uVar11);
    /// analogico/dirAnalogico/dirMov; vyPrev = vy prevista em k. Devolve 0 = não serve (tenta k menor ou recusa).
    public static int ClipeRecepcaoAlta(FichaPES f, int v, int k, float yk, int distK, int vBola, int anguloBola, bool analogico, int dirAnalogico, int dirMov,
                                        int corpo, int dirBola, int vyPrev, out bool espelho, int angBola = 0)
    {
        // lado da bola (bVar25 = (ang. da bola − direção do jogador até ela) < 0x8001) comparado ao pé preferido [O]
        bool ladoBola = Ang.U(angBola - dirBola) < 0x8001;
        espelho = ladoBola != (f.PePreferido == 1);
        int H = f.AlturaCm;
        int iDist = ((distK - v * k * 5 / 0xa00) * 0x708 / 256) / H;     // índice de distância (iVar21)
        if (iDist > 0x10) return 0;                                       // (o ramo > 0x10 só serve na 2ª tentativa com bola rápida) [O simplificado]
        if (iDist < 0) iDist = 0;                                         // [I] o jogo não protege o índice negativo
        int iAlt = (int)(Math.Abs(yk) * 180.0 * 10.0 / 256.0 / H);        // índice de altura (iVar22) = |y|·1800/(256·H)
        if (iAlt > 0xe) return 0;
        int cat = TabRecepcaoAlta[(0xe - iAlt) * 0x11 + (0x10 - iDist)];
        switch (cat)
        {
            case 0: if (anguloBola < 0x50) return espelho ? 0x1ee : 0x1f1; return 0;          // mesmo lado do pé -> 0x1F1; outro lado -> 0x1EE espelhado [O]
            case 1: case 4: case 5:
                if (vBola > 0xfff && (vBola > 0x1fff || anguloBola > 0x20))
                    return (analogico && Ang.Dif(dirAnalogico, dirMov) < 0x3000) ? 0x836 : 0x1ed;
                return 0;
            case 3:
                if (!analogico) return 0x1ed;
                if (anguloBola > 0x30) return Ang.Dif(dirAnalogico, dirMov) < 0x3000 ? 0x836 : 0x1ed;
                return 0;
            case 7: return vyPrev > -0xbc1 ? (Ang.Dif(corpo, dirBola) > 0x2000 ? 0x222 : 0x6b9) : 0;
            case 8: case 9: return 0x836;
            case 12: return 0x6b1;
            default: return 0;                                            // 2, 6, 10 e 0xFF: sem clipe nessa faixa [O]
        }
    }

    /// FUN_00fa1010 chamado pela condução (FUN_00f4bbe0 @0xf4e3c9 com os parâmetros corpo, dirMov e 1 = "pode ir ao alto") [O, salvo indicação].
    /// t = quadros desde o último toque (_DAT_01a2b344); tipo = bola+0x244; souDono = DAT_01a2ac54 sou eu; naoEMinha = FUN_01045f40.
    /// yPrev10 = altura prevista no índice FUN_01011b80(10, FUN_01009f20) (~10 q; passo 1,0/1,07/1,1/1,2 pela faixa de Explosão).
    /// vPrev6/angBola6 = velocidade e ângulo (de mim até a bola) previstos em 6 q (FUN_00f994f0).
    public static Recepcao AceitaRecepcao(FichaPES f, int v, int corpo, int mov, int dirBola, EstadoBola b, int t, int tipo, bool souDono, bool naoEMinha,
                                         int corpoAdv, bool outroChegaAntes, float yPrev10, int vPrev6, int angBola6, bool r1, bool analogico,
                                         int clipe, bool outroPertoDaBola, out int clipeAereo, int distK10 = 0, int vyPrev10 = 0, int dirAnalogico = 0)
    {
        clipeAereo = 0;
        // G1 FUN_010464b0: janela de tempo [O]
        if (!JanelaDeTempo(v, corpo, dirBola, b, t, tipo, naoEMinha, corpoAdv, outroPertoDaBola)) return Recepcao.Rejeita;
        // G2 FUN_00f92a60 [O]
        if (outroChegaAntes) return Recepcao.Rejeita;
        // G3 bola prevista acima de lim(0x90) com "pode ir ao alto" (=1 na condução) [O]
        if (yPrev10 < f.Lim(0x90))
        {
            // FUN_00f964f0: time da bola = meu ou ninguém; só para quem NÃO é o dono (ou bola desviada 0xB); t > 32; sem R1;
            // bola rápida (vel > 0xFFF ou |vy| >= 6016); corpo e movimento alinhados -> recepção alta (estado 0xE, 0) [O entrada]
            if ((!souDono || tipo == 0xb) && t > 32 && !r1 && (b.vel > 0xfff || Math.Abs(b.vy) >= 6016) && Ang.Dif(corpo, mov) < 0x2000)
            {
                int cA = ClipeRecepcaoAlta(f, v, 10, yPrev10, distK10, b.vel, Ang.Dif(b.ang, dirBola) >> 8, analogico, dirAnalogico, mov, corpo, dirBola, vyPrev10, out _, b.ang);
                if (cA != 0) { clipeAereo = cA; return Recepcao.DominioAereo; }
            }
            // FUN_00f994f0 -> FUN_00f975a0: domínio aéreo EM CORRIDA (clipes de categoria 0x09) [O]
            if ((t > 0x13 || souDono) && !naoEMinha && (v > 0x1800 || analogico))
            {
                bool ok = !(vPrev6 > 0x17ff && Ang.Dif(b.ang, angBola6) > 0x6fff);
                if (ok && v >= 0x1100 && Ang.Dif(mov, corpo) <= 0x1fff && (Ang.Dif(b.ang, corpo) >> 8) <= 0x5f)
                {
                    clipeAereo = ClipeAereoEmCorrida(f, yPrev10, distK10, Ang.Dif(b.ang, dirAnalogico) > 0x1000);
                    return Recepcao.DominioAereoEmCorrida;
                }
            }
        }
        // G4 durante os clipes de toque de sprint não há recepção [O]
        if (clipe == 0x1dd || clipe == 0x1de || clipe == 0x6fd || clipe == 0x769 || clipe == 0x784 || clipe == 0x5e8) return Recepcao.Rejeita;
        if (b.y < f.Lim(0x210) && yPrev10 < f.Lim(0x210)) return Recepcao.Rejeita;
        return Recepcao.Domina;                                            // -> estado (0xE, 0x83); clipe por FUN_00f8d740 [O]
    }

    /// FUN_010464b0 [O] (t = quadros desde o toque; tipo = bola+0x244)
    public static bool JanelaDeTempo(int v, int corpo, int dirBola, EstadoBola b, int t, int tipo, bool disputada /* FUN_01045f40 = bola não é do meu time */, int corpoAdv, bool outroPertoDaBola = false)
    {
        int vB = b.vel;
        if (tipo == 0xc || tipo == 6) return true;
        if (tipo == 1 || tipo == 8 || tipo == 3)
        {
            if (t >= 18) return true;
            if (t >= 10 && ((b.y > -64f && vB < 0x3000) || !disputada || Ang.Dif(dirBola, corpo) < 0x2801)) return true;
        }
        if ((tipo == 10 || tipo == 0xf || tipo == 0xb) && Ang.Dif(dirBola, b.ang) > 0x6fff && vB < 0x2000 && t > 11) return true;
        if (vB < 0x1000 && outroPertoDaBola) return false;                 // outro jogador a < 0x101 u (1 m) da bola [O]
        if ((tipo != 1 || disputada) && t < 0x1d && v > 0xc00 && vB > t * 0xc0 + 0x4000) return false;
        if (tipo == 1)
        {
            if (!disputada && (v < 0x600 || t > 9) && Ang.Dif(dirBola, corpo) < 0x2001 && t > 11) return true;
        }
        else if (tipo == 4 && vB > 0x3800 && t < 0x21) return false;
        if (!disputada)
        {
            if (tipo != 1 || t < 0x10 || v > 0x5ff || Ang.Dif(dirBola, corpo) > 0x2000)
            {
                if (t <= vB / 2048 + 0x10) return false;
                if (tipo != 1 && ((tipo != 10 && tipo != 0xf) || t < 0x10) &&
                    (v > 0x10ff || Ang.Dif(corpo, dirBola) > 0x2000) && (v > 0x7ff || t < 0x11))
                    return t > 0x10;
            }
        }
        else
        {
            if (t <= vB / 0xc00 + 0xe) return false;
            if (Ang.Dif(corpoAdv, dirBola) < 0x4000)
            {
                if (t <= vB / 0xc00 + 0xc) return false;
                if (v > 0x10ff || Ang.Dif(corpo, dirBola) > 0x2000) return vB / 4096 + 0xe < t;
            }
        }
        return true;
    }

    /// Primeiro toque orientado: comando pela diferença entre a direção pedida e a da bola (FUN_01013750) [O]
    /// Δ em 1/256 de volta: < 0x18 (33,75°) -> 0x1000 (seguir); > 0x4F com v > v_drib+0x200 -> 0x2003 (arrancada);
    /// > 0x6F (156°) -> 0x1002 (meia-volta); > 0x50 -> 0x1001 (135°); senão 0x1101 (lateral, 0x52 = 90°).
    public static int ComandoToque(int dirPedida, int dirBola, int v, int vDrib)
    {
        int D = Ang.Dif(dirPedida, dirBola) >> 8;
        if (D < 0x18) return 0x1000;
        if (v > vDrib + 0x200 && D > 0x4f) return 0x2003;
        if (D > 0x6f) return 0x1002;
        return D > 0x50 ? 0x1001 : 0x1101;
    }
    /// Clipes de primeiro toque rasteiro e giro gravado na tabela 0x2C (graus) [O]
    public static readonly (int clipe, int giro, int quadroToque60)[] Rasteiros =
    {
        (0x3C0, 45, 12), (0x052, -90, 12), (0x336, 135, 12), (0x036, 135, 12), (0x035, -135, 12),
        (0x637, 180, 10), (0x039, 180, 12), (0x63C, -180, 10), (0x83D, 180, 10), (0x83F, -180, 10),
    };
}

// [UNITY] classe de exemplo (MonoBehaviour) removida no port: mexia em Time.fixedDeltaTime do jogo inteiro.


}
