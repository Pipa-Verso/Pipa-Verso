# -*- coding: utf-8 -*-
"""
23/11/2026 (T26, PREP_b18): rabiola/cauda sólida em TODA a malha (não só no centro do laço / no osso).

CAUSA (pela medida do cq11):
  - ParedeCauda.Solida trata cada ponto como UMA esfera de raio = meia-espessura + folga. O laço (27 cm de ponta a ponta, franzido)
    e a fita do modelo (vértices a 0,13–0,18 m do osso, log cq11 w1_Mdesc/w1_M-45/w2_M-45) passam muito além dessa esfera.
  - A largura só era conferida por 4 raios do centro (±largura, ±comprimento do laço) e o resultado era IGNORADO quando a superfície
    tinha a mesma normal da que o laço encosta (Dot >= 0.8): quina de degrau/peitoril (FrentePedra_G78 n=(0,1,0), Vila_Patamares_pedra
    n=(0,1,0)) e esquinas/diagonais do laço nunca eram testadas. A fita do modelo não tinha teste nenhum na largura além do "deitar".
  - O tremor e o giro de deitar são aplicados DEPOIS do teste: a rotação final do laço nunca era conferida.
CORREÇÃO:
  - Amostras da malha (o vértice mais extremo em 26 direções) do laço e, na cauda do modelo, de cada osso (no espaço do osso, medidas
    na malha em repouso, junto com MedirLarguras: 1 vez por malha, cache).
  - Depois da rotação FINAL (com tremor/deitar), cada amostra é ligada ao centro por Linecast; se cruza o cenário, o ponto sai pela
    normal o que a amostra passou + 1 mm (3 voltas); só aceita se o trecho do ponto de cima até ele não cruza nada. Só roda quando a
    corrente tem cenário perto (Solida devolveu true): pipa no céu não paga nada.
  - O teste (tools/ue/rs/t26_teste.cs) passa a ignorar malha "Medio_*" quando a célula "Perto_*" do mesmo índice está ligada
    (proxy de longe, ex.: Medio_0_0/medio_0_0/LOD2_medio do caso 81 mm).

Uso (Unity FECHADO ou fora do Play, com a trava tools/.trava_unity):
    python aplicar.py --conferir   # só confere que todos os trechos batem 1 vez (não grava)
    python aplicar.py              # grava (faz cópias datadas em b18/antes/ antes)
    python aplicar.py --desfazer   # volta b18/antes/*_2026-11-23_antes_b18.cs
"""
import os, sys, io, shutil

RAIZ = r"D:\Pipa Verse\Pipa-Verse"
S = os.path.join(RAIZ, r"PipaVerse-Unity63\Assets\PipaVerse\Scripts")
AQUI = os.path.dirname(os.path.abspath(__file__))
ANTES = os.path.join(AQUI, "antes")
ARQ = {
    "Pipa": os.path.join(S, "Pipa.cs"),
    "Cauda": os.path.join(S, "CaudaFisica.cs"),
    "Teste": os.path.join(RAIZ, r"tools\ue\rs\t26_teste.cs"),
}
E = []

# ------------------------------------------------------------------------------------------------ Pipa.cs (rabiola de laços)
E.append(("Pipa",
"""            ParedeCauda.Solida(points, prev, okR, cnR, presoIdx > 0 ? fim + 1 : n, Mathf.Max(FOLGA_PAREDE, espLaco + 0.01f), 0.3f);   // 23/11: raio = meia-espessura do laço + 1 cm""",
"""            bool pertoR = ParedeCauda.Solida(points, prev, okR, cnR, presoIdx > 0 ? fim + 1 : n, Mathf.Max(FOLGA_PAREDE, espLaco + 0.01f), 0.3f);   // 23/11: raio = meia-espessura do laço + 1 cm"""))
E.append(("Pipa",
"""                var axisZ = Tri.Cruz(axisX, axisY);
                bows[i - 1].position = points[i];
                // o plástico tremula no vento
                float trem = (Mathf.Sin(tempo * 11f + i * 1.7f) * 28f + Mathf.Sin(tempo * 4.3f + i) * 12f) * tremK;
                bows[i - 1].rotation = Quaternion.AngleAxis(trem, axisY) * Quaternion.LookRotation(axisZ, axisY);""",
"""                var axisZ = Tri.Cruz(axisX, axisY);
                // o plástico tremula no vento
                float trem = (Mathf.Sin(tempo * 11f + i * 1.7f) * 28f + Mathf.Sin(tempo * 4.3f + i) * 12f) * tremK;
                var rotL = Quaternion.AngleAxis(trem, axisY) * Quaternion.LookRotation(axisZ, axisY);
                // 23/11/2026 (T26 b18): o laço inteiro (vértices extremos da malha, na rotação final) fica fora do cenário
                if (pertoR && (presoIdx <= 0 || i <= fim))
                {
                    var c0 = points[i]; var c1 = ParedeCauda.AmostrasFora(c0, rotL, bows[i - 1].lossyScale, AmostrasLaco(bows[i - 1]), points[i - 1]);
                    if (c1 != c0) { prev[i] += c1 - c0; points[i] = c1; okR[i] = c1; obj.SetPosition(i, c1); }
                }
                bows[i - 1].position = points[i];
                bows[i - 1].rotation = rotL;"""))
E.append(("Pipa",
"""        void MedirLaco()
        {""",
"""        static Vector3[] amostrasLaco;
        /// <summary>23/11/2026 (T26 b18): vértices extremos da malha do laço (espaço local, 26 direções), 1 vez para todas as rabiolas.</summary>
        static Vector3[] AmostrasLaco(Transform bow)
        {
            if (amostrasLaco != null) return amostrasLaco;
            var mf = bow != null ? bow.GetComponent<MeshFilter>() : null;
            amostrasLaco = ParedeCauda.Extremos(mf != null ? mf.sharedMesh : null);
            return amostrasLaco;
        }

        void MedirLaco()
        {"""))

# ------------------------------------------------------------------------------------------------ CaudaFisica.cs (cauda do modelo)
E.append(("Cauda",
"""        class Larguras { public float[] meia, esp; public Vector3[] eixo; public float[][] espK; }""",
"""        class Larguras { public float[] meia, esp; public Vector3[] eixo; public float[][] espK; public Vector3[][][] amostra; }"""))
E.append(("Cauda",
"""                lg = new Larguras { meia = new float[nc], esp = new float[nc], eixo = new Vector3[nc], espK = new float[nc][] };""",
"""                lg = new Larguras { meia = new float[nc], esp = new float[nc], eixo = new Vector3[nc], espK = new float[nc][], amostra = new Vector3[nc][][] };
                // 23/11/2026 (T26 b18): por osso, o vértice mais extremo em cada uma das 26 direções (no espaço do osso)
                var exD = new float[nc][][]; var exV = new Vector3[nc][][];
                for (int c = 0; c < nc; c++)
                {
                    int no = cadeias[c].conjuntos[0].Length; exD[c] = new float[no][]; exV[c] = new Vector3[no][];
                    for (int k = 0; k < no; k++) { exD[c][k] = new float[26]; exV[c][k] = new Vector3[26]; for (int d = 0; d < 26; d++) exD[c][k][d] = float.MinValue; }
                }"""))
E.append(("Cauda",
"""                        offs.Add(w - cp); segs.Add(sg.sqrMagnitude > 1e-10f ? sg.normalized : Vector3.down); quem.Add(melhor); qual.Add(mk);""",
"""                        offs.Add(w - cp); segs.Add(sg.sqrMagnitude > 1e-10f ? sg.normalized : Vector3.down); quem.Add(melhor); qual.Add(mk);
                        {   // 23/11/2026 (T26 b18)
                            var ob = cadeias[melhor].conjuntos[0][mk]; var lv = Quaternion.Inverse(ob.rotation) * (w - ob.position);
                            var D = ParedeCauda.Dirs26;
                            for (int d = 0; d < 26; d++) { float s = Vector3.Dot(lv, D[d]); if (s > exD[melhor][mk][d]) { exD[melhor][mk][d] = s; exV[melhor][mk][d] = lv; } }
                        }"""))
E.append(("Cauda",
"""                    lg.espK[c][qual[j]] = Mathf.Max(lg.espK[c][qual[j]], e1);
                }""",
"""                    lg.espK[c][qual[j]] = Mathf.Max(lg.espK[c][qual[j]], e1);
                }
                for (int c = 0; c < nc; c++)
                {
                    int no = exV[c].Length; lg.amostra[c] = new Vector3[no][];
                    for (int k = 0; k < no; k++)
                    {
                        var l = new System.Collections.Generic.List<Vector3>();
                        for (int d = 0; d < 26; d++) if (exD[c][k][d] > float.MinValue && exV[c][k][d].sqrMagnitude > 1e-6f && !l.Contains(exV[c][k][d])) l.Add(exV[c][k][d]);
                        lg.amostra[c][k] = l.ToArray();
                    }
                }"""))
E.append(("Cauda",
"""                ch.meia = lg.meia[c]; ch.esp = lg.esp[c]; ch.largK = lg.eixo[c];""",
"""                ch.meia = lg.meia[c]; ch.esp = lg.esp[c]; ch.largK = lg.eixo[c]; ch.amostra = lg.amostra[c];"""))
E.append(("Cauda",
"""            public float meia;
        }""",
"""            public float meia;
            /// <summary>23/11/2026 (T26 b18): por osso, vértices extremos da fita (espaço do osso): o que a esfera do osso não cobre.</summary>
            public Vector3[][] amostra;
        }"""))
E.append(("Cauda",
"""                ch.rw[k] = R;
            }""",
"""                ch.rw[k] = R;
                // 23/11/2026 (T26 b18): a fita inteira em volta deste osso (vértices extremos, na rotação final) fica fora do cenário
                if (ch.perto && k > 0 && ch.amostra != null && k < ch.amostra.Length && ch.amostra[k] != null && ch.amostra[k].Length > 0)
                {
                    var c0 = ch.p[k]; var c1 = ParedeCauda.AmostrasFora(c0, R, Vector3.one, ch.amostra[k], ch.p[k - 1]);
                    if (c1 != c0) { ch.prev[k] += c1 - c0; ch.p[k] = c1; ch.ok[k] = c1; }
                }
            }"""))

# ------------------------------------------------------------------------------------------------ ParedeCauda (em PipaParede.cs? não: no Pipa.cs não) -> helpers novos
ARQ["Parede"] = os.path.join(S, "PipaParede.cs")
E.append(("Parede",
"""        static readonly Vector3[] DIRS = { Vector3.down, Vector3.up, Vector3.left, Vector3.right, Vector3.forward, Vector3.back };""",
"""        static readonly Vector3[] DIRS = { Vector3.down, Vector3.up, Vector3.left, Vector3.right, Vector3.forward, Vector3.back };

        static Vector3[] dirs26;
        /// <summary>23/11/2026 (T26 b18): as 26 direções do cubo (6 faces, 12 arestas, 8 cantos), normalizadas.</summary>
        public static Vector3[] Dirs26
        {
            get
            {
                if (dirs26 != null) return dirs26;
                var l = new System.Collections.Generic.List<Vector3>();
                for (int x = -1; x <= 1; x++) for (int y = -1; y <= 1; y++) for (int z = -1; z <= 1; z++) if (x != 0 || y != 0 || z != 0) l.Add(new Vector3(x, y, z).normalized);
                return dirs26 = l.ToArray();
            }
        }

        /// <summary>23/11/2026 (T26 b18): vértices extremos de <paramref name="m"/> nas 26 direções (sem malha legível: 8 cantos da caixa).</summary>
        public static Vector3[] Extremos(Mesh m)
        {
            if (m == null) return new Vector3[0];
            var b = m.bounds; var l = new System.Collections.Generic.List<Vector3>();
            if (!m.isReadable)
            {
                for (int q = 0; q < 8; q++) l.Add(new Vector3((q & 1) == 0 ? b.min.x : b.max.x, (q & 2) == 0 ? b.min.y : b.max.y, (q & 4) == 0 ? b.min.z : b.max.z));
                return l.ToArray();
            }
            var v = m.vertices; var D = Dirs26;
            for (int d = 0; d < D.Length; d++)
            {
                float mx = float.MinValue; int bi = -1;
                for (int i = 0; i < v.Length; i++) { float s = Vector3.Dot(v[i] - b.center, D[d]); if (s > mx) { mx = s; bi = i; } }
                if (bi >= 0 && !l.Contains(v[bi])) l.Add(v[bi]);
            }
            return l.ToArray();
        }

        /// <summary>
        /// 23/11/2026 (T26 b18): centro <paramref name="c"/> de uma peça sólida (laço/fita) com rotação <paramref name="R"/> e escala
        /// <paramref name="esc"/>: cada amostra (vértice extremo, espaço local) ligada ao centro por Linecast; a que cruza o cenário empurra
        /// o centro pela normal o que passou + 1 mm (3 voltas). Só aceita se o trecho de <paramref name="cima"/> até o centro novo não
        /// cruza nada e o centro novo está livre. Devolve o centro (igual a <paramref name="c"/> se nada entrou ou não deu para sair).
        /// </summary>
        public static Vector3 AmostrasFora(Vector3 c, Quaternion R, Vector3 esc, Vector3[] am, Vector3 cima)
        {
            if (am == null || am.Length == 0) return c;
            int mask = Tri.MascaraCenario; const QueryTriggerInteraction QT = QueryTriggerInteraction.Ignore;
            var p = c; bool mexeu = false;
            for (int it = 0; it < 3; it++)
            {
                float pior = 0f; var nP = Vector3.zero;
                for (int s = 0; s < am.Length; s++)
                {
                    var w = p + R * Vector3.Scale(esc, am[s]);
                    if (!Physics.Linecast(p, w, out var h, mask, QT)) continue;
                    float prof = Vector3.Dot(h.point - w, h.normal);
                    if (prof > pior) { pior = prof; nP = h.normal; }
                }
                if (pior <= 0f) break;
                p += nP * (pior + 0.001f); mexeu = true;
            }
            if (!mexeu) return c;
            if (Physics.Linecast(cima, p, mask, QT) || Physics.CheckSphere(p, 0.003f, mask, QT)) return c;
            return p;
        }"""))

# ------------------------------------------------------------------------------------------------ teste: proxy Medio_* com Perto_* ligado
E.append(("Teste",
"""      if (!NoLod0(mr)) continue;   // 23/11: LOD1/LOD2 (de longe) estão ligados mas o LODGroup não os desenha de perto""",
"""      if (!NoLod0(mr)) continue;   // 23/11: LOD1/LOD2 (de longe) estão ligados mas o LODGroup não os desenha de perto
      if (MedioComPerto(mr)) { medioIgnorado++; continue; }   // 23/11 b18: proxy de longe com a célula de perto ligada"""))
E.append(("Teste",
"""  static readonly Dictionary<Renderer, bool> lod0 = new Dictionary<Renderer, bool>();""",
"""  static int medioIgnorado;
  /// <summary>23/11 b18: malha dentro de uma célula "Medio_X_Y" quando a "Perto_X_Y" do mesmo índice está ligada (de perto só a Perto aparece).</summary>
  static bool MedioComPerto(Renderer mr) {
    var t = mr.transform; while (t != null && !t.name.StartsWith("Medio_")) t = t.parent;
    if (t == null) return false;
    var perto = GameObject.Find("Perto_" + t.name.Substring(6));
    return perto != null && perto.activeInHierarchy;
  }
  static readonly Dictionary<Renderer, bool> lod0 = new Dictionary<Renderer, bool>();"""))


def ler(p):
    s = io.open(p, encoding="utf-8-sig" if p.endswith("t26_teste.cs") else "utf-8", newline="").read()
    nl = "\r\n" if "\r\n" in s else "\n"
    return s.replace("\r\n", "\n"), nl


def novos():
    out = {}
    for k, p in ARQ.items():
        out[k] = ler(p)
    ok = True
    for k, a, d in E:
        n = out[k][0].count(a)
        if n != 1:
            print("NAO BATE", k, n, repr(a[:100])); ok = False; continue
        out[k] = (out[k][0].replace(a, d), out[k][1])
    return out, ok


def main():
    if "--desfazer" in sys.argv:
        for k, p in ARQ.items():
            c = os.path.join(ANTES, os.path.basename(p)[:-3] + "_2026-11-23_antes_b18.cs")
            if os.path.exists(c): shutil.copy2(c, p); print("voltou", p)
        return
    out, ok = novos()
    if not ok: sys.exit(1)
    if "--conferir" in sys.argv:
        print("ok: %d trechos batem 1 vez em %d arquivos (nada gravado)" % (len(E), len(ARQ))); return
    os.makedirs(ANTES, exist_ok=True)
    for k, p in ARQ.items():
        c = os.path.join(ANTES, os.path.basename(p)[:-3] + "_2026-11-23_antes_b18.cs")
        if not os.path.exists(c): shutil.copy2(p, c)
    for k, p in ARQ.items():
        s, nl = out[k]
        if nl == "\r\n": s = s.replace("\n", "\r\n")
        io.open(p, "w", encoding="utf-8", newline="").write(s); print("gravado", p)


if __name__ == "__main__":
    main()
