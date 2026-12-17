# -*- coding: utf-8 -*-
# T26 b31 (25/11/2026) — fita da rabiola caída: pousa DEITADA na superfície (pele a <= 8 mm), sem entrar. Um passo só:
#   CaudaFisica.cs ORIGINAL (md5 f93e3085…)  ->  b19 fita (base/CaudaFisica_b19_fita.cs, md5 791e669b…) + correção b31 (16 trechos)
#   tools/ue/rs/t26_teste.cs (md5 d35f157f…, laço + corpo já aplicados)  ->  b19 fita (base/t26_teste_b19_fita.cs, 76239a08…) + medida b31 (4 trechos)
# Não depende do estado do b19/ (a base vem desta pasta, com md5 conferido). Não mexe em Pipa.cs nem em PipaParede.cs.
#
# O QUE A CORREÇÃO b31 MUDA (CaudaFisica.cs) — causa medida na rodada b25 (DIAGNOSTICO.txt):
#   o osso para à distância do RAIO dele do apoio, e o raio do b19 é fixo: LARGO (~173 mm = alcance da pele em qualquer orientação)
#   ou FINO fixo (26–144 mm = a maior espessura de QUALQUER vértice em que o osso pesa > 1%). Só em 24 ossos o fino fixo é a
#   espessura de verdade da pele daquele osso. b31: com apoio embaixo e lugar para a fita deitada (as 2 consultas que o b19 já faz),
#   o raio passa a ser MEDIDO na pele: altura do osso − (altura do vértice mais baixo em que ele pesa > 1%) + 4 mm, calculada com
#   os pesos da pele e a pose que vai ser desenhada (sem consulta de física). Sobe na hora; desce só o que a medida mostrou que sobra.
#   - sem apoio, sem lugar (quina, pé de parede, vão estreito) ou com aviso de levantar mudando no osso/vizinho: raio do b19, como antes;
#   - raio que cresce com o osso baixo: o osso sobe na hora pela normal do apoio (não depende da varredura, que começaria tocando);
#   - osso sem diferença largo/fino também deita (antes ficava de pé no raio largo: 31 ossos da rodada b25).
#   Custo novo: no máximo 6 medidas por quadro por cauda (só contas, ~450–900 vértices cada); osso parado não mede de novo.
#
# USO (sem um modo, ou com argumento desconhecido, NADA é gravado — código 2):
#   python aplicar.py --conferir             SÓ LEITURA: os 2 arquivos têm o md5 esperado? cada âncora bate 1 vez? mostra os md5
#   python aplicar.py --aplicar              GRAVA (exige tools/.trava_unity/dono.txt contendo "T26" ou "RODADA")
#   python aplicar.py --desfazer             devolve idênticos (md5) os 2 arquivos; recusa (tudo ou nada) se algum mudou depois
#   (qualquer um) --copia PASTA              trabalha em PASTA (CaudaFisica.cs e t26_teste.cs), sem tocar no projeto; sem trava, a não
#                                            ser que exista PASTA\dono.txt: aí a trava é conferida NELE
import os, sys, io, json, hashlib

RAIZ = r"D:\Pipa Verse\Pipa-Verse"
AQUI = os.path.dirname(os.path.abspath(__file__))
MD5_CAUDA_ORIG = "f93e3085d8fc8dc0fdf36a1a0d1e83a5"; MD5_TESTE_ORIG = "d35f157f31c65a0fb646fc325f1b2ffa"
# md5 da base com o fim de linha NORMALIZADO para LF: um checkout do git que troque CRLF/LF na pasta base/ não muda este md5
# (em bytes, como gerada: Cauda 791e669b… só LF; Teste 76239a08… só CRLF). O fim de linha gravado é o do arquivo do projeto (NL).
MD5_BASE = {"Cauda": "791e669bcdb2b6b241db7f498c2877b6", "Teste": "f2e7339b30dc435789ff894433f052b3"}
NL = {"Cauda": "\n", "Teste": "\r\n"}
BASE = {"Cauda": os.path.join(AQUI, "base", "CaudaFisica_b19_fita.cs"), "Teste": os.path.join(AQUI, "base", "t26_teste_b19_fita.cs")}
ESPERADO = {"Cauda": MD5_CAUDA_ORIG, "Teste": MD5_TESTE_ORIG}
USO = """uso (exatamente um modo):
    python aplicar.py --conferir | --aplicar | --desfazer   [--copia PASTA]
Sem modo, com dois modos ou com argumento desconhecido (--help, erro de digitação), NADA é gravado."""


def _modo(args):
    modos = []; copia = None; i = 0
    while i < len(args):
        a = args[i]
        if a == "--copia":
            if i + 1 >= len(args) or args[i + 1].startswith("--"): return None
            copia = args[i + 1]; i += 2; continue
        if a in ("--conferir", "--aplicar", "--desfazer"): modos.append(a[2:]); i += 1; continue
        return None
    return (modos[0], copia) if len(modos) == 1 else None


_m = _modo(sys.argv[1:])
if _m is None: print(USO); sys.exit(2)
MODO, COPIA = _m
TRAVA = os.path.join(RAIZ, r"tools\.trava_unity\dono.txt")
if COPIA is None:
    ARQ = {"Cauda": os.path.join(RAIZ, r"PipaVerse-Unity63\Assets\PipaVerse\Scripts\CaudaFisica.cs"), "Teste": os.path.join(RAIZ, r"tools\ue\rs\t26_teste.cs")}
    ANTES = os.path.join(AQUI, "antes")
else:
    COPIA = os.path.abspath(COPIA); _c = COPIA.lower().replace("/", "\\")
    if "pipaverse-unity63" in _c or "pipaverse-web" in _c or "\\tools\\ue" in _c:
        print("RECUSADO: --copia não pode apontar para o projeto do Unity, o PipaVerse-Web nem tools/ue."); sys.exit(3)
    ARQ = {"Cauda": os.path.join(COPIA, "CaudaFisica.cs"), "Teste": os.path.join(COPIA, "t26_teste.cs")}
    ANTES = os.path.join(COPIA, "antes_b31"); TRAVA = os.path.join(COPIA, "dono.txt")
REG = os.path.join(ANTES, "b31_md5.json")


def guarda(k): return os.path.join(ANTES, os.path.basename(ARQ[k])[:-3] + "_2026-11-25_antes_b31.cs")


# ------------------------------------------------------------------------------------------------ trechos: (âncora, modo, texto)
# modo: "apos" = acrescenta logo depois da âncora; "antes" = acrescenta logo antes; "troca" = substitui a âncora. Cada âncora bate 1 vez.
CAUDA = [
 ("public bool[] deitado, levanta; public float[] semApoio, bloqueio, rUso, face; public Vector3[] nL, nAplic;", "apos", r"""
            /// <summary>25/11/2026 (T26 b31): raio MEDIDO na pele por osso (0 = sem medida: vale o raio do b19), raio usado no quadro
            /// anterior, o apoio do osso (ponto, normal — zero = sem apoio — e se a fita deitada cabe nele), o aviso de levantar do
            /// quadro anterior e a pose (deste osso e dos dois vizinhos) em que a medida foi feita; gid0 = nº do 1º osso na lista geral.</summary>
            public float[] rMed, rAnt; public Vector3[] apP, apN, pMed; public bool[] apOk, levAnt; public Quaternion[] qMed; public int gid0;
            /// <summary>25/11/2026 (T26 b31): osso sem lugar para a fita deitada inteira (pé de parede, degrau ao lado) — as faces ao lado
            /// achadas rente ao apoio (até 4 por osso: ponto e normal), quantas são, e o empurrão (m) que tira a pele medida de dentro
            /// de uma face, aplicado no quadro seguinte sem dar velocidade.</summary>
            public Vector3[] latP, latN, empurra; public int[] nLat;"""),
 ("class Larguras { public float[] meia, esp; public Vector3[] eixo; public float[][] espK; public float[][] alcK, rigK, misK; public Vector3[][] eixoK; }", "troca",
  r"""class Larguras { public float[] meia, esp; public Vector3[] eixo; public float[][] espK; public float[][] alcK, rigK, misK; public Vector3[][] eixoK;
            /// <summary>25/11/2026 (T26 b31): a pele para medir no jogo — 1º osso de cada cadeia na lista geral; por vértice, 4 influências
            /// (osso na lista geral ou −1, peso, afastamento no espaço do osso em repouso); por osso, os vértices em que ele pesa > 1%.</summary>
            public int[] ini, vI; public int[][] vDe; public float[] vP; public Vector3[] vD; }
        Larguras medida; Vector3[] gP, gNl; Quaternion[] gR; float[] gH; int orcamento;   // 25/11/2026 (T26 b31)"""),
 ("ch.podeDeitar[k] = tem && ch.eixoK[k] != Vector3.zero && ch.largoK[k] - ch.finoRK[k] > 0.01f;", "troca",
  "ch.podeDeitar[k] = tem && ch.eixoK[k] != Vector3.zero;   // 25/11/2026 (T26 b31): deita mesmo sem diferença largo/fino — o raio do osso apoiado é o MEDIDO"),
 ("ch.meia = lg.meia[c]; ch.esp = lg.esp[c]; ch.largK = lg.eixo[c];", "apos", " ch.gid0 = lg.ini != null ? lg.ini[c] : 0; medida = lg;   // 25/11/2026 (T26 b31)"),
 ("            lg.alcK = new float[nc][]; lg.rigK = new float[nc][]; lg.misK = new float[nc][]; lg.eixoK = new Vector3[nc][];", "antes",
  r"""            // 25/11/2026 (T26 b31): guarda a pele para medir no jogo — por vértice as 4 influências (osso, peso, afastamento no espaço
            // do osso em repouso) e, por osso, os vértices em que ele pesa mais de 1%
            lg.ini = ini; lg.vI = vI.ToArray(); lg.vP = vP.ToArray(); lg.vD = new Vector3[4 * nv];
            var qInv = new Quaternion[tot]; var listas = new List<int>[tot];
            for (int c = 0; c < nc; c++)
            {
                var os = cadeias[c].conjuntos[0];
                for (int k = 0; k < os.Length; k++) { qInv[ini[c] + k] = Quaternion.Inverse(os[k].rotation); listas[ini[c] + k] = new List<int>(); }
            }
            for (int v = 0; v < nv; v++)
                for (int j = 0; j < 4; j++)
                {
                    int id = vI[4 * v + j]; if (id < 0) continue;
                    lg.vD[4 * v + j] = qInv[id] * (vW[v] - pos[id]);
                    if (vP[4 * v + j] > 0.01f) listas[id].Add(v);
                }
            lg.vDe = new int[tot][]; for (int g = 0; g < tot; g++) lg.vDe[g] = listas[g].ToArray();
"""),
 ("public static int custoQuadros, custoConsultas, custoDeitados;", "apos", r""" public static int custoMedidas;   // b31: medidas da pele
        /// <summary>25/11/2026 (T26 b31): prova de que a medida da pele agiu — por osso e por quadro, em que porta do MedirPele ele parou:
        /// 0 sem apoio ao alcance, 1 só conferido e empurrado (sem lugar, de pé, avisando levantar ou outro plano: raio do b19),
        /// 4 sem vértices, 5 parado (já medido), 6 sem vez no quadro, 7 RAIO MEDIDO, 9 medidas contra face ao lado; 8 = chamada que
        /// saiu sem dados da pele (2 e 3 não são usados). O teste lê e zera.</summary>
        public static readonly int[] portaMed = new int[10];"""),
 ("        void Reiniciar()", "antes", r"""        // ------------------------------------------------------------ 25/11/2026 (T26 b31): o raio do osso apoiado é MEDIDO na pele
        /// <summary>Menor raio (m) de um osso apoiado; medidas da pele por quadro, no máximo, por cauda.</summary>
        const float RAIO_MIN = 0.005f; const int MED_POR_QUADRO = 6;

        /// <summary>Meia-espessura (m) da caixa de "cabe" enquanto o osso não tem raio medido: rente ao apoio. A caixa do b19 usava
        /// o fino rígido (até 165 mm = caixa de 33 cm de altura), que esbarra em qualquer coisa perto e deixava o osso "sem lugar".</summary>
        const float ESP_CABE = 0.024f;

        /// <summary>25/11/2026 (T26 b31): altura (m) acima do plano (P0, N) do vértice mais baixo da lista <paramref name="vs"/> na pose
        /// que vai ser desenhada, só entre os vértices acima de <paramref name="acimaDe"/>; <paramref name="qual"/> = o vértice (−1 = nenhum).</summary>
        float Sobra(int[] vs, Larguras lg, int tot, Vector3 N, Vector3 P0, float acimaDe, out int qual)
        {
            for (int g = 0; g < tot; g++) { gH[g] = Vector3.Dot(N, gP[g] - P0); gNl[g] = Quaternion.Inverse(gR[g]) * N; }
            float sobra = float.MaxValue; qual = -1;
            for (int a = 0; a < vs.Length; a++)
            {
                int v4 = 4 * vs[a]; float alt = 0f;
                for (int j = 0; j < 4; j++) { int id = lg.vI[v4 + j]; if (id >= 0) alt += lg.vP[v4 + j] * (gH[id] + Vector3.Dot(gNl[id], lg.vD[v4 + j])); }
                if (alt < sobra && alt > acimaDe) { sobra = alt; qual = vs[a]; }
            }
            return sobra;
        }

        /// <summary>25/11/2026 (T26 b31): como <see cref="Sobra"/>, mas um vértice ABAIXO do plano só vale se a face existe ali (1 raio
        /// de 6 cm de cima para baixo no lugar dele): vértice além da borda (fita pendurada na beira da laje, fim da parede) não
        /// conta, senão o osso da beira seria levantado. Até 3 vértices conferidos; sem nenhum vértice válido devolve PELE.</summary>
        float SobraSolida(int[] vs, Larguras lg, int tot, Vector3 N, Vector3 P0)
        {
            float lim = float.NegativeInfinity, s = PELE;
            for (int t = 0; t < 4; t++)
            {
                s = Sobra(vs, lg, tot, N, P0, lim, out int q);
                if (q < 0) return PELE;
                if (s >= -0.001f || t == 3) return s;
                Vector3 w = Vector3.zero; int v4 = 4 * q;
                for (int j = 0; j < 4; j++) { int id = lg.vI[v4 + j]; if (id >= 0) w += lg.vP[v4 + j] * (gP[id] + gR[id] * lg.vD[v4 + j]); }
                custoConsultas++;
                if (Physics.Raycast(w + N * (0.05f - s), -N, 0.06f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) return s;
                lim = s + 0.003f;
            }
            return s;
        }

        /// <summary>25/11/2026 (T26 b31): o osso tem apoio mas a fita deitada inteira não cabe (algo rente ao apoio dentro da largura):
        /// acha as faces ao lado com 4 raios rentes ao apoio (para os dois lados da largura e do comprimento) e guarda ponto e normal.
        /// Devolve se achou e se elas não estão dos dois lados (corredor mais estreito que a fita: aí vale a regra do b19).</summary>
        bool Laterais(Cadeia ch, int k, Vector3 pt, Vector3 nS, Vector3 dP)
        {
            var D = dP.normalized; var W = Vector3.Cross(nS, D); var o = pt + nS * (PELE + 0.006f);
            float alc = ch.largoK[k] + PELE + 0.02f; int c = 0;
            for (int i = 0; i < 4; i++)
            {
                var d = i == 0 ? W : i == 1 ? -W : i == 2 ? D : -D;
                custoConsultas++;
                if (!Physics.Raycast(o, d, out var hl, alc, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) continue;
                for (int j = 0; j < c; j++) if (Vector3.Dot(ch.latN[4 * k + j], hl.normal) < -0.5f) { ch.nLat[k] = 0; return false; }
                ch.latP[4 * k + c] = hl.point; ch.latN[4 * k + c] = hl.normal; c++;
            }
            ch.nLat[k] = c; return c > 0;
        }

        /// <summary>25/11/2026 (T26 b31): o osso <paramref name="k"/> e os dois vizinhos estão na pose em que ele foi medido.</summary>
        static bool Parado(Cadeia ch, int k, int n)
        {
            for (int i = 0; i < 3; i++)
            {
                int j = i == 0 ? k : i == 1 ? k - 1 : k + 1; if (j < 0 || j >= n) continue;
                if ((ch.p[j] - ch.pMed[3 * k + i]).sqrMagnitude > 2.5e-7f || Mathf.Abs(Quaternion.Dot(ch.rw[j], ch.qMed[3 * k + i])) < 0.999999f) return false;
            }
            return true;
        }

        /// <summary>
        /// 25/11/2026 (T26 b31, Eduardo: a fita caída "flutua"): para cada osso com apoio onde a fita deitada cabe e com a orientação
        /// deitada já calculada nesse apoio, mede com os pesos da pele (vértice = soma p_j · (osso_j + R_j · d_j), a pose que vai ser
        /// desenhada) a altura do vértice mais baixo em que o osso pesa mais de 1% acima do plano do apoio, e guarda o raio que deixa
        /// esse vértice a PELE (4 mm) do apoio: raio = altura do osso − altura do vértice + 4 mm. Só contas (nenhuma consulta de
        /// física). Como TODO vértice do osso fica com pelo menos essa sobra, os ossos podem descer juntos sem a pele passar do plano
        /// (deitados, a altura do vértice é a soma p_j · altura do osso_j + constante). Osso parado desde a última medida não mede de novo.
        /// </summary>
        void MedirPele(Cadeia ch)
        {
            int n = ch.p.Length; var lg = medida;
            if (lg == null || lg.vDe == null || ch.rMed == null || ch.deitado == null || ch.rMed.Length != n || ch.nAplic == null || ch.nAplic.Length != n || ch.rw == null || n < 2) { portaMed[8]++; return; }
            int tot = lg.vDe.Length; if (ch.gid0 + n > tot) { portaMed[8]++; return; }
            if (gP == null || gP.Length != tot)
            {
                gP = new Vector3[tot]; gR = new Quaternion[tot]; gH = new float[tot]; gNl = new Vector3[tot];
                for (int g = 0; g < tot; g++) gR[g] = Quaternion.identity;
                foreach (var c2 in cadeias)
                    for (int k2 = 0; k2 < c2.p.Length && c2.gid0 + k2 < tot; k2++)
                    {
                        gP[c2.gid0 + k2] = c2.p[k2];
                        if (c2.rw != null && k2 < c2.rw.Length && (c2.rw[k2].x != 0f || c2.rw[k2].y != 0f || c2.rw[k2].z != 0f || c2.rw[k2].w != 0f)) gR[c2.gid0 + k2] = c2.rw[k2];
                    }
            }
            for (int k2 = 0; k2 < n; k2++) { gP[ch.gid0 + k2] = ch.p[k2]; gR[ch.gid0 + k2] = ch.rw[k2]; }
            if (!ch.perto) return;
            int k0 = quadro % (n - 1);
            for (int i = 0; i < n - 1; i++)
            {
                int k = 1 + (k0 + i) % (n - 1);
                if (ch.apN[k] == Vector3.zero) { portaMed[0]++; ch.rMed[k] = 0f; continue; }   // sem apoio ao alcance: no ar
                // sem as condições do raio medido (sem lugar, avisando levantar, de pé, outro plano): fica o raio do b19, mas a pele é
                // conferida do mesmo jeito e, se passou dos 4 mm do apoio, o osso é empurrado para fora (nunca fica dentro)
                bool soSobe = !ch.apOk[k] || ch.levanta[k] || ch.nAplic[k] == Vector3.zero || Vector3.Dot(ch.nAplic[k], ch.apN[k]) <= MESMO_PLANO;
                if (soSobe) ch.rMed[k] = 0f;
                var vs = lg.vDe[ch.gid0 + k]; if (vs.Length == 0) { portaMed[4]++; ch.rMed[k] = 0f; continue; }
                if ((soSobe || ch.rMed[k] > 0f) && Parado(ch, k, n)) { portaMed[5]++; continue; }
                if (orcamento <= 0) { portaMed[6]++; continue; }   // sem vez neste quadro: fica com o raio que tinha (a ordem roda a cada quadro)
                orcamento--; custoMedidas++;
                Vector3 N = ch.apN[k], P0 = ch.apP[k];
                float sobra = SobraSolida(vs, lg, tot, N, P0); var emp = Vector3.zero;
                if (soSobe) { portaMed[1]++; if (sobra < PELE) emp = N * Mathf.Min(PELE - sobra, ch.largoK[k]); }
                else
                {
                    portaMed[7]++;
                    ch.rMed[k] = Mathf.Clamp(Vector3.Dot(N, ch.p[k] - P0) - sobra + PELE, RAIO_MIN, ch.largoK[k]);
                    for (int j3 = 0; j3 < ch.nLat[k]; j3++)
                    {   // face ao lado (pé de parede, degrau): a pele que chegou a menos de 4 mm dela empurra o osso para longe da face
                        float s2 = SobraSolida(vs, lg, tot, ch.latN[4 * k + j3], ch.latP[4 * k + j3]); portaMed[9]++;
                        if (s2 < PELE) emp += ch.latN[4 * k + j3] * Mathf.Min(PELE - s2, ch.largoK[k]);
                    }
                }
                ch.empurra[k] = emp;
                for (int i2 = 0; i2 < 3; i2++)
                {
                    int j2 = i2 == 0 ? k : i2 == 1 ? k - 1 : k + 1;
                    if (j2 >= 0 && j2 < n) { ch.pMed[3 * k + i2] = ch.p[j2]; ch.qMed[3 * k + i2] = ch.rw[j2]; }
                }
            }
        }

        /// <summary>
        /// 25/11/2026 (T26 b31, só para o teste): pouso por osso. Recebe a folga de <see cref="FolgaPorTrecho"/>; para cada osso (a
        /// raiz não conta: é da pipa) diz se há superfície EMBAIXO a até <paramref name="alcance"/> m (raio para baixo ou contra a
        /// normal em que deita). Com apoio: a folga entra em <paramref name="comApoio"/> (e, se passa de 8 mm, uma linha "ALTO" com
        /// raio usado/medido/b19). Sem apoio: linha "PENDURADO" (fora da conta). Devolve o nº de pendurados.
        /// </summary>
        /// <remarks>b31: o apoio achado só contra a normal em que o osso deita, com essa normal quase horizontal (y &lt;= 0,5), é PAREDE
        /// (fita pendurada encostada): vai para <paramref name="naParede"/> e sai da conta do pouso (linha "PAREDE" se a pele passa
        /// de 8 mm). <paramref name="medidos"/> = ossos desta cauda com raio MEDIDO na pele neste instante.</remarks>
        public int PousoB31(float[] folga, float alcance, List<float> comApoio, List<float> naParede, List<string> linhas, out int medidos)
        {
            Preparar(); medidos = 0;
            int g = 0, pend = 0, alto = 0, tem = 0, nPar = 0; int mask = Tri.MascaraCenario; const QueryTriggerInteraction QT = QueryTriggerInteraction.Ignore;
            var ci = System.Globalization.CultureInfo.InvariantCulture;
            foreach (var ch in cadeias)
            {
                int n = ch.p.Length; string nome = ch.conjuntos[0][0].name.Substring(0, 3);
                bool temEst = ch.deitado != null && ch.deitado.Length == n && ch.rMed != null && ch.rMed.Length == n;
                for (int k = 0; k < n; k++, g++)
                {
                    if (k == 0 || folga == null || g >= folga.Length || folga[g] < 0f) continue;
                    var nl = temEst ? ch.nL[k] : Vector3.zero; var p = ch.p[k];
                    if (temEst && ch.rMed[k] > 0f) medidos++;
                    bool ap = Physics.Raycast(p, Vector3.down, out var h, alcance, mask, QT), parede = false;
                    if (!ap && nl != Vector3.zero && Physics.Raycast(p, -nl, out h, alcance, mask, QT)) { ap = true; parede = nl.y <= 0.5f; }
                    if (!ap)
                    {
                        pend++;
                        linhas.Add(string.Format(ci, "PENDURADO {0}_{1:00} p=({2:0.00},{3:0.00},{4:0.00}) sem superfície a {5:0} mm embaixo; pele a {6:0} mm do cenário", nome, k, p.x, p.y, p.z, alcance * 1000f, folga[g] * 1000f));
                        continue;
                    }
                    if (parede) { nPar++; naParede.Add(folga[g]); } else { tem++; comApoio.Add(folga[g]); }
                    if (folga[g] <= 0.008f) continue;
                    if (!parede) alto++;
                    linhas.Add(string.Format(ci, (parede ? "PAREDE " : "ALTO ") + "{0}_{1:00} p=({2:0.00},{3:0.00},{4:0.00}) pele a {5:0} mm; osso a {6:0} mm do apoio (n y {7:0.00}); raio usado {8:0} medido {9:0} largo {10:0} fino {11:0}; {12}/{13}; cabe={14} levanta={15} bloq={16:0.00}s semApoio={17:0.00}s",
                        nome, k, p.x, p.y, p.z, folga[g] * 1000f, h.distance * 1000f, h.normal.y, temEst ? ch.rUso[k] * 1000f : -1f, temEst ? ch.rMed[k] * 1000f : -1f, ch.largoK != null ? ch.largoK[k] * 1000f : -1f, ch.finoK != null ? ch.finoK[k] * 1000f : -1f,
                        temEst && ch.deitado[k] ? "FINO" : "LARGO", temEst && ch.nAplic[k] != Vector3.zero ? "deitada" : "de-pé", temEst && ch.apOk[k] ? "s" : "n", temEst && ch.levanta[k] ? "s" : "n", temEst ? ch.bloqueio[k] : 0f, temEst ? ch.semApoio[k] : 0f));
                }
            }
            linhas.Add(string.Format(ci, "pouso: {0} ossos com apoio a <= {1:0} mm embaixo, {2} deles com a pele a <= 8 mm, {3} altos; {4} pendurados (fora da conta); {5} encostados em parede (fora da conta); ossos com raio MEDIDO na pele: {6}", tem, alcance * 1000f, tem - alto, alto, pend, nPar, medidos));
            return pend;
        }

"""),
 ("long tk0 = System.Diagnostics.Stopwatch.GetTimestamp();   // 24/11/2026 (T26 b19): custo medido", "apos",
  "\n            orcamento = MED_POR_QUADRO;   // 25/11/2026 (T26 b31): vez das medidas da pele deste quadro (no b28 esta atribuição caiu DENTRO do comentário da linha de cima e nunca rodou)"),
 ("ch.rUso = new float[n]; ch.face = new float[n]; ch.nL = new Vector3[n]; ch.nAplic = new Vector3[n];", "apos", r"""
                ch.rMed = new float[n]; ch.rAnt = new float[n]; ch.apP = new Vector3[n]; ch.apN = new Vector3[n]; ch.apOk = new bool[n]; ch.levAnt = new bool[n];   // b31
                ch.pMed = new Vector3[3 * n]; ch.qMed = new Quaternion[3 * n];
                ch.latP = new Vector3[4 * n]; ch.latN = new Vector3[4 * n]; ch.empurra = new Vector3[n]; ch.nLat = new int[n];"""),
 ("ch.rUso[k] = !ch.deitado[k] ? ch.largoK[k] : k == 1 ? ch.finoRK[k] : ch.finoK[k];   // o 1º osso é vizinho da raiz (da pipa): fino rígido", "apos", r"""
                // 25/11/2026 (T26 b31): com apoio onde a fita cabe, vale o raio MEDIDO na pele (o osso desce até a pele ficar a 4 mm do
                // apoio). Aviso de levantar que mudou (neste osso ou num vizinho) ou apoio perdido: a medida cai e volta o raio do b19.
                // (b31: o aviso de levantar de um vizinho NÃO derruba mais a medida — voltar ao raio largo por 1 quadro jogava o osso
                // 13 cm para cima e a corrente ficava pulando; a medida do quadro seguinte já vê a pose nova e sobe só o que falta.)
                if (!ch.apOk[k]) ch.rMed[k] = 0f;
                // a pele medida a menos de 4 mm de uma face (apoio sem lugar, parede ao lado): o osso é EMPURRADO para fora, sem ganhar velocidade
                if (ch.empurra[k] != Vector3.zero) { ch.p[k] += ch.empurra[k]; ch.prev[k] += ch.empurra[k]; ch.ok[k] = ch.p[k]; ch.empurra[k] = Vector3.zero; }
                if (ch.rMed[k] > 0f) ch.rUso[k] = Mathf.Min(ch.rMed[k], ch.largoK[k]);
                // raio que cresce com o osso baixo: o osso SOBE na hora pela normal do apoio (a varredura do Solida começaria tocando —
                // varredura cega — e não tiraria o osso de lá)
                if (ch.rAnt[k] > 0f && ch.rUso[k] > ch.rAnt[k] + 1e-4f && ch.apN[k] != Vector3.zero)
                {
                    float falta = ch.rUso[k] + 0.001f - Vector3.Dot(ch.apN[k], ch.p[k] - ch.apP[k]);
                    if (falta > 0f) { var sobe = ch.apN[k] * Mathf.Min(falta, ch.largoK[k]); ch.p[k] += sobe; ch.prev[k] += sobe; ch.ok[k] = ch.p[k]; }
                }
                ch.rAnt[k] = ch.rUso[k];"""),
 ("ch.perto = ParedeCauda.Solida(ch.p, ch.prev, ch.ok, ch.cn, n, rc, PERTO_APOIO, ch.rUso, ch.comp);", "antes",
  "for (int k = 0; k < n; k++) ch.levAnt[k] = ch.levanta[k];   // b31: o aviso deste quadro vira o \"anterior\"\n            "),
 ("for (int k = 0; k < n; k++) { ch.deitado[k] = ch.levanta[k] = false; ch.semApoio[k] = 0f; ch.nL[k] = ch.nAplic[k] = Vector3.zero; }", "troca",
  "for (int k = 0; k < n; k++) { ch.deitado[k] = ch.levanta[k] = false; ch.semApoio[k] = 0f; ch.nL[k] = ch.nAplic[k] = Vector3.zero; ch.apOk[k] = false; ch.apN[k] = Vector3.zero; ch.rMed[k] = 0f; ch.nLat[k] = 0; ch.empurra[k] = Vector3.zero; }"),
 ("if (ch.bloqueio[k] > 0f) ch.bloqueio[k] -= dt;", "apos", "\n                ch.apOk[k] = false; ch.apN[k] = Vector3.zero; ch.nLat[k] = 0; bool lat = false;   // b31: o apoio é o deste quadro; lat = sem lugar para a fita inteira, mas com a face ao lado achada"),
 ("float rT = Mathf.Max(0.002f, ch.finoRK[k] - PELE), m = ch.largoK[k] - PELE,", "troca",
  "float rT = Mathf.Max(0.002f, (ch.rMed[k] > 0f ? ch.rMed[k] : Mathf.Min(ch.finoRK[k], ESP_CABE)) - PELE), m = ch.largoK[k] - PELE,"),
 ("quer = !cabe && !baixo;", "troca", "quer = !cabe && !baixo && !lat;"),
 ("// assenta: o osso deitado que ficou acima do raio dele desce até o apoio (no máximo 2 cm por quadro), sem ganhar velocidade", "antes",
  "if (!cabe && dP.sqrMagnitude > 0.25f * dir.sqrMagnitude) lat = Laterais(ch, k, h.point, nS, dP);   // 25/11/2026 (T26 b31): sem lugar para a fita inteira: acha a face ao lado\n                        "
  "ch.apP[k] = h.point; ch.apN[k] = nS; ch.apOk[k] = cabe || lat;   // 25/11/2026 (T26 b31): o apoio deste quadro (ponto, normal; a fita deita nele)\n                        "),
 ("if (ch.deitado[k] && cabe && h.distance > ch.rUso[k] + 0.002f)", "troca", "if ((ch.deitado[k] || ch.rMed[k] > 0f) && (cabe || lat) && h.distance > ch.rUso[k] + 0.002f)   // b31: também o osso de raio medido"),
 ("for (int s = 0; s < ch.conjuntos.Count; s++)", "antes", "MedirPele(ch);   // 25/11/2026 (T26 b31): raio do osso apoiado para o próximo quadro, medido na pose que vai ser desenhada\n            "),
]

TESTE = [
 ("static int naoDesenhado; static readonly List<float> folgasB19 = new List<float>();", "apos",
  " static readonly List<float> pousoB31 = new List<float>(), paredeB31 = new List<float>(); static int pendB31, medidosB31; static float penColB31, penMalhaB31;   // 25/11 b31"),
 ("naoDesenhado = 0; folgasB19.Clear();", "apos", " pousoB31.Clear(); paredeB31.Clear(); pendB31 = medidosB31 = 0; penColB31 = penMalhaB31 = 0f; PipaVerse.CaudaFisica.custoMedidas = 0; System.Array.Clear(PipaVerse.CaudaFisica.portaMed, 0, PipaVerse.CaudaFisica.portaMed.Length);"),
 ("folgasB19.AddRange(fg.Where(x => x >= 0f)); }", "apos", r"""
      // 25/11 b31: pouso por osso — só os ossos com superfície embaixo (<= 0,3 m) entram na conta; os pendurados são listados à parte
      if (cfF != null && fg.Length > 0) { var lb31 = new List<string>(); pendB31 += cfF.PousoB31(fg, 0.3f, pousoB31, paredeB31, lb31, out int med31); medidosB31 += med31; foreach (var s28 in lb31) L($"    {c.id} b31 {s28}"); }
      penColB31 = Mathf.Max(penColB31, (float)pca); penMalhaB31 = Mathf.Max(penMalhaB31, (float)vca);"""),
 ("ossos deitados por quadro\");", "apos", r"""
      int nA28 = pousoB31.Count, nOk28 = pousoB31.Count(x => x <= 0.008f); float pc28 = nA28 > 0 ? 100f * nOk28 / nA28 : 0f, pior28 = nA28 > 0 ? pousoB31.Max() * 1000f : 0f;
      bool passa28 = nA28 > 0 && penColB31 <= 0.0005f && penMalhaB31 <= 0.0005f && nOk28 >= 0.95f * nA28;
      L($"RESUMO b31 fita: penetração máx no colisor {penColB31 * 1000f:0.0} mm, na malha desenhada {penMalhaB31 * 1000f:0.0} mm; ossos com apoio embaixo (<= 0,3 m): {nA28}, com a pele a <= 8 mm: {nOk28} ({pc28:0.0}%), pior folga {pior28:0} mm; pendurados/vão (fora da conta, listados por caso): {pendB31}; medidas da pele por quadro: {PipaVerse.CaudaFisica.custoMedidas / (float)q:0.00}");
      var pm31 = PipaVerse.CaudaFisica.portaMed; bool agiu31 = PipaVerse.CaudaFisica.custoMedidas > 0 && medidosB31 > 0;
      L($"RESUMO b31 caminho novo: medidas da pele {PipaVerse.CaudaFisica.custoMedidas} em {q} quadros; ossos com raio MEDIDO na pele no pouso (soma dos casos M): {medidosB31}; portas por osso e quadro: sem apoio ao alcance {pm31[0]}, só conferido/empurrado (raio do b19) {pm31[1]}, sem vértices {pm31[4]}, parado já medido {pm31[5]}, sem vez no quadro {pm31[6]}, RAIO MEDIDO {pm31[7]}, medidas contra face ao lado {pm31[9]}, sem dados da pele {pm31[8]}");
      int nPar31 = paredeB31.Count, nParOk31 = paredeB31.Count(x => x <= 0.008f);
      L($"RESUMO b31 as duas contas: (A, a do VEREDITO = superfície EMBAIXO a <= 0,3 m) {nA28} ossos, {nOk28} a <= 8 mm = {pc28:0.0}% | (B, contando também os {nPar31} encostados só em parede, {nParOk31} deles a <= 8 mm) {nA28 + nPar31} ossos, {nOk28 + nParOk31} a <= 8 mm = {(nA28 + nPar31 > 0 ? 100f * (nOk28 + nParOk31) / (nA28 + nPar31) : 0f):0.0}%");
      L("VEREDITO b31: " + (!agiu31 ? "CAMINHO NOVO NÃO AGIU (0 medidas da pele ou 0 ossos com raio medido) — NÃO PASSA" : passa28 ? "PASSA" : "NÃO PASSA") + " (critério: 0 mm dentro no colisor e na malha desenhada, e >= 95% dos ossos com apoio embaixo, no chão, com a pele a <= 8 mm)");"""),
]
TRECHOS = {"Cauda": CAUDA, "Teste": TESTE}


def md5b(b): return hashlib.md5(b).hexdigest()
def ler(p): return io.open(p, "rb").read()


def exigir_trava():
    if COPIA is not None and not os.path.exists(TRAVA): return
    dono = io.open(TRAVA, encoding="utf-8", errors="replace").read() if os.path.exists(TRAVA) else None
    if dono is None or not ("RODADA" in dono or "T26" in dono):
        print("RECUSADO: --%s sem a trava do Unity desta tarefa (%s %s). Nada foi gravado." % (MODO, TRAVA, "não existe" if dono is None else "é de outro dono: " + dono.strip()[:80]))
        sys.exit(3)


def novos():
    """Devolve {k: bytes novos}: a base desta pasta (md5 conferido) + os trechos, cada âncora batendo exatamente 1 vez."""
    out = {}; ruim = []
    for k in ("Cauda", "Teste"):
        bruto = ler(BASE[k]).replace(b"\r\n", b"\n") if os.path.exists(BASE[k]) else None
        if bruto is None or b"\r" in bruto or md5b(bruto) != MD5_BASE[k]: print("ERRO: a base %s não existe ou não tem o md5 %s (conteúdo com fim de linha LF). Nada foi gravado." % (BASE[k], MD5_BASE[k])); sys.exit(1)
        nl = NL[k]; s = bruto.decode("utf-8").replace("\n", nl)
        for i, (anc, modo, txt) in enumerate(TRECHOS[k]):
            n = s.count(anc)
            if n != 1: ruim.append("%s trecho %d: a âncora bate %d vez(es): %s" % (k, i + 1, n, anc[:90])); continue
            t = txt.replace("\r\n", "\n").replace("\n", nl)
            # b31: o trecho não pode cair DENTRO de um comentário de linha (foi o defeito do b28: código acrescentado depois de um
            # "//" da âncora nunca rodou e compilou sem erro), nem comentar o resto da linha com o "//" dele
            pos = s.index(anc); ini_linha = s.rfind("\n", 0, pos) + 1
            antes_txt = s[ini_linha:pos] + (anc if modo == "apos" else "")
            fim = pos + len(anc); fim_linha = s.find("\n", fim); fim_linha = len(s) if fim_linha < 0 else fim_linha
            resto = (anc if modo == "antes" else "") + s[fim:fim_linha]
            if "//" in antes_txt and not t.startswith(nl): ruim.append("%s trecho %d: cairia DENTRO do comentário da linha da âncora: %s" % (k, i + 1, anc[:90])); continue
            if "//" in t.split(nl)[-1] and resto.strip("\r\n \t"): ruim.append("%s trecho %d: o comentário do trecho comentaria o resto da linha: %s" % (k, i + 1, anc[:90])); continue
            s = s.replace(anc, anc + t if modo == "apos" else t + anc if modo == "antes" else t)
        out[k] = s.encode("utf-8")
    if ruim:
        for r in ruim: print("NAO CASA: " + r)
        print("Nada foi gravado."); sys.exit(1)
    return out


def main():
    for k in ARQ:
        if not os.path.exists(ARQ[k]): print("ERRO: falta %s. Nada foi gravado." % ARQ[k]); sys.exit(1)
    atual = {k: md5b(ler(ARQ[k])) for k in ARQ}
    if MODO == "desfazer":
        exigir_trava()
        if not os.path.exists(REG): print("nada a desfazer: %s não existe (o --aplicar não rodou aqui)" % REG); sys.exit(1)
        r = json.load(io.open(REG, encoding="utf-8"))
        for k in ARQ:   # tudo ou nada
            if atual[k] == r[k]["antes"]: continue
            if atual[k] != r[k]["depois"]: print("RECUSADO (tudo ou nada): %s mudou depois do --aplicar (md5 %s, esperado %s). Nada foi gravado." % (ARQ[k], atual[k], r[k]["depois"])); sys.exit(3)
            if not os.path.exists(guarda(k)) or md5b(ler(guarda(k))) != r[k]["antes"]: print("RECUSADO: a cópia de antes de %s não confere. Nada foi gravado." % ARQ[k]); sys.exit(3)
        for k in ARQ:
            if atual[k] != r[k]["antes"]: io.open(ARQ[k], "wb").write(ler(guarda(k)))
            print("desfeito %s -> md5 %s (%s)" % (ARQ[k], md5b(ler(ARQ[k])), "igual ao de antes" if md5b(ler(ARQ[k])) == r[k]["antes"] else "DIFERENTE"))
        ok = all(md5b(ler(ARQ[k])) == r[k]["antes"] for k in ARQ)
        if ok: os.remove(REG)
        sys.exit(0 if ok else 1)
    out = novos(); dep = {k: md5b(out[k]) for k in ARQ}
    if all(atual[k] == dep[k] for k in ARQ): print("JA APLICADO: os 2 arquivos já têm o b31 (Cauda %s, Teste %s). Nada foi gravado." % (dep["Cauda"], dep["Teste"])); sys.exit(3)
    ruim = [k for k in ARQ if atual[k] != ESPERADO[k]]
    if ruim:
        for k in ruim: print("RECUSADO: %s tem md5 %s; o b31 só entra sobre %s (%s). Nada foi gravado." % (ARQ[k], atual[k], ESPERADO[k],
                             "CaudaFisica.cs ORIGINAL, sem o b19 fita" if k == "Cauda" else "t26_teste.cs com laço + corpo, sem o b19 fita/lote/fotos"))
        sys.exit(3)
    if MODO == "conferir":
        print("ok: %d + %d trechos batem 1 vez sobre a base (nada gravado)" % (len(CAUDA), len(TESTE)))
        for k in ARQ: print("   %-6s md5 %s -> ficaria %s  %s" % (k, atual[k], dep[k], ARQ[k]))
        sys.exit(0)
    exigir_trava()
    if os.path.exists(REG): print("RECUSADO: %s já existe (um --aplicar anterior não foi desfeito). Nada foi gravado." % REG); sys.exit(3)
    os.makedirs(ANTES, exist_ok=True); reg = {}
    for k in ARQ:
        io.open(guarda(k), "wb").write(ler(ARQ[k]))
        if md5b(ler(guarda(k))) != atual[k]: print("cópia de antes não confere: " + guarda(k)); sys.exit(1)
        reg[k] = {"arquivo": ARQ[k], "antes": atual[k], "depois": dep[k]}
    json.dump(reg, io.open(REG, "w", encoding="utf-8"), indent=1)
    for k in ARQ:
        io.open(ARQ[k], "wb").write(out[k]); print("gravado %s  md5 %s (antes %s)" % (ARQ[k], md5b(ler(ARQ[k])), reg[k]["antes"]))
    sys.exit(0)


if __name__ == "__main__":
    main()
