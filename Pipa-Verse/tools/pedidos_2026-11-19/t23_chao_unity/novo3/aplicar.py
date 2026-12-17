# -*- coding: utf-8 -*-
"""
23/11/2026 (T23 novo3): chute de bico e pisão no morador deitado com o pé a 1–8 mm da MALHA, nenhum vértice dentro.

POR QUE o pé parava 16–18 mm antes (medido na r15):
  O passo pela malha (CorpoLuta.PassoNoChao) testa só a distância VERTICAL do pé a uma FAIXA de altura por coluna de 1 cm, e:
  (1) célula vazia herda a faixa das 4 vizinhas -> na borda (silhueta) do corpo o corpo fica 1 cm MAIS GORDO para os lados;
  (2) a faixa de cada coluna é o mín/máx da superfície em 1 cm: na lateral do tronco (parede quase vertical) a coluna inteira
      fica "cheia" assim que toca a parede -> o bico do chute é barrado até 1 cm antes da parede de verdade;
  (3) a "folga prevista" (13,0 mm chute / 5,8 mm pisão) é vertical e não é a distância que a prova mede (3D, pé × triângulos):
      por isso o jogo media 18,3/16,2 mm no chute e 9,0 mm no pisão. A amostragem dos quadros NÃO é a causa: o passo já usa os
      quadros inteiros qi−1…qi+2 (contato do chute em q10 e do pisão no platô q9–q12, os dois dentro).
CORREÇÃO MÍNIMA: a busca grossa (faixa por coluna, segura) fica como está; depois dela, um AJUSTE EXATO avança o pé de 1 em 1 mm
  (até 4 cm) medindo a MESMA coisa que a prova: distância 3D de cada vértice do sapato aos TRIÂNGULOS do corpo (só nas colunas
  vizinhas que podem estar a menos da margem) e "dentro" pelo raio vertical (nº ímpar de cruzamentos). Para no último passo com
  todos os vértices a >= MARGEM_EXATA (3 mm) e nenhum dentro; se já começar perto demais, recua de 1 em 1 mm (até 3 cm).
  Triângulos guardados por coluna junto com o mapa (mesmo cache: só mede de novo se o deitado mexer).
Só CorpoLuta.cs muda (Golpes.cs e PoseCalculadaGenies.cs ficam iguais). A prova t23_chao_diag.cs passa a escrever onde o passo parou.

Uso:
    python aplicar.py --conferir   # só confere que os trechos batem (não grava)
    python aplicar.py              # grava (trava do Unity pega; NUNCA com o Play rodando)
    python aplicar.py --desfazer   # volta as cópias de novo3/antes/*_2026-11-23.cs
Prova: bash ../rodada.sh r16 "<npc>"   (ver PROVA.txt)
"""
import os, sys, shutil

RAIZ = r"D:\Pipa Verse\Pipa-Verse"
S = os.path.join(RAIZ, r"PipaVerse-Unity63\Assets\PipaVerse\Scripts")
AQUI = os.path.dirname(os.path.abspath(__file__))
ANTES = os.path.join(AQUI, "antes")
ARQ = {
    "Corpo": os.path.join(S, r"Mundo\CorpoLuta.cs"),
    "Diag": os.path.join(RAIZ, r"tools\ue\rs\t23_chao_diag.cs"),
}
E = []  # (arquivo, antes, depois)

# 1) zera o guarda-triângulos junto com a grade
E.append(("Corpo",
"""            for (int i = 0; i < gCima.Length; i++) { gCima[i] = float.NegativeInfinity; gBaixo[i] = float.PositiveInfinity; }
""",
"""            for (int i = 0; i < gCima.Length; i++) { gCima[i] = float.NegativeInfinity; gBaixo[i] = float.PositiveInfinity; }
            nTv = 0; nTt = 0;   // 23/11/2026 (T23 novo3): triângulos do corpo para o ajuste exato
"""))

# 2) guarda os triângulos de cada malha (mundo)
E.append(("Corpo",
"""                var tr = mesh.triangles;
""",
"""                var tr = mesh.triangles;
                GuardarTris(w, tr);   // 23/11/2026 (T23 novo3)
"""))

# 3) monta as colunas de triângulos depois de todas as malhas
E.append(("Corpo",
"""            Object.Destroy(mesh);
            return true;
        }
""",
"""            Object.Destroy(mesh);
            MontarColunas();   // 23/11/2026 (T23 novo3)
            return true;
        }
"""))

# 4) ajuste exato depois da busca grossa
E.append(("Corpo",
"""            passo = frente * sOk;
            Penetra(p0 + passo, n, margem, out folga);
            return bateu;
""",
"""            // 23/11/2026 (T23 novo3, r15: chute parava 16–18 mm e pisão 9 mm antes): a faixa por coluna é segura mas grossa (célula vazia
            // herda a vizinha = corpo 1 cm mais gordo na silhueta; parede lateral enche a coluna inteira). Ajuste EXATO como a prova mede:
            // distância 3D vértice do sapato × triângulos do corpo e "dentro" pelo raio vertical; 1 mm por vez.
            PassoParou = bateu ? "malha" : "nao_alcanca";
            if (bateu)
            {
                int volta = 0;
                while (volta < 30 && PertoExato(p0 + frente * sOk, n, MARGEM_EXATA, true, out _)) { sOk -= 0.001f; volta++; }
                if (volta > 0) PassoParou = "recuou_" + volta + "mm";
                else
                {
                    float sFim = Mathf.Min(PASSO_MAX, sOk + AVANCO_EXATO); PassoParou = "limite_avanco";
                    for (float s = sOk + 0.001f; s <= sFim + 1e-5f; s += 0.001f)
                    {
                        if (!Livre(s)) { PassoParou = "distancia_min"; break; }
                        if (PertoExato(p0 + frente * s, n, MARGEM_EXATA, true, out _)) { PassoParou = "malha_exata"; break; }
                        sOk = s;
                    }
                }
            }
            passo = frente * sOk;
            Penetra(p0 + passo, n, margem, out folga);
            PertoExato(p0 + passo, n, 0.03f, false, out var fx);   // folga prevista = a mesma medida da prova (3D; < 0 = dentro)
            if (!float.IsInfinity(fx)) folga = fx;
            return bateu;
"""))

# 5) código novo do ajuste exato
E.append(("Corpo",
"""        /// <summary>A ponta do golpe encosta no corpo de quem apanha (cabeça ou tronco)? Devolve o ponto de contato e a região.</summary>
""",
"""        // ------------------------------------------------------------------ 23/11/2026 (T23 novo3): ajuste EXATO do pé × malha do deitado
        /// <summary>m mínimos de qualquer vértice do sapato à superfície do corpo deitado no ajuste exato (a prova mede o mesmo).</summary>
        public static float MARGEM_EXATA = 0.003f;
        /// <summary>m que o ajuste exato pode avançar além da busca grossa.</summary>
        public static float AVANCO_EXATO = 0.04f;
        /// <summary>Para a prova: por que o último passo no chão parou (malha_exata, distancia_min, limite_avanco, recuou_Nmm, nao_alcanca).</summary>
        public static string PassoParou = "-";
        static Vector3[] tv = new Vector3[0]; static int nTv;
        static int[] tt = new int[0]; static int nTt;
        static readonly int[] cCab = new int[NG * NG];
        static readonly float[] cMin = new float[NG * NG], cMax = new float[NG * NG];
        static int[] eProx = new int[0], eTri = new int[0]; static int nE;

        static void GuardarTris(Vector3[] w, int[] tr)
        {
            if (tv.Length < nTv + w.Length) System.Array.Resize(ref tv, Mathf.Max(nTv + w.Length, tv.Length * 2));
            if (tt.Length < nTt + tr.Length) System.Array.Resize(ref tt, Mathf.Max(nTt + tr.Length, tt.Length * 2));
            System.Array.Copy(w, 0, tv, nTv, w.Length);
            for (int i = 0; i < tr.Length; i++) tt[nTt + i] = tr[i] + nTv;
            nTv += w.Length; nTt += tr.Length;
        }

        /// <summary>Cada triângulo entra nas colunas de 1 cm que a caixa XZ dele toca; cada coluna guarda o y mín/máx dessas caixas.</summary>
        static void MontarColunas()
        {
            for (int i = 0; i < cCab.Length; i++) { cCab[i] = -1; cMin[i] = float.PositiveInfinity; cMax[i] = float.NegativeInfinity; }
            nE = 0;
            for (int t = 0; t < nTt; t += 3)
            {
                Vector3 a = tv[tt[t]], b = tv[tt[t + 1]], c = tv[tt[t + 2]];
                float x0 = Mathf.Min(a.x, Mathf.Min(b.x, c.x)), x1 = Mathf.Max(a.x, Mathf.Max(b.x, c.x));
                float z0 = Mathf.Min(a.z, Mathf.Min(b.z, c.z)), z1 = Mathf.Max(a.z, Mathf.Max(b.z, c.z));
                float y0 = Mathf.Min(a.y, Mathf.Min(b.y, c.y)), y1 = Mathf.Max(a.y, Mathf.Max(b.y, c.y));
                int ix0 = Mathf.Max(0, Mathf.FloorToInt((x0 - gOrigem.x) / CELULA)), ix1 = Mathf.Min(NG - 1, Mathf.FloorToInt((x1 - gOrigem.x) / CELULA));
                int iz0 = Mathf.Max(0, Mathf.FloorToInt((z0 - gOrigem.z) / CELULA)), iz1 = Mathf.Min(NG - 1, Mathf.FloorToInt((z1 - gOrigem.z) / CELULA));
                if (ix1 < ix0 || iz1 < iz0 || (ix1 - ix0 + 1) * (iz1 - iz0 + 1) > 400) continue;
                for (int ix = ix0; ix <= ix1; ix++) for (int iz = iz0; iz <= iz1; iz++)
                {
                    int k = ix * NG + iz;
                    if (nE >= eTri.Length) { System.Array.Resize(ref eTri, Mathf.Max(1024, eTri.Length * 2)); System.Array.Resize(ref eProx, eTri.Length); }
                    eTri[nE] = t; eProx[nE] = cCab[k]; cCab[k] = nE++;
                    if (y0 < cMin[k]) cMin[k] = y0;
                    if (y1 > cMax[k]) cMax[k] = y1;
                }
            }
        }

        /// <summary>Algum vértice do sapato (raiz em 'raiz') fica DENTRO do corpo ou a menos de 'limite' da superfície (triângulos)?
        /// 'menor' = menor distância medida (< 0 = dentro). Só olha vértices cuja vizinhança 3×3 de colunas tem triângulo a menos de
        /// 'limite' na vertical (o resto está a ≥ 'limite' com certeza, para limite ≤ 1 cm). 'parar' = sai no primeiro que falhar.</summary>
        static bool PertoExato(Vector3 raiz, int n, float limite, bool parar, out float menor)
        {
            menor = float.PositiveInfinity; bool falhou = false;
            for (int i = 0; i < n; i++)
            {
                var w = raiz + pe[i];
                int ix = Mathf.FloorToInt((w.x - gOrigem.x) / CELULA), iz = Mathf.FloorToInt((w.z - gOrigem.z) / CELULA);
                if (ix < 1 || ix >= NG - 1 || iz < 1 || iz >= NG - 1) continue;
                bool perto = false;
                for (int dx = -1; dx <= 1 && !perto; dx++) for (int dz = -1; dz <= 1; dz++)
                {
                    int k = (ix + dx) * NG + iz + dz;
                    if (cCab[k] >= 0 && w.y >= cMin[k] - limite && w.y <= cMax[k] + limite) { perto = true; break; }
                }
                if (!perto) continue;
                // dentro: raio para cima cruza a superfície um nº ímpar de vezes (só triângulos da própria coluna)
                int cruz = 0;
                for (int e = cCab[ix * NG + iz]; e >= 0; e = eProx[e]) if (RaioCima(w, eTri[e])) cruz++;
                if ((cruz & 1) == 1) { menor = -0.001f; return true; }
                for (int dx = -1; dx <= 1; dx++) for (int dz = -1; dz <= 1; dz++)
                    for (int e = cCab[(ix + dx) * NG + iz + dz]; e >= 0; e = eProx[e])
                    {
                        int t = eTri[e];
                        float d = DistTri(w, tv[tt[t]], tv[tt[t + 1]], tv[tt[t + 2]]);
                        if (d < menor) menor = d;
                    }
                if (menor < limite) { falhou = true; if (parar) return true; }
            }
            return falhou;
        }

        /// <summary>O raio de 'p' para +Y cruza o triângulo t (p dentro dele no plano XZ e o triângulo acima de p)?</summary>
        static bool RaioCima(Vector3 p, int t)
        {
            Vector3 a = tv[tt[t]], b = tv[tt[t + 1]], c = tv[tt[t + 2]];
            float d = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z);
            if (Mathf.Abs(d) < 1e-12f) return false;
            float u = ((b.z - c.z) * (p.x - c.x) + (c.x - b.x) * (p.z - c.z)) / d;
            float v = ((c.z - a.z) * (p.x - c.x) + (a.x - c.x) * (p.z - c.z)) / d;
            if (u < 0f || v < 0f || u + v > 1f) return false;
            return u * a.y + v * b.y + (1f - u - v) * c.y > p.y;
        }

        /// <summary>Distância do ponto ao triângulo (ponto mais perto, Ericson 5.1.5).</summary>
        static float DistTri(Vector3 p, Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 ab = b - a, ac = c - a, ap = p - a;
            float d1 = Vector3.Dot(ab, ap), d2 = Vector3.Dot(ac, ap);
            if (d1 <= 0f && d2 <= 0f) return ap.magnitude;
            Vector3 bp = p - b; float d3 = Vector3.Dot(ab, bp), d4 = Vector3.Dot(ac, bp);
            if (d3 >= 0f && d4 <= d3) return bp.magnitude;
            float vc = d1 * d4 - d3 * d2;
            if (vc <= 0f && d1 >= 0f && d3 <= 0f) return (p - (a + ab * (d1 / (d1 - d3)))).magnitude;
            Vector3 cp = p - c; float d5 = Vector3.Dot(ab, cp), d6 = Vector3.Dot(ac, cp);
            if (d6 >= 0f && d5 <= d6) return cp.magnitude;
            float vb = d5 * d2 - d1 * d6;
            if (vb <= 0f && d2 >= 0f && d6 <= 0f) return (p - (a + ac * (d2 / (d2 - d6)))).magnitude;
            float va = d3 * d6 - d5 * d4;
            if (va <= 0f && (d4 - d3) >= 0f && (d5 - d6) >= 0f) return (p - (b + (c - b) * ((d4 - d3) / ((d4 - d3) + (d5 - d6))))).magnitude;
            float den = 1f / (va + vb + vc);
            return (p - (a + ab * (vb * den) + ac * (vc * den))).magnitude;
        }

        /// <summary>A ponta do golpe encosta no corpo de quem apanha (cabeça ou tronco)? Devolve o ponto de contato e a região.</summary>
"""))

# 6) prova: escreve onde o passo parou e a margem exata (por reflexão: compila com ou sem o novo3)
E.append(("Diag",
"""  const string ARG = "@ARG@";
""",
"""  const string ARG = "@ARG@";
  // 23/11/2026 (T23 novo3): onde o passo no chão parou e a margem exata (reflexão: a prova compila com ou sem o novo3)
  static string Campo(string n) { var f = typeof(PipaVerse.CorpoLuta).GetField(n, BindingFlags.Public | BindingFlags.Static); var v = f != null ? f.GetValue(null) : null; return v is float x ? (x * 1000f).ToString("0.0") + " mm" : v != null ? v.ToString() : "-"; }
  static string Parou() => Campo("PassoParou");
  static string Exata() => Campo("MARGEM_EXATA");
"""))
E.append(("Diag",
"""margem {mg * 1000f:0.0} mm | deitado:""",
"""margem {mg * 1000f:0.0} mm, exata {Exata()}, passo parou: {Parou()} | deitado:"""))


def ler(c):
    b = open(c, "rb").read()
    bom = b.startswith(bytes([0xEF, 0xBB, 0xBF]))
    t = b.decode("utf-8-sig")
    crlf = "\r\n" in t
    return t.replace("\r\n", "\n"), bom, crlf


def main():
    if "--desfazer" in sys.argv:
        for k, c in ARQ.items():
            src = os.path.join(ANTES, os.path.basename(c)[:-3] + "_2026-11-23.cs")
            shutil.copy2(src, c); print("voltou", c)
        return 0
    textos = {k: ler(c) for k, c in ARQ.items()}
    novo = {k: v[0] for k, v in textos.items()}
    erros = 0
    for i, (k, a, d) in enumerate(E):
        n = novo[k].count(a)
        if n != 1:
            print(f"FALHA edição {i} ({k}): trecho aparece {n} vezes:\n{a[:160]}"); erros += 1; continue
        novo[k] = novo[k].replace(a, d)
    if erros:
        print(f"{erros} trecho(s) não bateram: NADA gravado."); return 1
    print(f"ok: {len(E)} edições batem em {len(ARQ)} arquivos")
    if "--conferir" in sys.argv: return 0
    for k, c in ARQ.items():
        t, bom, crlf = textos[k]
        s = novo[k].replace("\n", "\r\n") if crlf else novo[k]
        open(c, "wb").write((b"\xef\xbb\xbf" if bom else b"") + s.encode("utf-8"))
        print("gravado", c)
    return 0


if __name__ == "__main__":
    sys.exit(main())
