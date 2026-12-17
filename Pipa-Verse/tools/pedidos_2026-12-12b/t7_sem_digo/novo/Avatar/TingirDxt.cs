using System.Collections.Generic;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;

namespace PipaVerse.Avatares
{
    /// <summary>
    /// 05/11/2026 (agente GG, CPU): compressão DXT1/DXT5 das roupas tingidas fora da thread principal. Antes o
    /// <see cref="TingirRoupas"/> comprimia ladrilhos de 256 com Texture2D.Compress na thread principal (orçamento de 4 ms por
    /// quadro, gasto inteiro enquanto se anda: 4,7 ms/quadro medidos pelo agente EE). Agora os mipmaps (caixa 2x2) e os blocos
    /// DXT são feitos em jobs Burst em paralelo; a thread principal só agenda e, no fim, sobe os bytes prontos
    /// (LoadRawTextureData + Apply sem cópia na CPU).
    /// O compressor segue o stb_dxt (domínio público, Rich Geldreich/Fabian Giesen): eixo principal (PCA) por bloco, refinamento por
    /// mínimos quadrados e tabelas ótimas para blocos de uma cor só; alfa do DXT5 com os índices ótimos de min/max.
    /// Só nas plataformas de mesa (onde o Compress da Unity também dá DXT1/DXT5); nas outras fica o caminho antigo.
    /// </summary>
    public static class TingirDxt
    {
        /// <summary>Plataforma onde o caminho por job vale (mesmo formato do Compress antigo). Desliga sozinho se um job falhar.</summary>
        public static bool Disponivel
        {
            get
            {
                if (desligado) return false;
                switch (Application.platform)
                {
                    case RuntimePlatform.WindowsPlayer: case RuntimePlatform.WindowsEditor:
                    case RuntimePlatform.OSXPlayer: case RuntimePlatform.OSXEditor:
                    case RuntimePlatform.LinuxPlayer: case RuntimePlatform.LinuxEditor:
                        return SystemInfo.SupportsTextureFormat(TextureFormat.DXT1) && SystemInfo.SupportsTextureFormat(TextureFormat.DXT5);
                    default: return false;
                }
            }
        }
        static bool desligado;
        /// <summary>Um job deu erro: daqui em diante só o caminho antigo (Compress em ladrilhos).</summary>
        public static void Desligar(string motivo) { if (!desligado) Debug.LogWarning("Tecido: compressão por job desligada (" + motivo + ")"); desligado = true; }

        // ---------------------------------------------------------------- tabelas de uma cor só (stb__OMatch5/6), feitas 1 vez num job
        static NativeArray<byte> tabela;   // [0..511] OMatch5 (i*2: max, i*2+1: min), [512..1023] OMatch6
        static JobHandle tabelaJob;

        static JobHandle Tabela()
        {
            if (!tabela.IsCreated)
            {
                tabela = new NativeArray<byte>(1024, Allocator.Persistent);
                tabelaJob = new FazerTabela { tab = tabela }.Schedule();
            }
            return tabelaJob;
        }

        [BurstCompile]
        struct FazerTabela : IJob
        {
            public NativeArray<byte> tab;
            public void Execute() { Opt(0, 32, true); Opt(512, 64, false); }
            void Opt(int ini, int tam, bool cinco)
            {
                for (int i = 0; i < 256; i++)
                {
                    int melhor = 256;
                    for (int mn = 0; mn < tam; mn++)
                        for (int mx = 0; mx < tam; mx++)
                        {
                            int mine = cinco ? E5(mn) : E6(mn), maxe = cinco ? E5(mx) : E6(mx);
                            int err = Abs(L13(maxe, mine) - i);
                            err += Abs(maxe - mine) * 3 / 100;   // tolerância de 3% da interpolação (DX10)
                            if (err < melhor) { tab[ini + i * 2] = (byte)mx; tab[ini + i * 2 + 1] = (byte)mn; melhor = err; }
                        }
                }
            }
        }

        // ---------------------------------------------------------------- trabalho de uma textura
        /// <summary>Uma textura em compressão: pixels do nível 0 (preenchidos por quem pede), cadeia de mipmaps e blocos de saída.</summary>
        public sealed class Trabalho
        {
            public readonly int w, h, niveis; public readonly bool dxt5;
            /// <summary>Todos os níveis RGBA em sequência; o nível 0 (w*h) é preenchido antes de <see cref="Agendar"/>.</summary>
            public NativeArray<Color32> px;
            /// <summary>Blocos DXT de todos os níveis, no formato cru da Unity (LoadRawTextureData).</summary>
            public NativeArray<byte> saida;
            NativeArray<int> info;
            JobHandle h0; bool agendado, solto;

            internal Trabalho(int w, int h, bool dxt5)
            {
                this.w = w; this.h = h; this.dxt5 = dxt5;
                int n = 1; while ((w >> n) > 0 || (h >> n) > 0) n++;   // igual ao mipmapCount da Unity: até 1x1
                niveis = n;
                info = new NativeArray<int>(n * 5 + 1, Allocator.Persistent);
                int pixOff = 0, linhas = 0, bytes = 0, bb = dxt5 ? 16 : 8;
                for (int k = 0; k < n; k++)
                {
                    int lw = Mathf.Max(1, w >> k), lh = Mathf.Max(1, h >> k);
                    info[k * 5] = pixOff; info[k * 5 + 1] = lw; info[k * 5 + 2] = lh; info[k * 5 + 3] = linhas; info[k * 5 + 4] = bytes;
                    pixOff += lw * lh; linhas += (lh + 3) / 4; bytes += ((lw + 3) / 4) * ((lh + 3) / 4) * bb;
                }
                info[n * 5] = linhas;
                px = new NativeArray<Color32>(pixOff, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
                saida = new NativeArray<byte>(bytes, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
                ativos.Add(this);
            }

            /// <summary>Mipmaps e compressão em jobs (depois de o nível 0 estar em <see cref="px"/>).</summary>
            public void Agendar()
            {
                var dep = Tabela();
                var hm = new Mipmaps { px = px, info = info, n = niveis }.Schedule();
                h0 = new Comprimir { px = px, info = info, tab = tabela, n = niveis, dxt5 = dxt5, saida = saida }
                    .Schedule(info[niveis * 5], 4, JobHandle.CombineDependencies(hm, dep));
                agendado = true;
                JobHandle.ScheduleBatchedJobs();
            }

            public bool Pronto => !agendado || h0.IsCompleted;
            public void Concluir() { if (agendado) h0.Complete(); }

            public void Soltar()
            {
                if (solto) return;
                solto = true;
                if (agendado) h0.Complete();
                if (px.IsCreated) px.Dispose();
                if (saida.IsCreated) saida.Dispose();
                if (info.IsCreated) info.Dispose();
                ativos.Remove(this);
            }
        }

        static readonly List<Trabalho> ativos = new List<Trabalho>();

        /// <summary>Novo trabalho (alocado aqui, na thread principal).</summary>
        public static Trabalho Novo(int w, int h, bool dxt5) => new Trabalho(w, h, dxt5);

        /// <summary>Cidade saiu ou fila parou: espera os jobs e solta tudo (inclusive a tabela).</summary>
        public static void SoltarTudo()
        {
            for (int i = ativos.Count - 1; i >= 0; i--) ativos[i].Soltar();
            ativos.Clear();
            if (tabela.IsCreated) { tabelaJob.Complete(); tabela.Dispose(); }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void AoIniciar()
        {
            desligado = false;
            Application.quitting -= SoltarTudo;
            Application.quitting += SoltarTudo;
        }

        // ---------------------------------------------------------------- mipmaps: caixa 2x2 (como o Apply(true) da Unity)
        [BurstCompile]
        struct Mipmaps : IJob
        {
            public NativeArray<Color32> px;
            [ReadOnly] public NativeArray<int> info;
            public int n;
            public void Execute()
            {
                for (int k = 1; k < n; k++)
                {
                    int so = info[(k - 1) * 5], sw = info[(k - 1) * 5 + 1], sh = info[(k - 1) * 5 + 2];
                    int d0 = info[k * 5], lw = info[k * 5 + 1], lh = info[k * 5 + 2];
                    for (int y = 0; y < lh; y++)
                    {
                        int y0 = Min(y * 2, sh - 1), y1 = Min(y * 2 + 1, sh - 1);
                        for (int x = 0; x < lw; x++)
                        {
                            int x0 = Min(x * 2, sw - 1), x1 = Min(x * 2 + 1, sw - 1);
                            var a = px[so + y0 * sw + x0]; var b = px[so + y0 * sw + x1]; var c = px[so + y1 * sw + x0]; var d = px[so + y1 * sw + x1];
                            px[d0 + y * lw + x] = new Color32((byte)((a.r + b.r + c.r + d.r + 2) >> 2), (byte)((a.g + b.g + c.g + d.g + 2) >> 2),
                                                              (byte)((a.b + b.b + c.b + d.b + 2) >> 2), (byte)((a.a + b.a + c.a + d.a + 2) >> 2));
                        }
                    }
                }
            }
        }

        // ---------------------------------------------------------------- blocos (uma linha de blocos por índice)
        [BurstCompile]
        struct Comprimir : IJobParallelFor
        {
            [ReadOnly] public NativeArray<Color32> px;
            [ReadOnly] public NativeArray<int> info;
            [ReadOnly] public NativeArray<byte> tab;
            public int n; public bool dxt5;
            [NativeDisableParallelForRestriction] public NativeArray<byte> saida;

            public void Execute(int linha)
            {
                int k = 0;
                while (k + 1 < n && linha >= info[(k + 1) * 5 + 3]) k++;
                int off = info[k * 5], lw = info[k * 5 + 1], lh = info[k * 5 + 2], by = linha - info[k * 5 + 3], bo = info[k * 5 + 4];
                int bpr = (lw + 3) / 4, bb = dxt5 ? 16 : 8;
                var blk = new NativeArray<int>(64, Allocator.Temp, NativeArrayOptions.UninitializedMemory);
                var cor = new NativeArray<int>(16, Allocator.Temp, NativeArrayOptions.ClearMemory);
                for (int bx = 0; bx < bpr; bx++)
                {
                    for (int j = 0; j < 16; j++)
                    {
                        int x = Min(bx * 4 + (j & 3), lw - 1), y = Min(by * 4 + (j >> 2), lh - 1);
                        var c = px[off + y * lw + x];
                        blk[j * 4] = c.r; blk[j * 4 + 1] = c.g; blk[j * 4 + 2] = c.b; blk[j * 4 + 3] = dxt5 ? c.a : 255;   // DXT1: RGB24 (sem alfa)
                    }
                    int dst = bo + (by * bpr + bx) * bb;
                    if (dxt5) { Alfa(blk, saida, dst); dst += 8; }
                    BlocoCor(blk, cor, tab, saida, dst);
                }
                blk.Dispose(); cor.Dispose();
            }
        }

        static int Min(int a, int b) => a < b ? a : b;
        static int Abs(int a) => a < 0 ? -a : a;
        static int E5(int i) => (i << 3) | (i >> 2);
        static int E6(int i) => (i << 2) | (i >> 4);
        static int L13(int a, int b) => (2 * a + b) / 3;
        static int Mul8(int a, int b) { int t = a * b + 128; return (t + (t >> 8)) >> 8; }
        static int As16(int r, int g, int b) => (Mul8(r, 31) << 11) + (Mul8(g, 63) << 5) + Mul8(b, 31);

        /// <summary>stb__CompressAlphaBlock: min/max e índices ótimos (fgiesen 2009).</summary>
        static void Alfa(NativeArray<int> blk, NativeArray<byte> o, int d)
        {
            int mn = blk[3], mx = blk[3];
            for (int i = 1; i < 16; i++) { int a = blk[i * 4 + 3]; if (a < mn) mn = a; else if (a > mx) mx = a; }
            o[d] = (byte)mx; o[d + 1] = (byte)mn; d += 2;
            int dist = mx - mn, dist4 = dist * 4, dist2 = dist * 2;
            int bias = (dist < 8) ? (dist - 1) : (dist / 2 + 2);
            bias -= mn * 7;
            int bits = 0, mask = 0;
            for (int i = 0; i < 16; i++)
            {
                int a = blk[i * 4 + 3] * 7 + bias, ind, t;
                t = (a >= dist4) ? -1 : 0; ind = t & 4; a -= dist4 & t;
                t = (a >= dist2) ? -1 : 0; ind += t & 2; a -= dist2 & t;
                ind += (a >= dist) ? 1 : 0;
                ind = -ind & 7;
                ind ^= (2 > ind) ? 1 : 0;
                mask |= ind << bits;
                if ((bits += 3) >= 8) { o[d++] = (byte)mask; mask >>= 8; bits -= 8; }
            }
        }

        static void Avaliar(NativeArray<int> cor, int c0, int c1)
        {
            cor[0] = E5((c0 >> 11) & 31); cor[1] = E6((c0 >> 5) & 63); cor[2] = E5(c0 & 31);
            cor[4] = E5((c1 >> 11) & 31); cor[5] = E6((c1 >> 5) & 63); cor[6] = E5(c1 & 31);
            for (int c = 0; c < 3; c++) { cor[8 + c] = L13(cor[c], cor[4 + c]); cor[12 + c] = L13(cor[4 + c], cor[c]); }
        }

        /// <summary>stb__MatchColorsBlock: projeta no eixo c0-c1 e escolhe o índice mais perto.</summary>
        static uint Casar(NativeArray<int> blk, NativeArray<int> cor)
        {
            int dr = cor[0] - cor[4], dg = cor[1] - cor[5], db = cor[2] - cor[6];
            int s0 = cor[0] * dr + cor[1] * dg + cor[2] * db, s1 = cor[4] * dr + cor[5] * dg + cor[6] * db;
            int s2 = cor[8] * dr + cor[9] * dg + cor[10] * db, s3 = cor[12] * dr + cor[13] * dg + cor[14] * db;
            int c0Point = s1 + s3, halfPoint = s3 + s2, c3Point = s2 + s0;
            uint mask = 0;
            for (int i = 15; i >= 0; i--)
            {
                int dot = (blk[i * 4] * dr + blk[i * 4 + 1] * dg + blk[i * 4 + 2] * db) * 2;
                mask <<= 2;
                if (dot < halfPoint) mask |= (dot < c0Point) ? 1u : 3u;
                else mask |= (dot < c3Point) ? 2u : 0u;
            }
            return mask;
        }

        /// <summary>stb__OptimizeColorsBlock: extremos do bloco ao longo do eixo principal (iteração de potência na covariância).</summary>
        static void Otimizar(NativeArray<int> blk, out int max16, out int min16)
        {
            int mu0, mu1, mu2, mn0, mn1, mn2, mx0, mx1, mx2;
            Canal(blk, 0, out mu0, out mn0, out mx0); Canal(blk, 1, out mu1, out mn1, out mx1); Canal(blk, 2, out mu2, out mn2, out mx2);
            int c0 = 0, c1 = 0, c2 = 0, c3 = 0, c4 = 0, c5 = 0;
            for (int i = 0; i < 16; i++)
            {
                int r = blk[i * 4] - mu0, g = blk[i * 4 + 1] - mu1, b = blk[i * 4 + 2] - mu2;
                c0 += r * r; c1 += r * g; c2 += r * b; c3 += g * g; c4 += g * b; c5 += b * b;
            }
            float f0 = c0 / 255f, f1 = c1 / 255f, f2 = c2 / 255f, f3 = c3 / 255f, f4 = c4 / 255f, f5 = c5 / 255f;
            float vr = mx0 - mn0, vg = mx1 - mn1, vb = mx2 - mn2;
            for (int it = 0; it < 4; it++)
            {
                float r = vr * f0 + vg * f1 + vb * f2, g = vr * f1 + vg * f3 + vb * f4, b = vr * f2 + vg * f4 + vb * f5;
                vr = r; vg = g; vb = b;
            }
            double magn = System.Math.Abs(vr);
            if (System.Math.Abs(vg) > magn) magn = System.Math.Abs(vg);
            if (System.Math.Abs(vb) > magn) magn = System.Math.Abs(vb);
            int ir, ig, ib;
            if (magn < 4.0f) { ir = 299; ig = 587; ib = 114; }   // eixo pequeno demais: luminância
            else { magn = 512.0 / magn; ir = (int)(vr * magn); ig = (int)(vg * magn); ib = (int)(vb * magn); }
            int pmin = 0, pmax = 0;
            int mind = blk[0] * ir + blk[1] * ig + blk[2] * ib, maxd = mind;
            for (int i = 1; i < 16; i++)
            {
                int dot = blk[i * 4] * ir + blk[i * 4 + 1] * ig + blk[i * 4 + 2] * ib;
                if (dot < mind) { mind = dot; pmin = i; }
                if (dot > maxd) { maxd = dot; pmax = i; }
            }
            max16 = As16(blk[pmax * 4], blk[pmax * 4 + 1], blk[pmax * 4 + 2]);
            min16 = As16(blk[pmin * 4], blk[pmin * 4 + 1], blk[pmin * 4 + 2]);
        }

        static void Canal(NativeArray<int> blk, int ch, out int mu, out int mn, out int mx)
        {
            int s = blk[ch]; mn = mx = s;
            for (int i = 1; i < 16; i++) { int v = blk[i * 4 + ch]; s += v; if (v < mn) mn = v; else if (v > mx) mx = v; }
            mu = (s + 8) >> 4;
        }

        static float Meio5(int q) => q >= 31 ? 1f : (E5(q) + E5(q + 1)) * 0.5f / 255f;
        static float Meio6(int q) => q >= 63 ? 1f : (E6(q) + E6(q + 1)) * 0.5f / 255f;
        static int Q5(float x) { x = x < 0 ? 0 : x > 1 ? 1 : x; int q = (int)(x * 31); if (x > Meio5(q)) q++; return q; }
        static int Q6(float x) { x = x < 0 ? 0 : x > 1 ? 1 : x; int q = (int)(x * 63); if (x > Meio6(q)) q++; return q; }

        /// <summary>stb__RefineBlock: melhores extremos para os índices escolhidos (mínimos quadrados, regra de Cramer).</summary>
        static bool Refinar(NativeArray<int> blk, NativeArray<byte> tab, ref int max16, ref int min16, uint mask)
        {
            int oldMin = min16, oldMax = max16, nmax, nmin;
            if ((mask ^ (mask << 2)) < 4)
            {
                // todos com o mesmo índice: sistema singular → melhor par para a cor média
                int r = 8, g = 8, b = 8;
                for (int i = 0; i < 16; i++) { r += blk[i * 4]; g += blk[i * 4 + 1]; b += blk[i * 4 + 2]; }
                r >>= 4; g >>= 4; b >>= 4;
                nmax = (tab[r * 2] << 11) | (tab[512 + g * 2] << 5) | tab[b * 2];
                nmin = (tab[r * 2 + 1] << 11) | (tab[512 + g * 2 + 1] << 5) | tab[b * 2 + 1];
            }
            else
            {
                int a1r = 0, a1g = 0, a1b = 0, a2r = 0, a2g = 0, a2b = 0, akku = 0;
                uint cm = mask;
                for (int i = 0; i < 16; i++, cm >>= 2)
                {
                    int step = (int)(cm & 3);
                    int w1 = step == 0 ? 3 : step == 1 ? 0 : step == 2 ? 2 : 1;
                    akku += step == 0 ? 0x090000 : step == 1 ? 0x000900 : step == 2 ? 0x040102 : 0x010402;
                    int r = blk[i * 4], g = blk[i * 4 + 1], b = blk[i * 4 + 2];
                    a1r += w1 * r; a1g += w1 * g; a1b += w1 * b;
                    a2r += r; a2g += g; a2b += b;
                }
                a2r = 3 * a2r - a1r; a2g = 3 * a2g - a1g; a2b = 3 * a2b - a1b;
                int xx = akku >> 16, yy = (akku >> 8) & 0xff, xy = akku & 0xff;
                float f = 3.0f / 255.0f / (xx * yy - xy * xy);
                nmax = (Q5((a1r * yy - a2r * xy) * f) << 11) | (Q6((a1g * yy - a2g * xy) * f) << 5) | Q5((a1b * yy - a2b * xy) * f);
                nmin = (Q5((a2r * xx - a1r * xy) * f) << 11) | (Q6((a2g * xx - a1g * xy) * f) << 5) | Q5((a2b * xx - a1b * xy) * f);
            }
            min16 = nmin; max16 = nmax;
            return oldMin != nmin || oldMax != nmax;
        }

        /// <summary>stb__CompressColorBlock (modo de alta qualidade: até 2 refinamentos).</summary>
        static void BlocoCor(NativeArray<int> blk, NativeArray<int> cor, NativeArray<byte> tab, NativeArray<byte> o, int d)
        {
            int max16, min16; uint mask;
            int i = 1;
            for (; i < 16; i++)
                if (blk[i * 4] != blk[0] || blk[i * 4 + 1] != blk[1] || blk[i * 4 + 2] != blk[2] || blk[i * 4 + 3] != blk[3]) break;
            if (i == 16)
            {
                int r = blk[0], g = blk[1], b = blk[2];
                mask = 0xaaaaaaaa;
                max16 = (tab[r * 2] << 11) | (tab[512 + g * 2] << 5) | tab[b * 2];
                min16 = (tab[r * 2 + 1] << 11) | (tab[512 + g * 2 + 1] << 5) | tab[b * 2 + 1];
            }
            else
            {
                Otimizar(blk, out max16, out min16);
                if (max16 != min16) { Avaliar(cor, max16, min16); mask = Casar(blk, cor); }
                else mask = 0;
                for (int it = 0; it < 2; it++)
                {
                    uint ultimo = mask;
                    if (Refinar(blk, tab, ref max16, ref min16, mask))
                    {
                        if (max16 != min16) { Avaliar(cor, max16, min16); mask = Casar(blk, cor); }
                        else { mask = 0; break; }
                    }
                    if (mask == ultimo) break;
                }
            }
            if (max16 < min16) { int t = min16; min16 = max16; max16 = t; mask ^= 0x55555555; }
            o[d] = (byte)max16; o[d + 1] = (byte)(max16 >> 8); o[d + 2] = (byte)min16; o[d + 3] = (byte)(min16 >> 8);
            o[d + 4] = (byte)mask; o[d + 5] = (byte)(mask >> 8); o[d + 6] = (byte)(mask >> 16); o[d + 7] = (byte)(mask >> 24);
        }
    }
}
