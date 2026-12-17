# -*- coding: utf-8 -*-
# T26 b19 (24/11/2026) — rabiola/fita da pipa: não entra na parede nem flutua. Parte do arquivo ATUAL do jogo (não do b18 aplicado).
#
# O QUE FAZ (18 trechos em 4 arquivos):
#  LAÇO (Pipa.cs 3 trechos + PipaParede.cs 1 trecho): os trechos do laço do b18, sem alteração (trechos_laco.py): laço junto do
#    cenário não tremula e é conferido em todos os vértices; deu 0/0 mm nos casos C do Play de 24/11.
#  FITA (CaudaFisica.cs, 9 trechos): SEM conferência por vértice, SEM teto, SEM pose limpa, SEM lista, SEM modos. Colisão por osso
#    com o ParedeCauda.Solida que o jogo já usa (não é alterado), com o raio escolhido por osso:
#      - osso SEM apoio: raio LARGO = alcance real da pele em volta do osso (medido na malha, com os pesos da pele) + 4 mm. Em
#        qualquer orientação do osso a pele não chega a um plano.
#      - osso APOIADO (há superfície a até raio largo + 3 cm, na direção contrária à normal do contato): 1º a fita é DEITADA no
#        plano (eixo da largura medido NAQUELE osso fica paralelo à superfície, e o osso passa a apontar ao longo dela, não para
#        o osso seguinte que sobe); só no quadro seguinte, com a orientação já aplicada e havendo lugar para a largura deitada
#        (1 CheckBox rente ao apoio: largura inteira e 3/4 de trecho para a frente e para trás), o raio vira FINO = meia-espessura real + 4 mm.
#      - histerese: perde o apoio no ar por mais de 0,2 s -> volta ao raio largo (com outra superfície ao alcance, volta na hora);
#        sem lugar para a fita deitada (vão estreito, pé de parede, quina)
#        -> raio largo na hora e 0,5 s sem tentar deitar de novo (não fica alternando). A fita só volta a ficar de pé um quadro
#        depois de avisar e já afastada (raio largo), para a largura nunca descer dentro do piso.
#    Custo novo: 0 consultas em osso sem cenário perto ou sem contato; 2 consultas (1 Raycast + 1 CheckBox) por osso apoiado
#    por quadro = no máximo 56 por cauda de 29 ossos. Em troca saem os 2 Raycast por osso que o Aplicar fazia perto do cenário.
#    O Solida (que já roda hoje) continua com o custo dele.
#  TESTE (tools/ue/rs/t26_teste.cs, 5 trechos): pula malha com forceRenderingOff; folga por trecho da fita no pouso (casos M);
#    resumo no fim: penetração da FITA (casos M) e do LAÇO (casos C/V) no colisor e na malha desenhada, trechos <= 8 mm,
#    ms por quadro da cauda (média/pior).
#  NÃO mexe no corpo da pipa nem na linha.
#
# USO: sempre um modo E as partes (sem os dois, ou com argumento desconhecido, NADA é gravado):
#    python aplicar.py --conferir --partes laco          # SÓ LEITURA
#    python aplicar.py --aplicar  --partes laco          # só o LAÇO (8 trechos); exige tools/.trava_unity/dono.txt com "T26" ou "RODADA"
#    python aplicar.py --aplicar  --partes laco,fita     # tudo (20 trechos)
#    python aplicar.py --aplicar  --partes fita          # só a fita, por cima do laço já aplicado
#    python aplicar.py --desfazer --partes <as mesmas>   # devolve idêntico (md5); não sobrescreve arquivo que mudou depois
#    (qualquer um) --copia PASTA                         # trabalha numa cópia, sem trava (com PASTA\dono.txt, confere a trava nele)
import os, sys, io, json, shutil, hashlib

RAIZ = r"D:\Pipa Verse\Pipa-Verse"
S = os.path.join(RAIZ, r"PipaVerse-Unity63\Assets\PipaVerse\Scripts")
AQUI = os.path.dirname(os.path.abspath(__file__))
ANTES = os.path.join(AQUI, "antes")
TESTE = os.path.join(RAIZ, r"tools\ue\rs\t26_teste.cs")
USO = """uso (um modo E as partes, sempre os dois):
    python aplicar.py --conferir --partes P      SÓ LEITURA: confere que os trechos dessas partes batem 1 vez e mostra os md5
    python aplicar.py --aplicar  --partes P      GRAVA nos arquivos do projeto (exige a trava do Unity: tools/.trava_unity/dono.txt com T26 ou RODADA)
    python aplicar.py --desfazer --partes P      devolve idênticos (md5) os arquivos que o --aplicar dessas partes gravou; exige a mesma trava
    P = laco        só o laço da rabiola: Pipa.cs (3) + PipaParede.cs (1) + t26_teste.cs (4)                     -> 8 trechos
        laco,fita   tudo: + CaudaFisica.cs (9) + t26_teste.cs (3)                                              -> 20 trechos
        fita        só a fita, POR CIMA do laço já aplicado (quem aplicou laco e depois fita desfaz fita e depois laco)
    (qualquer um) --copia PASTA                  trabalha numa cópia dos arquivos em PASTA, sem tocar no projeto; sem trava, a não ser
                                                 que exista PASTA\\dono.txt: aí a trava é conferida NELE (prova da recusa)
Sem modo, sem --partes, ou com argumento desconhecido (--help, -h, erro de digitação), NADA é gravado."""


def _modo(args):
    """Devolve (modo, pasta da cópia ou None, partes); None se os argumentos não são exatamente um modo + --partes (+ --copia PASTA)."""
    modos = []; copia = None; partes = None; i = 0
    while i < len(args):
        a = args[i]
        if a in ("--copia", "--partes"):
            if i + 1 >= len(args) or args[i + 1].startswith("--"): return None
            if a == "--copia":
                if copia is not None: return None
                copia = args[i + 1]
            else:
                if partes is not None: return None
                partes = args[i + 1]
            i += 2; continue
        if a in ("--conferir", "--aplicar", "--desfazer"): modos.append(a); i += 1; continue
        return None
    if len(modos) != 1 or partes not in ("laco", "laco,fita", "fita"): return None
    return modos[0], copia, partes


_m = _modo(sys.argv[1:]) if __name__ == "__main__" else ("--conferir", None, "laco,fita")
if _m is None:
    print(USO); sys.exit(2)
MODO, COPIA, PARTES_TXT = _m
PARTES = PARTES_TXT.split(",")
TRAVA = os.path.join(RAIZ, r"tools\.trava_unity\dono.txt")
if COPIA is not None:
    COPIA = os.path.abspath(COPIA)
    if COPIA.lower().startswith((os.path.join(RAIZ, "PipaVerse-Unity63").lower(), r"d:\pipa verse\pipaverse-web")):
        print("RECUSADO: --copia não pode apontar para dentro do projeto do Unity nem do PipaVerse-Web."); sys.exit(3)
    S = COPIA; ANTES = os.path.join(S, "antes"); TESTE = os.path.join(S, "t26_teste.cs")
    TRAVA = os.path.join(COPIA, "dono.txt")   # só vale se existir (prova da recusa); a trava real nunca é tocada


def exigir_trava():
    """Gravar ou desfazer nos arquivos do projeto só com a trava do Unity em nome desta tarefa/rodada."""
    if COPIA is not None and not os.path.exists(TRAVA): return
    dono = io.open(TRAVA, encoding="utf-8", errors="replace").read() if os.path.exists(TRAVA) else None
    if dono is None or not ("RODADA" in dono or "T26" in dono):
        print("RECUSADO: %s sem a trava do Unity desta tarefa (%s %s). Nada foi gravado." % (MODO, TRAVA, "não existe" if dono is None else "é de outro dono: " + dono.strip()[:80]))
        sys.exit(3)


ARQ_TODOS = {
    "Pipa": os.path.join(S, "Pipa.cs"),
    "Cauda": os.path.join(S, "CaudaFisica.cs"),
    "Parede": os.path.join(S, "PipaParede.cs"),
    "Teste": TESTE,
}
sys.path.insert(0, AQUI)
from trechos_laco import E as E_LACO   # noqa: E402  (4 trechos do laço, cópia do b18)
E = []   # a seguir: só os trechos da FITA (CaudaFisica.cs)

# ================================================================================================ CaudaFisica.cs (fita)
# 1. estado por osso
E.append(("Cauda",
"""            public float meia;
        }
""",
"""            public float meia;
            /// <summary>24/11/2026 (T26 b19): por osso — raio largo (alcance real da pele em volta do osso + 4 mm: a pele não chega a um
            /// plano em nenhuma orientação), raio fino com os vizinhos de pé (meia-espessura da pele que o osso leva + 4 mm), raio fino
            /// com os vizinhos também deitados no mesmo plano (meia-espessura da pele já misturada pelos pesos + 4 mm), eixo da largura
            /// naquele osso (espaço da pipa; a fita é torcida em hélice) e se há diferença que justifique deitar.</summary>
            public float[] largoK, finoRK, finoK; public Vector3[] eixoK; public bool[] podeDeitar;
            /// <summary>24/11/2026 (T26 b19): estado por osso — deitado (raio fino), avisou que vai levantar, segundos sem apoio, segundos
            /// sem tentar deitar, raio usado neste quadro, lado da fita virado para cima, normal em que deita (zero = de pé) e a normal
            /// com que a orientação deitada FOI aplicada no último Aplicar (zero = não foi).</summary>
            public bool[] deitado, levanta; public float[] semApoio, bloqueio, rUso, face; public Vector3[] nL, nAplic;
        }
"""))

# 2. medidas guardadas por malha
E.append(("Cauda",
"""        class Larguras { public float[] meia, esp; public Vector3[] eixo; public float[][] espK; }""",
"""        class Larguras { public float[] meia, esp; public Vector3[] eixo; public float[][] espK; public float[][] alcK, rigK, misK; public Vector3[][] eixoK; }"""))

# 3. mede por osso junto com as larguras (1 vez por malha)
E.append(("Cauda",
"""                largCache[chave] = lg;""",
"""                MedirOssos(lg);   // 24/11/2026 (T26 b19)
                largCache[chave] = lg;"""))

# 4. raios por osso de cada cadeia
E.append(("Cauda",
"""                ch.rcK = new float[n]; ch.comp = new float[n];
""",
"""                ch.rcK = new float[n]; ch.comp = new float[n];
                if (lg.alcK != null)
                {   // 24/11/2026 (T26 b19)
                    ch.largoK = new float[n]; ch.finoRK = new float[n]; ch.finoK = new float[n]; ch.eixoK = new Vector3[n]; ch.podeDeitar = new bool[n];
                    for (int k = 0; k < n; k++)
                    {
                        float al = Mathf.Min(lg.alcK[c][k], 0.3f); bool tem = al > 1e-4f;
                        // osso sem pele: o raio que o jogo já usava
                        ch.largoK[k] = tem ? al + PELE : Mathf.Max(0.015f, Mathf.Min(lg.espK[c][k], 0.25f) + 0.04f);
                        ch.finoRK[k] = tem ? Mathf.Min(lg.rigK[c][k], al) + PELE : ch.largoK[k];
                        ch.finoK[k] = tem ? Mathf.Min(Mathf.Min(lg.misK[c][k], lg.rigK[c][k]), al) + PELE : ch.largoK[k];
                        ch.eixoK[k] = lg.eixoK[c][k];
                        ch.podeDeitar[k] = tem && ch.eixoK[k] != Vector3.zero && ch.largoK[k] - ch.finoRK[k] > 0.01f;
                    }
                }
"""))

# 5. constantes, custo, medida por osso, folga (teste)
E.append(("Cauda",
"""        void Reiniciar()
        {""",
"""        // ------------------------------------------------------------ 24/11/2026 (T26 b19): a fita deita onde apoia
        /// <summary>Pele (m) entre a malha e a superfície; alcance extra (m) em que o Solida já dá a normal de quem está perto; tempo
        /// (s) sem apoio para o osso deitado voltar ao raio largo; tempo (s) sem tentar deitar depois de não caber; cosseno mínimo
        /// entre duas normais para valerem como o mesmo plano.</summary>
        const float PELE = 0.004f, PERTO_APOIO = 0.02f, T_SEM_APOIO = 0.2f, BLOQUEIO = 0.5f, MESMO_PLANO = 0.97f, ASSENTA = 0.02f;
        /// <summary>24/11/2026 (T26 b19): os dois vizinhos do osso (a raiz não conta; a ponta só tem um) deitados no mesmo plano que ele.</summary>
        static bool Vizinhos(Cadeia ch, int k, int n) => (k == 1 || Plano(ch, k - 1, k)) && (k == n - 1 || Plano(ch, k + 1, k));
        /// <summary>Custo medido da cauda (Passo + Chao + Aplicar) nos quadros com cenário perto: soma e pior (ticks do Stopwatch),
        /// nº de quadros, consultas novas do b19 (Raycast de apoio + CheckCapsule da largura) e ossos no raio fino. O teste lê e zera.</summary>
        public static long custoTicks, custoPiorTicks; public static int custoQuadros, custoConsultas, custoDeitados;

        static int OssoDe(Dictionary<Transform, int> mapa, Transform[] bones, int i)
            => i >= 0 && i < bones.Length && bones[i] != null && mapa.TryGetValue(bones[i], out int id) ? id : -1;
        static Vector3 Perp(Vector3 e, Vector3 s) { var p = Vector3.ProjectOnPlane(e, s); return p.sqrMagnitude > 1e-8f ? p.normalized : Vector3.zero; }

        /// <summary>
        /// 24/11/2026 (T26 b19): mede na malha em repouso (LOD0), com os pesos da pele, o que cada osso precisa para a pele que ele
        /// leva não chegar a um plano. Vértice v = soma p_i · (osso_i + R_i · d_i), d_i = v − osso_i em repouso:
        ///  - largo: de pé, em qualquer rotação, o osso i leva v no máximo |d_i| para baixo; alcK = maior soma p_j·|d_j| dos vértices dele;
        ///  - eixo: direção do maior afastamento perpendicular ao osso (a largura ALI), sinais alinhados ao longo da cadeia;
        ///  - fino com vizinho de pé (rigK): deitado (largura e comprimento no plano) o osso só leva a componente b_i = d_i·(osso × eixo),
        ///    mais o que o vizinho de pé puxa para baixo além do raio largo dele, dividido pelo peso deste osso;
        ///  - fino com vizinhos deitados no mesmo plano (misK): |soma p_j·b_j| (as torções de cada osso se cancelam na mistura).
        /// Sem pesos legíveis: o trecho de osso mais perto, com os pesos pela posição no trecho.
        /// </summary>
        void MedirOssos(Larguras lg)
        {
            int nc = cadeias.Count, tot = 0; var ini = new int[nc]; var mapa = new Dictionary<Transform, int>();
            for (int c = 0; c < nc; c++) { var os = cadeias[c].conjuntos[0]; ini[c] = tot; for (int k = 0; k < os.Length; k++) mapa[os[k]] = tot + k; tot += os.Length; }
            var pos = new Vector3[tot]; var sd = new Vector3[tot]; var eixo = new Vector3[tot];
            var meia = new float[tot]; var alc = new float[tot]; var rig = new float[tot]; var mis = new float[tot];
            for (int c = 0; c < nc; c++)
            {
                var os = cadeias[c].conjuntos[0]; int n = os.Length;
                for (int k = 0; k < n; k++)
                {
                    var d = k < n - 1 ? os[k + 1].position - os[k].position : os[k].position - os[k - 1].position;
                    pos[ini[c] + k] = os[k].position; sd[ini[c] + k] = d.sqrMagnitude > 1e-10f ? d.normalized : Vector3.down;
                }
            }
            var vW = new List<Vector3>(); var vI = new List<int>(); var vP = new List<float>();   // 4 influências por vértice (osso −1 = nenhuma)
            var tmp = new Mesh(); var vs = new List<Vector3>(); var qi = new int[4]; var qp = new float[4];
            foreach (var smr in peles[0])
            {
                if (smr == null || smr.sharedMesh == null) continue;
                BoneWeight[] bw = null; var bones = smr.bones;
                try { if (smr.sharedMesh.isReadable) bw = smr.sharedMesh.boneWeights; } catch { }
                if (bw != null && bw.Length == 0) bw = null;
                smr.BakeMesh(tmp, false); tmp.GetVertices(vs); var M = Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one);
                for (int i = 0; i < vs.Count; i++)
                {
                    var w = M.MultiplyPoint3x4(vs[i]);
                    for (int j = 0; j < 4; j++) { qi[j] = -1; qp[j] = 0f; }
                    if (bw != null && i < bw.Length)
                    {
                        var b = bw[i];
                        qi[0] = OssoDe(mapa, bones, b.boneIndex0); qp[0] = b.weight0; qi[1] = OssoDe(mapa, bones, b.boneIndex1); qp[1] = b.weight1;
                        qi[2] = OssoDe(mapa, bones, b.boneIndex2); qp[2] = b.weight2; qi[3] = OssoDe(mapa, bones, b.boneIndex3); qp[3] = b.weight3;
                        for (int j = 0; j < 4; j++) if (qi[j] < 0 || qp[j] <= 0f) { qi[j] = -1; qp[j] = 0f; }
                    }
                    else
                    {
                        float md = float.MaxValue;
                        for (int c = 0; c < nc; c++)
                        {
                            int n = cadeias[c].conjuntos[0].Length;
                            for (int k = 0; k < n - 1; k++)
                            {
                                Vector3 a = pos[ini[c] + k], ab = pos[ini[c] + k + 1] - a;
                                float t = ab.sqrMagnitude > 1e-10f ? Mathf.Clamp01(Vector3.Dot(w - a, ab) / ab.sqrMagnitude) : 0f;
                                float d2 = (a + ab * t - w).sqrMagnitude;
                                if (d2 < md) { md = d2; qi[0] = ini[c] + k; qp[0] = 1f - t; qi[1] = ini[c] + k + 1; qp[1] = t; }
                            }
                        }
                        for (int j = 0; j < 2; j++) if (qp[j] <= 0f) { qi[j] = -1; qp[j] = 0f; }
                    }
                    float soma = qp[0] + qp[1] + qp[2] + qp[3];
                    if (soma < 1e-4f) continue;   // vértice que não é da cauda
                    vW.Add(w); for (int j = 0; j < 4; j++) { vI.Add(qi[j]); vP.Add(qp[j] / soma); }
                }
            }
            Object.Destroy(tmp);
            int nv = vW.Count;
            for (int v = 0; v < nv; v++)
            {   // eixo da largura: nos vértices em que o osso pesa mais
                int m = 0; for (int j = 1; j < 4; j++) if (vP[4 * v + j] > vP[4 * v + m]) m = j;
                int id = vI[4 * v + m]; if (id < 0) continue;
                // peso × afastamento: o vértice mais largo JUNTO do osso (o de meio de trecho já está torcido em relação a ele)
                var pp = Vector3.ProjectOnPlane(vW[v] - pos[id], sd[id]); float mg = pp.magnitude, pm = mg * vP[4 * v + m];
                if (pm > meia[id] && mg > 1e-6f) { meia[id] = pm; eixo[id] = pp / mg; }
            }
            for (int c = 0; c < nc; c++)
            {   // osso sem vértice próprio: eixo do vizinho; sinais alinhados ao longo da cadeia (torção entre dois ossos < 90°)
                int n = cadeias[c].conjuntos[0].Length, o = ini[c];
                for (int k = 1; k < n; k++) if (eixo[o + k] == Vector3.zero) eixo[o + k] = Perp(eixo[o + k - 1], sd[o + k]);
                for (int k = n - 2; k >= 0; k--) if (eixo[o + k] == Vector3.zero) eixo[o + k] = Perp(eixo[o + k + 1], sd[o + k]);
                for (int k = 1; k < n; k++) if (Vector3.Dot(eixo[o + k], eixo[o + k - 1]) < 0f) eixo[o + k] = -eixo[o + k];
            }
            for (int v = 0; v < nv; v++)
            {   // raio largo: soma p_j·|d_j|
                float D = 0f;
                for (int j = 0; j < 4; j++) { int id = vI[4 * v + j]; if (id >= 0) D += vP[4 * v + j] * (vW[v] - pos[id]).magnitude; }
                for (int j = 0; j < 4; j++) { int id = vI[4 * v + j]; if (id >= 0 && vP[4 * v + j] > 0.01f) alc[id] = Mathf.Max(alc[id], D); }
            }
            for (int v = 0; v < nv; v++)
            {   // raios finos
                float B = 0f;
                for (int j = 0; j < 4; j++) { int id = vI[4 * v + j]; if (id >= 0) B += vP[4 * v + j] * Vector3.Dot(vW[v] - pos[id], Vector3.Cross(sd[id], eixo[id])); }
                B = Mathf.Abs(B);
                for (int j = 0; j < 4; j++)
                {
                    int id = vI[4 * v + j]; float p = vP[4 * v + j]; if (id < 0 || p <= 0.01f) continue;
                    float falta = 0f;   // o que os outros ossos, de pé no raio largo, ainda puxam este vértice para baixo
                    for (int j2 = 0; j2 < 4; j2++) { int i2 = vI[4 * v + j2]; if (j2 != j && i2 >= 0) falta += vP[4 * v + j2] * ((vW[v] - pos[i2]).magnitude - alc[i2]); }
                    float b = Mathf.Abs(Vector3.Dot(vW[v] - pos[id], Vector3.Cross(sd[id], eixo[id])));
                    rig[id] = Mathf.Max(rig[id], b + Mathf.Max(0f, falta) / p);
                    mis[id] = Mathf.Max(mis[id], B);
                }
            }
            lg.alcK = new float[nc][]; lg.rigK = new float[nc][]; lg.misK = new float[nc][]; lg.eixoK = new Vector3[nc][];
            for (int c = 0; c < nc; c++)
            {
                int n = cadeias[c].conjuntos[0].Length, o = ini[c];
                lg.alcK[c] = new float[n]; lg.rigK[c] = new float[n]; lg.misK[c] = new float[n]; lg.eixoK[c] = new Vector3[n];
                for (int k = 0; k < n; k++)
                {
                    lg.alcK[c][k] = alc[o + k]; lg.rigK[c][k] = rig[o + k]; lg.misK[c][k] = mis[o + k];
                    var e = transform.InverseTransformDirection(eixo[o + k]); lg.eixoK[c][k] = e.sqrMagnitude > 1e-8f ? e.normalized : Vector3.zero;
                }
            }
        }

        /// <summary>24/11/2026 (T26 b19): o osso <paramref name="j"/> está com a orientação deitada aplicada, no mesmo plano e com o mesmo
        /// lado para cima que o osso <paramref name="k"/>, e não avisou que vai levantar.</summary>
        static bool Plano(Cadeia ch, int j, int k)
            => ch.nAplic[j] != Vector3.zero && !ch.levanta[j] && ch.face[j] == ch.face[k] && Vector3.Dot(ch.nAplic[j], ch.nL[k]) > MESMO_PLANO;

        static readonly Vector3[] DIR6 = { Vector3.down, Vector3.up, Vector3.left, Vector3.right, Vector3.forward, Vector3.back };

        /// <summary>
        /// 24/11/2026 (T26 b19, só para o teste): folga (m) de cada trecho da cauda — a menor distância de um vértice da pele (LOD0, o
        /// osso de maior peso é o trecho) ao cenário, por raio nos 6 eixos e contra a normal em que o osso deita; 0,25 = nada a menos
        /// de 25 cm; −1 = osso sem vértices. Caro (um raio por vértice e direção): não chamar no jogo.
        /// </summary>
        public float[] FolgaPorTrecho()
        {
            Preparar();
            int tot = 0; var mapa = new Dictionary<Transform, int>(); var nrm = new List<Vector3>();
            foreach (var ch in cadeias)
            {
                var os = ch.conjuntos[0];
                for (int k = 0; k < os.Length; k++) { mapa[os[k]] = tot + k; nrm.Add(ch.nL != null && ch.nL.Length == os.Length ? ch.nL[k] : Vector3.zero); }
                tot += os.Length;
            }
            var f = new float[tot]; for (int i = 0; i < tot; i++) f[i] = -1f;
            if (peles.Count == 0) return f;
            int mask = Tri.MascaraCenario; const QueryTriggerInteraction QT = QueryTriggerInteraction.Ignore;
            var tmp = new Mesh(); var vs = new List<Vector3>();
            foreach (var smr in peles[0])
            {
                if (smr == null || smr.sharedMesh == null || !smr.sharedMesh.isReadable) continue;
                var bw = smr.sharedMesh.boneWeights; var bones = smr.bones; if (bw.Length == 0) continue;
                smr.BakeMesh(tmp, false); tmp.GetVertices(vs); var M = Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one);
                for (int i = 0; i < vs.Count && i < bw.Length; i++)
                {
                    int id = OssoDe(mapa, bones, bw[i].boneIndex0); if (id < 0) continue;
                    var w = M.MultiplyPoint3x4(vs[i]); float d = 0.25f;
                    if (Physics.CheckSphere(w, d, mask, QT))
                    {
                        for (int a = 0; a < 6; a++) if (Physics.Raycast(w, DIR6[a], out var h, d, mask, QT)) d = h.distance;
                        if (nrm[id] != Vector3.zero && Physics.Raycast(w, -nrm[id], out var h2, d, mask, QT)) d = h2.distance;
                    }
                    f[id] = f[id] < 0f ? d : Mathf.Min(f[id], d);
                }
            }
            Object.Destroy(tmp);
            return f;
        }

        void Reiniciar()
        {"""))

# 6. teleporte: estado do zero
E.append(("Cauda",
"""            iniciado = true;
            ultimaRaiz = transform.position;""",
"""            foreach (var ch in cadeias) ch.deitado = null;   // 24/11/2026 (T26 b19): todos de pé, no raio largo
            iniciado = true;
            ultimaRaiz = transform.position;"""))

# 7. custo medido
E.append(("Cauda",
"""            for (int s = 0; s < passos; s++) foreach (var ch in cadeias) Passo(ch, h, esc);
            foreach (var ch in cadeias) Chao(ch, dt);
            foreach (var ch in cadeias) Aplicar(ch);""",
"""            long tk0 = System.Diagnostics.Stopwatch.GetTimestamp();   // 24/11/2026 (T26 b19): custo medido
            for (int s = 0; s < passos; s++) foreach (var ch in cadeias) Passo(ch, h, esc);
            foreach (var ch in cadeias) Chao(ch, dt);
            foreach (var ch in cadeias) Aplicar(ch);
            bool pertoQ = false; foreach (var ch in cadeias) pertoQ |= ch.perto;
            if (pertoQ)
            {
                long tk = System.Diagnostics.Stopwatch.GetTimestamp() - tk0;
                custoTicks += tk; custoQuadros++; if (tk > custoPiorTicks) custoPiorTicks = tk;
            }"""))

# 8. colisão: raio por osso + estado deitado
E.append(("Cauda",
"""            ch.perto = ParedeCauda.Solida(ch.p, ch.prev, ch.ok, ch.cn, n, rc, ch.meia + 0.02f, ch.rcK, ch.comp);   // 23/11/2026 (T26)""",
"""            if (ch.largoK == null || ch.largoK.Length != n)
            {   // sem medida por osso (cauda sem pele no LOD0): como antes
                ch.perto = ParedeCauda.Solida(ch.p, ch.prev, ch.ok, ch.cn, n, rc, ch.meia + 0.02f, ch.rcK, ch.comp);   // 23/11/2026 (T26)
                return;
            }
            // 24/11/2026 (T26 b19): raio LARGO no osso de pé; raio FINO só no osso que JÁ está deitado (orientação aplicada no quadro
            // anterior); o fino misturado só com os dois vizinhos deitados no mesmo plano (o 1º osso depois da raiz nunca: a raiz é da pipa)
            if (ch.deitado == null || ch.deitado.Length != n)
            {
                ch.deitado = new bool[n]; ch.levanta = new bool[n]; ch.semApoio = new float[n]; ch.bloqueio = new float[n];
                ch.rUso = new float[n]; ch.face = new float[n]; ch.nL = new Vector3[n]; ch.nAplic = new Vector3[n];
            }
            ch.rUso[0] = ch.largoK[0];
            for (int k = 1; k < n; k++)
            {   // nada de raio fino com um vizinho fora do mesmo plano de apoio (borda de degrau, quina): volta ao largo e espera 0,5 s
                if (ch.deitado[k] && !Vizinhos(ch, k, n)) { ch.deitado[k] = false; ch.bloqueio[k] = BLOQUEIO; }
                ch.rUso[k] = !ch.deitado[k] ? ch.largoK[k] : k == 1 ? ch.finoRK[k] : ch.finoK[k];   // o 1º osso é vizinho da raiz (da pipa): fino rígido
            }
            ch.perto = ParedeCauda.Solida(ch.p, ch.prev, ch.ok, ch.cn, n, rc, PERTO_APOIO, ch.rUso, ch.comp);
            if (!ch.perto)
            {
                for (int k = 0; k < n; k++) { ch.deitado[k] = ch.levanta[k] = false; ch.semApoio[k] = 0f; ch.nL[k] = ch.nAplic[k] = Vector3.zero; }
                return;
            }
            int mask = Tri.MascaraCenario; const QueryTriggerInteraction QT = QueryTriggerInteraction.Ignore;
            for (int k = 1; k < n; k++)
            {
                if (ch.bloqueio[k] > 0f) ch.bloqueio[k] -= dt;
                if (!ch.podeDeitar[k]) continue;
                var dir = k < n - 1 ? ch.p[k + 1] - ch.p[k] : ch.p[k] - ch.p[k - 1];
                var nRef = ch.nL[k] != Vector3.zero ? ch.nL[k] : ch.cn[k];
                bool apoio = false, cabe = false, baixo = false; var nS = Vector3.zero;
                if (nRef != Vector3.zero && dir.sqrMagnitude > 1e-10f)
                {
                    custoConsultas++;
                    if (Physics.Raycast(ch.p[k], -nRef, out var h, ch.largoK[k] + PERTO_APOIO + 0.01f, mask, QT))   // consulta 1: o apoio
                    {
                        apoio = true; nS = h.normal; baixo = h.distance < ch.largoK[k] - 0.005f;
                        var dP = Vector3.ProjectOnPlane(dir, nS);
                        if (dP.sqrMagnitude > 0.25f * dir.sqrMagnitude)   // trecho a menos de 60° da superfície
                        {   // consulta 2: há lugar para a fita deitada — caixa rente ao apoio com a largura inteira e 3/4 de trecho para a
                            // frente e para trás (o osso deitado leva a pele ao longo do plano, não para o osso seguinte que sobe): em vão
                            // mais estreito que a fita, pé de parede ou quina ela NÃO deita (fica no raio largo)
                            float rT = Mathf.Max(0.002f, ch.finoRK[k] - PELE), m = ch.largoK[k] - PELE, a = 0.75f * Mathf.Max(ch.comp[k], k < n - 1 ? ch.comp[k + 1] : 0f);
                            custoConsultas++;
                            cabe = !Physics.CheckBox(h.point + nS * (rT + PELE), new Vector3(m, rT, a), Quaternion.LookRotation(dP, nS), mask, QT);
                        }
                        // assenta: o osso deitado que ficou acima do raio dele desce até o apoio (no máximo 2 cm por quadro), sem ganhar velocidade
                        if (ch.deitado[k] && cabe && h.distance > ch.rUso[k] + 0.002f)
                        {
                            var ds = -nRef * Mathf.Min(ASSENTA, h.distance - ch.rUso[k] - 0.001f);
                            ch.p[k] += ds; ch.prev[k] += ds; ch.ok[k] = ch.p[k];
                        }
                    }
                }
                bool quer;   // quer ficar de pé
                if (apoio)
                {
                    ch.semApoio[k] = 0f;
                    quer = !cabe && !baixo;     // sem lugar e já afastado (raio largo): pode ficar de pé
                    if (!quer || !ch.levanta[k]) ch.nL[k] = nS;
                    if (ch.deitado[k] && !cabe) { ch.deitado[k] = false; ch.bloqueio[k] = BLOQUEIO; }
                    else if (!ch.deitado[k] && cabe && ch.bloqueio[k] <= 0f && !ch.levanta[k] && ch.nAplic[k] != Vector3.zero && Vector3.Dot(ch.nAplic[k], nS) > MESMO_PLANO && Vizinhos(ch, k, n))
                        ch.deitado[k] = true;   // orientação deitada já aplicada nesta normal e os dois vizinhos deitados no mesmo plano: raio fino a partir do próximo quadro
                }
                else
                {
                    ch.semApoio[k] += dt;
                    // a espera de 0,2 s só vale no ar: sem apoio e com outra coisa ao alcance (a borda do degrau, a parede), raio largo já
                    quer = !ch.deitado[k] || ch.semApoio[k] > T_SEM_APOIO || ch.cn[k] != Vector3.zero;
                    if (quer && ch.deitado[k]) { ch.deitado[k] = false; ch.bloqueio[k] = BLOQUEIO; }   // raio largo no próximo quadro; 0,5 s sem deitar de novo
                }
                // só levanta um quadro depois de avisar: os vizinhos já saíram do raio fino misturado e este osso já está no raio largo
                if (quer && ch.levanta[k]) ch.nL[k] = Vector3.zero;
                ch.levanta[k] = quer;
                if (ch.deitado[k]) custoDeitados++;
            }"""))

# 9. orientação: deitada no plano do apoio (o bloco antigo fica só para a cauda sem medida por osso)
E.append(("Cauda",
"""                if (ch.perto && ch.cn != null && dir.sqrMagnitude > 1e-10f)
""",
"""                if (ch.largoK != null && ch.nAplic != null && ch.nAplic.Length == n)
                {   // 24/11/2026 (T26 b19): osso apoiado deita — comprimento e largura (o eixo medido NESTE osso) no plano da superfície;
                    // o mesmo lado para cima que o osso anterior (as torções se cancelam na pele entre os dois)
                    ch.nAplic[k] = Vector3.zero;
                    var nS = ch.nL[k > 0 ? k : Mathf.Min(1, n - 1)]; var ex = ch.eixoK[k];   // a raiz deita como o osso seguinte
                    if (ch.perto && nS != Vector3.zero && ex != Vector3.zero && restW.sqrMagnitude > 1e-10f && dir.sqrMagnitude > 1e-10f)
                    {
                        var dP = Vector3.ProjectOnPlane(dir, nS);
                        // trecho quase em pé sobre o apoio (o osso seguinte sobe o degrau): deita ao longo do trecho anterior, ou de qualquer
                        // direção do plano — o osso que está baixo NUNCA fica de pé (era a largura descendo 50 mm no piso ao pé do degrau)
                        if (dP.sqrMagnitude <= 0.03f * dir.sqrMagnitude && k > 0) dP = Vector3.ProjectOnPlane(ch.p[k] - ch.p[k - 1], nS);
                        if (dP.sqrMagnitude <= 1e-8f) dP = Vector3.ProjectOnPlane(Mathf.Abs(nS.y) < 0.9f ? Vector3.up : Vector3.right, nS);
                        {
                            var dN = dP.normalized; var qP = Quaternion.FromToRotation(restW, dN);
                            var alvoW = Vector3.Cross(nS, dN); var wP = Vector3.ProjectOnPlane(qP * (rot * ex), dN);
                            if (wP.sqrMagnitude > 1e-6f)
                            {
                                float f = k > 0 && ch.nAplic[k - 1] != Vector3.zero ? ch.face[k - 1] : (Vector3.Dot(wP, alvoW) < 0f ? -1f : 1f);
                                R = Quaternion.AngleAxis(Vector3.SignedAngle(wP, alvoW * f, dN), dN) * (qP * (rot * ch.restRot[k]));
                                ch.nAplic[k] = nS; ch.face[k] = f;
                            }
                        }
                    }
                }
                if (ch.largoK == null && ch.perto && ch.cn != null && dir.sqrMagnitude > 1e-10f)   // b19: só na cauda sem medida por osso (como antes)
"""))

# ================================================================================================ teste (tools/ue/rs/t26_teste.cs)
E_FITA = E; LACO_T = []; FITA_T = []
T_RESET = """    log.Clear(); csv.Clear(); casos.Clear(); paredes.Clear(); fase = 0; fotoN = 0; quadro = 0;"""
T_FIM = """    L($"fim: {porque}; casos {n}, com malha dentro no fim: {dentro}");"""
# ---- parte LAÇO: malha que o streaming apagou (SetorCidade.Ligar põe forceRenderingOff nos anéis que não são o mais detalhado) não é
# desenhada; resumo da penetração separando FITA (casos M) de LAÇO (casos C e V)
LACO_T.append(("Teste",
"""      if (!NoLod0(mr)) continue;""",
"""      if (!NoLod0(mr)) continue; if (mr.forceRenderingOff) { naoDesenhado++; continue; }   // 24/11 b19: anel que o streaming apagou não aparece na tela"""))
LACO_T.append(("Teste",
"""  static readonly Dictionary<Renderer, bool> lod0 = new Dictionary<Renderer, bool>();""",
"""  /// <summary>24/11 b19: renderizadores pulados por forceRenderingOff; folgas (m) por trecho da fita no pouso, de todos os casos M.</summary>
  static int naoDesenhado; static readonly List<float> folgasB19 = new List<float>();
  static readonly Dictionary<Renderer, bool> lod0 = new Dictionary<Renderer, bool>();"""))
LACO_T.append(("Teste", T_RESET, T_RESET + """
    naoDesenhado = 0; folgasB19.Clear();   // 24/11 b19: só desta passada"""))
LACO_T.append(("Teste", T_FIM,
"""    {   // 24/11 b19: resumo — fita (casos M) e laço (casos C e V) no colisor e na malha desenhada
      var ci = System.Globalization.CultureInfo.InvariantCulture; float fc = 0f, fv = 0f, lc = 0f, lv = 0f; int nM = 0, nLc = 0;
      foreach (var c in casos) {
        if (c.res == null) continue; var s = c.res.Split(';'); if (s.Length < 16) continue;
        float.TryParse(s[10], System.Globalization.NumberStyles.Float, ci, out float a); float.TryParse(s[15], System.Globalization.NumberStyles.Float, ci, out float b);
        if (c.tipo == "M") { nM++; fc = Mathf.Max(fc, a); fv = Mathf.Max(fv, b); } else { nLc++; lc = Mathf.Max(lc, a); lv = Mathf.Max(lv, b); }
      }
      L($"RESUMO b19 penetração: FITA (casos M: {nM}) máx no colisor {fc:0} mm, na malha desenhada {fv:0} mm; LAÇO (casos C e V: {nLc}) no colisor {lc:0} mm, na malha desenhada {lv:0} mm; malhas puladas por forceRenderingOff: {naoDesenhado}");
    }
""" + T_FIM))
# ---- parte FITA: folga por trecho no pouso (casos M) e custo da cauda
FITA_T.append(("Teste", T_RESET, T_RESET + """
    PipaVerse.CaudaFisica.custoTicks = PipaVerse.CaudaFisica.custoPiorTicks = 0; PipaVerse.CaudaFisica.custoQuadros = PipaVerse.CaudaFisica.custoConsultas = PipaVerse.CaudaFisica.custoDeitados = 0;   // 24/11 b19: custo só desta passada"""))
FITA_T.append(("Teste",
"""    csv.AppendLine(c.res);""",
"""    csv.AppendLine(c.res);
    if (c.tipo == "M") {   // 24/11 b19: folga no pouso por trecho da fita (mm; "-" = osso sem vértices; 250 = nada a menos de 25 cm)
      var kmF = Get(k, "kiteMesh") as Transform; var cfF = kmF != null ? kmF.GetComponentInChildren<PipaVerse.CaudaFisica>(false) : null;
      var fg = cfF != null ? cfF.FolgaPorTrecho() : new float[0];
      if (fg.Length > 0) { L($"    {c.id}: folga no pouso por trecho (mm): " + string.Join(" ", fg.Select(x => x < 0f ? "-" : (x * 1000f).ToString("0")))); folgasB19.AddRange(fg.Where(x => x >= 0f)); }
    }"""))
FITA_T.append(("Teste", T_FIM,
"""    {   // 24/11 b19: resumo da fita — folga no pouso por trecho e custo da cauda
      double ms = 1000.0 / System.Diagnostics.Stopwatch.Frequency; int q = Mathf.Max(1, PipaVerse.CaudaFisica.custoQuadros);
      string fol = folgasB19.Count > 0 ? $"mín {folgasB19.Min() * 1000f:0} / mediana {folgasB19.OrderBy(x => x).ElementAt(folgasB19.Count / 2) * 1000f:0} / máx {folgasB19.Max() * 1000f:0} mm; trechos a <= 8 mm: {folgasB19.Count(x => x <= 0.008f)} de {folgasB19.Count}" : "sem cauda de modelo";
      L($"RESUMO b19 fita: folga no pouso por trecho: {fol}; cauda com cenário perto: {PipaVerse.CaudaFisica.custoTicks * ms / q:0.000} ms por quadro (pior {PipaVerse.CaudaFisica.custoPiorTicks * ms:0.000} ms) em {PipaVerse.CaudaFisica.custoQuadros} quadros, {PipaVerse.CaudaFisica.custoConsultas / (float)q:0.0} consultas novas e {PipaVerse.CaudaFisica.custoDeitados / (float)q:0.0} ossos deitados por quadro");
    }
""" + T_FIM))

# ================================================================================================ aplicar / conferir / desfazer
TODOS = [("laco",) + tuple(e) for e in E_LACO] + [("fita",) + tuple(e) for e in E_FITA] + [("laco",) + e for e in LACO_T] + [("fita",) + e for e in FITA_T]
E = [e[1:] for e in TODOS if e[0] in PARTES]
ARQ = {k: p for k, p in ARQ_TODOS.items() if any(e[0] == k for e in E)}
SUF = PARTES_TXT.replace(",", "+")
ESTADO = "estado_b19_%s.json" % SUF


def md5(p):
    h = hashlib.md5(); h.update(open(p, "rb").read()); return h.hexdigest()


def ler(p):
    s = io.open(p, encoding="utf-8", newline="").read()      # o BOM (se houver) fica no texto e volta igual
    nl = "\r\n" if "\r\n" in s else "\n"
    return s.replace("\r\n", "\n"), nl


def novos():
    out = {}; ok = True
    for k, p in ARQ.items():
        if not os.path.exists(p): print("NAO EXISTE", p); ok = False; continue
        out[k] = ler(p)
    if not ok: return out, False
    if PARTES == ["fita"] and "folgasB19" not in out["Teste"][0]:
        print("RECUSADO: --partes fita só por cima do laço já aplicado (o t26_teste.cs ainda não tem o laço). Use --partes laco,fita."); return out, False
    for k, a, d in E:
        n = out[k][0].count(a)
        if n != 1:
            print("NAO BATE", k, n, repr(a[:100])); ok = False; continue
        out[k] = (out[k][0].replace(a, d), out[k][1])
    return out, ok


def copia_de(p): return os.path.join(ANTES, os.path.basename(p)[:-3] + "_2026-11-24_antes_b19_%s.cs" % SUF)


def desfazer():
    """Devolve os arquivos destas partes idênticos (md5) ao que eram antes do aplicar delas. Só mexe no arquivo que ainda é o que
    o aplicar gravou: se outra sessão (ou outra parte) alterou depois, NÃO sobrescreve (avisa e sai com erro)."""
    pe = os.path.join(ANTES, ESTADO)
    if not os.path.exists(pe): print("nada a desfazer: %s não existe (o aplicar --partes %s não rodou aqui)" % (pe, PARTES_TXT)); sys.exit(1)
    est = json.load(io.open(pe, encoding="utf-8")); ruim = False; fazer = []
    for k, p in ARQ.items():
        e = est[k]; c = copia_de(p); agora = md5(p)
        if agora == e["antes"]: print("já está como antes", p); continue
        if agora != e["depois"]: print("NAO DESFEITO: %s mudou depois do aplicar (md5 %s; o aplicar gravou %s). Resolver à mão." % (p, agora, e["depois"])); ruim = True; continue
        if not os.path.exists(c) or md5(c) != e["antes"]: print("NAO DESFEITO: a cópia %s não confere com o md5 de antes (%s)" % (c, e["antes"])); ruim = True; continue
        fazer.append((p, c, e))
    if ruim: print("NADA DESFEITO (tudo ou nada): resolva primeiro o arquivo acima (se foi outra parte por cima, desfaça ela antes)."); sys.exit(1)
    for p, c, e in fazer:
        shutil.copyfile(c, p)
        print("voltou %s  md5 %s %s" % (p, md5(p), "= antes" if md5(p) == e["antes"] else "DIFERENTE DE ANTES")); ruim |= md5(p) != e["antes"]
    sys.exit(1 if ruim else 0)


def main():
    if MODO == "--desfazer": exigir_trava(); desfazer()
    out, ok = novos()
    if not ok: sys.exit(1)
    if MODO == "--conferir":
        print("ok [partes %s]: %d trechos batem 1 vez em %d arquivos (nada gravado)" % (PARTES_TXT, len(E), len(ARQ)))
        for k, p in ARQ.items(): print("   %-7s md5 %s  %s" % (k, md5(p), p))
        return
    if MODO != "--aplicar": print(USO); sys.exit(2)
    exigir_trava()
    os.makedirs(ANTES, exist_ok=True); est = {"_partes": PARTES_TXT}
    for k, p in ARQ.items():
        c = copia_de(p); shutil.copyfile(p, c)                 # cópia do que está no disco AGORA
        if md5(c) != md5(p): print("cópia não confere", c); sys.exit(1)
        est[k] = {"arquivo": p, "antes": md5(p)}
    for k, p in ARQ.items():
        s, nl = out[k]
        if nl == "\r\n": s = s.replace("\n", "\r\n")
        io.open(p, "w", encoding="utf-8", newline="").write(s); est[k]["depois"] = md5(p); print("gravado", p, est[k]["depois"])
    json.dump(est, io.open(os.path.join(ANTES, ESTADO), "w", encoding="utf-8"), indent=1, ensure_ascii=False)


if __name__ == "__main__":
    main()
