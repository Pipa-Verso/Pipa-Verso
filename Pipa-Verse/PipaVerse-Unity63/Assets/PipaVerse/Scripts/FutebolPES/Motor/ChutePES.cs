// [UNITY] Gerado por tools/futebol_pes_unity/portar.py a partir de C:\tools\pes\work_chute\ChutePES.cs (versão de 15/10 09:21). NÃO editar aqui:
//         mude o original e rode o portar.py de novo.
// versão 2026-10-15 regras PES
// ChutePES.cs — saída da bola em cada tipo de toque do PES 2013 (engenharia reversa estática do pes2013_dec.exe).
// Relatório: C:\tools\pes\relatorios\chute_passe.md (seção "Pendências fechadas") e rascunhos
// C:\tools\pes\work_chute\rasc_potencia.md / rasc_spin.md / rasc_erro.md.
// Física em voo: BolaPES.cs (C:\tools\pes\work_bola). Este arquivo só calcula o instante do toque
// (o que FUN_00e1fdb0/FUN_00e1ffb0 gravam na bola) e usa FisicaBola.Passo (EstadoBola) nos solvers que simulam o voo.
//
// Unidades (iguais às do jogo):
//   posição 1 u = 1/256 m; y do PES negativo para cima (bola no chão y = -28).
//   s (velocidade horizontal) int: 1092,27 = 1 m/s; 0x7684 = 100 km/h; teto na bola 0x9FFF (135 km/h).
//   vert = quadros até o ápice: vy0 = vert*188 (int) = vert*0,1721 m/s; gravidade 188/quadro (60 Hz).
//   ângulo u16: 0x10000 = 360°; direção PES (cos a, -sin a) no plano x/z.
//   spin >0 topspin, <0 backspin (mesma unidade de s). contCurva = divisor da curva (menor = mais efeito; 0 = nenhum).
// Certeza: [O] lido no código/asm; [I] inferido; [S] simplificação deste port (marcada no ponto).
// 15/10: + BarraCpu (FUN_00fb8020, barra de força da CPU) e NivelCpu (FUN_01281f40).
using System;
using System.Collections.Generic;
using UnityEngine;
using Random = System.Random;

namespace PipaVerse.FutebolPES
{
// (sem dependência da Unity: usa EstadoBola/FisicaBola/MundoBola do BolaPES.cs)

public static class ChutePES
{
    // =====================================================================================
    // Tipos de entrada/saída
    // =====================================================================================
    public class Jogador
    {
        // ficha *(jog+0x5a8): byte por offset, 7 bits, <=99 [O]. Nomes oficiais PT-BR (relatoriostributos.md):
        // 0x04 Equilíbrio · 0x0A Drible (precisão) · 0x0C Passe curto (precisão) · 0x0D Passe curto (velocidade)
        // 0x0E Passe longo (precisão) · 0x0F Passe longo (velocidade) · 0x10 Chute (precisão) · 0x11 Força do chute
        // 0x13 Chute colocado (bola parada) · 0x14 Efeito · 0x15 Precisão do cabeceio · 0x16 Impulsão
        // 0x17 Trabalho em equipe · 0x18 Domínio de bola · 0x30 = altura em cm − 148 (+0x12 não existe no PES 2013)
        public byte[] A = new byte[0x40];
        public int pePreferido;          // bit0 do dword 0 (0 = direito, 1 = esquerdo) [O]
        public int WF = 3;               // Pior pé (prec.): byte +0x1D bits 3–5 (= dword+0x1c >>11 &7), 0..7, tela 1–8 [O]
        public bool cpu;                 // time não controlado por humano (FUN_012957d0 == −1) [I forte]
        public bool carta1e;             // bit0 de ficha+0x1e (habilidade especial que reduz erro) [I]
        public bool carta2000000;        // bit 0x2000000 de ficha+0x20 (habilidade de chute colocado) [I]
        public int S(int off) => Math.Min(A[off] & 0x7F, 99);
        public int AlturaCm => 148 + A[0x30];
        public void Def(int off, int v) => A[off] = (byte)Math.Max(0, Math.Min(99, v));
        public Jogador() { for (int i = 0; i < A.Length; i++) A[i] = 70; A[0x30] = 32; }
    }

    /// Situação no quadro do toque (o que o seletor/estado lê do jogador e da bola).
    public class Contexto
    {
        public EstadoBola bola;          // estado da bola no quadro do toque (x,y,z,vel,vy,ang)
        public ushort mira;              // direção desejada (gol ou receptor) u16
        public int distAlvo;             // distância até o alvo em u (1/256 m)
        public ushort facing;            // jog+0x9c (olhar)
        public ushort dirMov;            // jog+0x9e (corrida)
        public int vJog;                 // jog+0x94 (1092,27 = 1 m/s)
        public int espelho;              // pé do toque: motion+0x14 (0 = pé D gravado, 1 = espelhado/pé E) [O]
        public int barra = 0x80;         // jog+0xA7 0..128 (gomos = barra>>3) [O]
        public int quadrosDesdeToque = 100; // T = DAT_01a2b344 [O]
        public bool pressao;             // jog+0x188&0x10 = FUN_00fb42c0 (marcador perto) [O]
        public int desequilibrio;        // jog+0x228 (8 quadros após sofrer bote) [O]
        public bool colocado;            // jog+0x188&0x800 (botão de chute colocado; R2 [I])
        public int distGol2 = 0x1000000; // local_30 = min(dist² ao goleiro, jog+0xd4) em u² [O]
        public int p1c4 = 0x200;         // distância pé↔bola prevista 8 quadros à frente [O]
        public bool peFraco => false;    // calculado: espelho != pePreferido (ver PeFraco())
        public float alcanceCabeca = -540f; // _DAT_01a2aca8: altura máx. de contato (u, negativo = alto) [O]
        public int p198 => Math.Abs((short)(facing - dirMov)) <= 0x2000 ? vJog : 0; // vel. de corrida no chute [O]
    }

    public struct Toque
    {
        public string tipo;
        public int clipe;                // ID do clipe (u16 0x0E) ou −1
        public int potencia;             // jog+0x1B0 (%) quando houver
        public int s;                    // velocidade int gravada em bola+0x210 (antes do teto 0x9FFF)
        public ushort dir;               // bola+0x218
        public int vert;                 // bola+0x1E0 = −vert*188
        public int spin;                 // bola+0x234
        public ushort contCurva;         // bola+0x22A
        public bool sinal;               // bola+0x22C (nibble ≠ 0 → +1)
        public int quadroContato60;      // quadro do contato no clipe a 60 Hz (u16 0x1E ×2) ou −1
        public float VelMs => Math.Min(s, 0x9FFF) * 60f / 65536f;
        public float AnguloGraus => dir * 360f / 65536f;
        public float VertMs => vert * 188f * 60f / 65536f;
        public override string ToString() =>
            $"{tipo} clipe 0x{clipe:X} pot {potencia}% s={s} ({VelMs:F1} m/s) dir {AnguloGraus:F1}° vert {vert} ({VertMs:F2} m/s) spin {spin} curva {contCurva} sinal {(sinal ? '+' : '-')} contato q{quadroContato60}";
    }

    // =====================================================================================
    // Aleatório idêntico ao do jogo: xorshift de 8 bits (DAT_019e86a1), rand(n) = (x*n)>>8 [O FUN_004806f0]
    // =====================================================================================
    static byte rng = 0x5A;
    public static void Semente(byte s) { rng = s == 0 ? (byte)1 : s; }
    static int X8() { byte r = rng; r ^= (byte)(r << 5); r ^= (byte)(r >> 3); r ^= (byte)(r << 7); rng = r; return r; }
    static int R(int n) => n <= 0 ? 0 : (X8() * n) >> 8;
    static int SR(int n) => (X8() & 1) != 0 ? R(n) : -R(n);          // ±rand(n) 50/50
    static int R100() => R(100);
    static int Clamp(int v, int a, int b) => v < a ? a : v > b ? b : v;
    static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v;
    static int AngDif(int a, int b) { int d = Math.Abs((a & 0xFFFF) - (b & 0xFFFF)); return d > 0x8000 ? 0x10000 - d : d; } // FUN_00481500
    static bool Giro(ushort dir, ushort facing) => (ushort)(dir - facing) < 0x8001;
    static float BolaAcima(Jogador j, int k) => -(148 + j.A[0x30]) * k / 180f;  // limiar (u) usado em todo o código [O]
    static bool PeFraco(Jogador j, Contexto c) => c.espelho != j.pePreferido;

    // FUN_010119c0: classe de atributo [O]
    static int Classe(int a) => a > 94 ? 5 : a > 89 ? 4 : a > 79 ? 3 : a > 69 ? 2 : 1;
    // FUN_01011990: classe do pé fraco [O]
    static int ClasseWF(int wf) => wf <= 3 ? 1 : wf == 4 ? 2 : wf == 5 ? 3 : wf == 6 ? 4 : 5;
    // FUN_010093d0: penalidade do pior pé (prec.) — erro ×1,30/1,20/1,15/1,08/1,05 [O]
    static int MultWF(Jogador j, int x) => x * new[] { 130, 120, 115, 108, 105 }[ClasseWF(j.WF) - 1] / 100;
    static int AccN(int a) => a < 31 ? 1 : (a - 30) * 100 / 70;      // normalização usada no passe e no erro [O]

    // jog+0x23E = km/h máximo do chute, a partir de S11 [O 0x0105b76b; faixa 90–94 maior que 95–99 como no exe]
    public static int MaxKmh(Jogador j)
    {
        int s = j.S(0x11);
        if (s < 70) return 96 - (70 - s) / 4;
        if (s < 80) return 96 + (s - 70) / 3;
        if (s < 90) return 96 + (s - 70) / 2;
        if (s < 95) return s + 28;
        return s + 17;
    }

    // =====================================================================================
    // Tabela clipe → (potência %, quadro de contato a 30 fps, rótulo) [O potência/contato; I rótulo]
    // (quadro a 60 Hz = 2×). Cabeceios não têm tabela de contato: usa-se o pico de velocidade da cabeça [I].
    // =====================================================================================
    public struct InfoClipe { public int pot, q30; public string nome; public InfoClipe(int p, int q, string n) { pot = p; q30 = q; nome = n; } }
    public static readonly Dictionary<int, InfoClipe> Clipes = new Dictionary<int, InfoClipe>
    {
        // chute de frente (mira até 67° do corpo)
        {0xEE,  new InfoClipe(100, 8, "chute forte de frente")},  {0x722, new InfoClipe(100, 8, "chute forte de frente (id 0x11AA)")},
        {0xF9,  new InfoClipe(95, 8,  "chute de frente com a bola vindo")}, {0xF5, new InfoClipe(100, 8, "chute forte ajustado (100 − ang>>9)")},
        {0xF7,  new InfoClipe(102, 8, "chute forte mira 22–67°")}, {0x2BA, new InfoClipe(94, 8, "reserva aproximação lenta")},
        {0x648, new InfoClipe(94, 8,  "reserva")}, {0x76A, new InfoClipe(100, 8, "chute caindo sob marcação")},
        {0x228, new InfoClipe(82, 5,  "bola chegando de lado")}, {0x229, new InfoClipe(82, 7, "bola chegando de lado")},
        {0x75E, new InfoClipe(80, 5,  "chute correndo de lado")}, {0x1D4, new InfoClipe(90, 5, "chute especial (habilidade)")},
        {0x255, new InfoClipe(110, 10, "chute de longe ≥24 m (barra > 5 gomos)")}, {0x267, new InfoClipe(110, 10, "chute de longe ≥24 m")},
        {0x327, new InfoClipe(110, 10, "chute de longe virando 45°")}, {0xD2, new InfoClipe(104, 10, "chute de longe pé fraco do lado")},
        {0xDA,  new InfoClipe(97, 5,  "colocado em corrida")},
        // mira 67–112° do corpo (chute cruzando)
        {0x30A, new InfoClipe(88, 5,  "chute forte bola colada/corrida rápida")}, {0xF8, new InfoClipe(90, 8, "chute forte com passada")},
        {0x2EC, new InfoClipe(92, 8,  "chute forte de longe (>20 m)")}, {0x304, new InfoClipe(74, 5, "chute curto (<8 m)")},
        {0xD0,  new InfoClipe(84, 5,  "chute curto de lado (fad240 força 84)")}, {0x295, new InfoClipe(78, 5, "colocado cruzando")},
        {0x20B, new InfoClipe(80, 5,  "colocado")}, {0x204, new InfoClipe(74, 5, "bola do lado contrário")},
        {0x605, new InfoClipe(80, 10, "gira p/ o pé bom")}, {0x331, new InfoClipe(70, 5, "reserva ≤10 m")},
        {0x599, new InfoClipe(80, 8,  "reserva")}, {0x4D2, new InfoClipe(76, 5, "reserva colocada")}, {0x27F, new InfoClipe(74, 5, "reserva colocada")},
        // voleios
        {0xDF,  new InfoClipe(75, 5,  "voleio de perto")}, {0x59B, new InfoClipe(74, 5, "voleio com pulo")},
        {0xFC,  new InfoClipe(92, 10, "voleio")}, {0x128, new InfoClipe(90, 8, "voleio girando")}, {0x12B, new InfoClipe(88, 8, "voleio girando")},
        {0x2A0, new InfoClipe(65, 5,  "voleio girando 180°")}, {0x751, new InfoClipe(65, 5, "voleio com pulo (habilidade)")},
        {0x834, new InfoClipe(65, 8,  "voleio acrobático")}, {0xFA, new InfoClipe(106, 8, "voleio de primeira de longe")},
        {0x2C1, new InfoClipe(108, 8, "voleio acrobático/bicicleta de primeira")}, {0x53, new InfoClipe(108, 8, "voleio acrobático")},
        // bicicleta (estado 0x20)
        {0x603, new InfoClipe(-1, 12, "bicicleta")}, {0x6CE, new InfoClipe(-1, 12, "bicicleta")}, {0x604, new InfoClipe(-1, 12, "bicicleta bola alta")},
        // cavadinha (subtipos 1/2): força do solver
        {0x28B, new InfoClipe(-1, 5,  "cavadinha/toque curto")}, {0x0D, new InfoClipe(-1, 5, "cavadinha (backspin forte)")},
        {0x579, new InfoClipe(-1, 5,  "cavadinha correndo")},
        // passe, lançamento, cruzamento
        {0x790, new InfoClipe(-1, 3,  "passe curto parado")}, {0x2AF, new InfoClipe(-1, 4, "passe curto em movimento")},
        {0x681, new InfoClipe(-1, 5,  "passe para trás/lado")}, {0x00A, new InfoClipe(-1, 5, "lançamento")},
        {0x24A, new InfoClipe(-1, 8,  "cruzamento em corrida")}, {0xF4, new InfoClipe(-1, 8, "cruzamento")},
        // cabeceio (sem tabela de contato: pico da cabeça) [I]
        {0xB0,  new InfoClipe(-1, 4,  "cabeceio em pé")}, {0x9D, new InfoClipe(-1, 4, "cabeceio em corrida")},
        {0x8C,  new InfoClipe(-1, 8,  "cabeceio com salto")}, {0x8D, new InfoClipe(-1, 8, "cabeceio com salto")},
        // condução e domínio
        {0x033, new InfoClipe(-1, 3,  "condução curta")}, {0x637, new InfoClipe(-1, 5, "domínio rasteiro")},
        {0x671, new InfoClipe(-1, 5,  "domínio de pé (meia altura)")},
    };
    static int Contato(int clipe) => Clipes.TryGetValue(clipe, out var i) ? i.q30 * 2 : -1;

    // =====================================================================================
    // Simulação (usa a física de BolaPES num objeto de rascunho) — base dos solvers do jogo
    // =====================================================================================
    static readonly RngPes rngSim = new RngPes(0x5A);   // [S] gerador separado para não consumir o do toque
    static EstadoBola Prepara(EstadoBola origem, ushort dir, int s, int vert, int spin, ushort curva, bool sinal)
    {
        var b = new EstadoBola { x = origem.x, y = origem.y, z = origem.z };
        b.ang = dir; b.vel = Math.Min(s, 0x9FFF); b.vy = -vert * 188; b.spin = spin;
        b.cont = curva; b.flags = sinal ? 1 : 0;
        b.estado = (byte)((b.vy != 0 || b.y < -36f) ? 1 : 2);
        return b;
    }
    struct Fim { public int quadros; public float y; public int s; public bool chegou; public int apices; public float x, z; }
    // anda até cobrir a distância d (u) ou 255 quadros; conta passagens pelo ápice/quique (local_50 de fbf0f0)
    static Fim Simula(EstadoBola origem, ushort dir, int s, int vert, int spin, ushort curva, bool sinal, int d, int passo = 4)
    {
        var b = Prepara(origem, dir, s, vert, spin, curva, sinal);
        float x0 = b.x, z0 = b.z; var f = new Fim(); int fase = 0;
        for (int q = 0; q < 0xFF; q += passo)
        {
            for (int k = 0; k < passo; k++) FisicaBola.Passo(b, rngSim);
            if (fase == 0 && b.vy > 0) fase = 1; else if (fase == 1 && b.vy < 0) fase = 2;
            float dx = b.x - x0, dz = b.z - z0;
            f.quadros = q + passo; f.y = b.y; f.s = b.vel; f.apices = fase; f.x = b.x; f.z = b.z;
            if (dx * dx + dz * dz > (float)d * d) { f.chegou = true; break; }
            if (b.estado == 0) break;
        }
        return f;
    }

    // FUN_00fbf0f0: busca binária da velocidade simulando o voo [O estrutura e banda; rasc_erro §9]
    // tipo: 0/4 chute/cruz. alto, 1 cavadinha, 3/5/6 cruz./lanç., 7, 8 cavadinha colocada.
    static int SolverAltura(Jogador j, Contexto c, ushort dir, int d, ref int vert, int spin, float alturaAlvo, int tipo)
    {
        int vPref;
        switch (tipo)
        {
            case 0: case 4:
            {
                int a = j.S(0x0F) + 1;
                vPref = d / 32 + 0x3400 + a * 20; if (a >= 0x60) vPref += 0x800; else if (a > 0x5A) vPref += 0x400;
                vPref = Math.Min(vPref, a * 0x1000 / 100 + 0x3400);
                if (tipo == 4) vPref -= 0x3000;
                if (PeFraco(j, c)) vPref = (vPref << 8) / ((MultWF(j, 100) + 0x100) / 2);
                if (d < 0x2000) vPref += d - 0x2000;
                if (j.cpu) vPref += 0x800 + R(0x800);
                break;
            }
            case 1: vPref = j.S(0x10) * 10 + 0x2000; break;
            case 3:
            {
                int t = j.S(0x0F) - R(99 - j.S(0x0E)); if (PeFraco(j, c)) t = j.S(0x0F) * 90 / MultWF(j, 100) * 100 / 100;
                vPref = Math.Min(d / 2 + 0x1830 + Math.Max(t, 0x14) * 0x28, 0x4800); break;
            }
            case 5:
            {
                int e = R(j.S(0x0E) + 99) * j.S(0x0F) / 200;
                vPref = Math.Min(d / 2 + 0x3000 + e * 0x28, e + 0x4000);
                if (PeFraco(j, c)) vPref = (vPref << 8) / ((MultWF(j, 100) + 0x100) / 2);
                if (j.cpu) vPref += 0x800 + R(0x800);
                break;
            }
            case 6: vPref = Math.Min((R(j.S(0x0E) + 99) * j.S(0x0F) / 200) * 0x28 + 0x3800, 0x4800); break;
            case 7: vPref = 0x1800; break;
            default: vPref = j.S(0x18) * 10 + 0x2400; break; // 8
        }
        int lo = Clamp(d * 14 / 10, 0x1800, 0x6000);
        int s11 = j.S(0x11);
        int hi = (tipo == 0 || tipo == 4 || tipo == 5) ? (s11 < 31 ? 1 : (s11 - 30) * 100 / 70) * 0x28 + 0x7600
                                                       : (s11 < 31 ? 0x6828 : ((s11 - 30) * 100 / 70) * 0x28 + 0x6800);
        int banda = (99 - j.S(0x0E)) * 40;
        float hMin = Math.Min(alturaAlvo, -256f);         // local_40 = min(alvo, −0x100) [O, x87 ftol]
        int vert0 = vert, mid = (lo + hi) / 2;
        for (int it = 0; it < 64; it++)
        {
            if (Math.Abs(mid - lo) < 0x41 && Math.Abs(mid - hi) < 0x41) return mid;
            var f = Simula(c.bola, dir, mid, vert, spin, 0, true, d);
            bool naBanda = f.s > vPref - banda - 0x800 && f.s < vPref + banda + 0x800;
            bool alturaOk = f.y > alturaAlvo - 32f && f.y <= alturaAlvo + (tipo == 8 ? 32f : 144f);
            if (tipo == 8 && (f.y > alturaAlvo + 32f || f.apices >= 2)) { mid += 0x400; if ((it & 1) == 0) vert++; continue; }
            if (naBanda && alturaOk)
            {
                if (tipo == 0 && f.apices >= 2) { mid += 0x400; continue; }
                if (f.y > hMin) return mid;
            }
            if (!f.chegou || f.y > hMin)                   // não chegou / bateu no chão antes: mais força
            {
                if (it < 4) { lo = mid; mid = (mid + hi) / 2; } else mid += 0x100;
                if (mid > hi) return mid;
            }
            else if (f.s > vPref + banda)                  // chegou rápido demais: menos força
            {
                if (it < 4) { hi = mid; mid = (mid + lo) / 2; } else mid -= 0x100;
            }
            else if (tipo != 3 && tipo != 7 && f.s + 0x1000 > vPref && vert > vert0 * 6 / 10) vert -= 2; // [O] ajusta o arco
            else { if (it < 4) { hi = mid; mid = (mid + lo) / 2; } else mid -= 0x100; }
        }
        return mid;
    }

    // FUN_00fc9e20: velocidade mínima para rolar/voar d chegando ainda com vMin [O]
    static int SolverChegada(Contexto c, ushort dir, int d, int vMin, int spin, int vert)
    {
        for (int s = vMin + 0x100; s < 0xFF00; s += 0x800)
        {
            var b = Prepara(c.bola, dir, s, vert, spin, 0, true);
            float x0 = b.x, z0 = b.z;
            for (int q = 0; q < 0xE0; q++)
            {
                FisicaBola.Passo(b, rngSim);
                float dx = b.x - x0, dz = b.z - z0;
                if (dx * dx + dz * dz >= (float)d * d) return s;
                if (b.vel <= vMin || b.vel <= 0x80) break;
            }
        }
        return 0xFF00;
    }

    // FUN_00fca130 (passe com receptor) — [S] versão reduzida: a menor velocidade, em passos de (0x123−acc')·4,
    // que leva a bola até d ainda com >= vChegada, depois limitada a [ideal, teto]. O original compara também o
    // tempo de chegada com o do receptor (dist·DAT_01a2aa40/velReceptor), dado que não existe fora da partida.
    static int SolverPasse(Jogador j, Contexto c, ushort dir, int d, ref int vert, int spin, int ideal, int teto, int inicio, int vChegada)
    {
        int passo = Math.Max((0x123 - AccN(j.S(0x0C))) * 4, 0x100);
        int s = Math.Max(inicio, 0x400);
        float hLim = -(148 + j.A[0x30]) * 0x170 / 180f;   // bola não pode passar de ~2 m sobre o receptor [O]
        for (int it = 0; it < 64 && s < teto; it++)
        {
            var f = Simula(c.bola, dir, s, vert, spin, 0, true, d, 1);
            if (f.chegou && f.s >= vChegada)
            {
                if (vert > 2 && f.y < hLim) { vert -= 2; continue; }
                break;
            }
            s += passo; if (teto - s < 0x601) passo = 0x100;
        }
        return Clamp(Math.Max(s, ideal), 0x800, teto);
    }

    // FUN_00facff0: compensa a curva — simula até d e mira em 2·dir − direção do ponto atingido [O]
    static ushort CompensaCurva(Contexto c, ushort dir, int s, int vert, int spin, ushort curva, bool sinal, int d)
    {
        if (curva == 0) return dir;
        var f = Simula(c.bola, dir, s, vert, spin, curva, sinal, d, 1);
        float ax = f.x - c.bola.x, az = f.z - c.bola.z;
        ushort atingido = (ushort)PesMat.AngPts(c.bola.x, c.bola.z, f.x, f.z);   // FUN_00d8b110 [O]
        return (ushort)(dir * 2 - atingido);
    }

    // =====================================================================================
    // Curva comum FUN_00fb54e0(jog, c, tipo) [O rasc_spin §1]
    // =====================================================================================
    static void CurvaFb54e0(Jogador j, Contexto c, int clipe, ushort dir, int cIn, int tipo, bool estadoChute, out ushort curva, out bool sinal)
    {
        int cc = Math.Max(cIn, AngDif(dir, c.facing) >> 8);
        if (c.bola.y < BolaAcima(j, 0x40)) cc = cc * (10 + ((X8() * 6) >> 8)) / 10;   // bola acima de ~0,64 m
        bool pedeCurva = false;                                                        // estado 4 com +0x188&0x200 [I botão]
        int esp = c.espelho, piso = 0x30; int sg = esp ^ 1;
        bool pe = esp == j.pePreferido;
        switch (clipe)
        {
            case 0x20B: case 0x295: case 0x2B3: case 0x561: case 0xDA:
                cc = pe ? j.S(0x14) / 5 + 0x24 : j.WF + j.S(0x14) / 5 + 0x1A; if (j.carta2000000) cc += 4; sg = esp ^ 1; piso = 0x28; break;
            case 0x27E: case 0x27F: case 0x4D2: case 0x7EA:
                cc = pe ? j.S(0x14) / 5 + 0x20 : j.WF + j.S(0x14) / 5 + 0x16; if (j.carta2000000) cc += 4; sg = esp ^ 1; piso = 0x28; break;
            case 0x243: case 0x24A: case 0x272: case 0x27A: case 0x6A8: case 0x7C7: case 0x80C: case 0x88E:
                cc = j.S(0x14) / 10 + 0x30; sg = esp ^ 1; piso = 0x28; break;
            case 0x2EC: cc >>= 2; sg = esp ^ 1; break;
            case 0xD9: case 0xF8: case 0xD5: case 0xF4: case 0xF5: case 0x2B2: case 0x308: case 0x596: cc >>= 1; sg = esp ^ 1; break;
            case 0x3CF: case 0x4DB: case 0x59E: case 0x655: cc >>= 2; sg = esp ^ 1; break;
            case 0x25D: cc >>= 2; sg = esp; break;
            case 0x255: case 0x722: case 0xEE: case 0xFA: cc = Math.Max(cc, 8); sg = esp; break;
            case 0x76A: case 0x76B: cc >>= 2; sg = Giro(dir, c.facing) ? 1 : 0; break;
            case 0x1D4: sg = esp; piso = 0x28; if (j.S(0x18) > 89) cc = 0x30; break;
            case 0x110: case 0x128: case 0x12B: case 0x1D5: case 0x2BA: case 0x2EE: case 0x3AB: case 0x3AC: case 0x3B4:
            case 0x3B7: case 0x486: case 0x498: case 0x649: case 0x676: case 0x6D8: case 0x6E9: case 0x7FD: case 0x80A:
                if (estadoChute) { sg = esp; cc = cc * 14 / 10; } else sg = esp ^ 1; break;
            case 0xF7: case 0x327: case 0x648:
                if (cc <= 0x20 && (tipo == 2 || tipo == 3)) { cc = cc * (clipe == 0x648 ? 14 : 12) / 10; } sg = esp; break;
            default:
                if (cc <= 0x20 && (tipo == 2 || tipo == 3)) { cc = Math.Max(cc, 0xC) * 14 / 10; sg = esp; }
                else sg = pedeCurva ? esp : esp ^ 1;
                break;
        }
        if (estadoChute) { int lim = sg == esp ? 8 : 4; if (cc <= lim) cc = lim; else cc = Math.Min(cc, 0x40); }
        else cc = Math.Min(cc, 0x40);
        int cv = EhColocado(clipe) ? 0xE0 - 6 * cc : (0x38 - cc) * 4 - ((X8() * cc * 2) >> 8);
        if (cv <= piso || cv > 0x7FF) cv = piso;
        cv += (X8() * (cv >> 3)) >> 8;
        curva = (ushort)Math.Min(cv, 0xC0); sinal = sg != 0;
    }
    // FUN_00fb4070 [O]
    public static bool EhColocado(int clipe) => clipe == 0xDA || clipe == 0x20B || clipe == 0x27E || clipe == 0x27F || clipe == 0x295
                                             || clipe == 0x2B3 || clipe == 0x4D2 || clipe == 0x561 || clipe == 0x7EA;
    // FUN_00fac010 "efeito de especialista" [O rasc_spin §1; segundo bloco +0x5ac tomado = 0 [S]]
    static ushort CurvaEspecialista(Jogador j)
    {
        int b = 0x62; if (R100() < j.S(0x14)) b = 0x5E;
        int cv = b - j.S(0x14) / 10; cv += R(cv / 5); return (ushort)cv;
    }

    // =====================================================================================
    // 1) ESCOLHA DO CLIPE DO CHUTE e POTÊNCIA (FUN_00fbb6e0) [O rasc_potencia]
    // =====================================================================================
    public static int EscolheClipeChute(Jogador j, Contexto c, out int potencia)
    {
        ushort corpo = (AngDif(c.dirMov, c.facing) < 0x2000 && c.vJog > 0x67F) ? c.dirMov : c.facing;  // FUN_01009870
        int a34 = AngDif(corpo, c.mira);                    // ângulo corpo↔mira
        bool bolaAlta = c.bola.y < BolaAcima(j, 0x60);      // ≈0,94 m p/ 1,80 m
        int d2 = c.distGol2; int clipe; potencia = 100;
        if (a34 >= 0x5000) { clipe = 0x105; potencia = 100; return clipe; }   // de costas: 01053820/010529b0 (herda potência) [O]
        if (a34 >= 0x3000)                                   // 67–112°: chute cruzando o corpo
        {
            if (bolaAlta)
            {
                if (d2 < 0x400000) { clipe = 0xDF; potencia = 75; }
                else { clipe = 0xFC; potencia = 92; if (a34 > 0x4000) potencia -= 6; }
                return clipe;
            }
            if (d2 < 0x400000 || (d2 < 0x640000 && c.colocado))
                clipe = (c.p198 <= 0x1480 && (!j.cpu || AngDif(c.bola.ang, c.mira) >= 0x4000)) ? 0xD0 : 0x304;
            else if (d2 < 0x2400000 && c.colocado) clipe = a34 < 0x3C00 ? 0x20B : 0x295;
            else
            {
                clipe = (c.p1c4 < 0x121 || c.p198 > 0x1480) ? 0x30A : 0xF8;
                if (d2 > 0x18FFFFF) clipe = 0x2EC;
            }
            potencia = Clipes[clipe].pot;
            if (a34 > 0x4000) { if (clipe == 0x30A || clipe == 0xF8 || clipe == 0x2EC) potencia -= 6; }
            return clipe;
        }
        // até 67°: chute de frente
        if (d2 >= 0x2400000)
        {
            if (a34 < 0x1401) { clipe = (c.barra > 0x28) ? 0x255 : 0x267; potencia = 110; }
            else if (PeFraco(j, c) && ClasseWF(j.WF) <= 3 && a34 <= 0x1C00) { clipe = 0xD2; potencia = 104; }
            else { clipe = 0x327; potencia = 110; }
            return clipe;
        }
        if (a34 < 0x1001)
        {
            clipe = (AngDif(c.bola.ang, corpo) <= 0x2000 && c.bola.vel > 0x1000) ? 0xF9 : 0xEE;
            potencia = Clipes[clipe].pot;
        }
        else
        {
            clipe = PeFraco(j, c) ? 0xF5 : 0xF7;
            potencia = clipe == 0xF5 ? 98 : 102;
        }
        if (c.p1c4 > 0x7F && AngDif(corpo, (ushort)(c.bola.ang + 0x8000)) >= 0x5000) potencia -= 10;
        return clipe;
    }

    // =====================================================================================
    // 2) CHUTE (estado 4, subtipo 0) — FUN_00fad240 [O; rasc_erro §1–2, rasc_spin, relatório §5]
    // =====================================================================================
    // =====================================================================================
    // BARRA DE FORÇA DA CPU — FUN_00fb8020 [O] (15/10). Chamada por FUN_00fad240 quando jog+0xa0 != 0 (CPU):
    // jog+0xA7 = FUN_00fb8020() (0x00fad4f8 e 0x00faeb.. ), e pelo seletor de clipe FUN_00fbb6e0 (0x255 × 0x267).
    // No chute normal (estado 4) a barra NÃO muda a velocidade-base: define a altura (vert) e soma erro.
    // Unidades: distâncias em u (1/256 m), distâncias² em u², ângulos u16. Asm conferido em 0xfb8020–0xfb893d.
    // =====================================================================================
    public class ContextoBarraCpu
    {
        public int estado = 4;            // jog+0x79: 4 = chute normal; 0xFB → 0x80; 0x30 = falta (ramo próprio)
        public int distGolU;              // |bola − (lado·13465, 0)| (centro da linha do gol adversário), em u
        public int dist2GolBola;          // dx² + dz² inteiros da mesma conta (0x00fb8099)
        public int dist2Goleiro = int.MaxValue; // jog+0x108[id do goleiro adv] (u²)
        public uint dist2GolJog;          // jog+0xd4: distância² do jogador ao gol adversário (u²)
        public ushort angGol;             // jog+0xd0: direção jogador → gol adversário
        public ushort dirPretendida;      // jog+0x1da
        public ushort corpo;              // jog+0x9c
        public bool miraLadoDoJogador;    // (jog+0x1ac)·(jog+0x8c) > 0: mira lateral do mesmo lado do jogador [I nome]
        public bool jogadorDoCursor;      // jog+0x78 == FUN_012957d0() (jogador do cursor humano). CPU × CPU: false
        public bool semHumano = true;     // FUN_012957d0() == 0xFF (nenhum humano nesse controle) [I]
        public bool goleiroAvancando;     // GK adv: estado 0x91, jog+0x94 ≥ 0x1100 e |angGol − mov(+0x9e) do GK| ≥ 0x6000 [O cond.]
        public int subestado;             // jog+0x7a (0x13 muda a faixa do caso do goleiro avançando)
        public ushort dirBola;            // bola+0x218 (direção do movimento da bola)
        public ushort angGoleiro;         // jog+0xd8[id do GK adv]: direção jogador → goleiro
        public bool corredorBloqueado;    // FUN_0104f470(dirBola) = FUN_00fffc00 (adversário no corredor)
        public int nivel = 3;             // FUN_01281f40 (0..4): use NivelCpu(...)
        public bool peFraco;              // pé do toque (motion+0x14) != pé preferido (ficha bit 0)
    }

    /// FUN_01281f40 [O]: nível da CPU = dificuldade (FUN_00d91720) ajustada pelos atributos-base (jog+0x5ac):
    /// d ≥ 4 → 4; d ≤ 0 → 0; senão −1 se Drible (precisão) &lt; 76 ou Passe curto (precisão) &lt; 76, +1 se algum &gt; 89 (teto 4).
    public static int NivelCpu(int dificuldade, Jogador j)
    {
        if (dificuldade > 3) return 4;
        if (dificuldade < 1) return 0;
        int dp = j.A[0x0A] & 0x7F, pc = j.A[0x0C] & 0x7F, n = dificuldade;
        if (dp < 0x4C || pc < 0x4C) n--;
        if (dp > 0x59 || pc > 0x59) n++;
        return Math.Min(n, 4);
    }

    /// Barra 0..0x80 que a CPU "aperta" no chute (FUN_00fb8020) [O]. Consome o mesmo rand(n) do jogo (R).
    public static int BarraCpu(Jogador j, ContextoBarraCpu c)
    {
        if (c.estado == 0xFB) return 0x80;
        int d = c.distGolU;
        int S10 = j.S(0x10), S11 = j.S(0x11), S18 = j.S(0x18);
        if (c.estado == 0x30)
        {   // falta (não usado na pelada; transcrito para completar o ramo) — o jogo aqui ainda lê bola+0x22a e +0x278
            return 0x40;   // [S] ramo 0x30 (bola parada) não portado: devolve meia barra
        }
        if (c.estado != 4)
        {   // outros estados (cabeceio/voleio): perto do gol devolve (−5 − rand 4)·8; senão d/(…)
            if (d <= 0x800) return (-5 - R(4)) * 8;
            d -= 0x800;
            int S15 = j.S(0x15);
            int v0 = R((99 - S15) / 10 + (99 - S10) / 10 + 1) == 0 ? d / (0x600 - R(0x100)) - 0x18 : d / (0x2C0 - R(0x40)) - 0x10;
            return Math.Min(v0, 0x80);
        }
        int dm = d < 0x800 ? 0 : d - 0x800;                              // desconta 8 m
        int d2gk = c.dist2Goleiro;
        // 1) jogador do cursor humano, de lado, perto (não ocorre CPU × CPU)
        if (c.jogadorDoCursor && R(2) != 0 && AngDif(c.angGol, c.dirPretendida) >= 0x1000 && d2gk <= 0x900000 && c.dist2GolJog <= 0xC40000 && c.miraLadoDoJogador)
            return (R(0xB) + 0x37) * 0x80 / 100;
        // 2) goleiro avançando a menos de 6 m
        if (d2gk < 0x240000 && c.goleiroAvancando)
        {
            if (S18 > 0x54 || R(100) < S18 - 0x28)
            {
                if (c.subestado == 0x13) return (R(0xB) + 0x23) * 0x80 / 100;
                return (R(0xB) + 0x2D) * 0x80 / 100;
            }
        }
        // 3) goleiro a menos de 4 m: barra baixa (4 em 5)
        if (d2gk < 0x100000 && R(5) != 0 && dm < 0x1400) return R(3) * 8 + 8;
        int b;
        // 4) perto do gol (< 25 m do centro do gol), goleiro a < 12 m, sorteio pela precisão e precisão > força
        if (c.dist2GolBola < 0x2710000 && d2gk < 0x900000 && R(100) < S10 && S10 > S11)
        {
            b = (dm >> 11) + 8 + R(3) * 8;
            if (R(100) >= S10 && c.peFraco && j.WF <= 3)
            {
                int m = dm >> 8;                                           // FUN_010093d0(m): pior pé ≤ 3 → ×130%
                b += (MultWF(j, m) - m) * 8;
            }
            if (c.semHumano) { if (c.nivel >= 4) b += 0x18; else if (c.nivel >= 3) b += 0x10; }
            return Math.Min(b, 0x80);
        }
        // 5) bola indo na direção do goleiro (a ≤ 8 m), 1 em 4
        if (R(4) == 0 && d2gk < 0x400000 && AngDif(c.dirBola, c.angGoleiro) <= 0xC00)
            return Math.Min((dm >> 11) + 0x38, 0x80);
        // 6) goleiro longe (> 12 m) e mais de 12 m além dos 8 m
        if (d2gk > 0x900000 && dm > 0xC00)
        {
            int q = dm * 8 / (0x800 - R(0x100));
            b = q + 0x10;
            if (dm > 0x1400) b = q + 0x20 + R(3);
            return Math.Min(b, 0x80);
        }
        // 7) curto
        bool tentaCurto = true;
        if (d2gk <= 0x400000)
        {
            if (dm < 0x1400) { if (R(2) != 0) return 8; }
            else tentaCurto = false;
        }
        if (tentaCurto && dm < 0x1400 && R(3) == 0 && !c.corredorBloqueado)
            return R(3) + 8 + (dm * 8 >> 11);
        // 8) geral
        b = dm * 8 / (0x400 - R(0x60)) + 0x10;
        if (b < 0x20) b = 0x20;
        if (c.nivel < 2)
        {
            b += R(6) * 8;
            if (R(100) >= S10 + c.nivel * 10) { if (R(2) == 0) b += 0x28; else b = 8; }
            if (AngDif(c.angGol, c.corpo) < 0x3000 && R(100) < S11 && R(100) < (j.A[0x19] & 3) * 0x14 + 0x32) b += 0x10;
        }
        return Math.Min(b, 0x80);
    }

    public static Toque ChuteForte(Jogador j, Contexto c) => Chute(j, c, false);
    public static Toque ChuteColocado(Jogador j, Contexto c) { c.colocado = true; return Chute(j, c, true); }

    static Toque Chute(Jogador j, Contexto c, bool forcarColocado)
    {
        int clipe = EscolheClipeChute(j, c, out int power);
        if (forcarColocado && !EhColocado(clipe)) { clipe = AngDif(c.facing, c.mira) < 0x3C00 ? 0x20B : 0x295; power = Clipes[clipe].pot; }
        bool colocado = EhColocado(clipe);
        // reescritas de fad240 [O]
        if (clipe == 0xCE || clipe == 0xCF || clipe == 0xD0) power = 84;
        int S10 = j.S(0x10), S04 = j.S(0x04), S11 = j.S(0x11), S10n = AccN(S10);
        int g = Math.Min(c.barra, 128) >> 3;
        bool pe = !PeFraco(j, c);
        bool bolaBaixa = c.bola.y >= BolaAcima(j, 0x60);
        int ev = clipe == 0x255 || clipe == 0x267 || clipe == 0xD2 || clipe == 0x327 ? 0x10 : clipe == 0x75E ? 0x12 : clipe == 0xF5 ? 0x25 : 0x11;
        int errBase = ev == 0x10 ? (clipe == 0x267 ? 4 : 6) : ev == 0x12 ? 4 : ev == 0x25 ? 10 : 5;
        int baseDir = ev == 0x10 ? 0x600 : ev == 0x12 ? 0x280 : ev == 0x25 ? 0x480 : (c.p198 < 0x1100 ? 0x400 : 0x500);
        bool press = c.pressao || c.desequilibrio != 0;

        // ---- potência e km/h ----
        if (power > 90) power = power * (100 - R((99 - S10n) / 10 + 8) / 2) / 100;
        int maxKmh = MaxKmh(j);
        if (!pe && power * maxKmh > 9000)
        {
            int pen = Math.Min(MultWF(j, 100) - 100, 20) * (bolaBaixa ? 40 : 20);
            maxKmh = Clamp(maxKmh * (100 - pen / 100) / 100, 75, 108); g = g * (100 + pen / 100) / 100;
        }
        int angBolaFacing = AngDif(c.bola.ang, c.facing);
        if (angBolaFacing > 0x2000 && angBolaFacing < 0x6000 && c.bola.vel > 0x1800) maxKmh -= R((99 - S10) / 10 + 8) * maxKmh / 100;
        if (c.quadrosDesdeToque < 16 && c.p1c4 < 0x80) { maxKmh = maxKmh * (S11 < 90 ? 95 : 98) / 100; g = g * 11 / 10; } // de primeira
        if (press && AngDif(c.mira, c.bola.ang) <= 0x3800)
        { maxKmh = maxKmh * (R(S04 / 20) + 95) / 100; if (power > 95) power = (power + 95) / 2; }
        if (c.bola.vy < -3008 && AngDif(c.bola.ang, c.mira) <= 0x2000) power += c.bola.vy / 376;
        int num = colocado ? ((maxKmh + 110) / 2) * power : power * maxKmh;
        int kmh = num / (100 + R((99 - S10) / 40));
        int K = ((X8() * S10 * 4) >> 8) + 960 + S10 * 4 - c.p198 / 16;
        int penT = (AngDif(c.bola.ang, c.dirMov) <= 0x2000 && c.bola.vel > 0x1400 && c.p198 > 0x1100) ? (c.p198 - 0x1100) >> 8 : 0;
        kmh = kmh * K / (K + penT);
        int s = Clamp(kmh * 0x7684 / 100, 0x2000, 0xB000);

        // ---- altura (vert) ----
        int vert;
        if (press) { vert = (((((99 - S10) / 10 + 2 + g / 2) * X8()) >> 8) + 26) * g / (7 + R(2)); vert = Math.Min(vert, 40); errBase = errBase * 12 / 10; }
        else vert = ((R((99 - S10) / 10 + g / 5) + 28) * g) / (power < 101 ? 9 : 10);
        int err = ((X8() * (errBase * 12 / 10)) >> 8) + R((99 - S10) / 10 + (power > 70 ? (power - 70) / 10 : 0));
        if (R100() < 99 - S10) err = err * (g + 32) / 48;
        if (angBolaFacing >= 0x2000 && c.bola.vel > 0x1800) err += R((99 - S10) / 10 + 4);
        if (c.bola.vel > 0x1800 && c.bola.vy < -3008) { int a = (int)Math.Abs(c.bola.vy); err += (j.carta1e ? 3 : 4) * a / 1880; vert += (j.carta1e ? 1 : 2) * a / 1880; } // [O x87 0xfaf0a3]
        if (colocado && j.carta2000000) err = err * 95 / 100;
        vert = Math.Max(vert + err, 4);
        if (clipe == 0xF8 || clipe == 0x2EC) vert += 8;                                // [O fad240 reescrita]
        if (colocado) { vert = vert * 140 / 100; if (vert > 0x38) vert = 0x38 + R(8); }
        // bola acima do joelho com chance de "abafar" (S10−20 %) [O 0xfaf3xx]
        if (bolaBaixa && c.bola.y < BolaAcima(j, 0x60) && !press && R100() < S10 - 20) vert += (int)c.bola.y / (R(16) + 20);

        // ---- efeito ----
        int spin;
        if (colocado)
        {
            spin = pe ? j.S(0x14) * 0x200 / 99 - R(0x80) + 0x80 : j.WF * 16 + j.S(0x14) * 0x180 / 99 - R(0x80);
            if (j.carta2000000) spin += 0x80 + R(0x40);
            if (vert > 0x20) spin -= (vert - 0x18) * 0x20;
        }
        else
        {
            spin = bolaBaixa ? -(4 * power + 0x680) - R(0x200) : -(2 * power + 0x400) - R(0x200);   // [O, corrige §5.3]
            if (!c.pressao && R100() < S04 - 20 && (AngDif(c.bola.ang, c.facing) >> 8) < 0x21 && pe
                && AngDif(c.bola.ang, c.mira) <= 0x2000 && c.bola.vel > 0x1000) spin = -0x20 - R(0x40);  // "sem giro"
            if (clipe == 0xF8 || clipe == 0x2EC) { spin = -0x600 - R(0x400); if (AngDif(c.dirMov, c.mira) < 0x1000 && vert < 0x30) spin = spin * vert / 48; }
            if (c.bola.y > -40f && AngDif(c.bola.ang, c.mira) < 0x1000 && vert < 0x10) spin = spin * (vert + 32) / 64;
        }
        CurvaFb54e0(j, c, clipe, c.mira, AngDif(c.facing, c.mira) >> 8, 0, true, out ushort curva, out bool sinal);
        if (colocado && vert > 0x30) curva = (ushort)(curva + vert / 2);

        // ---- direção (FUN_00fb6470) ----
        ushort dir = ErroDirecaoChute(j, c, clipe, baseDir, power, c.mira);
        if (R100() < S10 + 10 || power < 95) dir = CompensaCurva(c, dir, s, vert, spin, curva, sinal, c.distAlvo);
        return new Toque { tipo = colocado ? "chute colocado" : "chute forte", clipe = clipe, potencia = power, s = s, dir = dir, vert = vert,
                           spin = spin, contCurva = curva, sinal = sinal, quadroContato60 = Contato(clipe) };
    }

    // FUN_00fb6470: envelope E e sorteio (ramo "não girando") [O rasc_erro §1]
    public static ushort ErroDirecaoChute(Jogador j, Contexto c, int clipe, int baseDir, int power, ushort aim)
    {
        int S10 = j.S(0x10), S04 = j.S(0x04);
        bool press = c.pressao || c.desequilibrio != 0; int T = c.quadrosDesdeToque;
        if (clipe == 0x228 || clipe == 0x229) baseDir += 0x400;
        int E = (99 - S10) * 22 + baseDir;
        if (c.p198 > 0x1800 && T < 0x28 && c.bola.vel >= 0x1400)
            E += (S10 < 80 || press) ? (c.p198 - 0x1800) / 4 + (0x352 - 6 * S10) * power / 100 : (c.p198 - 0x1800) / 2;
        float avy = Math.Abs(c.bola.vy);
        if (avy > 3008f) E = (int)(E + (avy - 3008f) * (S10 * 32 / 99 + 32) / 188f);
        int p1c9 = AngDif(c.bola.ang, c.facing) >> 8;
        if (press) E += (p1c9 <= 0x20 ? S10 * 1024 / 100 : S10 * 0x600 / 100 + 0x600) * power / (((X8() * S04) >> 8) + 100);
        if (power > 94) E += S10 <= 80 ? 0x80 : S10 <= 90 ? 0x40 : 0;
        if (T < 16) E += 0x80 + (((99 - S10) * X8() * 4) >> 8); else if (T < 24) E += R((99 - S10) * 3);
        E = (ushort)(E + (16 - S10 / 25) * p1c9);
        int abf = AngDif(c.bola.ang, c.facing);
        if (abf > 0x1FFF && abf <= 0x5000 && c.bola.vel > 0x2000) { int a = Math.Min(c.bola.vel, 0x4000); E += c.vJog < 0x1480 ? a / (S10 / 10 + 16) : a / 16; }
        if (AngDif(c.bola.ang, aim) <= 0x2000 && c.bola.vel > 0x1800 && c.bola.vy < -3008) E = (ushort)(E - c.bola.vy * 64f / 188f);
        if (c.bola.vel > 0x5000) E = E * 140 / 100; else if (c.bola.vel > 0x4000) E = E * 120 / 100;
        else if (c.bola.vel > 0x3000) E = E * 110 / 100; else if (c.bola.vel > 0x2000) E = E * 105 / 100;
        if (EhColocado(clipe) && j.carta2000000) E = E * 95 / 100;
        if (PeFraco(j, c) && j.WF < 7) E += E * new[] { 0, 50, 35, 20, 10, 0 }[ClasseWF(j.WF)] / 100;
        if (power < 95 && !press) E = E * 90 / 100;
        else if (T > 0x5F && !press) E = E * 92 / 100;
        else if (T > 0x27 && !press) E = E * 95 / 100;
        if (E <= 0) return aim;
        // [S] ramo "girando" (cantos/analógico) omitido; usa o sorteio simples: mira ± rand(E)
        return (ushort)(aim + SR(E));
    }

    // =====================================================================================
    // 3) CAVADINHA (subtipo 1 = LOOP) e TOQUE POR CIMA CURTO (subtipo 2 = LOOP2) [O rasc_erro §3; I rótulos]
    // =====================================================================================
    public static Toque Cavadinha(Jogador j, Contexto c, int clipe = 0x28B)
    {
        bool colocado = c.colocado || EhColocado(clipe);
        int g = Math.Min(c.barra, 128) >> 3, S10 = j.S(0x10);
        int distGol = (int)Math.Sqrt(c.distGol2);
        int d = j.cpu ? distGol + 0x200 : (int)(distGol * (g * 0.0625 + 0.5));
        d = Clamp(d, 2048, 14336);
        int cls = Classe(S10), div = new[] { 2, 4, 6, 8, 10 }[cls - 1];
        int b1 = Math.Min(99 - S10, 50), b2 = Math.Min(99 - j.S(0x18), 50);
        int vert = 0x60 - d / 0x350 - SR(b2 * 2) / div + SR(b1 * g / 100 + 2);
        if (c.p198 > 0x1800) vert = vert * 90 / 100; else if (c.p198 > 0x1100) vert = vert * 95 / 100;
        int spin; float alvoY; int tipo;
        if (colocado) { spin = 0x200 + R(0x200); alvoY = -560f; tipo = 8; }
        else { spin = -(clipe == 0xD || clipe == 0x579 ? 0x800 : 0x200) - SR(0x200); alvoY = -64f; tipo = 1; }
        int s = (int)(SolverAltura(j, c, c.mira, d, ref vert, spin, alvoY, tipo) * 1.2f);
        int teto = (int)(Clamp((c.barra >> 7) + 0.7f, 0.7f, 1f) * (MaxKmh(j) * 0x7684 / 100 * 80 / 100));
        int e = c.pressao ? (c.p198 > 0x1500 ? 300 : 100) + (c.p198 > 0x1100 ? 100 : 0) + 2 * R(0xC6 - j.S(0x0E) - j.S(0x0C))
                          : R(0xC6 - j.S(0x0E) - j.S(0x0C));
        e += c.p198 / 64;
        if (c.bola.y < BolaAcima(j, 0x60)) e /= 3;
        e = cls == 3 ? e * 90 / 100 + 400 : cls == 4 ? e * 80 / 100 + 300 : cls == 5 ? e * 70 / 100 + 200 : e + 400;
        if (colocado) e = e * 40 / 100;
        vert = vert * (1000 + R(e / 10)) / 1000;
        if (c.p198 > 0x1500) { e += 100; s = s * new[] { 180, 180, 150, 135, 120 }[cls - 1] / 100; }
        else if (c.p198 > 0x1100) s = s * new[] { 120, 120, 110, 105, 100 }[cls - 1] / 100;
        s = Math.Min(s * (1000 + R(e)) / 1000, teto);
        if ((c.p1c4 < 0x50 || AngDif(c.bola.ang, c.facing) > 0x3000) && s < 0x3000) s = 0x3000;
        vert = Math.Max(vert, 0x20);
        ushort curva; bool sinal;
        if (colocado) { sinal = (c.espelho ^ 1) != 0; curva = (ushort)(CurvaEspecialista(j) * 100 / (150 + R(60))); }
        else CurvaFb54e0(j, c, clipe, c.mira, (AngDif(c.facing, c.mira) >> 8) + e / 32, 0, true, out curva, out sinal);
        ushort dir = ErroDirecaoChute(j, c, clipe, 0x400, 65 + R(8), c.mira);   // evento 0x1d/0x1e: base 0x400, pot 65–72 [O]
        return new Toque { tipo = colocado ? "cavadinha colocada" : "cavadinha", clipe = clipe, potencia = -1, s = s, dir = dir, vert = vert,
                           spin = spin, contCurva = curva, sinal = sinal, quadroContato60 = Contato(clipe) };
    }

    public static Toque ToquePorCima(Jogador j, Contexto c, int clipe = 0x28B)
    {
        int g = Math.Min(c.barra, 128) >> 3;
        int d = g * 0x330; if (j.cpu) d = d * (6 + R(7)) / 10; d = Math.Max(d, 0x800);
        int vert = Math.Min(20 + d / 640 + R((99 - j.S(0x10)) / 4), 32);
        int s = Math.Min(R(198 - j.S(0x10) - j.S(0x18)) * 32 + (d * 192 / vert) / 2, 0x6000);
        int spin = -0x40 + R(0x40);
        CurvaFb54e0(j, c, clipe, c.mira, (AngDif(c.facing, c.mira) >> 8) / 2, 0, true, out ushort curva, out bool sinal);
        return new Toque { tipo = "toque por cima (LOOP2)", clipe = clipe, potencia = -1, s = s, dir = c.mira, vert = vert, spin = spin,
                           contCurva = curva, sinal = sinal, quadroContato60 = Contato(clipe) };
    }

    // =====================================================================================
    // 4) PASSES (FUN_00fcd3a0) [O relatório §5 + rasc_spin]
    // =====================================================================================
    static int Fc9d90(Jogador j) => new[] { 0, 0x200, 0x400, 0x800, 0xA00 }[Classe(j.S(0x0D)) - 1];   // [O valores; I índice]
    static int Fc9ab0(int d, int div) => Math.Min(d / div, 18);
    static int NivelL(Jogador j) { int a = j.S(0x0C); return a < 70 ? 1 : a < 80 ? 2 : a < 90 ? 3 : a < 95 ? 4 : 5; }
    // sinal do passe — nota P [O]
    static bool SinalPasse(Contexto c, ushort dir)
    {
        if (AngDif(c.facing, dir) <= 0x2800) return (c.espelho ^ 1) != 0;
        return Giro(dir, c.facing);
    }

    public static Toque PasseRasteiro(Jogador j, Contexto c, bool enfiada = false)
    {
        int acc = AccN(j.S(0x0C)), sps = j.S(0x0D), L = NivelL(j);
        int d = Math.Min(c.distAlvo, 0x2000);
        int spread = (99 - acc) * 10;
        if (PeFraco(j, c)) spread += MultWF(j, 100) - ((X8() * acc * 5) >> 8);
        if (c.pressao) spread += 0x700 - ((X8() * ((j.S(0x04) - 50) * 2) * 3) >> 8);
        spread += (AngDif(c.mira, c.facing) >> 8) * 16;                               // +0x1d0·16
        if (R100() >= acc) spread = (99 - acc) * spread / 100;
        ushort dir = (ushort)(c.mira + SR((X8() * spread) >> 8));
        int ideal = Math.Min(0x1400 + sps * 0x200 / 99 + (d * 0x140 >> 8), 0x2400) + Fc9d90(j);
        int teto = Fc9d90(j) + 0x3000 + (enfiada ? 0x800 : 0);
        ideal = Math.Min(ideal, teto);
        int vert = Clamp(d / (d > 0xDFF ? 0x280 : 0x240), 0, 18); if (d > 0x11FF) vert -= 4; vert = Math.Max(vert, 0);
        int spin = -(L == 3 ? 0x600 + R(0x400) : L == 4 ? 0x700 + R(0x500) : L == 5 ? 0xA00 + R(0x600) : 0x500 + R(0x300));
        if (vert < 0x20 && d < 0xC00) spin = (vert + 16) * spin / 48;
        int s = SolverPasse(j, c, dir, d, ref vert, spin, Math.Max(ideal, 0xC00), 0x6800 + Fc9d90(j), ideal / 2 + 2 * d, 0x800);
        int e = (99 - acc) / 5; if (PeFraco(j, c)) e += (MultWF(j, 100) - 100) / 10;
        e = e * new[] { 100, 70, 50, 20, 10 }[L - 1] / 100; e = Math.Min(e, 20);
        e = acc != 0 ? ((e / 2) * X8()) >> 8 : e / 2 + (((e / 2) * X8()) >> 8);
        s = s * (100 + ((X8() & 1) != 0 ? e : -e)) / 100; vert = vert * (100 + ((X8() & 1) != 0 ? e : -e)) / 100;
        ushort curva = (ushort)(0x58 + R(0x28)); bool sinal = SinalPasse(c, dir);
        dir = CompensaCurva(c, dir, s, vert, spin, curva, sinal, d);
        int clipe = c.vJog < 0xD80 && d < 0xC00 ? 0x790 : (AngDif(c.mira, c.facing) < 0x4C01 ? 0x2AF : 0x681);
        return new Toque { tipo = enfiada ? "enfiada rasteira" : "passe rasteiro", clipe = clipe, potencia = -1, s = s, dir = dir, vert = vert,
                           spin = spin, contCurva = curva, sinal = sinal, quadroContato60 = Contato(clipe) };
    }

    public static Toque PasseAlto(Jogador j, Contexto c, bool enfiada = false)
    {
        int acc = AccN(j.S(0x0C)), r = AccN(j.S(0x0E)); int d = c.distAlvo;
        int spread = (99 - acc) * 10; if (PeFraco(j, c)) spread += MultWF(j, 100) - (0x800 - R(r * 10));
        ushort dir = (ushort)(c.mira + SR((X8() * spread) >> 8));
        // [S] denominador do termo d/(…) do caminho B lido como 2·(r+0x800) − R(2r)
        int vert = Clamp(Fc9ab0(d, 0x180) + d / Math.Max(2 * (r + 0x800) - R(2 * r + 1), 1) + 0x10 + R(r / 14 + 1), 24, 80);
        int spin = PeFraco(j, c) ? -(0x800 + R(0x200)) : -(0xE00 + R(0x200)) * 8 / 10;
        if (R100() < j.S(0x0C) - 20) spin -= 0x800 + R(0x200);
        int ideal = j.S(0x0D) * 0x400 / 99;
        int teto = 2 * Fc9d90(j) + 0x7800;
        int s = SolverPasse(j, c, dir, d, ref vert, spin, Math.Min(ideal, 0x5800), teto, d / 4 + Math.Min(d + 0x800, teto - 0x1000), 0x800);
        int e = (0x129 - 2 * acc - r) / 0x3C; if (PeFraco(j, c)) e += (MultWF(j, 100) - 100) / 2; e = Math.Min(e, 50);
        int e2 = R100() < j.S(0x0C) ? R(e) : e / 2 + R(e / 2 + 1);
        s = s * (100 + ((X8() & 1) != 0 ? e2 / 2 : -e2 / 2)) / 100; vert = vert * (100 + ((X8() & 1) != 0 ? e2 / 2 : -e2 / 2)) / 100;
        s = Math.Max(s, 0x1800);
        ushort curva = (ushort)(0x58 + R(0x28)); bool sinal = SinalPasse(c, dir);
        dir = CompensaCurva(c, dir, s, vert, spin, curva, sinal, d);
        return new Toque { tipo = enfiada ? "enfiada alta" : "passe alto", clipe = 0x00A, potencia = -1, s = s, dir = dir, vert = vert,
                           spin = spin, contCurva = curva, sinal = sinal, quadroContato60 = Contato(0x00A) };
    }

    // Lançamento p/ companheiro (estado 8, subtipo 0) — FUN_00ffa3d0 [O rasc_spin/rasc_erro §8]
    public static Toque Lancamento(Jogador j, Contexto c)
    {
        int d = c.distAlvo, S0E = j.S(0x0E), S0F = j.S(0x0F);
        ushort dir = (ushort)(c.mira + (PeFraco(j, c) ? SR(MultWF(j, (99 - S0E) * 20)) : SR((99 - S0E) * 20)));
        int vert = VertCruzAlto(j, c, d, S0F);
        if (AngDif(c.mira, c.facing) >> 8 > 0x2F && d > 0x1800) vert += 4;
        int spin = -(0x100 + S0E) * 8;
        CurvaFb54e0(j, c, 0x00A, dir, AngDif(c.facing, c.mira) >> 8, 0, false, out ushort curva, out bool sinal);
        if (!PeFraco(j, c) && !c.pressao && R100() < S0E + 30)
        { curva = CurvaEspecialista(j); if (spin < -0xB00) curva = (ushort)(curva - ((spin + 0xB00) / 1280) * 16); }
        int s = SolverChegada(c, dir, d, S0F * 20 + 0x1800, spin, vert);
        int accL = S0E <= 40 ? 1 : (S0E - 40) * 100 / 60;
        int e = 0x12A - accL - j.S(0x04); if (PeFraco(j, c)) e += MultWF(j, 100) - 100;
        if (c.p198 > 0x1800) e += (c.p198 - 0x1800) / 64;
        int p1d0 = AngDif(c.mira, c.facing) >> 8; if (p1d0 > 0x37) e = e * ((p1d0 + 0x38) / 2) / 0x28;
        if (!c.pressao) e = e * new[] { 100, 90, 80, 70, 60 }[Classe(S0E) - 1] / 100;
        e = Math.Min(e, 400); e = R100() < accL - 40 ? R(e) : e / 2 + R(e / 2 + 1);
        bool menos = R(3) < 2 || s > 0x4FFF;
        s = s * (1000 + (menos ? -e : e)) / 1000; vert = vert * (1000 + (R(3) < 2 ? -e : e)) / 1000;
        s = Math.Max(Math.Min(s, S0F * 0x1000 / 99 + 0x7200 - p1d0 * (p1d0 < 0x38 ? 24 : 32)), 0x1800);
        return new Toque { tipo = "lançamento", clipe = 0x00A, potencia = -1, s = s, dir = dir, vert = vert, spin = spin,
                           contCurva = curva, sinal = sinal, quadroContato60 = Contato(0x00A) };
    }
    // FUN_00ff9eb0 (vert do cruzamento alto / lançamento) [O]
    static int VertCruzAlto(Jogador j, Contexto c, int d, int a)
    {
        int acc = PeFraco(j, c) ? a * 90 / MultWF(j, 100) * 100 / 100 : a;
        acc -= AngDif(c.mira, c.facing) >> 11;
        if (AngDif(c.mira, c.facing) <= 0x2000) acc -= 30;
        return Clamp(d / 512 - (d / 1024) * acc / 99 + 40, 32, 80);
    }

    // =====================================================================================
    // 5) CRUZAMENTO (FUN_00fc44c0) tipo 0 alto, 1 baixo, 2 rasteiro [O relatório §6.2 + rasc_spin]
    // =====================================================================================
    public static Toque Cruzamento(Jogador j, Contexto c, int tipo)
    {
        int d = Clamp(c.distAlvo, 0xC00, 0x3800); ushort dir = c.mira; int vert, s, spin;
        bool noAr = c.bola.y <= BolaAcima(j, 0x60);
        int giro = AngDif(c.mira, c.facing) >> 8;
        int clipe = c.vJog < 0x1E00 ? 0x24A : 0xF4;
        CurvaFb54e0(j, c, clipe, dir, giro, 0, false, out ushort curva, out bool sinal);
        if (!PeFraco(j, c) && giro <= 0x48 && !c.pressao && R100() < j.S(0x0E) + 30 && c.distAlvo * (long)c.distAlvo > 0x18FFFFF)
        {
            curva = CurvaEspecialista(j);
            float f = (Clamp(j.S(0x14), 60, 99) - 60) / 39f;
            curva = (ushort)(curva * (f * 0.4167f + (1 - f) * 0.5f) * 2f);   // [I] fator relativo; ver relatório §6.2
        }
        if (tipo == 0)
        {
            vert = VertCruzAlto(j, c, d, j.S(0x0F));
            spin = noAr ? 0x600 + R(0x400) : (giro > 0x50 ? -0xC00 - R(0x400) : -0x600 - R(0x400));
            if (!noAr && curva < 0x60) spin += (R(16) + 40) * (0x60 - curva) + 0x80;
            s = Math.Max(SolverAltura(j, c, dir, d, ref vert, spin, -64f, 0), 0x3000);
        }
        else if (tipo == 1)
        {
            vert = Clamp(d / 0x160 + 24, 32, 64);
            spin = noAr ? 0x600 + R(0x400) : -0x400 - R(0x400);
            s = SolverAltura(j, c, dir, d, ref vert, spin, -64f, 5);
        }
        else
        {
            vert = Fc9ab0(d, 0x180); spin = -0x200 - R(0x400);
            s = SolverChegada(c, dir, d, j.S(0x0F) * 10 + 0x3400, spin, vert);
        }
        int A0E = j.S(0x0E);
        int e = A0E <= 40 ? 99 : 99 - (A0E - 40) * 100 / 60; if (c.pressao) e *= 2;
        if (PeFraco(j, c)) e += MultWF(j, 100) - 100;
        if (c.p198 > 0x1800) e += (c.p198 - 0x1800) / 64; else if (c.p198 <= 0xA00) e = e * 70 / 100;
        if (giro > 63) e = e * ((giro + 56) / 2) / 56;
        e = e * new[] { 100, 90, 80, 70, 60 }[Classe(A0E) - 1] / 100; e = Math.Min(e, 400);
        e = R100() < AccN(A0E) - 20 ? (X8() * e) >> 8 : e / 2 + ((X8() * (e / 2)) >> 8);
        if (s <= 0x7684) s = s * (1000 + (R(3) == 0 ? e / 2 : -e / 2)) / 1000;
        vert = vert * (1000 + (R(3) == 0 ? -e / 2 : e / 2)) / 1000;
        dir = CompensaCurva(c, dir, s, vert, spin, curva, sinal, d);
        if (R100() >= (j.cpu ? A0E + 20 : A0E - 20)) dir = (ushort)(dir + (0x400 - X8() * A0E * 8 / 256) * (sinal ? -1 : 1));
        int cap = j.S(0x0F) * 4096 / 99 + 0x7200 - giro * (giro < 0x38 ? 24 : 48);
        s = Math.Max(Math.Min(Math.Max(s, 0x3000), cap), 0x2800);
        return new Toque { tipo = new[] { "cruzamento alto", "cruzamento baixo", "cruzamento rasteiro" }[tipo], clipe = clipe, potencia = -1,
                           s = s, dir = dir, vert = vert, spin = spin, contCurva = curva, sinal = sinal, quadroContato60 = Contato(clipe) };
    }

    // =====================================================================================
    // 6) CABECEIO
    // =====================================================================================
    // FUN_00ef0cb0: erro de direção de cabeça (pe=0) [O rasc_erro §6]
    static ushort ErroCabeca(Jogador j, Contexto c, ushort mira, int extra)
    {
        int S15 = j.S(0x15), S10 = j.S(0x10);
        int E = (99 - S15) * 0x600 / 100 + 0x400;
        bool marcado = c.desequilibrio != 0 || c.pressao;
        if (marcado) E += (99 - S15) * 0x800 / 100 + 0x800 + (99 - j.S(0x04)) * 0xC00 / 99;
        E += extra;
        int amb = AngDif(mira, c.bola.ang); if (amb < 0x2000) E += (0x2000 - amb) / 10;
        if (!j.carta1e) E = (int)Math.Round(E + Math.Abs(c.bola.vy) * 32 * S15 / 18612f);
        if (c.vJog > 0xFFF) E += (16 - S10 / 25) * (AngDif(c.dirMov, c.facing) >> 8);
        if (j.carta1e) E = E * 7 / 10;
        return (ushort)(mira + SR(E));
    }
    // FUN_00f820e0: limita a velocidade do cabeceio pela bola que chega [O rasc_spin nota H]
    static int F820e0(Jogador j, Contexto c, int s, int vert, int a, int b)
    {
        int vin = Clamp(c.bola.vel + (int)Math.Abs(c.bola.vy) / 2, 0x1800, 0x3800);
        if (c.pressao || c.desequilibrio != 0) a = a * (900 + j.S(0x04)) / 1000;
        b += (vert - 16) * 256;
        s = Math.Min(s, a + vin); if (s < 0x800) s = 0x800;
        if (s + vert / 2 + b < vin) s = Math.Max(vin - b, 0x800);
        return s;
    }

    /// Cabeceio de passe/disputa (FUN_00f0ea50, estados 0x26–0x28). clipe: 0xB0 em pé, 0x9D corrida, 0x8D salto. [O nota H]
    public static Toque Cabeceio(Jogador j, Contexto c, int clipe = 0xB0)
    {
        int H = j.S(0x15);
        ushort dir = ErroCabeca(j, c, c.mira, 0);
        int s = 0x5000 - R((99 - H) * 25) + R(0x400);
        int vb = c.bola.vel;
        if (vb < 0x3000) s += (vb - 0x3000) * 11 / 10; else if (AngDif(c.facing, c.bola.ang) >= 0x2000) s += vb / 8;
        int ang = AngDif(c.dirMov, dir); if (ang > 0x37FF) s = s * 0x140 / (((ang - 0x3800) >> 8) + 0x140);
        int vert = R(8) + R((99 - H) / 4) - 6 + (j.cpu ? (c.barra >> 3) : 0);
        int dd = (int)(c.alcanceCabeca - c.bola.y);
        if (Math.Abs(dd) > 8) vert += dd / (4 - R(2));
        if (Math.Abs(dd) > 4) { if (dd < 1) vert = Math.Min(vert, dd); else if (dd > 16 && vert < (dd - 16) * 8 / 10) vert = (R(10) + 80) * (dd - 16) / 100; }
        vert = Math.Min(vert, 0x48);
        vert = Math.Max(vert, -16);   // [S] a escala de d (u) → quadros no x87 de 0xf0f77d não foi fechada; evita bola “enterrada”
        if (clipe >= 0xB0 && clipe <= 0xB2) { vert = Math.Min(vert, 0x24); s = Math.Min(s, 0x4000); s = F820e0(j, c, s, vert, 0x2800, 0x2000); s = Math.Min(s, vb + 0x2000); }
        else if (clipe == 0x9D || clipe == 0x9E) { s = Math.Min(s, 0x6400); s = F820e0(j, c, s + c.vJog / 4, vert, c.vJog / 2 + 0x3000, 0x400); }
        else { s = Clamp(s, 0x3000, 0x5400); s = F820e0(j, c, s, vert, 0x2800, 0x2000); vert = Math.Min(vert, c.bola.y < c.alcanceCabeca + 40 ? 0x30 : 8); }
        return new Toque { tipo = "cabeceio", clipe = clipe, potencia = -1, s = s, dir = dir, vert = vert, spin = -0x400 - R(0x200),
                           contCurva = (ushort)(0xC0 - R(0x30)), sinal = Giro(c.facing, dir), quadroContato60 = Contato(clipe) };
    }

    /// Cabeceio de finalização (estado 0x22, FUN_00f101d0; clipes 0x8C/0x77/0x83/0x92…) [O rasc_erro §5]
    public static Toque CabeceioGol(Jogador j, Contexto c, int clipe = 0x8C)
    {
        int S15 = j.S(0x15), S10 = j.S(0x10);
        ushort dir = ErroCabeca(j, c, c.mira, ((AngDif(c.facing, c.mira) >> 8) + 0x80) * 8);
        int vert = R((99 - S15) / 3 + 1) - 8 + (int)(Math.Sqrt(c.distGol2) / Math.Max(0x300 - R(99 - S15), 1)) + R(8);
        if (j.AlturaCm > 180) vert -= (j.AlturaCm - 180) / (3 + R(3));
        int s = 0x5E00 - R(0x400) + (S15 - 99) * 0x400 / 99;
        s -= R(Math.Min((99 - S15) / 8, 10) * s / 100);
        if (S15 >= 80) s += R(10 * S15) + (5 * S15 - 350) * 2;
        int vb = c.bola.vel;
        s += (vb > 0x3800 && AngDif(dir, c.bola.ang) >= 0x3000) ? (vb - 0x3800) / 6 : (vb < 0x2800 ? -(0x2800 - vb) / 2 : 0);
        if (AngDif(c.facing, dir) < 0x800 && c.vJog > 0xC00 && clipe != 0x8C) s += 0x800 + c.vJog * 7 / 10;
        if (c.desequilibrio != 0 || c.pressao) s = s * (R(j.S(0x04)) + 900) / 1000;
        if (vert > 4)
        {
            float h = Math.Abs(c.alcanceCabeca - c.bola.y);
            s = (int)(s - (R((99 - S15) / 15) + 12) * h * 0.5f);
            s = (int)(s - (16 - R(S10 / 10)) * (c.bola.vy / 188f + vert) * 0.5f);
        }
        if (AngDif(dir, c.bola.ang) <= 0x2000) s = s * (S15 * 10 / 99 + 90) / 100;
        s = Math.Min(s, (AngDif(c.facing, dir) >> 8) < 0x31 ? 0x7C00 : 0x6400); s = Math.Max(s, 0x2000 - R(0x400)); s -= R(s / 8);
        return new Toque { tipo = "cabeceio de finalização", clipe = clipe, potencia = -1, s = s, dir = dir, vert = vert,
                           spin = -(s / 24) - R(0x800), contCurva = (ushort)(0xA0 - R(0x30)), sinal = Giro(dir, c.facing),
                           quadroContato60 = Contato(clipe) };
    }

    // =====================================================================================
    // 7) TOQUE DE CONDUÇÃO (FUN_00e253b0 → e20190, sobrescrito) e DOMÍNIO [O rasc_spin]
    // =====================================================================================
    /// sCond = velocidade do toque calculada pelo drible (FUN_0103d1d0 — ver movimento_drible.md §7.3).
    public static Toque ToqueConducao(Jogador j, Contexto c, ushort dir, int sCond, int clipe = 0x033)
    {
        int vert = 4 + R(4);                                      // bola baixa: alt 4+R(4) [O]
        int s = sCond - vert * 0xBC / 2;
        int a = AngDif(c.facing, dir) >> 10;
        int curva = (0xC0 - R(a + 0x40)) * 10 / (R(6) + 15);
        return new Toque { tipo = "toque de condução", clipe = clipe, potencia = -1, s = Math.Max(s, 0), dir = dir, vert = vert,
                           spin = -0x800 - R(0x100), contCurva = (ushort)curva, sinal = Giro(dir, c.facing), quadroContato60 = Contato(clipe) };
    }

    /// Domínio. clipe 0x637 (rasteiro: spin s/4) ou 0x671/0x672 (meia altura: backspin). exc = excesso de velocidade
    /// da bola sobre o pé (u), vb = velocidade da bola recebida.
    public static Toque Dominio(Jogador j, Contexto c, ushort dir, int clipe = 0x637, int exc = 0)
    {
        int s, spin, vert; int vb = c.bola.vel;
        if (clipe == 0x671 || clipe == 0x672)
        {
            s = clipe == 0x671 ? 2 * exc + 0x280 : 2 * exc + 0xC00;
            spin = -0x800 - R(0x100);
            vert = Clamp(2 + vb / 0x2C0, 2, 32);
        }
        else
        {
            s = c.vJog * 14 / 10 + 0x800 + exc * 17 / 10;            // 1,4·v + 0x800 + 1,7·exc (+erro omitido [S])
            spin = s / 4; vert = 0;
        }
        return new Toque { tipo = "domínio", clipe = clipe, potencia = -1, s = s, dir = dir, vert = vert, spin = spin, contCurva = 0,
                           sinal = Giro(dir, c.facing), quadroContato60 = Contato(clipe) };
    }

    // =====================================================================================
    // Entrega à bola (FUN_00e1ffb0 → FUN_00e1fdb0) [O]
    // =====================================================================================
    /// Grava o toque na bola do MundoBola (BolaPES.cs). tipoToque = bola+0x244 (4 chute, 5 toque normal…) [O]
    public static void Aplicar(MundoBola m, Toque t, int tipoToque = 4)
    {
        var b = m.b;
        int s = t.s; if (s * 100 / 0x7684 > 135) s = 0x9FFF;     // teto 135 km/h (e1fdb0)
        b.ang = t.dir; b.vy = -t.vert * 188; b.vel = s;
        b.spin = t.spin; b.cont = t.contCurva; b.flags = t.sinal ? 1 : 0;
        m.knuckle = new ChuteInfo { velChute = s, tipoToque = tipoToque, variante = R(8) };   // bola+0x240/+0x244/+0x6bfc [O]
        m.ctx.toque = tipoToque; m.ctx.jogadorComABola = 0xff;
        b.estado = (byte)((s != 0 || b.y <= -36f || t.vert != 0) ? 4 : 0);
    }
}

}
