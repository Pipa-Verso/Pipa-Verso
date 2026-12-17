// [UNITY] Gerado por tools/futebol_pes_unity/portar.py a partir de C:\tools\pes\work_bola\BolaPES.cs (versão de 15/10 09:18). NÃO editar aqui:
//         mude o original e rode o portar.py de novo.
// versão 2026-10-15 regras PES
// BolaPES.cs — física da bola do PES 2013 (PC) transcrita do executável, quadro a quadro.
// 15/10: a geometria do gol (trave, travessão, rede, suporte, bandeira, linhas) virou parâmetro (MedidaGol).
//        MedidaGol.PES (padrão) usa exatamente as constantes do exe; resultados idênticos aos de antes.
//   Voo/quique/rolamento ........ FUN_00e1e3e0
//   Rede e armação (triângulos) .. FUN_00e94ec0 (+ FUN_00e4cc90/FUN_00e4ce10/FUN_01295060/FUN_00d86be0)
//   Trave/travessão/bandeira/suporte da rede ... FUN_00e601d0 (via FUN_00e61ce0)
//   Modo do gol (dentro/fora) ... FUN_00e2a080
// As transcrições em Python (sim_bola.py, pes_trave.py, pes_rede.py) foram comparadas bit a bit com o
// código original rodando num emulador x86 (emu.py): 0 divergências em ~29 mil casos.
// Este C# segue o mesmo texto do Python: contas intermediárias em double (o x87 do jogo trabalha
// com precisão 53 bits) e (float) exatamente onde o jogo grava float. Ver relatorios/fisica_bola.md.
//
// UNIDADES INTERNAS: 1 u = 1/256 m; y NEGATIVO = PARA CIMA; bola no chão: y = -28.
// vel/vy/spin inteiros: deslocamento por quadro = v/65536 m (1 m/s = 1092,27). Ângulo u16 (65536 = 360°).
// Passo fixo de 1/60 s. Unity: pos = (x/256, -y/256, z/256); dx = vel·cos(ang), dz = -vel·sin(ang).
using System;
using UnityEngine;
using Random = System.Random;

namespace PipaVerse.FutebolPES
{

public sealed class EstadoBola
{
    public byte estado = 0;      // 0 parada, 1 voo/quique, 2 rolando, 3 presa ao jogador, 4 recém-chutada, 5 congelada
    public int flags;            // nibble baixo != 0 => curva para o lado +
    public int cont;             // divisor da curva (u16); 0 = sem curva
    public float x, y = -28f, z;
    public int ang;              // u16
    public int vy, vel, spin;
    public EstadoBola Copia() { return (EstadoBola)MemberwiseClone(); }
}

public static class PesMat
{
    public static readonly int[] TAB = CriaTab();
    static int[] CriaTab() { var t = new int[514]; for (int i = 0; i < 513; i++) t[i] = (int)(-4096.0 * Math.Sin(i * 2.0 * Math.PI / 512.0)); t[513] = t[1]; return t; }
    public static float F(double v) { return (float)v; }
    public static int Trunc(double v)   // _ftol2 (FUN_0092e3c0)
    {
        if (double.IsNaN(v) || double.IsInfinity(v) || Math.Abs(v) >= 9.2e18) return int.MinValue;
        return unchecked((int)(long)Math.Truncate(v));
    }
    public static double Raiz(double v) { return v >= 0 ? Math.Sqrt(v) : double.NaN; }
    public static int CosT(int a, int s)   // FUN_00d8add0: s·cos(a)
    {
        unchecked { a = (a - 0x4000) & 0xffff; int i = a >> 7, f = a & 0x7f; int v = ((128 - f) * TAB[i] + TAB[i + 1] * f) / 128; return (v * s) / 4096; }
    }
    public static int SinT(int a, int s)   // FUN_00d8ad60: -s·sin(a)
    {
        unchecked { a &= 0xffff; int i = a >> 7, f = a & 0x7f; int v = ((128 - f) * TAB[i] + TAB[i + 1] * f) / 128; return (v * s) / 4096; }
    }
    const double C13 = 0.3333333432674408, PI4 = 0.7853981852531433, AT15 = 0.9827937483787537, PI2F = 1.5707963705062866;
    public const double DOISPI = 6.2831854820251465, PI = 3.1415927410125732;
    public static float AtanPes(float x)   // FUN_00d8aee0
    {
        uint bits = BitConverter.ToUInt32(BitConverter.GetBytes(x), 0) & 0x7fffffff;
        if (bits < 0x3ee00000) { float x2 = F((double)x * x); float w = F(x2 * C13); return F(x - (double)w * x); }
        float t = F(Math.Abs((double)x)); double b, u;
        if (bits < 0x3f980000) { b = PI4; u = (t - 1.0) / (t + 1.0); }
        else if (bits < 0x401c0000) { b = AT15; u = (t - 1.5) / (t * 1.5 + 1.0); }
        else { b = PI2F; u = -1.0 / t; }
        float uf = F(u); float u2 = F((double)uf * uf); float wf = F(u2 * C13);
        float r = F(b - ((double)wf * uf - uf));
        bool neg = x < 0 || (x == 0 && BitConverter.GetBytes(x)[3] >= 0x80);
        return neg ? -r : r;
    }
    public static float Atan2Pes(double y, double x)   // FUN_00d8afe0
    {
        if (x == 0) return (float)(y > 0 ? PI2F : -PI2F);
        float r = AtanPes(F(y / x));
        if (x > 0) return r;
        return y < 0 ? F(r - PI) : F(r + PI);
    }
    public static int Ang16(double rad) { return Trunc(rad / DOISPI * 65536.0 + 65536.0) & 0xffff; }
    public static int AngI(int a, int b) { return Ang16(Atan2Pes(a, b)); }                    // FUN_00d8b0d0
    public static int AngF(double y, double x) { return Ang16(Atan2Pes(F(y), F(x))); }        // FUN_00d8b090
    public static int AngPts(float ax, float az, float bx, float bz)                        // FUN_00d8b110
    { int dx = Trunc((double)bx - ax); int dz = -Trunc((double)bz - az); return Ang16(Atan2Pes(dz, dx)); }
    public static int DifAng(int p1, int p2)   // FUN_00481500
    { int d = Math.Abs(p2 - p1); if (d > 0x8000) d = (d & unchecked((int)0xffff0000)) | ((-d) & 0xffff); return d; }
}

public sealed class RngPes   // DAT_019e86a1 (xorshift 8 bits) + FUN_004806f0
{
    public byte b;
    public RngPes(byte s) { b = s; }
    public int Passo() { int r = b; r ^= (r << 5) & 0xff; r ^= r >> 3; r ^= (r << 7) & 0xff; b = (byte)r; return r; }
    public int N(int n) { return (Passo() * n) / 256; }
}

// =====================================================================================
//  VOO, QUIQUE, ROLAMENTO — FUN_00e1e3e0
// =====================================================================================
public static class FisicaBola
{
    const double ESC = 2560.0, K = 246526896.0;
    public static double DTF = 1.0;  // 60/fps
    public static int DTI = 10;      // (int)(DTF*10)
    public static bool Molhado = false;   // DAT_018e667c & 1 (o exe nunca liga)

    static float D(int V) { if (V > 29429) return V - 29429 + 14259f; if (V > 21844) return (float)(21844 - (V - 21844.0)); return V; }
    static void Jitter(EstadoBola s) { int r = Math.Abs((PesMat.Trunc(s.z) - PesMat.Trunc(s.y) + PesMat.Trunc(s.x)) % 9); s.ang = (s.ang + 4 - r) & 0xffff; }
    static void Arrasto(EstadoBola s, double sf, float vyf, int vyi, int g)
    {
        int V = PesMat.Trunc(PesMat.F(Math.Sqrt(PesMat.F(sf * sf + (double)vyf * vyf))));
        int p = V != 0 ? PesMat.Trunc(100.0 * V / (Math.Abs((double)vyf) + V)) : 0;
        double D2 = D(V); D2 *= D2;
        s.vel = PesMat.Trunc(sf - D2 * p / K);
        int q = 100 - p;
        s.vy = vyi > 0 ? PesMat.Trunc(vyi - g * D2 * q / K) : PesMat.Trunc(g * D2 * q / K + vyi);
    }
    public static void Passo(EstadoBola s, RngPes rng, ChuteInfo knuckle = null)
    {
        if (s.estado == 4) s.estado = (byte)((s.vy == 0 && s.y >= -36f) ? 2 : 1);
        if (s.estado == 1) Voo(s, rng, knuckle);
        else if (s.estado == 2) Rola(s);
        else if (s.estado == 0) { s.y = -28f; s.vy = 0; s.vel = 0; }
    }
    static void Voo(EstadoBola s, RngPes rng, ChuteInfo kn)
    {
        int sinal = (s.flags & 0xf) != 0 ? 1 : -1;
        bool semEfeito = s.spin == 0 && (s.cont == 0 || s.cont > 0xA0);
        if (s.cont != 0) s.ang = (s.ang + ((s.vel + 0x7000) / 2 * DTI * sinal / s.cont) / 140) & 0xffff;
        Jitter(s);
        int dz = PesMat.SinT(s.ang, s.vel) * DTI, dx = PesMat.SinT(s.ang - 0x4000, s.vel) * DTI;
        s.x = PesMat.F((s.x * ESC + dx) / ESC);
        s.z = PesMat.F((s.z * ESC + dz) / ESC);
        s.y = PesMat.F((s.y * ESC + (double)s.vy * DTI) / ESC);
        int g = 1;
        if (kn != null && semEfeito) g = Knuckle(s, kn);   // [OBS no código, não validado no emulador]
        if (s.y > -28f) { Quique(s, rng); return; }
        double sf = s.vel;
        float c = PesMat.F(sf > 40959 ? 0.27777099609375 : sf / 147456.0);
        float A = PesMat.F((double)s.spin * c * c);
        if (A < 0) A = PesMat.F(A * 0.75);
        if (A <= -100f) A = -100f;
        if (s.y > -96f) A = PesMat.F(A - (s.y + 96.0) * 90.0 / 100.0);
        float vyf = PesMat.F((A + 188.0) * DTF + s.vy);
        Arrasto(s, sf, vyf, PesMat.Trunc(vyf), g);
    }
    static int Knuckle(EstadoBola s, ChuteInfo kn)
    {
        if (!(kn.velChute * 100 / 0x7684 >= 0x6A && s.vel * 100 / 0x7684 >= 0x50 && kn.tipoToque == 4 && s.vel * 100 / 0x7684 >= 0x60)) return 1;
        int edi = Math.Abs(DTI * s.vy) + s.vel;
        int X = unchecked(s.vel * 100 / edi * s.vel * s.vel);
        if (PesMat.Trunc(s.vel - X / K) * 100 / 0x7684 > 100) return 1;
        int dir, taxa, g;
        switch (kn.variante)
        {
            case 1: dir = 1; taxa = 0x48; g = 2; break;  case 2: dir = -1; taxa = 0x30; g = 1; break;
            case 3: dir = -1; taxa = 0x48; g = 2; break; case 4: dir = 1; taxa = 0x30; g = 2; break;
            case 5: dir = 1; taxa = 0x48; g = 3; break;  case 6: dir = -1; taxa = 0x30; g = 2; break;
            case 7: dir = -1; taxa = 0x48; g = 3; break; default: dir = 1; taxa = 0x30; g = 1; break;
        }
        int alvo = (s.ang + dir * 0x2000) & 0xffff, dif = (alvo - s.ang) & 0xffff;
        if (dif < 0x8000) s.ang = dif > taxa ? (s.ang + taxa) & 0xffff : alvo;
        else s.ang = (0x10000 - dif) > taxa ? (s.ang - taxa) & 0xffff : alvo;
        return g;
    }
    static void Quique(EstadoBola s, RngPes rng)
    {
        s.y = -28f; int vy = s.vy, vel = s.vel;
        int R = Math.Abs(vy) * 45 / (Math.Abs(vel) + 1);
        int T = PesMat.Trunc(vel / (Math.Abs(vy) + 1.0));
        if (Molhado) T -= 4;
        if (T > 16) T = 16;
        vel -= (32 - T) * vel / 256;
        if (R > 4) vel -= vel * (R > 20 ? 18 : R - 2) / 256;
        int e = Math.Min(T * 8 + 152, 216);
        int vyn = vy < 0x2340 ? -(vy * e / 256) : ((0x1d60 - vy) * 0xb8 / 256 * 256 - e * 0x1d60) / 256;
        vyn += 0x11a;
        int sinal = (s.flags & 0xf) != 0 ? 1 : -1;
        if (s.cont != 0)
        {
            int q = 0xc000 / s.cont;
            int a = vel <= 0x4000 ? (0x5000 - vel) * q / 0x1800 : q / ((vel - 0x3000) / 4096);
            if (a > 0xc000) a = 0xc000;
            s.ang = (s.ang + sinal * a) & 0xffff; s.cont = (s.cont + 0x40) & 0xffff;
        }
        int P = Math.Abs(vyn);
        int pp = P < 0x5dc ? 0 : (P > 0x1300 ? 100 : (P - 0x5dc) * 100 / 0xd24);
        int c = s.spin / 10, w = pp * 75 / 100 + 25, m = w * c * c / 100 / 320;
        if (s.spin < 0) { vel -= 4 * m; vyn -= 4 * m / 10; } else { vel += 2 * m / 10; vyn -= m / 9; }
        int d = 2 * vel / 3, w2 = pp * 65 / 100 + 25;
        int sp = ((100 - w2) * s.spin + w2 * d) / 100; if (sp > d) sp = d; if (sp > 0x1500) sp = 0x1500;
        s.spin = sp; s.vel = vel;
        if (vel < 0x2400) { if (vyn > -0x178) { vyn = 0; s.estado = 2; } }
        else
        {
            int r = rng.Passo();
            int n = r * (vel / 0xe00 + 4) / 256 + vel / 0xe00 + 2;
            n = n * (s.ang % 0x81 + 0x100) / 0x180; n = Math.Max(2, Math.Min(n, 40));
            if (vyn > -188 * n) { s.vel -= (188 * n + vyn) * 4 / 10; vyn = -188 * n; }
        }
        Arrasto(s, s.vel, vyn, vyn, 1);
        if (s.vel < 0) { s.ang = (s.ang + 0x8000) & 0xffff; s.vel = -7 * s.vel / 10; s.spin = -4 * s.spin / 10; }
    }
    static void Rola(EstadoBola s)
    {
        Jitter(s);
        s.vel = s.vel + (s.spin - s.vel) * 12 / 100;
        s.spin = (DTI * s.vel + 40 * s.spin) / 40;
        int dz = PesMat.SinT(s.ang, s.vel) * DTI, dx = PesMat.SinT(s.ang - 0x4000, s.vel) * DTI;
        s.cont = 0;
        s.x = PesMat.F((s.x * ESC + dx) / ESC);
        s.z = PesMat.F((s.z * ESC + dz) / ESC);
        if (s.vel > 0x800) { int h = PesMat.Trunc((double)(s.ang + s.vel) + s.x + s.z); s.y = -28f - Math.Abs(h % (s.vel / 2048 + 2)); }
        else s.y = -28f;
        s.vy = 0;
        int v = PesMat.Trunc(s.vel - s.vel / 250.0);
        if (v >= 2) v -= 2;
        int V = PesMat.Trunc(PesMat.F(Math.Sqrt(PesMat.F((double)v * v)))); double Dv = D(V);
        s.vel = V != 0 ? PesMat.Trunc(v - Dv * Dv * 100.0 / K) : v;
        if (s.spin > s.vel) s.spin = s.vel;
        if (s.vel < 0x100) { s.vel = 0; s.estado = 0; }
    }
}

public sealed class ChuteInfo { public int velChute; public int tipoToque; public int variante; }

// =====================================================================================
//  TRAVE, TRAVESSÃO, BANDEIRA DE ESCANTEIO, SUPORTE DA REDE — FUN_00e601d0
// =====================================================================================
public sealed class CtxGol
{
    public int toque;            // bola+0x244 (0xd = último toque foi na armação: não repete bandeira/suporte)
    public int trava227;         // bola+0x227 (1 após trave/travessão, 2 após suporte; bloqueia toque de jogador)
    // DAT_01a2b374 = jogador que está SEGURANDO a bola (bola presa, estado 3: goleiro com a bola na mão,
    // bola dominada colada no pé etc.). Byte = jogador+0x218: bits 0-2 = time (0 casa, 1 visitante),
    // bits 3-7 = posição na escalação. 0xFF = ninguém (é zerado quando a bola é solta/chutada).
    // O travessão só é testado se ninguém segura a bola (0xFF) ou se o "dono" não é jogador de linha/goleiro dos times 0/1.
    public int jogadorComABola = 0xff;
    public int tipo;             // bola+0x168c (1 trave, 2 travessão, 3 bandeira, 4 suporte)
    public RngPes rng = new RngPes(0x5a);
    public double FV = 256.0;    // DAT_01a2aa40 = fps/60*256
    public MedidaGol medida = MedidaGol.PES;   // geometria do gol (padrão = constantes do PES)
}

public static class TravePES
{
    static float F(double v) { return (float)v; }
    static int T(double v) { return PesMat.Trunc(v); }

    static void Decompoe(ref int a, int b, ref int s, float p4)   // FUN_00e5ffe0
    {
        bool flip = Math.Abs(b - a) > 0x8000;
        if (flip) { a = (a + 0x8000) & 0xffff; b = (b + 0x8000) & 0xffff; }
        int rel = ((a - b) + 0x4000) & 0xffff;
        if (s >= 0x3000) s = (s - 0x3000) * 7 / 10 + 0x3000;
        double N = PesMat.CosT(rel, s);
        int Tn = PesMat.SinT(rel, s);
        float A = F(F(Tn * 0.6) + F(p4 * 160.0));
        int th = PesMat.Ang16(PesMat.Atan2Pes(T(-A), T(-N)));
        if (flip) b = (b + 0x8000) & 0xffff;
        a = (b + th - 0x4000) & 0xffff;
        s = T(F(PesMat.Raiz(F((double)A * A + N * N))));
    }
    static int Gira(int alvo, int passo, int b)   // FUN_010113c0
    {
        int u = (alvo - b) & 0xffff; passo &= 0xffff;
        if (u < 0x8000) { if (passo < u) return b + passo; }
        else if (passo < 0x10000 - u) return b - passo + 0x10000;
        return alvo;
    }
    static int Mistura(int a0, int h, int d, double frac)
    {
        bool mais = a0 > h ? !(h + d == a0) : (a0 == h || a0 + d == h);
        return (mais ? T(d * frac + a0) : T(a0 - d * frac)) & 0xffff;
    }

    /// prev = posição do quadro anterior (unidades do jogo); s = estado após o passo. Retorna o tipo (0 = nada).
    public static int Colide(float px, float py, float pz, EstadoBola s, CtxGol c)
    {
        var mg = c.medida;
        if (Math.Abs(s.x) < mg.Guarda) { c.tipo = 0; return 0; }
        if (s.estado == 5) return 0;
        int vel0 = s.vel; float cx = s.x, cy = s.y, cz = s.z;
        const double k = 0.0078125;
        for (int i = 1; i <= 128; i++)
        {
            double kk = 128 - i;
            float xi = F((kk * px + (double)cx * i) * k), yi = F((kk * py + (double)cy * i) * k), zi = F((kk * pz + (double)cz * i) * k);
            float ax = Math.Abs(xi), az = Math.Abs(zi);
            int dxp = T(ax - (double)mg.PosteX), dzp = T(az - (double)mg.PosteZ);
            if (dzp * dzp + dxp * dxp <= mg.RaioArm2 && yi > -mg.PosteYmin && (az - (double)mg.Diag) > Math.Abs((double)yi))
                return Poste(s, xi, yi, zi, vel0, c);
            int dyc = T(yi + (double)mg.TravY);
            if (dyc * dyc + dxp * dxp <= mg.RaioArm2)
            {
                int u = c.jogadorComABola;
                if ((u == 0xff || ((u & 7) != 0 && (u & 7) != 1)) && az < mg.TravZmax && (az - (double)mg.Diag) < Math.Abs((double)yi))
                    return Travessao(s, xi, yi, zi, vel0, c);
            }
            int dxf = T(ax - (double)mg.BandeiraX), dzf = T(az - (double)mg.BandeiraZ);
            if (dxf * dxf + dzf * dzf <= mg.BandeiraR2 && -mg.BandeiraY < yi && c.toque != 0xd) return Bandeira(s, xi, yi, zi, vel0, c);
            if (c.trava227 == 0)
            {
                int dxs = T(ax - (double)mg.SuporteX), dzs = T(az - (double)mg.SuporteZ);
                if (dxs * dxs + dzs * dzs <= mg.RaioArm2 && -mg.SuporteY < yi && c.toque != 0xd) return Suporte(s, xi, yi, zi, vel0, c);
            }
        }
        return 0;
    }
    static int Fim(EstadoBola s, CtxGol c, int tipo, int vel0)   // FUN_00e5fed0 + limite
    {
        if (s.vel < 0x800) s.vel = 0x800;
        c.tipo = tipo; c.trava227 = 1; c.toque = 0xd;
        if (s.vel > vel0) s.vel = vel0;
        return tipo;
    }
    static void Reflete(EstadoBola s, int ang0, int vel0, float nx, float nz, double FV, out float vx2, out float vz2)
    {
        float vxs = F(PesMat.CosT(ang0, vel0) / FV), vzs = F(PesMat.SinT(ang0, vel0) / FV);
        float d = F(Math.Abs((double)F((double)vzs * nz + (double)vxs * nx)));
        vx2 = F(vxs + 2.0 * nx * d); vz2 = F(vzs + 2.0 * nz * d);
    }
    static int Poste(EstadoBola s, float xi, float yi, float zi, int vel0, CtxGol c)
    {
        s.x = xi; s.y = yi; s.z = zi;
        int ang0 = s.ang;
        double vyf = s.vy; if (Math.Abs(vyf) < 1024.0) vyf = F(vyf + 1024.0);
        int rev = (ang0 + 0x8000) & 0xffff;
        int sz = zi < 0 ? -1 : 1, sx = xi < 0 ? -1 : 1;
        var mg = c.medida;
        int phi = PesMat.AngPts(F(sx * (double)mg.PosteX), F(sz * (double)mg.PosteZ), xi, zi);
        int Vn = Math.Abs(PesMat.CosT(phi - rev, s.vel));
        int mask = ((phi + 0xbfff) & 0xffff) > 0x7ffe ? 0 : 0x8000;
        int tv = PesMat.AngI(T(vyf), Vn);
        int a1 = rev, vel1 = s.vel; Decompoe(ref a1, phi, ref vel1, 0f);
        int Vv = T(F(PesMat.Raiz(F((double)Vn * Vn + vyf * vyf))));
        int tv2 = (tv + 0x8000) & 0xffff;
        int a2 = (-tv2) & 0xffff, Vv2 = Vv; Decompoe(ref a2, (-mask) & 0xffff, ref Vv2, 0f);
        s.vy = PesMat.SinT(a2, Vv2);
        int n = T(F(PesMat.Raiz((double)unchecked(vel1 * vel1 + Vv2 * Vv2))));
        int velN = n * 7 / 10;
        s.ang = a1; s.vel = velN; s.spin = 0;
        int e = a1 - rev;
        int ad = e > 0 ? (e & 0xffff) : ((-e) & 0xffff);
        if (ad > 0x2000)
        {
            int w = (rev - phi + 0x4000) & 0xffff;
            int c1 = Math.Abs(PesMat.CosT(w, 0x68)), s1 = Math.Abs(PesMat.SinT(w, 0x68));
            int kk = unchecked((s1 + 3 * c1) * velN * 25) / 32768 / 100;
            s.cont = 0x60 - Math.Min(kk, 0x48);
            int a = a1, r = rev;
            if (Math.Abs(e) > 0x8000) { a += 0x8000; r += 0x8000; }
            if ((a & 0xffff) == (r & 0xffff)) s.cont = 0x90;
            else s.flags = (s.flags & 0xf0) | ((a & 0xffff) > (r & 0xffff) ? 1 : 0);
        }
        s.spin = (velN - vel0) / 2;
        float sxp = xi > 0 ? mg.PosteX : -mg.PosteX, szp = zi > 0 ? mg.PosteZ : -mg.PosteZ;
        float dx = F(xi - (double)sxp), dz = F(zi - (double)szp);
        float L = F(PesMat.Raiz(F((double)dx * dx + (double)dz * dz)));
        if (L == 0) { dx = 1f; L = 1f; dz = 0f; }
        float nx = F(dx / (double)L), nz = F(dz / (double)L);
        float pxn = F(sxp + nx * 44.0), pzn = F(szp + nz * 44.0);
        float vx2, vz2; Reflete(s, ang0, vel0, nx, nz, c.FV, out vx2, out vz2);
        int hN = PesMat.AngF(-vz2, vx2);
        double fat = (PesMat.DifAng(hN, s.ang) & 0xff00) >= 0x6000 ? 0.5 : 0.699999988079071;
        float sp = F(F(PesMat.Raiz(F((double)vx2 * vx2 + (double)vz2 * vz2))) * c.FV * fat);
        s.x = pxn; s.z = pzn; s.vel = T(sp); s.ang = hN;
        if (Math.Abs(s.vy) <= 0x1780) s.spin = c.rng.N(100) < 0x32 ? c.rng.N(0x800) : -c.rng.N(0x800);
        return Fim(s, c, 1, vel0);
    }
    static int Travessao(EstadoBola s, float xi, float yi, float zi, int vel0, CtxGol c)
    {
        int ang0 = s.ang; s.x = xi; s.y = yi; s.z = zi;
        int rev = (ang0 + 0x8000) & 0xffff;
        double vyf = s.vy;
        int sx = 0 > xi ? -1 : 1;
        var mg = c.medida;
        int bx = (xi - sx * (double)mg.PosteX) < 0 ? 0x8000 : 0;
        int Vx = PesMat.CosT(Math.Abs(rev - 0x8000), s.vel);
        double L60 = -(double)mg.TravL - yi;
        int tc8 = (PesMat.AngI(T(L60), T((double)mg.PosteX * sx - xi)) + 0x8000) & 0xffff;
        int tv8 = (PesMat.AngI(T(vyf), Vx) + 0x8000) & 0xffff;
        float sf = F(s.spin / 65535.0 * 12288.0);
        int a1 = rev, vel1 = s.vel; Decompoe(ref a1, bx, ref vel1, 0f);
        int esi = -PesMat.SinT(a1, vel1);
        int Vv = T(F(PesMat.Raiz(F((double)Vx * Vx + vyf * vyf))));
        int a2 = tv8, Vv2 = Vv; Decompoe(ref a2, tc8, ref Vv2, 0f);
        int g = T(sf + 65536.0 - a2);
        int cg = PesMat.CosT(g, Vv2);
        int gc = T(sf + 65536.0 - tc8);
        s.x = F(PesMat.CosT(gc, 4) + (double)xi);
        s.y = F(PesMat.SinT(gc, 4) + (double)yi);
        s.vy = PesMat.SinT(g, Vv2 + 0x800) * 7 / 10;
        int th = PesMat.AngI(esi, cg); s.ang = th;
        int dd1 = T(Math.Abs(s.x) - (double)mg.PosteX), dd2 = T(s.y + (double)mg.TravY);
        if (dd1 * dd1 + dd2 * dd2 <= mg.RaioArm2) s.y = F(s.y - (double)PesMat.SinT(a2, 0xc));
        int velN = T(F(PesMat.Raiz((double)unchecked(cg * cg + esi * esi))));
        s.vel = velN;
        int diff = th - tv8;
        int si = Math.Abs(diff) & 0xffff; if (si > 0x8000) si = (-si) & 0xffff;
        if (si > 0x1800)
        {
            int Vt = T(F(PesMat.Raiz((double)unchecked(s.vy * s.vy + velN * velN))));
            int w = si >> 1;
            int v = Math.Min((Math.Abs(PesMat.SinT(w, Vt)) + Math.Abs(PesMat.CosT(w, Vt))) / 4, 0x2800);
            if (cg < 0) v = -v; if (Math.Abs(diff) > 0x8000) v = -v; if (diff <= 0) v = -v;
            s.spin = v;
        }
        int t = tc8 + 0x4000;
        if ((t > 0x2000 && t < 0x6000) || (t > 0xa000 && t < 0xe000))
        {
            int A = a1, R = rev;
            if (Math.Abs((A & 0xffff) - R) > 0x8000) { A += 0x8000; R += 0x8000; }
            int diff2 = (A & 0xffff) - (R & 0xffff);
            if ((Math.Abs(diff2) & 0xffff) > 0x4000)
            {
                int w = (R - bx + 0x4000) & 0xffff;
                int c1 = Math.Abs(PesMat.CosT(w, 0x68)), s1 = Math.Abs(PesMat.SinT(w, 0x68));
                int kk = unchecked((s1 + 3 * c1) * velN * 25) / 32768 / 100 / 4;
                s.cont = 0x60 - Math.Min(kk, 0x48);
                int a3 = A, r3 = R;
                if (Math.Abs(diff2) > 0x8000) { a3 += 0x8000; r3 += 0x8000; }
                if ((a3 & 0xffff) == (r3 & 0xffff)) s.cont = 0x90;
                else s.flags = (s.flags & 0xf0) | ((a3 & 0xffff) > (r3 & 0xffff) ? 1 : 0);
            }
        }
        int sp = (velN - vel0) / 5; s.spin = sp;
        if (vel0 != 0 && Math.Abs(xi) != mg.PosteX)
        {
            float r1 = F(-vyf / vel0);
            int sx3 = 0 > s.x ? -1 : 1;
            float r2 = F(-(L60 / F(Math.Abs((double)mg.PosteX * sx3 - xi))));
            if (r1 >= r2) { if (sp < 0) s.spin = -sp; } else { if (sp > 0) s.spin = -sp; }
        }
        if ((PesMat.DifAng(ang0, th) & 0xffff) > 0x4000) s.spin = -s.spin;
        return Fim(s, c, 2, vel0);
    }
    static int Bandeira(EstadoBola s, float xi, float yi, float zi, int vel0, CtxGol c)
    {
        int ang0 = s.ang;
        int szf = 0 > s.z ? -1 : 1, sxf = 0 > s.x ? -1 : 1;
        var mg = c.medida;
        int phi = PesMat.AngPts(F(sxf * (double)mg.BandeiraX), F(szf * (double)mg.BandeiraZ), xi, zi);
        if (!(yi < -128f)) { s.x = xi; s.y = yi; s.z = zi; }
        int rev = (ang0 + 0x8000) & 0xffff;
        int di = PesMat.DifAng(rev, phi) & 0xffff;
        di = (di + c.rng.N(0x2000)) & 0xffff; if (di > 0x4800) di = 0x4800;
        int turn = ((c.rng.N(0xb) + 0xd) * di / 10) & 0xffff;
        int e = (phi - ang0 + 0x8000) & 0xffff;
        int Tg = (e > 0x8000 ? ang0 + 0x1000 : ang0 - 0x1000) & 0xffff;
        int h = Gira(Tg, turn, rev) & 0xffff;
        int dd = PesMat.DifAng(ang0, h) & 0xffff;
        s.vel = s.vel - unchecked(dd * s.vel) / 28672;
        s.ang = h; c.toque = 0xd; c.tipo = 3;
        if (s.vel > vel0) s.vel = vel0;
        int h2;
        if (yi < -128f) { s.vel = T(vel0 * 0.6000000238418579); h2 = Mistura(ang0, Tg, PesMat.DifAng(ang0, Tg) & 0xffff, 0.25); }
        else
        {
            int d3 = PesMat.DifAng(ang0, h) & 0xffff;
            h2 = Tg;
            if (d3 >= 0x4000) h2 = h;
            if (d3 >= 0x6500) h2 = ((h - ang0) & 0xffff) > 0x8000 ? (h + 0x1000) & 0xffff : (h + 0xf000) & 0xffff;
            int v = T(s.vel * 1.5); s.vel = v;
            double lim = vel0 * 0.800000011920929;
            if (!(v <= lim)) s.vel = T(lim);
        }
        s.flags = (s.flags & 0xf0) | (((ang0 - h2) & 0xffff) <= 0x8000 ? 1 : 0);
        s.ang = h2; s.cont = (0x120 - s.vel / 256) & 0xffff;
        return 3;
    }
    static int Suporte(EstadoBola s, float xi, float yi, float zi, int vel0, CtxGol c)
    {
        int ang0 = s.ang;
        int sz = 0 > s.z ? -1 : 1, sx = 0 > s.x ? -1 : 1;
        var mg = c.medida;
        int phi = PesMat.AngPts(sx * mg.SuporteX, sz * mg.SuporteZ, xi, zi);
        s.x = xi; s.y = yi; s.z = zi;
        int rev = (ang0 + 0x8000) & 0xffff;
        int si = PesMat.DifAng(rev, phi) & 0xffff;
        si = (si + 0xc00) & 0xffff; si = (si + si) & 0xffff; si = (si + c.rng.N(0x1000)) & 0xffff;
        if (si < 0x7000) si = (si * (c.rng.N(4) + 0xe) / 10) & 0xffff;
        if (si > 0x5000) si = (c.rng.N(0x1800) + 0x5000) & 0xffff;
        int e = (phi - ang0 + 0x8000) & 0xffff;
        int Tg = (e > 0x8000 ? ang0 + 0x1000 : ang0 - 0x1000) & 0xffff;
        s.flags = (s.flags & 0xf0) | (((Tg - rev) & 0xffff) <= 0x8000 ? 1 : 0);
        s.cont = (0x90 - (si >> 8)) & 0xffff;
        int h = Gira(Tg, si, rev) & 0xffff;
        int vel = s.vel;
        int dd = PesMat.DifAng(ang0, h) & 0xffff;
        int kk = unchecked(dd * vel) / 32768;
        s.vel = T(vel - kk / 1.2999999523162842);
        s.ang = h;
        s.x = F(PesMat.CosT(h, 4) + (double)s.x); s.z = F(PesMat.SinT(h, 4) + (double)s.z);
        c.toque = 0xd; c.tipo = 4; c.trava227 = 2;
        if (s.vel > vel0) s.vel = vel0;
        float sxs = xi > 0 ? mg.SuporteX : -mg.SuporteX, szs = zi > 0 ? mg.SuporteZ : -mg.SuporteZ;
        float dx = F(xi - (double)sxs), dz = F(zi - (double)szs);
        float L = F(PesMat.Raiz(F((double)dx * dx + (double)dz * dz)));
        if (L == 0) { dx = 1f; L = 1f; dz = 0f; }
        float nx = F(dx / (double)L), nz = F(dz / (double)L);
        float vxs = F(PesMat.CosT(ang0, vel0) / c.FV), vzs = F(PesMat.SinT(ang0, vel0) / c.FV);
        float d = F(Math.Abs((double)F((double)nz * vzs + (double)nx * vxs)));
        float vx2 = F(vxs + 2.0 * nx * d), vz2 = F(vzs + 2.0 * nz * d);
        float sp = F(F(PesMat.Raiz(F((double)vx2 * vx2 + (double)vz2 * vz2))) * c.FV * 0.6499999761581421);
        int hN = PesMat.AngF(-vz2, vx2);
        s.x = F(sxs + 44.0 * nx); s.z = F(44.0 * nz + szs);
        s.vel = T(sp); s.ang = hN;
        int d1 = PesMat.DifAng(ang0, hN) & 0xffff;
        if ((PesMat.DifAng(hN, ang0) & 0xffff) >= 0x4000) return 4;
        s.ang = Mistura(ang0, hN, d1, 0.5);
        return 4;
    }
}

// =====================================================================================
//  REDE E ARMAÇÃO DO GOL (triângulos) — FUN_00e94ec0
// =====================================================================================
public sealed class TriRedePES { public float[][] v = new float[3][]; public float[] n, c, g; public int fl; }
public sealed class GolPES { public int lado; public int p5, p6; public float p7 = 8f; public int bl; public GolPES(int l) { lado = l; } }

public static class RedePES
{
    static float F(double v) { return (float)v; }
    // Tabelas do exe: v0(3) v1(3) v2(3) normal-de-empurrão(3) coeficientes(3) flags.  Coordenadas em
    // "porcentagem" do gol: x -100 = linha do gol, +100 = fundo da rede; y 100 = chão, -100 = travessão;
    // z ±100 = traves.  Flags: 1 fundo, 2/4 laterais, 8 teto, 0x10 = aresta/armação "macia".
    public static readonly float[,] DADOS_DENTRO = {
        {120.00000762939453f,100,-600,120.00000762939453f,100,0,120.00000762939453f,60.000003814697266f,0,-0.7071067690849304f,0.7071067690849304f,0,0.5f,0.5f,0.5f,0x11},
        {120.00000762939453f,100,600,120.00000762939453f,60.000003814697266f,-0f,120.00000762939453f,100,-0f,-0.7071067690849304f,0.7071067690849304f,0,0.5f,0.5f,0.5f,0x11},
        {200,100,100,-100,50,100,220,80,100,0,0.7071067690849304f,-0.7071067690849304f,0.5f,0.5f,0.5f,0x14},
        {200,100,100,-100,100,100,-100,50,100,0,0.7071067690849304f,-0.7071067690849304f,0.5f,0.5f,0.5f,0x14},
        {-100,100,-100,220,80,-100,-100,50,-100,0,0.7071067690849304f,0.7071067690849304f,0.5f,0.5f,0.5f,0x12},
        {-100,100,-100,200,100,-100,220,50,-100,0,0.7071067690849304f,0.7071067690849304f,0.5f,0.5f,0.5f,0x12},
        {130,100,90,70,-200,110,130,-200,90,-0.7071067690849304f,0,-0.7071067690849304f,0.5f,0.5f,1.2000000476837158f,0x14},
        {130,100,90,70,100,110,70,-200,110,-0.7071067690849304f,0,-0.7071067690849304f,0.5f,0.5f,1.2000000476837158f,0x14},
        {70,100,-110,130,-200,-90,70,-200,-110,-0.7071067690849304f,0,0.7071067690849304f,0.5f,0.5f,1.2000000476837158f,0x12},
        {70,100,-110,130,100,-90,130,-200,-90,-0.7071067690849304f,0,0.7071067690849304f,0.5f,0.5f,1.2000000476837158f,0x12},
        {100,100,-200,100,-100,200,100,-100,-200,-8,0,0,0.949999988079071f,0.9800000190734863f,0.9800000190734863f,0x1},
        {100,100,-200,100,100,200,100,-100,200,-8,0,0,0.949999988079071f,0.9800000190734863f,0.9800000190734863f,0x1},
        {130,130,-200,130,-130,200,130,-130,-200,-8,0,0,0.8700000047683716f,0.9800000190734863f,0.9900000095367432f,0x1},
        {130,130,-200,130,130,200,130,-130,200,-8,0,0,0.8700000047683716f,0.9800000190734863f,0.9900000095367432f,0x1},
        {160,160,-200,160,-160,200,160,-160,-200,-8,0,0,0.800000011920929f,0.9800000190734863f,1,0x1},
        {160,160,-200,160,160,200,160,-160,200,-8,0,0,0.800000011920929f,0.9800000190734863f,1,0x1},
        {200,100,100,-100,-200,100,200,-200,100,0,0,-15,0.9800000190734863f,0.9800000190734863f,0.949999988079071f,0x4},
        {200,100,100,-100,100,100,-100,-200,100,0,0,-15,0.9800000190734863f,0.9800000190734863f,0.949999988079071f,0x4},
        {200,130,110,-100,-200,100,200,-230,110,0,0,-15,0.9900000095367432f,0.9800000190734863f,0.8999999761581421f,0x4},
        {200,130,110,-100,100,100,-100,-200,100,0,0,-15,0.9900000095367432f,0.9800000190734863f,0.8999999761581421f,0x4},
        {200,160,120.00000762939453f,-100,-200,100,200,-260,120.00000762939453f,0,0,-15,1,0.9800000190734863f,0.800000011920929f,0x4},
        {200,160,120.00000762939453f,-100,100,100,-100,-200,100,0,0,-15,1,0.9800000190734863f,0.800000011920929f,0x4},
        {200,160,120.00000762939453f,-100,-200,100,200,-260,120.00000762939453f,0.7071067690849304f,0,-0.7071067690849304f,1,0.5f,0.5f,0x14},
        {200,160,120.00000762939453f,-100,100,100,-100,-200,100,0.7071067690849304f,0,-0.7071067690849304f,1,0.5f,0.5f,0x14},
        {-100,100,-100,200,-200,-100,-100,-200,-100,0,0,15,0.9800000190734863f,0.9800000190734863f,0.949999988079071f,0x2},
        {-100,100,-100,200,100,-100,200,-200,-100,0,0,15,0.9800000190734863f,0.9800000190734863f,0.949999988079071f,0x2},
        {-100,100,-100,200,-230,-110,-100,-200,-100,0,0,15,0.9900000095367432f,0.9800000190734863f,0.8999999761581421f,0x2},
        {-100,100,-100,200,130,-110,200,-200,-100,0,0,15,0.9900000095367432f,0.9800000190734863f,0.8999999761581421f,0x2},
        {-100,100,-100,200,-260,-120.00000762939453f,-100,-200,-100,0,0,15,1,0.9800000190734863f,0.800000011920929f,0x4},
        {-100,100,-100,200,160,-120.00000762939453f,200,-260,-120.00000762939453f,0,0,15,1,0.9800000190734863f,0.800000011920929f,0x4},
        {-100,100,-100,200,-260,-120.00000762939453f,-100,-200,-100,0.7071067690849304f,0,0.7071067690849304f,1,0.5f,0.5f,0x12},
        {-100,100,-100,200,160,-120.00000762939453f,200,-260,-120.00000762939453f,0.7071067690849304f,0,0.7071067690849304f,1,0.5f,0.5f,0x12},
        {200,-100,-200,-100,-100,200,-100,-100,-200,0,-8,0,0.949999988079071f,0.949999988079071f,0.8999999761581421f,0x8},
        {200,-100,-200,200,-100,200,-100,-100,200,0,-8,0,0.949999988079071f,0.949999988079071f,0.8999999761581421f,0x8},
        {200,-140,-200,-100,-100,200,-100,-100,-200,0,-8,0,0.949999988079071f,0.8999999761581421f,0.8999999761581421f,0x8},
        {200,-140,-200,200,-140,200,-100,-100,200,0,-8,0,0.949999988079071f,0.8999999761581421f,0.8999999761581421f,0x8},
        {200,-180,-200,-100,-100,200,-100,-100,-200,-0f,-8,0,0.949999988079071f,0.800000011920929f,0.8999999761581421f,0x8},
        {200,-180,-200,200,-180,200,-100,-100,200,-0f,-8,0,0.949999988079071f,0.800000011920929f,0.8999999761581421f,0x8},
        {-100,100,-100,-100,-200,-100,-100,-200,-150,1,0,0,1,0,0,0x12},
        {-100,100,-150,-100,100,-100,-100,-200,-150,1,0,0,1,0,0,0x12},
        {-100,100,100,-100,-200,150,-100,-200,100,1,0,0,1,0,0,0x14},
        {-100,100,100,-100,100,150,-100,-200,150,1,0,0,1,0,0,0x14},
        {-100,-100,-150,-100,-200,150,-100,-200,-150,1,0,0,1,0,0,0x18},
        {-100,-100,-150,-100,-100,150,-100,-200,150,1,0,0,1,0,0,0x18},
    };
    public static readonly float[,] DADOS_FORA = {
        {80,100,-100,40,-80,-90,4,-40,0,6,0,0,0.800000011920929f,0.8999999761581421f,0.8500000238418579f,0x1},
        {80,100,-100,4,-40,0,8,100,0,6,0,0,0.800000011920929f,0.8999999761581421f,0.8500000238418579f,0x1},
        {8,100,0,4,-40,0,40,-80,90,6,0,0,0.800000011920929f,0.8999999761581421f,0.8500000238418579f,0x1},
        {8,100,0,40,-80,90,80,100,100,6,0,0,0.800000011920929f,0.8999999761581421f,0.8500000238418579f,0x1},
        {70,100,-90,30.000001907348633f,-70,-85,0,-35,0,8,0,0,0.800000011920929f,0.8999999761581421f,0.8500000238418579f,0x1},
        {70,100,-90,0,-35,0,0,100,0,8,0,0,0.800000011920929f,0.8999999761581421f,0.8500000238418579f,0x1},
        {0,100,0,0,-35,0,30.000001907348633f,-70,85,8,0,0,0.800000011920929f,0.8999999761581421f,0.8500000238418579f,0x1},
        {0,100,0,30.000001907348633f,-70,85,70,100,90,8,0,0,0.800000011920929f,0.8999999761581421f,0.8500000238418579f,0x1},
        {60.000003814697266f,100,-80,20,-60.000003814697266f,-80,-2,-30.000001907348633f,0,8,0,0,0.800000011920929f,0.8999999761581421f,0.8500000238418579f,0x1},
        {60.000003814697266f,100,-80,-2,-30.000001907348633f,0,-6.000000476837158f,100,0,8,0,0,0.800000011920929f,0.8999999761581421f,0.8500000238418579f,0x1},
        {-6.000000476837158f,100,0,-2,-30.000001907348633f,0,20,-60.000003814697266f,80,8,0,0,0.800000011920929f,0.8999999761581421f,0.8500000238418579f,0x1},
        {-6.000000476837158f,100,0,20,-60.000003814697266f,80,60.000003814697266f,100,80,8,0,0,0.800000011920929f,0.8999999761581421f,0.8500000238418579f,0x1},
        {80,100,100,40,-80,90,-100,-100,100,3,0,10,0.8500000238418579f,0.8500000238418579f,0.800000011920929f,0x4},
        {80,100,100,-100,-100,100,-100,100,100,3,0,10,0.8500000238418579f,0.8500000238418579f,0.800000011920929f,0x4},
        {70,100,90,30.000001907348633f,-70,85,-100,-100,100,3,0,10,0.8500000238418579f,0.8999999761581421f,0.800000011920929f,0x4},
        {70,100,90,-100,-100,100,-100,100,100,3,0,10,0.8500000238418579f,0.8999999761581421f,0.800000011920929f,0x4},
        {60.000003814697266f,100,80,20,-60.000003814697266f,80,-100,-100,100,3,0,5,0.800000011920929f,1,0.800000011920929f,0x4},
        {60.000003814697266f,100,80,-100,-100,100,-100,100,100,3,0,5,0.800000011920929f,1,0.800000011920929f,0x4},
        {-100,100,-100,-100,-100,-100,40,-80,-90,3,0,-10,0.8500000238418579f,0.8500000238418579f,0.800000011920929f,0x2},
        {-100,100,-100,40,-80,-90,80,100,-100,3,0,-10,0.8500000238418579f,0.8500000238418579f,0.800000011920929f,0x2},
        {-100,100,-100,-100,-100,-100,30.000001907348633f,-70,-85,3,0,-10,0.8500000238418579f,0.8999999761581421f,0.800000011920929f,0x2},
        {-100,100,-100,30.000001907348633f,-70,-85,70,100,-90,3,0,-10,0.8500000238418579f,0.8999999761581421f,0.800000011920929f,0x2},
        {-100,100,-100,-100,-100,-100,20,-60.000003814697266f,-80,3,0,-5,0.800000011920929f,1,0.800000011920929f,0x2},
        {-100,100,-100,20,-60.000003814697266f,-80,60.000003814697266f,100,-80,3,0,-5,0.800000011920929f,1,0.800000011920929f,0x2},
        {40,-80,-90,-100,-100,-100,-100,-100,0,1.5f,2,0,0.8999999761581421f,0.8999999761581421f,0.9300000071525574f,0x8},
        {40,-80,-90,-100,-100,0,4,-24,0,1.5f,2,0,0.8999999761581421f,0.8999999761581421f,0.9300000071525574f,0x8},
        {4,-24,0,-100,-100,0,-100,-100,100,1.5f,2,0,0.8999999761581421f,0.8999999761581421f,0.9300000071525574f,0x8},
        {4,-24,0,-100,-100,100,40,-80,90,1.5f,2,0,0.8999999761581421f,0.8999999761581421f,0.9300000071525574f,0x8},
        {30.000001907348633f,-70,-85,-100,-100,-100,-100,-100,0,4,4,0,0.8999999761581421f,0.8500000238418579f,0.9200000166893005f,0x8},
        {30.000001907348633f,-70,-85,-100,-100,0,0,-7,0,4,4,0,0.8999999761581421f,0.8500000238418579f,0.9200000166893005f,0x8},
        {0,-7,0,-100,-100,0,-100,-100,100,4,4,0,0.8999999761581421f,0.8500000238418579f,0.9200000166893005f,0x8},
        {0,-7,0,-100,-100,100,30.000001907348633f,-70,85,4,4,0,0.8999999761581421f,0.8500000238418579f,0.9200000166893005f,0x8},
    };
    public static readonly TriRedePES[] DENTRO = MedidaGol.PES.Dentro, FORA = MedidaGol.PES.Fora;

    static float[] Transf(float x, float y, float z, MedidaGol mg)   // FUN_01294ba0 (495/466/13440/640/951 = MedidaGol.PES)
    {
        float X = F((x + 100.0) / 200.0), Y = F((y - 100.0) / 200.0), Z = F(z / 100.0);
        float gx = F(((1.0 - Y) * (double)mg.ProfBase + Y * (double)mg.ProfTopo) * X + (double)mg.PosteX), gy = F(Y * (double)mg.TravY), gz = F(Z * (double)mg.PosteZ);
        return new[] { F(gx / 256.0), F(gy / -256.0), F(gz / 256.0) };
    }
    internal static TriRedePES[] Monta(float[,] d, MedidaGol mg)
    {
        var r = new TriRedePES[d.GetLength(0)];
        for (int i = 0; i < r.Length; i++)
        {
            var t = new TriRedePES();
            for (int k = 0; k < 3; k++) t.v[k] = Transf(d[i, 3 * k], d[i, 3 * k + 1], d[i, 3 * k + 2], mg);
            t.n = new[] { d[i, 9], d[i, 10], d[i, 11] }; t.c = new[] { d[i, 12], d[i, 13], d[i, 14] }; t.fl = (int)d[i, 15];
            t.g = NormalTri(t.v); r[i] = t;
        }
        return r;
    }
    static float[] Sub(float[] a, float[] b) { return new[] { F((double)a[0] - b[0]), F((double)a[1] - b[1]), F((double)a[2] - b[2]) }; }
    static float[] Add(float[] a, float[] b) { return new[] { F((double)a[0] + b[0]), F((double)a[1] + b[1]), F((double)a[2] + b[2]) }; }
    static float[] Esc(float[] a, double s) { return new[] { F(s * a[0]), F(a[1] * s), F(s * a[2]) }; }
    static float[] Normaliza(float[] a)   // FUN_011fa0a0
    {
        double x = a[0], y = a[1], z = a[2];
        float L = F(PesMat.Raiz(F((x * x + y * y) + z * z)));
        if (L == 0) return new[] { 1f, 1f, 1f };
        float inv = F(1.0 / L);
        return new[] { F(x * inv), F(inv * y), F(inv * z) };
    }
    static float[] Cruz(float[] a, float[] b)   // FUN_00416ca0
    {
        float t0 = F((double)b[0] * a[2] - (double)a[0] * b[2]), t1 = F((double)b[1] * a[0] - (double)a[1] * b[0]);
        return new[] { F((double)a[1] * b[2] - (double)b[1] * a[2]), t0, t1 };
    }
    static float[] NormalTri(float[][] v)   // FUN_00d86ac0
    {
        float[] A = Sub(v[2], v[1]), B = Sub(v[0], v[1]);
        return Normaliza(new[] { F((double)B[2] * A[1] - (double)A[2] * B[1]), F((double)B[0] * A[2] - (double)B[2] * A[0]), F((double)A[0] * B[1] - (double)B[0] * A[1]) });
    }
    static float Dot3(float[] a, float[] b) { return F(((double)a[1] * b[1] + (double)b[0] * a[0]) + (double)a[2] * b[2]); }
    static float? SegTri(float[] O, float[] D, float Ls, TriRedePES tri)   // FUN_00d86be0
    {
        float[] n = tri.g, v0 = tri.v[0], v1 = tri.v[1], v2 = tri.v[2];
        float[] V = Esc(D, Ls);
        float den = F(((double)V[1] * n[1] + (double)n[0] * V[0]) + (double)V[2] * n[2]);
        if (den == 0) return null;
        float e = F(((double)v0[1] * n[1] + (double)v0[0] * n[0]) + (double)v0[2] * n[2]);
        float o = F(((double)O[1] * n[1] + (double)O[0] * n[0]) + (double)O[2] * n[2]);
        float t = F(((double)e - o) / den);
        float[] P = Add(O, Esc(V, t));
        for (int k = 0; k < 3; k++) if (v0[k] > P[k] && v1[k] > P[k] && v2[k] > P[k]) return null;
        for (int k = 0; k < 3; k++) if (v0[k] < P[k] && v1[k] < P[k] && v2[k] < P[k]) return null;
        float[] a = Sub(v0, P), b = Sub(v1, P), c = Sub(v2, P);
        float[] ab = Cruz(a, b), bc = Cruz(b, c), ca = Cruz(c, a);
        float d1 = F(((double)bc[1] * ab[1] + (double)bc[0] * ab[0]) + (double)bc[2] * ab[2]);
        if (!(0 < d1)) return null;
        float d2 = F(((double)ca[1] * bc[1] + (double)ca[0] * bc[0]) + (double)ca[2] * bc[2]);
        if (!(0 < d2)) return null;
        return t;
    }

    /// modo = bola+0x1688: 0 nada, 1 bola dentro do gol, 2 bola fora (por trás/cima). Antes do passo físico.
    public static void Colide(GolPES gol, EstadoBola st, int modo, double FV = 256.0, MedidaGol mg = null)
    {
        mg = mg ?? MedidaGol.PES;
        if (modo == 0) { gol.bl = 0; gol.p5 = 0; gol.p6 = 0; return; }
        float[] p = { F(st.x * 0.00390625), F(st.y * -0.00390625), F(st.z * 0.00390625) };
        float vx = F(F(PesMat.CosT(st.ang, st.vel) / FV) / 256.0);
        float vy = F(F(st.vy / FV) / -256.0);
        float vz = F(F(PesMat.SinT(st.ang, st.vel) / FV) / 256.0);
        float Gx = F(p[0] * 256.0), Gy = F(-256.0 * p[1]), Gz = F(p[2] * 256.0);
        if (Math.Abs(Gz) > mg.RedeZmax || !(Math.Abs(Gx) >= mg.LinhaGol)) { gol.p5 = 0; gol.p6 = 0; }
        if (gol.lado == 1) { p[0] = F(p[0] * -1.0); p[2] = F(p[2] * -1.0); vx = F(vx * -1.0); vz = F(vz * -1.0); }
        float[] P0;
        if (modo == 1) P0 = new[] { F(mg.RedeP0x / 256.0), F(mg.RedeP0y / -256.0), 0f };
        else
        {
            float[] C = { F(mg.RedeCx / 256.0), F(mg.RedeCy / -256.0), 0f };
            P0 = Add(C, Esc(Normaliza(Sub(p, C)), mg.RedeRaio));
        }
        float[] d = Sub(p, P0);
        float L = F(PesMat.Raiz(F(((double)d[0] * d[0] + (double)d[1] * d[1]) + (double)d[2] * d[2])));
        if (L == 0) return;
        float inv = F(1.0 / L);
        float[] D = { F((double)d[0] * inv), F((double)d[1] * inv), F((double)inv * d[2]) };
        TriRedePES[] tris = modo == 1 ? mg.Dentro : mg.Fora;
        var hits = new System.Collections.Generic.List<TriRedePES>();
        foreach (var t in tris) { float? r = SegTri(P0, D, L, t); if (r.HasValue && r.Value >= 0f && r.Value < 1f) hits.Add(t); }
        if (hits.Count == 0) return;
        int bl = 0; foreach (var t in hits) bl |= t.fl;
        int spin = st.spin, cont = st.cont, flg = st.flags & 0xf;
        float inv10 = F(1.0 / 10.0), inv2560 = F(1.0 / 2560.0);
        foreach (var t in hits)
        {
            float[] n = t.n, c = t.c;
            if ((t.fl & 0x10) != 0)
            {
                float[] g = t.g;
                float d1 = F(((double)g[1] * vy + (double)g[0] * vx) + (double)g[2] * vz);
                if (!(d1 < 0)) continue;
                float d2 = F(((double)vy * n[1] + (double)vx * n[0]) + (double)n[2] * vz);
                if (!(d2 < 0)) continue;
                float s = F(d2 * -2.0);
                float[] w = { F((double)n[0] * c[0]), F((double)n[1] * c[1]), F((double)n[2] * c[2]) };
                float[] u = Esc(Esc(Esc(w, s), 5.0), inv10);
                vx = F((double)u[0] + vx); vy = F((double)u[1] + vy); vz = F((double)u[2] + vz);
                continue;
            }
            if (modo == 2 && (bl & 6) != 0)
            {
                double p7 = gol.p7;
                if (Gy <= mg.RedeAltoGy)
                {
                    if (vy > vx && vy > vz) { vx = F(n[0] / 2560.0 * 13.0 / 10.0 + vx); gol.p5 = 1; vz = F(n[2] / 2560.0 * 13.0 / 10.0 + vz); }
                    else if (gol.p5 == 0) { vx = F(p7 * n[0] / 2560.0 * 13.0 / 10.0 + vx); gol.p5 = 1; vz = F(n[2] * p7 / 2560.0 * 13.0 / 10.0 + vz); }
                    else
                    {
                        float[] u = Esc(Esc(Esc(Esc(n, F(p7 * 0.5)), inv2560), 5.0), inv10);
                        vx = F((double)u[0] + vx); vy = F((double)u[1] + vy); vz = F((double)u[2] + vz);
                    }
                }
                else if (vx <= vz || gol.p6 == 2)
                {
                    if (gol.p6 != 1)
                    {
                        double k = p7 + 2.0;
                        vx = F(n[0] * k / 2560.0 * 13.0 / 10.0 + vx); gol.p6 = 2; vz = F(n[2] * k / 2560.0 * 13.0 / 10.0 + vz);
                    }
                }
                else
                {
                    float[] u = Esc(Esc(Esc(Esc(n, F(p7 * 0.5)), inv2560), 13.0), inv10);
                    vx = F((double)u[0] + vx); vy = F((double)u[1] + vy); vz = F((double)u[2] + vz);
                    vz = 0 > vz ? 0.01f : -0.01f; gol.p6 = 1;
                }
            }
            else
            {
                bool alto = p[1] >= mg.RedeAltoP1 || p[0] <= -mg.RedeFundoX || p[0] >= mg.RedeFundoX;
                float[] u = Esc(Esc(Esc(Esc(n, 0.5), inv2560), alto ? 30.0 : 20.0), inv10);
                vx = F((double)u[0] + vx); vy = F((double)u[1] + vy); vz = F((double)u[2] + vz);
                if (!alto && spin > 0x100) spin = 0x100;
            }
            vx = F((double)c[0] * vx); vy = F((double)c[1] * vy); vz = F((double)vz * c[2]);
        }
        bool voo = vy > 0;
        if ((bl & 6) != 0)
        {
            int a = vx == 0 ? 0 : PesMat.Trunc(9.5 / vx) & 0xffff;
            int a16 = (a & 0x8000) != 0 ? a - 0x10000 : a;
            if (cont > a16) { cont = a; flg = (bl >> 1) & 1; }
            if (spin == 0) spin = -2560;
        }
        if ((bl & 1) != 0)
        {
            int a = vz == 0 ? 0 : PesMat.Trunc(9.5 / F(Math.Abs((double)vz))) & 0xffff;
            if (cont > a) { cont = a; flg = 0 < vz ? 1 : 0; }
            if (spin == 0) spin = -2560;
        }
        gol.bl = bl;
        if (gol.lado == 1) { p[0] = F(p[0] * -1.0); p[2] = F(p[2] * -1.0); vx = F(vx * -1.0); vz = F(vz * -1.0); }
        st.cont = cont; st.flags = (st.flags & 0xf0) | flg;
        if (voo) st.estado = 1;
        // FUN_00e4ce10
        st.x = F(p[0] * 256.0); st.y = F(-256.0 * p[1]); st.z = F(p[2] * 256.0);
        float X = F(F(vx * 256.0) * FV), Y = F(F(-256.0 * vy) * FV), Z = F(F(vz * 256.0) * FV);
        st.vy = PesMat.Trunc(Y);
        st.vel = PesMat.Trunc(F(PesMat.Raiz(F((double)Z * Z + (double)X * X))));
        if (!(Z == 0 && X == 0)) st.ang = PesMat.Trunc(PesMat.Atan2Pes(-Z, X) / PesMat.DOISPI * 65536.0 + 65536.0) & 0xffff;
        int edi = st.cont != 0 ? 0x3a980 / st.cont : 0;
        if ((st.flags & 0xf) == 0) edi = -edi;
        st.flags = (st.flags & 0xf0) | (edi >= 0 ? 1 : 0);
        edi = Math.Abs(edi);
        st.cont = edi != 0 ? (0x3a980 / edi) & 0xffff : 0;
        st.spin = spin;
    }
}


// =====================================================================================
//  GEOMETRIA DO GOL (15/10) — todas as constantes de gol/linha usadas por FUN_00e601d0 (trave),
//  FUN_00e94ec0/FUN_01294ba0 (rede), FUN_00e2a080 (modo/linha) e FUN_00e3c3e0 (gol).
//  MedidaGol.PES guarda os valores LITERAIS do exe (nada é recalculado), então a física padrão
//  continua bit a bit igual. MedidaGol.Criar(...) monta outra geometria mantendo as mesmas
//  relações do PES (folgas, raio da armação = 28 da bola + 12 da trave, profundidade da rede etc.).
//  Unidades: u (1/256 m); alturas positivas (o código usa −valor porque y negativo = para cima).
// =====================================================================================
public sealed class MedidaGol
{
    public float Guarda = 13398f;        // |x| abaixo disso não testa armação
    public float PosteX = 13440f;        // x do centro das traves e do travessão
    public float PosteZ = 951f;          // |z| do centro das traves (7,336 m entre as faces internas)
    public float TravY = 640f;           // altura do centro do travessão (2,453 m até a face de baixo)
    public int RaioArm2 = 1600;          // (28 da bola + 12 da armação)² — trave, travessão, suporte
    public float PosteYmin = 676f;       // a trave vale até esta altura
    public float Diag = 311f;            // PosteZ − TravY: separa canto da trave × travessão
    public float TravZmax = 991f;        // PosteZ + 40: comprimento do travessão
    public float TravL = 636f;           // TravY − 4 (L60 do travessão)
    public float BandeiraX = 13437f, BandeiraZ = 8701f, BandeiraY = 384f; public int BandeiraR2 = 1024;
    public float SuporteX = 14200f, SuporteZ = 1112f, SuporteY = 704f;
    public float ProfBase = 495f, ProfTopo = 466f;   // profundidade da rede no chão e no alto (FUN_01294ba0)
    public double RedeP0x = 13673.0, RedeP0y = -320.0;                 // centro de dentro do gol
    public double RedeCx = 13129.3330078125, RedeCy = 426.6666564941406, RedeRaio = 7.4296875;   // centro "de fora"
    public float RedeZmax = 965f, RedeAltoGy = -112f;
    public double RedeAltoP1 = 0.20000000298023224, RedeFundoX = 54.8;
    public float LinhaModo = 13412f, ModoM = 475.5f;                   // FUN_00e2a080
    public double ModoFundo = 13963.0, ModoAlt = 668.0, ModoLarg = 979.0;
    public float LinhaGol = 13465f, LinhaCruzou = 13483f;              // linha do gol / bola inteira além dela

    public static readonly MedidaGol PES = new MedidaGol();

    TriRedePES[] dentro, fora;
    public TriRedePES[] Dentro { get { return dentro ?? (dentro = RedePES.Monta(RedePES.DADOS_DENTRO, this)); } }
    public TriRedePES[] Fora { get { return fora ?? (fora = RedePES.Monta(RedePES.DADOS_FORA, this)); } }

    /// Monta uma geometria nova com as mesmas relações do PES.
    /// linhaGolM = |x| da linha do gol; larguraM/alturaM = vão interno (PES: 7,3359375 × 2,453125);
    /// profundidadeM = fundo da rede no chão (PES 1,93359375); meiaLarguraCampoM = |z| da linha lateral (PES 34).
    /// Criar(13465/256, 7.3359375, 2.453125, 495/256, 34) devolve exatamente os números de MedidaGol.PES.
    public static MedidaGol Criar(double linhaGolM, double larguraM, double alturaM, double profundidadeM = 495.0 / 256.0, double meiaLarguraCampoM = 34.0)
    {
        double L = Math.Round(linhaGolM * 256.0), kP = profundidadeM * 256.0 / 495.0;
        var g = new MedidaGol();
        g.LinhaGol = (float)L; g.LinhaCruzou = (float)(L + 18);
        g.PosteX = (float)(L - 25); g.Guarda = g.PosteX - 42f; g.LinhaModo = g.PosteX - 28f;
        g.PosteZ = (float)Math.Round(larguraM * 128.0 + 12.0); g.TravY = (float)Math.Round(alturaM * 256.0 + 12.0);
        g.PosteYmin = g.TravY + 36f; g.Diag = g.PosteZ - g.TravY; g.TravZmax = g.PosteZ + 40f; g.TravL = g.TravY - 4f;
        g.BandeiraX = (float)(L - 28); g.BandeiraZ = (float)(Math.Round(meiaLarguraCampoM * 256.0) - 3);
        g.ProfBase = (float)Math.Round(495.0 * kP); g.ProfTopo = (float)Math.Round(466.0 * kP);
        g.SuporteX = g.PosteX + (float)Math.Round(760.0 * kP); g.SuporteZ = g.PosteZ + 161f; g.SuporteY = g.TravY + 64f;
        g.RedeP0x = g.PosteX + g.ProfTopo / 2.0; g.RedeP0y = -g.TravY / 2.0;
        g.RedeCx = (float)(g.PosteX - g.ProfTopo * 2.0 / 3.0); g.RedeCy = (float)(g.TravY * 2.0 / 3.0);
        g.RedeRaio = 2.0 * g.PosteZ / 256.0; g.RedeZmax = g.PosteZ + 14f;
        g.RedeFundoX = 54.8 * (L / 13465.0);
        g.ModoM = g.PosteZ / 2f; g.ModoFundo = g.PosteX + g.ProfBase + 28.0; g.ModoAlt = g.TravY + 28.0; g.ModoLarg = g.PosteZ + 28.0;
        return g;
    }
    /// Compara duas geometrias campo a campo (usado no teste de equivalência).
    public bool IgualA(MedidaGol o)
    {
        foreach (var f in typeof(MedidaGol).GetFields())
            if (!f.IsStatic && !Equals(f.GetValue(this), f.GetValue(o))) return false;
        return true;
    }
}

// =====================================================================================
//  QUADRO COMPLETO (mesma ordem do jogo)
// =====================================================================================
public sealed class MundoBola
{
    public EstadoBola b = new EstadoBola();
    public GolPES[] gols = { new GolPES(0), new GolPES(1) };
    public CtxGol ctx = new CtxGol();
    public int modo;                 // bola+0x1688
    public float px, py = -28f, pz;  // bola+0x1690 (posição do quadro anterior)
    public ChuteInfo knuckle;
    /// Geometria do gol usada pela trave, rede e linha de gol (padrão: MedidaGol.PES, idêntico ao exe).
    public MedidaGol Medida { get { return ctx.medida; } set { ctx.medida = value ?? MedidaGol.PES; } }
    public int ultimoEvento;         // 1 trave, 2 travessão, 3 bandeira, 4 suporte, 0 nada

    public void Quadro()
    {
        if (b.estado == 5) return;
        // 1) rede/armação (FUN_00e94ec0, chamado dentro de FUN_00e24410 antes do passo)
        if (modo != 0) RedePES.Colide(gols[b.x <= 0 ? 1 : 0], b, modo, ctx.FV, ctx.medida);
        // 2) passo físico (FUN_00e1e3e0, 1 passo)
        FisicaBola.Passo(b, ctx.rng, knuckle);
        // 3) trava de toque (FUN_00d9cdd0: bola+0x227 é decrementado antes de FUN_00e2a080)
        if (ctx.trava227 > 0) ctx.trava227--;
        // 4) trave/travessão/bandeira/suporte no segmento anterior->atual (FUN_00e601d0)
        ultimoEvento = TravePES.Colide(px, py, pz, b, ctx);
        if (ultimoEvento != 0)
        {
            int edi = ultimoEvento <= 2 ? -4 - b.vy / 188 : -b.vy / 188;   // FUN_00e1fdb0: decide voo/rola
            b.estado = (byte)((edi != 0 || b.y < -36f) ? 1 : 2);
        }
        // 5) modo do gol e linha de gol (FUN_00e2a080) — transcrição validada no emulador
        ModoGol();
        px = b.x; py = b.y; pz = b.z;
    }

    // ---------- linha de gol ----------
    public int cruzouLinha;          // bola+0x1628: 1 = passou de |x| = 13483 (bola inteira além da linha)
    public float[] pontoCruzamento = new float[3];   // bola+0x161c..0x1624
    public int bolaFora, contFora;   // DAT_01a2b21a / DAT_01a2b220 (bola saiu pela linha de fundo; some após 2 s)
    public int fps = 60;             // DAT_01a2aa38
    /// FUN_00e3c3e0 (sem a checagem virtual +0xfc do modo de jogo): GOL = cruzou 13483 tendo entrado pela boca.
    public bool Gol => cruzouLinha != 0 && Math.Abs(pontoCruzamento[0]) >= ctx.medida.LinhaGol && modo == 1;
    static float F(double v) { return (float)v; }
    /// FUN_00e2a080 com a geometria de ctx.medida (MedidaGol.PES = 13412/640/951/475,5/13963/668/979/13483 do exe).
    public void ModoGol()
    {
        var g = ctx.medida;
        float ax = Math.Abs(b.x), apx = Math.Abs(px);
        float dx = F((double)b.x - px), dy = F((double)b.y - py), dz = F((double)b.z - pz);
        if (!(g.LinhaModo < ax)) modo = 0;
        else if (apx < g.LinhaModo && ax - apx != 0)
        {
            float f = F(((double)g.LinhaModo - apx) / ((double)ax - apx));
            float zc = F((double)f * dz + pz), yc = F((double)f * dy + py);
            modo = (-yc >= 0 && -yc < g.TravY && zc >= -g.PosteZ && zc < g.PosteZ) ? 1 : 2;
        }
        if (modo == 1)
        {
            float m = g.ModoM;
            if (ax < F((double)g.LinhaModo - m) || !(F(m + (double)g.ModoFundo) >= ax) || !(F(m + (double)g.ModoAlt) >= Math.Abs(b.y)) || !(F(m + (double)g.ModoLarg) >= Math.Abs(b.z))) modo = 2;
        }
        if (bolaFora != 0) { int old = contFora++; if (old > 2 * fps) bolaFora = 0; }
        if (!(g.LinhaCruzou < ax)) cruzouLinha = 0;
        else if (apx < g.LinhaCruzou && ax - apx != 0)
        {
            float f = F(((double)g.LinhaCruzou - apx) / ((double)ax - apx));
            cruzouLinha = 1; bolaFora = 1; contFora = 0;
            pontoCruzamento[0] = F(px + (double)f * dx); pontoCruzamento[1] = F((double)f * dy + py); pontoCruzamento[2] = F((double)f * dz + pz);
        }
    }

    // ---------- ponte para m/s e metros ----------
    public static int MsParaU(double ms) { return (int)Math.Round(ms * 65536.0 / 60.0); }
    public static double UParaMs(int u) { return u * 60.0 / 65536.0; }
    /// Chute: velocidade (m/s) em eixos do PES (x = comprimento, y = PARA CIMA, z = largura); spin em m/s (ω·r).
    public void Chutar(double vxMs, double vyCimaMs, double vzMs, double spinMs, int contCurva = 0, bool curvaPositiva = true)
    {
        double h = Math.Sqrt(vxMs * vxMs + vzMs * vzMs);
        b.vel = MsParaU(h); b.vy = -MsParaU(vyCimaMs);
        b.ang = ((int)Math.Round(Math.Atan2(-vzMs, vxMs) / (2 * Math.PI) * 65536.0)) & 0xffff;
        b.spin = MsParaU(spinMs); b.cont = contCurva; b.flags = curvaPositiva ? 1 : 0;
        b.estado = 4; ctx.toque = 0; ctx.jogadorComABola = 0xff;
    }
}

// [UNITY] classe de exemplo (MonoBehaviour) removida no port: mexia em Time.fixedDeltaTime do jogo inteiro.


}
