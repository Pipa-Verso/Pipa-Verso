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
  - Amostras da malha: os vértices extremos do laço (~1200 direções) e, na cauda do modelo, os de cada osso (~226 direções) de TODAS
    as malhas com pele de TODOS os LODs, com os pesos da pele (a posição da amostra é a conta da pele: soma de peso × osso × lugar).
    Medidas na malha em repouso, 1 vez por modelo (cache).
  - Depois da rotação FINAL (com tremor/deitar), cada amostra é ligada ao centro por Linecast; se cruza o cenário, o ponto sai pela
    normal o que a amostra passou + folga (até 8 voltas); só anda se o trecho do ponto de cima até ele não cruza nada.
  - REVISÃO (REV_T26, 23/11): amostras em ~1200 direções (26 deixavam vértices sem conferir), conferência do que SOBROU depois de sair,
    laço conferido em TODOS os vértices (os extremos não veem a quina que entra no meio da asa), laço parado no lugar já conferido não
    é conferido de novo, laço que não tem para onde sair gira em volta da linha, laço perto do cenário não tremula, atrito (o ponto não acumula queda),
    1 CheckSphere por laço/osso antes das amostras (desempenho), fita: rotação recalculada depois de mexer no ponto (até 3 voltas),
    folga 1,5 mm no laço e 4 mm na fita. Só roda quando a
    corrente tem cenário perto (Solida devolveu true): pipa no céu não paga nada.
  - O teste (tools/ue/rs/t26_teste.cs) passa a pular renderizador com forceRenderingOff: é assim que o SetorCidade apaga o anel
    médio/longe quando o perto chega (SetorCidade.cs:75 e 84) — ex.: Medio_0_0/medio_0_0/LOD2_medio do caso 81 mm, que não é desenhado.

Uso (Unity FECHADO ou fora do Play, com a trava tools/.trava_unity):
    python aplicar.py --conferir   # SÓ LEITURA: confere que todos os trechos batem 1 vez e mostra o md5 dos 4 arquivos
    python aplicar.py --aplicar    # grava (antes copia o que está no disco AGORA para b18/antes/ e anota os md5 em antes/estado_b18.json)
    Sem argumento ou com argumento desconhecido (--help): só imprime o uso, código 2, nada gravado (24/11: "--help" tinha aplicado).
    --aplicar e --desfazer fora de --copia exigem tools/.trava_unity/dono.txt com RODADA_b18 ou T26 (senão código 3, nada gravado).
    python aplicar.py --desfazer   # devolve os 4 arquivos idênticos (md5 conferido); não sobrescreve arquivo que mudou depois do aplicar
    (qualquer um deles) --copia PASTA   # numa cópia dos 4 arquivos, sem tocar no Assets

REV4 (23/11, noite): a FITA passa a ser conferida em TODOS os vértices (13 116 sem repetir, dos 3 LODs), não em 765 amostras: a quina
  que entrava ENTRE duas amostras não era vista (simulação: até 17 mm em 30 de 84 casos). Para não pesar, cada grupo de ~10 vértices
  é dado por livre por uma bola sem cenário em volta do osso ou por 1 CheckCapsule (com prova, ver PiorPele); só o grupo que essas
  duas não provam recebe 1 Linecast por vértice. Cadeia parada na pose conferida limpa não é conferida de novo (0,5 s).

REV9 (24/11): dois MODOS (CaudaFisica.modo): 0 = raio largo; 1 = fino + repouso (osso encostado e quieto dorme: volta ao lugar provado,
  sem tremor, e não é conferido de novo) com promoção largo->fino aos poucos. O teste roda os dois e escreve o resumo por modo.
REV8 (24/11): lista de colisores próximos 1 vez por quadro por cadeia (OverlapSphereNonAlloc); raios por Collider.Raycast só nesses
  colisores; esfera/cápsula: triagem pela caixa dos colisores da lista, consulta de cena só quando alguma caixa toca.
REV7 (24/11, depois): a cápsula do osso vale SÓ como fase larga. O raio de colisão voltou a ser o da rev5 (a fita pousa pela pele
  fina, ~4 mm; na rev6 pousava a ~3 cm); só o osso "apertado" em vão mais estreito que a fita fica com raio largo.
REV6 (24/11): 1) CÁPSULA DO OSSO: todos os vértices de um osso cabem numa cápsula em volta do eixo dele (raio medido na malha + o
  desvio que os outros ossos da pele podem dar, calculado na pose atual); 1 CheckCapsule falso = o osso inteiro conferido. Para a
  cápsula caber encostada, o osso colide com raio = raio da cápsula + 3 cm. Só o osso cuja cápsula toca algo vai para a conferência
  por grupos/vértices da rev4. 2) POSE DE PARTIDA: depois do Reiniciar (teleporte), se a pose de repouso está MESMO atravessada (a conferência de todo quadro
  acha vértice dentro), a cadeia é recolocada osso a osso numa direção com a cápsula livre, ANTES de ser desenhada. 3) NADA É DESENHADO SEM PROVA: do Reiniciar
  até o 1º quadro em que a conferência fecha, as malhas da cauda ficam com forceRenderingOff (no máximo OCULTA_MAX quadros).
"""
import os, sys, io, shutil, json, hashlib

RAIZ = r"D:\Pipa Verse\Pipa-Verse"
S = os.path.join(RAIZ, r"PipaVerse-Unity63\Assets\PipaVerse\Scripts")
AQUI = os.path.dirname(os.path.abspath(__file__))
ANTES = os.path.join(AQUI, "antes")
TESTE = os.path.join(RAIZ, r"tools\ue\rs\t26_teste.cs")
# --copia PASTA: trabalha numa cópia (PASTA\Pipa.cs, CaudaFisica.cs, PipaParede.cs, t26_teste.cs; cópias de antes em PASTA\antes):
# é assim que a compilação fora do Unity e a prova do --desfazer são feitas sem tocar no Assets.
USO = """uso (um modo, e só um):
    python aplicar.py --conferir                 SÓ LEITURA: confere que todos os trechos batem 1 vez e mostra os md5
    python aplicar.py --aplicar                  GRAVA nos arquivos do projeto (exige a trava do Unity: tools/.trava_unity/dono.txt com RODADA_b18 ou T26)
    python aplicar.py --desfazer                 devolve os arquivos idênticos (md5); exige a mesma trava
    (qualquer um) --copia PASTA                  trabalha numa cópia dos 4 arquivos em PASTA, sem tocar no projeto (não exige trava)
Sem argumento, ou com argumento desconhecido (--help, -h, erro de digitação), NADA é gravado."""


def _modo(args):
    """Devolve (modo, pasta da cópia ou None); None se os argumentos não são exatamente um modo conhecido (+ --copia PASTA)."""
    modos = []; copia = None; i = 0
    while i < len(args):
        a = args[i]
        if a == "--copia":
            if i + 1 >= len(args) or args[i + 1].startswith("--") or copia is not None: return None
            copia = args[i + 1]; i += 2; continue
        if a in ("--conferir", "--aplicar", "--desfazer"): modos.append(a); i += 1; continue
        return None
    return (modos[0], copia) if len(modos) == 1 else None


_m = _modo(sys.argv[1:]) if __name__ == "__main__" else ("--conferir", None)
if _m is None:
    print(USO); sys.exit(2)
MODO, COPIA = _m
TRAVA = os.path.join(RAIZ, r"tools\.trava_unity\dono.txt")


def exigir_trava():
    """Gravar ou desfazer nos arquivos do projeto só com a trava do Unity em nome desta rodada."""
    if COPIA is not None: return
    dono = io.open(TRAVA, encoding="utf-8", errors="replace").read() if os.path.exists(TRAVA) else None
    if dono is None or not ("RODADA_b18" in dono or "T26" in dono):
        print("RECUSADO: %s sem a trava do Unity desta rodada (%s %s). Nada foi gravado." % (MODO, TRAVA, "não existe" if dono is None else "é de outro dono: " + dono.strip()[:80]))
        sys.exit(3)


if COPIA is not None:
    S = COPIA; ANTES = os.path.join(S, "antes"); TESTE = os.path.join(S, "t26_teste.cs")
ARQ = {
    "Pipa": os.path.join(S, "Pipa.cs"),
    "Cauda": os.path.join(S, "CaudaFisica.cs"),
    "Teste": TESTE,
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
                // 23/11/2026 (T26 b18): laço com cenário ao alcance da malha dele: não tremula e é conferido vértice a vértice
                bool junto = pertoR && (presoIdx <= 0 || i <= fim) && Physics.CheckSphere(points[i], RaioLaco(bows[i - 1]), Tri.MascaraCenario, QueryTriggerInteraction.Ignore);
                // o plástico tremula no vento
                float trem = junto ? 0f : (Mathf.Sin(tempo * 11f + i * 1.7f) * 28f + Mathf.Sin(tempo * 4.3f + i) * 12f) * tremK;
                var rotL = Quaternion.AngleAxis(trem, axisY) * Quaternion.LookRotation(axisZ, axisY);
                // o laço inteiro (vértices extremos da malha, na rotação final) fica fora do cenário: o ponto sai pela normal; se não
                // há para onde sair (fresta, quina fechada), o laço gira em volta da linha até caber
                var posL = points[i];
                if (!junto) limpoT[i] = 0f;
                else if (limpoT[i] > 0f && tempo - limpoT[i] < 0.5f && (points[i] - limpoP[i]).sqrMagnitude < 2.5e-7f && Quaternion.Angle(rotL, limpoR[i]) < 0.3f)
                { posL = limpoP[i]; rotL = limpoR[i]; }   // parado (menos de 0,5 mm e 0,3°) no lugar conferido há menos de 0,5 s: fica nele
                else
                {
                    var am = AmostrasLaco(bows[i - 1]); var escL = bows[i - 1].lossyScale;
                    var c0 = points[i]; var c1 = ParedeCauda.AmostrasFora(c0, rotL, escL, am, points[i - 1], 0.0015f, out float resto);
                    for (int g = 1; g <= 6 && resto > 0f; g++)
                        for (int sg = -1; sg <= 1 && resto > 0f; sg += 2)
                        {
                            var rot2 = Quaternion.AngleAxis(sg * g * 15f, axisY) * rotL;
                            var c2 = ParedeCauda.AmostrasFora(c0, rot2, escL, am, points[i - 1], 0.0015f, out float r2);
                            if (r2 < resto) { resto = r2; c1 = c2; rotL = rot2; }
                        }
                    if (c1 != c0) { prev[i] = Vector3.Lerp(prev[i] + (c1 - c0), c1, 0.8f); points[i] = c1; okR[i] = c1; obj.SetPosition(i, c1); }   // atrito: não acumula queda
                    posL = points[i]; limpoP[i] = posL; limpoR[i] = rotL; limpoT[i] = resto <= 0f ? tempo : 0f;
                }
                bows[i - 1].position = posL;
                bows[i - 1].rotation = rotL;"""))
E.append(("Pipa",
"""        void MedirLaco()
        {""",
"""        /// <summary>23/11/2026 (T26 b18): lugar e rotação em que o laço i foi conferido inteiro fora do cenário, e quando (0 = não conferido).</summary>
        readonly Vector3[] limpoP = new Vector3[N]; readonly Quaternion[] limpoR = new Quaternion[N]; readonly float[] limpoT = new float[N];
        static Vector3[] amostrasLaco; static float raioLaco;
        /// <summary>23/11/2026 (T26 b18): os vértices da malha do laço (espaço local; todos, sem repetir), 1 vez para todas as rabiolas.</summary>
        static Vector3[] AmostrasLaco(Transform bow)
        {
            if (amostrasLaco != null) return amostrasLaco;
            var mf = bow != null ? bow.GetComponent<MeshFilter>() : null;
            amostrasLaco = ParedeCauda.Amostras(mf != null ? mf.sharedMesh : null);
            raioLaco = 0f; foreach (var a in amostrasLaco) raioLaco = Mathf.Max(raioLaco, a.magnitude);
            return amostrasLaco;
        }
        /// <summary>23/11/2026 (T26 b18): alcance (m, no mundo) do vértice mais distante do laço + 5 mm.</summary>
        static float RaioLaco(Transform bow)
        {
            AmostrasLaco(bow); var e = bow.lossyScale;
            return raioLaco * Mathf.Max(Mathf.Abs(e.x), Mathf.Max(Mathf.Abs(e.y), Mathf.Abs(e.z))) + 0.005f;
        }

        void MedirLaco()
        {"""))

# ------------------------------------------------------------------------------------------------ CaudaFisica.cs (cauda do modelo)
# rev4 (23/11): a fita é conferida em TODOS os vértices (antes: 765 extremos de 18 737, e a quina que entrava entre duas amostras
# não era vista). Fase larga com prova (bola livre do osso / cápsula do grupo) e raio por vértice só onde ela não prova.
E.append(("Cauda",
"""        class Larguras { public float[] meia, esp; public Vector3[] eixo; public float[][] espK; }""",
"""        class Larguras { public float[] meia, esp; public Vector3[] eixo; public float[][] espK; public Pele[][] pele; public float escala = 1f; }

        /// <summary>
        /// 23/11/2026 (T26 b18 rev4): TODOS os vértices da fita de que um osso é dono (o de maior peso, o mesmo de onde a prova mede),
        /// de todas as malhas com pele de todos os LODs, sem repetir, com os pesos da pele, em grupos de ~4 cm.
        /// Vértice v: influências iCod/iW/iL de vIni[v] a vIni[v+1] (iCod = cadeia*1024 + osso; −1 = osso fora das cadeias: anda com a
        /// pipa; iL = lugar no espaço desse osso em repouso, m no mundo). Posição na pose atual = conta da pele: soma de peso × (osso × lugar).
        /// Grupo g: vértices gIni[g]..gIni[g+1]; centro com os pesos médios do grupo em cCod/cW/cL de cIni[g] a cIni[g+1] (gDono[g] = a
        /// entrada do osso dono); gRho = maior distância de um vértice ao centro em repouso; cD = maior diferença entre o peso de um
        /// vértice e o peso médio, por osso. Limite usado em <see cref="PiorPele"/>:
        /// |vértice − centro| ≤ f·gRho + soma, nos ossos j ≠ dono, de cD_j × |T_j(centro) − T_dono(centro)|.
        /// </summary>
        class Pele
        {
            public float alcance; public int dono;
            /// <summary>rev5: maior distância (m) de um vértice deste osso a um osso que o puxa; primeiro e último osso da cadeia que
            /// puxam vértices dele; fora = algum vértice é puxado por osso de outra cadeia ou de fora das cadeias (não certifica).</summary>
            public float braco; public int jMin, jMax; public bool fora;
            /// <summary>rev6: cápsula do osso. No espaço do osso em repouso, capU = direção do osso; todo vértice dele fica entre capMin
            /// e capMax ao longo de capU, a no máximo capRho do eixo (m, na escala da medida). capWMin = menor peso do dono num vértice.
            /// Por osso j ≠ dono que também puxa vértices dele: oCod, o maior peso oW e os 8 cantos da caixa desses vértices, no espaço
            /// do dono (oCk) e no de j (oCj).</summary>
            public Vector3 capU; public float capMin, capMax, capRho, capWMin = 1f; public int[] oCod; public float[] oW; public Vector3[] oCk, oCj;
            public int[] vIni; public float[] vWDono; public int[] iCod; public float[] iW; public Vector3[] iL;
            public int[] gIni, cIni, gDono; public float[] gRho; public int[] cCod; public float[] cW, cD; public Vector3[] cL;
        }
        class VertPele { public Vector3 w; public int n; public readonly int[] cod = new int[4]; public readonly float[] pw = new float[4]; }

        /// <summary>Lado (m por unidade de escala da pipa) da célula que agrupa os vértices: 4 cm na pipa-modelo do jogo (escala 2,138).</summary>
        const float CEL_PELE = 0.0187f;
        /// <summary>Folga (m) somada ao raio de cada grupo (arredondamento das contas em ponto flutuante longe da origem).</summary>
        const float EPS_PELE = 0.0005f;

        /// <summary>24/11/2026 (T26 b18 rev5): medida do custo da conferência da fita (o teste lê e zera): tempo, consultas, aplicações com
        /// cenário perto, ossos dispensados pelo certificado, quadros no teto, voltas à pose limpa e dobras.</summary>
        public static long custoTicks; public static int custoEsferas, custoCapsulas, custoRaios, custoVezes, custoPulados, custoTetos, custoVoltas, custoDobras, custoOcultos, custoPartidas, custoPartidasSemSaida;
        /// <summary>rev5: teto de consultas de física por cadeia por quadro. Se a conferência não cabe, a cadeia volta para a última pose
        /// conferida limpa (raiz no mesmo lugar) e tenta de novo no quadro seguinte; sem pose limpa, continua do osso em que parou.</summary>
        const int TETO_PELE = 220;
        /// <summary>rev5: folga (m) do certificado: o osso conferido com esta folga não é conferido de novo enquanto os ossos que puxam os
        /// vértices dele não andarem mais que ela (prova no <see cref="Andou"/>); vence em 0,5 s.</summary>
        const float CL_PELE = 0.003f;
        float gastoPele, tetoPele = TETO_PELE;

        /// <summary>
        /// 24/11/2026 (T26 b18 rev8): LISTA DE COLISORES PRÓXIMOS, 1 vez por quadro por cadeia: 1 OverlapSphereNonAlloc na raiz com raio
        /// = comprimento da cadeia + alcance dos vértices + 30 cm (contém a cadeia em qualquer pose, todos os vértices e todos os raios
        /// osso→vértice). As conferências finas usam só esses colisores:
        ///  - raio osso→vértice: Collider.Raycast em cada colisor da lista (a mesma conta do Linecast, sem a busca na cena inteira;
        ///    vale para qualquer colisor, também MeshCollider não convexo);
        ///  - esfera/cápsula livre: se a caixa (bounds) de nenhum colisor da lista toca a esfera/cápsula, está livre sem consulta de
        ///    cena; se alguma toca, vale a consulta de cena (CheckSphere/CheckCapsule): Collider.ClosestPoint não serve para
        ///    MeshCollider não convexo, e é o que a cidade mais tem.
        /// Lista cheia (pode faltar colisor) ou usarLista = false: tudo por consulta de cena, como na rev7.
        /// O teto conta em "consultas de cena equivalentes": cena = 1, teste por colisor = PESO_TESTE (ESTIMATIVA: 0,3 µs / 1,9 µs; a
        /// cq12 mede o ms real com a lista ligada e desligada).
        /// </summary>
        public static bool usarLista = true;
        const float PESO_TESTE = 0.16f;
        readonly Collider[] prox = new Collider[48]; int nProx; bool listaOk;
        /// <summary>rev8 (o teste lê e zera): listas montadas, consultas de cena e testes por colisor da conferência da fita.</summary>
        public static int custoListas, custoCena, custoTestes, custoIguais; public static long custoPiorTicks;

        void ListarProximos(Cadeia ch, int mask)
        {
            listaOk = false; nProx = 0;
            if (!usarLista) return;
            float esc = transform.lossyScale.x, comp = 0f, alc = 0f, f = esc / Mathf.Max(1e-4f, ch.amEscala);
            for (int k = 1; k < ch.L.Length; k++) comp += ch.L[k] * esc;
            foreach (var pe in ch.pele) if (pe != null) alc = Mathf.Max(alc, Mathf.Max(pe.alcance, pe.capRho + Mathf.Max(-pe.capMin, pe.capMax)) * f);
            nProx = Physics.OverlapSphereNonAlloc(ch.p[0], comp + alc + 0.30f, prox, mask, QueryTriggerInteraction.Ignore);
            custoListas++; custoCena++; gastoPele += 1f;
            listaHash = nProx;
            for (int i = 0; i < nProx && i < prox.Length; i++) if (prox[i] != null) listaHash = unchecked(listaHash * 31 + prox[i].GetInstanceID() * 7 + prox[i].bounds.center.GetHashCode());
            listaOk = nProx < prox.Length;   // lista cheia: pode faltar colisor => este quadro usa as consultas de cena
        }

        /// <summary>rev8: CheckSphere, com a lista de próximos como triagem (caixa de nenhum colisor toca = livre).</summary>
        bool TocaEsfera(Vector3 c, float r, int mask)
        {
            if (listaOk)
            {
                bool perto = false; float r2 = r * r;
                for (int i = 0; i < nProx && !perto; i++) { var col = prox[i]; perto = col != null && col.bounds.SqrDistance(c) <= r2; }
                custoTestes += nProx; gastoPele += PESO_TESTE * nProx;
                if (!perto) return false;
            }
            custoCena++; gastoPele += 1f;
            return Physics.CheckSphere(c, r, mask, QueryTriggerInteraction.Ignore);
        }

        /// <summary>rev8: CheckCapsule (ou CheckSphere se a e b coincidem), com a lista de próximos como triagem.</summary>
        bool TocaCapsula(Vector3 a, Vector3 b, float r, int mask)
        {
            if (listaOk)
            {
                var bb = new Bounds((a + b) * 0.5f, new Vector3(Mathf.Abs(a.x - b.x) + 2f * r, Mathf.Abs(a.y - b.y) + 2f * r, Mathf.Abs(a.z - b.z) + 2f * r)); bool perto = false;
                for (int i = 0; i < nProx && !perto; i++) { var col = prox[i]; perto = col != null && col.bounds.Intersects(bb); }
                custoTestes += nProx; gastoPele += PESO_TESTE * nProx;
                if (!perto) return false;
            }
            custoCena++; gastoPele += 1f;
            return (b - a).sqrMagnitude > 1e-10f ? Physics.CheckCapsule(a, b, r, mask, QueryTriggerInteraction.Ignore) : Physics.CheckSphere(a, r, mask, QueryTriggerInteraction.Ignore);
        }

        /// <summary>rev8: Linecast de a até b; com a lista, Collider.Raycast em cada colisor próximo (fica o mais perto de a).</summary>
        bool Linha(Vector3 a, Vector3 b, out RaycastHit h, int mask)
        {
            if (!listaOk) { custoCena++; gastoPele += 1f; return Physics.Linecast(a, b, out h, mask, QueryTriggerInteraction.Ignore); }
            h = default; var d = b - a; float len = d.magnitude; bool achou = false;
            custoTestes += nProx; gastoPele += PESO_TESTE * nProx;
            if (len < 1e-7f) return false;
            var raio = new Ray(a, d / len);
            for (int i = 0; i < nProx; i++) { var col = prox[i]; if (col != null && col.Raycast(raio, out var hi, len)) { h = hi; len = hi.distance; achou = true; } }
            return achou;
        }
        /// <summary>rev6: o teto dobra no quadro seguinte a um que não fechou, até este multiplicador.</summary>
        const int TETO_MUL_MAX = 8;
        /// <summary>rev6: margem (m) da cápsula na pose de partida (depois do Reiniciar).</summary>
        const float MARGEM_PARTIDA = 0.02f;
        /// <summary>rev6: máximo de quadros calculados com a cauda oculta à espera da 1ª pose provada (depois disso aparece como está).</summary>
        const int OCULTA_MAX = 30;
        /// <summary>rev6: direções tentadas na pose de partida, depois da do trecho anterior e da de repouso: 8 horizontais, para cima, 8 inclinadas.</summary>
        static readonly Vector3[] PARTIDA = DirsPartida();
        static Vector3[] DirsPartida()
        {
            var l = new Vector3[17];
            for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4f; l[i] = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); l[9 + i] = (l[i] + Vector3.up).normalized; }
            l[8] = Vector3.up; return l;
        }
        /// <summary>rev6: o Reiniciar aconteceu neste quadro (o quadro é calculado mesmo longe da câmera); as malhas da cauda estão ocultas.</summary>
        bool partidaNova, ocultaPele;

        /// <summary>
        /// 24/11/2026 (T26 b18 rev9): MODO da cauda do modelo (o teste cq12 roda os dois e compara):
        /// 0 = RAIO LARGO: todo osso colide com raio = raio da cápsula dele + 6 mm (nunca entra; barato; a fita pousa a ~2 cm);
        /// 1 = FINO + REPOUSO: todo osso começa largo; encostado, passa a FINO (raio de 3 cm: pousa pela pele, a ~4 mm), no máximo
        ///     N_ATIVO finos acordados ao mesmo tempo; o fino apoiado e quieto há 3 quadros DORME: enquanto a física o tira menos de
        ///     8 mm do lugar provado ele volta exatamente para lá (sem tremor) e o osso cujos vértices estão na mesma pose do último
        ///     quadro provado limpo não é conferido de novo (0 consultas). Acorda se a raiz/pipa anda, se a lista de colisores
        ///     próximos muda ou depois de DORME_VENCE.
        /// </summary>
        public static int modo = 0;
        const float MARGEM_CAPSULA = 0.003f, RC_FINO = 0.03f, ACORDA = 0.008f, QUIETO = 0.008f, DORME_VENCE = 5f;
        const int N_ATIVO = 4, N_PROMO = 2;
        long ticksAp; bool semIgual; int listaHash;

        void PrepararRaios(Cadeia ch, int n, float esc)
        {
            if (ch.rcL == null || ch.rcL.Length != n)
            {
                float fA = esc / Mathf.Max(1e-4f, ch.amEscala);
                ch.rcL = new float[n]; ch.rcA = new float[n]; ch.fino = new bool[n]; ch.dorme = new bool[n]; ch.emp = new bool[n]; ch.aperto = new bool[n];
                ch.quieto = new int[n]; ch.dormeT = new float[n]; ch.ultimo = new Vector3[n]; ch.limpoCn = new Vector3[n];
                for (int k = 0; k < n; k++) ch.rcL[k] = k < ch.pele.Length && ch.pele[k] != null && ch.pele[k].oCod != null ? Mathf.Max(ch.rcK[k], ch.pele[k].capRho * fA + CL_PELE + MARGEM_CAPSULA) : ch.rcK[k];
                ch.apertoRaiz = ch.p[0];
            }
            if ((ch.p[0] - ch.apertoRaiz).sqrMagnitude > 1f) { for (int k = 0; k < n; k++) ch.aperto[k] = false; ch.apertoRaiz = ch.p[0]; }
            for (int k = 0; k < n; k++) ch.rcA[k] = ch.aperto[k] ? Mathf.Max(ch.rcL[k], ch.meia + 0.02f) : modo == 1 && ch.fino[k] ? RC_FINO : ch.rcL[k];
        }

        static bool Mesmo(Vector3 a, Vector3 b) => a.x == b.x && a.y == b.y && a.z == b.z;
        static bool Mesmo(Quaternion a, Quaternion b) => a.x == b.x && a.y == b.y && a.z == b.z && a.w == b.w;

        /// <summary>rev9: os ossos que puxam os vértices do osso k (e o seguinte, que dá a direção do último) estão EXATAMENTE onde
        /// estavam no último quadro provado limpo, com as mesmas rotações: os vértices são os mesmos, nada a conferir.</summary>
        bool Igual(Cadeia ch, int k, Pele pe)
        {
            if (pe.fora || ch.limpoP == null || ch.limpoR == null) return false;
            int n = ch.p.Length, b = Mathf.Min(pe.jMax + 1, n - 1);
            for (int j = pe.jMin; j <= b; j++) if (!Mesmo(ch.p[j], ch.limpoP[j]) || !Mesmo(ch.rw[j], ch.limpoR[j])) return false;
            return true;
        }

        /// <summary>rev9 (modo 1), depois da física e do Solida: osso dormindo que saiu menos de ACORDA do lugar provado volta para
        /// ele (parado); os outros acordam. Depois, promoção: osso largo encostado passa a fino, até N_ATIVO finos acordados.</summary>
        void Repouso(Cadeia ch, int n)
        {
            bool raizIgual = ch.limpo && ch.limpoP != null && ch.limpoP.Length == n && (ch.p[0] - ch.limpoP[0]).sqrMagnitude < 2.5e-7f && Quaternion.Angle(transform.rotation, ch.limpoK) < 0.3f;
            int at = 0, prom = 0;
            for (int k = 1; k < n; k++)
            {
                ch.emp[k] = false;
                if (ch.dorme[k])
                {
                    if (raizIgual && (ch.p[k] - ch.limpoP[k]).sqrMagnitude < ACORDA * ACORDA && Time.time - ch.dormeT[k] < DORME_VENCE)
                    { ch.p[k] = ch.limpoP[k]; ch.prev[k] = ch.p[k]; ch.ok[k] = ch.p[k]; ch.cn[k] = ch.limpoCn[k]; }
                    else { ch.dorme[k] = false; ch.quieto[k] = 0; }
                }
                if (ch.fino[k] && !ch.dorme[k]) at++;
            }
            for (int k = 1; k < n && at < N_ATIVO && prom < N_PROMO; k++)
                if (!ch.fino[k] && !ch.aperto[k] && k < ch.pele.Length && ch.pele[k] != null && ch.cn[k] != Vector3.zero)
                { ch.fino[k] = true; if (ch.cert != null && k < ch.cert.Length) ch.cert[k] = -1f; at++; prom++; }
        }

        /// <summary>rev9 (modo 1), no quadro que fechou limpo: quem está apoiado (empurrado pela conferência ou encostado pelo Solida) e
        /// quieto (menos de QUIETO por quadro) há 3 quadros dorme.</summary>
        void Adormecer(Cadeia ch, int n)
        {
            for (int k = 1; k < n; k++)
            {
                float mov = (ch.p[k] - ch.ultimo[k]).magnitude; ch.ultimo[k] = ch.p[k]; ch.limpoCn[k] = ch.cn[k];
                bool ap = ch.emp[k] || ch.cn[k] != Vector3.zero || ch.dorme[k];
                ch.quieto[k] = ap && mov < QUIETO ? ch.quieto[k] + 1 : 0;
                if (ch.quieto[k] >= 3 && !ch.dorme[k]) { ch.dorme[k] = true; ch.dormeT[k] = Time.time; }
            }
        }

        /// <summary>
        /// rev9 (só para o teste): de cada osso da cadeia mais longa, a distância (m) do vértice dele mais próximo do cenário
        /// (bisseção de CheckSphere; <paramref name="max"/> = nada a menos disso; −1 = osso sem vértices). É a "folga no pouso por trecho".
        /// </summary>
        public float[] FolgaPorTrecho(float max = 0.25f)
        {
            Preparar(); Cadeia ch = null;
            foreach (var c in cadeias) if (c.pele != null && c.rw != null && (ch == null || c.p.Length > ch.p.Length)) ch = c;
            if (ch == null) return new float[0];
            int n = Mathf.Min(ch.p.Length, ch.pele.Length), mask = Tri.MascaraCenario; var r = new float[n];
            float f = transform.lossyScale.x / Mathf.Max(1e-4f, ch.amEscala); pipaP = transform.position; pipaR = transform.rotation;
            for (int k = 0; k < n; k++)
            {
                r[k] = -1f; var pe = ch.pele[k]; if (pe == null || pe.vWDono == null || pe.vWDono.Length == 0) continue;
                float lim = max;
                for (int v = 0; v < pe.vWDono.Length; v++)
                {
                    var w = Vector3.zero; for (int j = pe.vIni[v], jf = pe.vIni[v + 1]; j < jf; j++) w += pe.iW[j] * LugarPele(pe.iCod[j], pe.iL[j], f);
                    if (!Physics.CheckSphere(w, lim, mask, QueryTriggerInteraction.Ignore)) continue;
                    float lo = 0f, hi = lim;
                    for (int b = 0; b < 8; b++) { float md = (lo + hi) * 0.5f; if (Physics.CheckSphere(w, md, mask, QueryTriggerInteraction.Ignore)) hi = md; else lo = md; }
                    lim = hi;
                }
                r[k] = lim;
            }
            return r;
        }
        /// <summary>rev6: orçamento (consultas) do quadro do Reiniciar: prova da pose de partida (até PARTIDA_EXATO antes de desistir e
        /// refazer), pose refeita e conferência somam PARTIDA_QUADRO; a conferência tem pelo menos PARTIDA_MIN.</summary>
        const int PARTIDA_EXATO = 100, PARTIDA_QUADRO = 260, PARTIDA_MIN = 60;
        float gastoPartida;

        static long Chave(Vector3 v, float passo) =>
            ((long)(Mathf.FloorToInt(v.x / passo) + 1048576) << 42) | ((long)(Mathf.FloorToInt(v.y / passo) + 1048576) << 21) | (long)(Mathf.FloorToInt(v.z / passo) + 1048576);

        /// <summary>Lugar do ponto <paramref name="w"/> (mundo, repouso) no espaço do osso <paramref name="cod"/> em repouso.</summary>
        Vector3 LocalPele(int cod, Vector3 w, Quaternion qiT)
        {
            if (cod < 0) return qiT * (w - transform.position);
            var o = cadeias[cod >> 10].conjuntos[0][cod & 1023]; return Quaternion.Inverse(o.rotation) * (w - o.position);
        }

        /// <summary>
        /// 23/11/2026 (T26 b18 rev4): de cada osso dono, TODOS os vértices (sem repetir: mesmo lugar a 0,01 mm e mesmos pesos) de TODAS as
        /// malhas com pele de TODOS os LODs, agrupados por célula no espaço do osso. Uma vez por modelo (cache), na pose de repouso.
        /// </summary>
        void MedirAmostras(Larguras lg)
        {
            int nc = cadeias.Count;
            lg.escala = Mathf.Max(1e-4f, transform.lossyScale.x); float cel = CEL_PELE * lg.escala;
            lg.pele = new Pele[nc][];
            var grupos = new Dictionary<long, List<VertPele>>[nc][]; var vistos = new HashSet<(long, long, long)>[nc][];
            for (int c = 0; c < nc; c++) { int no = cadeias[c].conjuntos[0].Length; lg.pele[c] = new Pele[no]; grupos[c] = new Dictionary<long, List<VertPele>>[no]; vistos[c] = new HashSet<(long, long, long)>[no]; }
            var tmp = new Mesh(); var vs = new List<Vector3>(); var bws = new List<BoneWeight>();
            var qiT = Quaternion.Inverse(transform.rotation); var mapa = new Dictionary<Transform, int>();
            var bi = new int[4]; var bw4 = new float[4];
            for (int s = 0; s < peles.Count; s++)
            {
                mapa.Clear();
                for (int c = 0; c < nc; c++) { if (s >= cadeias[c].conjuntos.Count) continue; var os = cadeias[c].conjuntos[s]; for (int k = 0; k < os.Length; k++) mapa[os[k]] = c * 1024 + k; }
                foreach (var smr in peles[s])
                {
                    if (smr == null || smr.sharedMesh == null || !smr.sharedMesh.isReadable) continue;
                    var bones = smr.bones; smr.sharedMesh.GetBoneWeights(bws);
                    smr.BakeMesh(tmp, false); tmp.GetVertices(vs); var M = Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one);
                    if (bws.Count != vs.Count) continue;
                    for (int i = 0; i < vs.Count; i++)
                    {
                        var w = M.MultiplyPoint3x4(vs[i]); var b = bws[i];
                        bi[0] = b.boneIndex0; bi[1] = b.boneIndex1; bi[2] = b.boneIndex2; bi[3] = b.boneIndex3;
                        bw4[0] = b.weight0; bw4[1] = b.weight1; bw4[2] = b.weight2; bw4[3] = b.weight3;
                        // dono: o osso de maior peso (pesos em ordem decrescente) que é de cadeia e não é a raiz presa na pipa
                        int dc = -1, dk = -1; float soma = 0f;
                        for (int j = 0; j < 4; j++)
                        {
                            if (bw4[j] <= 0f || bi[j] < 0 || bi[j] >= bones.Length) { bw4[j] = 0f; continue; }
                            soma += bw4[j];
                            if (dc < 0 && bw4[j] >= 0.2f && bones[bi[j]] != null && mapa.TryGetValue(bones[bi[j]], out int cod) && (cod & 1023) > 0) { dc = cod >> 10; dk = cod & 1023; }
                        }
                        if (dc < 0 || soma <= 0f) continue;
                        var dono = cadeias[dc].conjuntos[0][dk]; var lv = Quaternion.Inverse(dono.rotation) * (w - dono.position);
                        var a = new VertPele { w = w }; long kc = 0, kw = 0;
                        for (int j = 0; j < 4; j++)
                        {
                            if (bw4[j] <= 0f) continue;
                            int q = a.n++; a.pw[q] = bw4[j] / soma;
                            a.cod[q] = bones[bi[j]] != null && mapa.TryGetValue(bones[bi[j]], out int cj) ? cj : -1;
                            kc = (kc << 16) | (long)((a.cod[q] + 1) & 0xFFFF); kw = (kw << 16) | (long)Mathf.RoundToInt(a.pw[q] * 65535f);
                        }
                        if (vistos[dc][dk] == null) { vistos[dc][dk] = new HashSet<(long, long, long)>(); grupos[dc][dk] = new Dictionary<long, List<VertPele>>(); }
                        if (!vistos[dc][dk].Add((Chave(lv, 1e-5f), kc, kw))) continue;   // mesmo lugar e mesmos pesos: já guardado
                        long cg = Chave(lv, cel);
                        if (!grupos[dc][dk].TryGetValue(cg, out var lista)) grupos[dc][dk][cg] = lista = new List<VertPele>();
                        lista.Add(a);
                    }
                }
            }
            Object.Destroy(tmp);
            var uni = new List<int>(); var somaW = new List<float>();
            var cCod = new List<int>(); var cW = new List<float>(); var cD = new List<float>(); var cL = new List<Vector3>();
            for (int c = 0; c < nc; c++)
                for (int k = 0; k < grupos[c].Length; k++)
                {
                    var gs = grupos[c][k]; if (gs == null) continue;
                    var dono = cadeias[c].conjuntos[0][k]; int codK = c * 1024 + k;
                    var pe = new Pele { dono = codK, jMin = k, jMax = k };
                    int nv = 0, ni = 0; foreach (var l in gs.Values) { nv += l.Count; foreach (var a in l) ni += a.n; }
                    int ng = gs.Count, v = 0, i = 0, g = 0;
                    pe.vIni = new int[nv + 1]; pe.vWDono = new float[nv]; pe.iCod = new int[ni]; pe.iW = new float[ni]; pe.iL = new Vector3[ni];
                    pe.gIni = new int[ng + 1]; pe.cIni = new int[ng + 1]; pe.gDono = new int[ng]; pe.gRho = new float[ng];
                    cCod.Clear(); cW.Clear(); cD.Clear(); cL.Clear();
                    foreach (var l in gs.Values)
                    {
                        pe.gIni[g] = v; pe.cIni[g] = cCod.Count;
                        Vector3 mn = l[0].w, mx = l[0].w; uni.Clear(); somaW.Clear();
                        foreach (var a in l)
                        {
                            mn = Vector3.Min(mn, a.w); mx = Vector3.Max(mx, a.w);
                            pe.vIni[v] = i;
                            for (int j = 0; j < a.n; j++)
                            {
                                pe.iCod[i] = a.cod[j]; pe.iW[i] = a.pw[j]; pe.iL[i] = LocalPele(a.cod[j], a.w, qiT);
                                pe.braco = Mathf.Max(pe.braco, pe.iL[i].magnitude); i++;
                                if (a.cod[j] >= 0 && (a.cod[j] >> 10) == c) { pe.jMin = Mathf.Min(pe.jMin, a.cod[j] & 1023); pe.jMax = Mathf.Max(pe.jMax, a.cod[j] & 1023); } else pe.fora = true;
                                if (a.cod[j] == codK) pe.vWDono[v] += a.pw[j];
                                int u = uni.IndexOf(a.cod[j]); if (u < 0) { uni.Add(a.cod[j]); somaW.Add(a.pw[j]); } else somaW[u] += a.pw[j];
                            }
                            pe.alcance = Mathf.Max(pe.alcance, (a.w - dono.position).magnitude);
                            v++;
                        }
                        var ctr = (mn + mx) * 0.5f; float rho = 0f; foreach (var a in l) rho = Mathf.Max(rho, (a.w - ctr).magnitude);
                        pe.gRho[g] = rho; pe.gDono[g] = -1;
                        for (int u = 0; u < uni.Count; u++)
                        {
                            float wm = somaW[u] / l.Count, d = 0f;
                            foreach (var a in l) { float wv = 0f; for (int j = 0; j < a.n; j++) if (a.cod[j] == uni[u]) wv += a.pw[j]; d = Mathf.Max(d, Mathf.Abs(wv - wm)); }
                            if (uni[u] == codK) pe.gDono[g] = cCod.Count;
                            cCod.Add(uni[u]); cW.Add(wm); cD.Add(d); cL.Add(LocalPele(uni[u], ctr, qiT));
                        }
                        g++;
                    }
                    pe.vIni[nv] = i; pe.gIni[ng] = v; pe.cIni[ng] = cCod.Count;
                    pe.cCod = cCod.ToArray(); pe.cW = cW.ToArray(); pe.cD = cD.ToArray(); pe.cL = cL.ToArray();
                    {   // rev6: cápsula do osso e, por osso que também puxa vértices dele, o maior peso e a caixa desses vértices
                        var os0 = cadeias[c].conjuntos[0]; var qd = Quaternion.Inverse(dono.rotation);
                        var dirW = k < os0.Length - 1 ? os0[k + 1].position - dono.position : dono.position - os0[k - 1].position;
                        pe.capU = dirW.sqrMagnitude > 1e-12f ? (qd * dirW).normalized : Vector3.up;
                        var oc = new List<int>(); var ow = new List<float>(); var omn = new List<Vector3>(); var omx = new List<Vector3>();
                        foreach (var l in gs.Values)
                            foreach (var a in l)
                            {
                                var lv = qd * (a.w - dono.position); float ax = Vector3.Dot(lv, pe.capU), wd = 0f;
                                pe.capMin = Mathf.Min(pe.capMin, ax); pe.capMax = Mathf.Max(pe.capMax, ax); pe.capRho = Mathf.Max(pe.capRho, (lv - ax * pe.capU).magnitude);
                                for (int j = 0; j < a.n; j++)
                                {
                                    int cj = a.cod[j]; bool rep = false; float wv = 0f;
                                    for (int q = 0; q < a.n; q++) if (a.cod[q] == cj) { if (q < j) rep = true; wv += a.pw[q]; }
                                    if (rep) continue;
                                    if (cj == codK) { wd = wv; continue; }
                                    int u = oc.IndexOf(cj);
                                    if (u < 0) { oc.Add(cj); ow.Add(wv); omn.Add(lv); omx.Add(lv); }
                                    else { ow[u] = Mathf.Max(ow[u], wv); omn[u] = Vector3.Min(omn[u], lv); omx[u] = Vector3.Max(omx[u], lv); }
                                }
                                pe.capWMin = Mathf.Min(pe.capWMin, wd);
                            }
                        pe.oCod = oc.ToArray(); pe.oW = ow.ToArray(); pe.oCk = new Vector3[oc.Count * 8]; pe.oCj = new Vector3[oc.Count * 8];
                        for (int u = 0; u < oc.Count; u++)
                            for (int q = 0; q < 8; q++)
                            {
                                var ck = new Vector3((q & 1) == 0 ? omn[u].x : omx[u].x, (q & 2) == 0 ? omn[u].y : omx[u].y, (q & 4) == 0 ? omn[u].z : omx[u].z);
                                pe.oCk[u * 8 + q] = ck; pe.oCj[u * 8 + q] = LocalPele(oc[u], dono.position + dono.rotation * ck, qiT);
                            }
                    }
                    lg.pele[c][k] = pe;
                }
        }

        Vector3 pipaP; Quaternion pipaR = Quaternion.identity;
        /// <summary>23/11/2026 (T26 b18): onde o ponto <paramref name="l"/> do osso <paramref name="cod"/> está agora, com os pontos e rotações
        /// das cadeias; f = escala atual / escala da medida.</summary>
        Vector3 LugarPele(int cod, Vector3 l, float f)
        {
            if (cod < 0) return pipaP + pipaR * (l * f);
            var o = cadeias[cod >> 10]; int k = cod & 1023;
            if (o.rw != null) return o.p[k] + o.rw[k] * (l * f);
            var t = o.conjuntos[0][k]; return t.position + t.rotation * (l * f);
        }

        /// <summary>
        /// 23/11/2026 (T26 b18 rev4/rev5): o vértice do osso k que mais entrou no cenário (m; 0 = nenhum), a normal por onde sair e o peso
        /// do osso nele. Mesma conta da prova: raio do osso de maior peso até o vértice; profundidade = (ponto batido − vértice)·normal.
        /// TODOS os vértices do osso ficam conferidos, cada grupo por um de 3 caminhos:
        /// 1. bola livre: o grupo cabe (|centro − osso| + raio ≤ R) numa bola em volta do osso em que CheckSphere deu falso (R por 4
        ///    bisseções) — a bola não tem cenário, logo nem o vértice nem o raio osso→vértice tocam nada; nenhuma consulta por grupo;
        /// 2. cápsula livre: CheckCapsule(osso, centro, raio) falso — a cápsula é convexa e contém o osso e a bola dos vértices do
        ///    grupo, logo todos os raios osso→vértice do grupo estão livres;
        /// 3. senão, Linecast osso→vértice em cada vértice do grupo.
        /// Não há vértice sem conferir: o maior vão entre vértices conferidos é 0.
        /// <paramref name="certo"/> = todos os grupos passaram em 1 ou 2 com CL_PELE de folga (o osso pode ser certificado);
        /// <paramref name="incompleto"/> = bateu no teto antes do fim; <paramref name="oposta"/> = vértices do mesmo osso entraram por
        /// normais opostas (vão mais estreito que a fita: sair de um lado é entrar no outro).
        /// </summary>
        float PiorPele(Cadeia ch, int k, float f, int mask, out Vector3 nP, out float wP, out bool certo, out bool incompleto, out bool oposta)
        {
            float pior = 0f; nP = Vector3.zero; wP = 1f; certo = true; incompleto = false; oposta = false;
            var pe = ch.pele[k]; var c = ch.p[k]; const QueryTriggerInteraction QT = QueryTriggerInteraction.Ignore; var n1 = Vector3.zero;
            float livre = 0f, hi = pe.alcance * f + 0.03f;
            for (int i = 0; i < 4; i++) { float md = (livre + hi) * 0.5f; if (TocaEsfera(c, md, mask)) hi = md; else livre = md; }
            custoEsferas += 4;
            int ng = pe.gRho.Length;
            for (int g = 0; g < ng; g++)
            {
                if (gastoPele > tetoPele) { incompleto = true; certo = false; return pior; }
                int a = pe.cIni[g], b = pe.cIni[g + 1], gd = pe.gDono[g];
                var tk = gd >= 0 ? LugarPele(pe.cCod[gd], pe.cL[gd], f) : c;
                var m = Vector3.zero; float r = pe.gRho[g] * f + EPS_PELE;
                for (int j = a; j < b; j++)
                {
                    var t = j == gd ? tk : LugarPele(pe.cCod[j], pe.cL[j], f);
                    m += pe.cW[j] * t; if (j != gd) r += pe.cD[j] * (t - tk).magnitude;
                }
                float dm = (m - c).magnitude;
                if (dm + r + CL_PELE <= livre) continue;                                         // 1. dentro da bola livre, com folga
                if (dm + r <= livre) { certo = false; continue; }                                // 1. dentro da bola livre, sem folga
                custoCapsulas++;
                if (!TocaCapsula(c, m, r + CL_PELE, mask)) continue;   // 2. com folga
                certo = false; custoCapsulas++;
                if (!TocaCapsula(c, m, r, mask)) continue;                       // 2. sem folga
                for (int v = pe.gIni[g], vf = pe.gIni[g + 1]; v < vf; v++)                       // 3. vértice a vértice
                {
                    var w = Vector3.zero; for (int j = pe.vIni[v], jf = pe.vIni[v + 1]; j < jf; j++) w += pe.iW[j] * LugarPele(pe.iCod[j], pe.iL[j], f);
                    custoRaios++;
                    if (!Linha(c, w, out var h, mask)) continue;
                    float prof = Vector3.Dot(h.point - w, h.normal);
                    if (prof <= 0f) continue;
                    if (n1 == Vector3.zero) n1 = h.normal; else if (Vector3.Dot(h.normal, n1) < -0.7f) oposta = true;
                    if (prof > pior) { pior = prof; nP = h.normal; wP = pe.vWDono[v]; }
                }
            }
            return pior;
        }

        /// <summary>
        /// 24/11/2026 (T26 b18 rev5): quanto (m, no máximo) um vértice do osso k pode ter andado desde que o osso foi certificado.
        /// posição do vértice = soma de peso × T_j(v), com os pesos somando 1, logo |Δposição| ≤ o maior |ΔT_j(v)| entre os ossos j que o
        /// puxam, e |ΔT_j(v)| ≤ |Δp_j| + 2·sen(ângulo_j/2)·braço (braço = maior distância de um vértice ao osso que o puxa). O raio
        /// osso→vértice anda no máximo o mesmo. Enquanto isto for menor que a folga do certificado, nada do osso toca o cenário.
        /// </summary>
        float Andou(Cadeia ch, int k, Pele pe, float f)
        {
            var rp = ch.cP[k]; var rr = ch.cR[k]; float d = 0f, br = pe.braco * f;
            for (int j = pe.jMin; j <= pe.jMax; j++)
                d = Mathf.Max(d, (ch.p[j] - rp[j - pe.jMin]).magnitude + 2f * Mathf.Sin(Quaternion.Angle(ch.rw[j], rr[j - pe.jMin]) * Mathf.Deg2Rad * 0.5f) * br);
            return d;
        }

        void Certificar(Cadeia ch, int k, Pele pe, float folga)
        {
            if (pe.fora) folga = -1f;
            ch.cert[k] = folga; ch.certT[k] = Time.time;
            if (folga <= 0f) return;
            int m = pe.jMax - pe.jMin + 1;
            if (ch.cP[k] == null || ch.cP[k].Length != m) { ch.cP[k] = new Vector3[m]; ch.cR[k] = new Quaternion[m]; }
            for (int j = 0; j < m; j++) { ch.cP[k][j] = ch.p[pe.jMin + j]; ch.cR[k][j] = ch.rw[pe.jMin + j]; }
        }

        /// <summary>
        /// 24/11/2026 (T26 b18 rev5): o osso k está num vão mais estreito que a fita. Ele e os vizinhos passam a colidir (Solida) com
        /// raio = meia-largura da fita + 2 cm: não entram mais em vão em que a fita não cabe. Vale até a raiz andar 1 m.
        /// </summary>
        void Apertar(Cadeia ch, int k)
        {
            int n = ch.p.Length;
            if (ch.rcA == null || ch.rcA.Length != n) { ch.rcA = new float[n]; System.Array.Copy(ch.rcK, ch.rcA, n); }
            for (int j = Mathf.Max(1, k - 1); j <= k + 1 && j < n; j++) { ch.rcA[j] = Mathf.Max(ch.rcA[j], ch.meia + 0.02f); if (modo == 1 && ch.aperto != null && j < ch.aperto.Length) { ch.aperto[j] = true; ch.fino[j] = false; } };
            ch.apertoRaiz = ch.p[0];
        }

        /// <summary>
        /// 24/11/2026 (T26 b18 rev5): sem pose limpa para onde voltar (teleporte para dentro do vão): do osso k até a ponta a fita dobra em
        /// zigue-zague sobre os dois ossos anteriores (que estão fora do vão), afastada da superfície, e é conferida ali.
        /// </summary>
        void Dobrar(Cadeia ch, int k)
        {
            int n = ch.p.Length; var A = ch.p[k - 1]; var B = k >= 2 ? ch.p[k - 2] : A + Vector3.up * (ch.comp != null ? ch.comp[k] : 0.1f);
            var nS = ch.cn[k - 1] != Vector3.zero ? ch.cn[k - 1] : Vector3.up;
            float sobe = Mathf.Max(0f, ch.meia + 0.02f - Mathf.Min(ch.rcK[k - 1], ch.rcK[Mathf.Max(k - 2, 1)]));
            if (ch.rcA == null || ch.rcA.Length != n) { ch.rcA = new float[n]; System.Array.Copy(ch.rcK, ch.rcA, n); }
            for (int j = k; j < n; j++)
            {
                ch.p[j] = ((j - k) % 2 == 0 ? B : A) + nS * sobe; ch.prev[j] = ch.p[j]; ch.ok[j] = ch.p[j];
                { ch.rcA[j] = Mathf.Max(ch.rcA[j], ch.meia + 0.02f); if (modo == 1 && ch.aperto != null && j < ch.aperto.Length) { ch.aperto[j] = true; ch.fino[j] = false; } }; ch.cert[j] = -1f;
            }
            ch.apertoRaiz = ch.p[0]; custoDobras++;
        }

        /// <summary>24/11/2026 (T26 b18 rev5): a cadeia volta, parada, para a última pose conferida limpa.</summary>
        void VoltarLimpa(Cadeia ch)
        {
            int n = ch.p.Length;
            for (int k = 0; k < n; k++) { ch.p[k] = ch.limpoP[k]; ch.rw[k] = ch.limpoR[k]; ch.prev[k] = ch.p[k]; ch.ok[k] = ch.p[k]; }
            custoVoltas++;
        }

        /// <summary>
        /// 24/11/2026 (T26 b18 rev6): cápsula (A, B, raio devolvido) que contém TODOS os vértices do osso k na pose atual e o próprio osso.
        /// Prova: a parte rígida T_k(v) de cada vértice fica no cilindro medido na malha (eixo do osso, capMin..capMax, raio capRho);
        /// posição = T_k(v) + soma, nos ossos j ≠ k, de peso_j × (T_j(v) − T_k(v)), logo o desvio é ≤ soma de oW_j × e_j e também
        /// ≤ (1 − capWMin) × maior e_j, com e_j = maior |T_j(c) − T_k(c)| nos 8 cantos da caixa dos vértices que j puxa (a diferença de
        /// duas transformações rígidas é afim: a norma é máxima num canto). A cápsula é convexa e o osso está no eixo dela: todos os
        /// raios osso→vértice ficam dentro. CheckCapsule falso = nenhum vértice do osso dentro do cenário.
        /// </summary>
        float CapsulaOsso(Cadeia ch, int k, Pele pe, float f, out Vector3 A, out Vector3 B)
        {
            var c = ch.p[k]; var R = ch.rw[k]; float soma = 0f, emax = 0f;
            for (int u = 0; u < pe.oCod.Length; u++)
            {
                float e = 0f;
                for (int q = u * 8, qf = q + 8; q < qf; q++) e = Mathf.Max(e, (LugarPele(pe.oCod[u], pe.oCj[q], f) - (c + R * (pe.oCk[q] * f))).sqrMagnitude);
                e = Mathf.Sqrt(e); soma += pe.oW[u] * e; if (e > emax) emax = e;
            }
            var ax = R * pe.capU; A = c + ax * (pe.capMin * f); B = c + ax * (pe.capMax * f);
            return pe.capRho * f + Mathf.Min(soma, (1f - pe.capWMin) * emax) + EPS_PELE;
        }

        /// <summary>rev6 (pose de partida): a cápsula do osso j, apontado na direção <paramref name="d"/>, está livre com margem?</summary>
        bool LivreEm(Cadeia ch, int j, Vector3 d, float f, int mask)
        {
            int n = ch.p.Length; var pe = j < ch.pele.Length ? ch.pele[j] : null;
            if (pe == null || pe.oCod == null) { int j2 = Mathf.Min(j + 1, Mathf.Min(n, ch.pele.Length) - 1); pe = j2 >= 0 ? ch.pele[j2] : null; }
            if (pe == null || pe.oCod == null) return true;
            custoCapsulas++;
            Vector3 a = ch.p[j] + d * (pe.capMin * f), b = ch.p[j] + d * (pe.capMax * f); float r = pe.capRho * f + CL_PELE + MARGEM_PARTIDA;
            float g0 = gastoPele; bool toca = TocaCapsula(a, b, r, mask); gastoPartida += gastoPele - g0; gastoPele = g0;
            return !toca;
        }

        /// <summary>rev6: depois do Reiniciar, a pose de partida está atravessada no cenário? É a conferência de todo quadro (cápsula do
        /// osso, depois grupos e vértices), sem empurrar nada; para no 1º osso com vértice dentro ou no teto (não provou = refazer).</summary>
        bool PartidaSuja(Cadeia ch, float f)
        {
            int n = ch.p.Length, mask = Tri.MascaraCenario; const QueryTriggerInteraction QT = QueryTriggerInteraction.Ignore;
            pipaP = transform.position; pipaR = transform.rotation;
            int nk = Mathf.Min(n, ch.pele.Length) - 1;
            if (ch.cert == null || ch.cert.Length != n)
            { ch.cert = new float[n]; ch.certT = new float[n]; ch.cP = new Vector3[n][]; ch.cR = new Quaternion[n][]; for (int k = 0; k < n; k++) ch.cert[k] = -1f; }
            for (int k = 1; k <= nk; k++)
            {
                var pe = ch.pele[k]; if (pe == null || pe.gRho.Length == 0) continue;
                if (gastoPele > PARTIDA_EXATO) return true;   // orçamento da prova da pose de partida
                float rCap = CapsulaOsso(ch, k, pe, f, out var cA, out var cB); bool cFio = (cB - cA).sqrMagnitude > 1e-10f;
                custoCapsulas++;
                if (!TocaCapsula(cA, cB, rCap + CL_PELE, mask)) { Certificar(ch, k, pe, CL_PELE); continue; }
                custoCapsulas++;
                if (!TocaCapsula(cA, cB, rCap, mask)) continue;
                float pior = PiorPele(ch, k, f, mask, out _, out _, out _, out bool inc, out _);
                if (inc || pior > 0f) return true;
            }
            return false;
        }

        /// <summary>
        /// 24/11/2026 (T26 b18 rev6): pose de partida. A cadeia é recolocada osso a osso, a partir da raiz, numa direção em que a cápsula
        /// do osso está livre e o trecho não cruza nada (1ª: a do trecho anterior — fita reta; depois a de repouso e as de PARTIDA).
        /// Se um osso não acha direção livre a busca para ali (custo limitado): a cauda segue oculta até a conferência limpar.
        /// </summary>
        void Assentar(Cadeia ch, float f, int mask)
        {
            int n = ch.p.Length; var rot = transform.rotation; var dprev = Vector3.zero; bool falhou = false; float esc = transform.lossyScale.x;
            for (int k = 1; k < n; k++)
            {
                int j = k - 1; float comp = ch.L[k] * esc; var achou = Vector3.zero; var r0 = (rot * ch.restDir[j]).normalized;
                if (!falhou)
                {
                    for (int q = dprev == Vector3.zero ? 1 : 0; q < PARTIDA.Length + 2 && achou == Vector3.zero; q++)
                    {
                        var d = q == 0 ? dprev : q == 1 ? r0 : PARTIDA[q - 2];
                        if (d == Vector3.zero || !LivreEm(ch, j, d, f, mask)) continue;
                        custoRaios++; gastoPartida++;
                        if (!Physics.Linecast(ch.p[j], ch.p[j] + d * comp, mask, QueryTriggerInteraction.Ignore)) achou = d;
                    }
                    if (achou == Vector3.zero)
                    {   // sem direção livre daqui em diante: o resto da fita fica dobrado em zigue-zague sobre o último trecho provado
                        // livre (os dois ossos anteriores), em vez de seguir reto para dentro do vão
                        falhou = true;
                        if (k >= 2) { for (int m = k; m < n; m++) ch.p[m] = (m - k) % 2 == 0 ? ch.p[k - 2] : ch.p[k - 1]; break; }
                    }
                }
                if (achou == Vector3.zero) achou = dprev != Vector3.zero ? dprev : r0 != Vector3.zero ? r0 : Vector3.down;
                ch.p[k] = ch.p[j] + achou * comp; dprev = achou;
            }
            if (!falhou && !LivreEm(ch, n - 1, dprev, f, mask)) falhou = true;
            for (int k = 0; k < n; k++) { ch.prev[k] = ch.p[k]; ch.ok[k] = ch.p[k]; ch.cn[k] = Vector3.zero; if (ch.cert != null && k < ch.cert.Length) ch.cert[k] = -1f; }
            custoPartidas++; if (falhou) custoPartidasSemSaida++;
        }

        /// <summary>rev6: as malhas da cauda só são desenhadas quando nenhuma cadeia espera a 1ª pose provada depois do Reiniciar.</summary>
        void MostrarPeles()
        {
            bool oc = false; foreach (var ch in cadeias) oc |= ch.provar;
            if (oc == ocultaPele) return;
            ocultaPele = oc;
            foreach (var l in peles) foreach (var r in l) if (r != null) r.forceRenderingOff = oc;
        }

        void OnDisable() { if (ocultaPele) { ocultaPele = false; foreach (var l in peles) foreach (var r in l) if (r != null) r.forceRenderingOff = false; } }

        /// <summary>Folga (m) da fita depois de sair do cenário.</summary>
        const float FOLGA_PELE = 0.004f;

        /// <summary>
        /// 23/11/2026 (T26 b18): a fita inteira (todos os vértices de cada osso, na posição que a PELE dá a eles) fica fora do cenário: o
        /// osso dono sai pela normal o que o vértice passou + 4 mm, dividido pelo peso dele no vértice (até 10 voltas). Só anda para um
        /// lugar livre e se o trecho do osso de cima até ele não cruza nada. Devolve se mexeu em algum ponto; <paramref name="limpa"/> =
        /// todos os ossos ficaram conferidos (ou certificados) sem vértice dentro; <paramref name="estourou"/> = bateu no teto de
        /// consultas; <paramref name="preso"/> = primeiro osso que não tem por onde sair (vão mais estreito que a fita), −1 = nenhum.
        /// </summary>
        bool AmostrasCadeia(Cadeia ch, float f, out bool limpa, out bool estourou, out int preso)
        {
            limpa = true; estourou = false; preso = -1;
            if (ch.pele == null || ch.rw == null) return false;
            int n = ch.p.Length, mask = Tri.MascaraCenario; bool mexeu = false; const QueryTriggerInteraction QT = QueryTriggerInteraction.Ignore;
            pipaP = transform.position; pipaR = transform.rotation;
            int nk = Mathf.Min(n, ch.pele.Length) - 1; if (nk < 1) return false;
            if (ch.cert == null || ch.cert.Length != n)
            { ch.cert = new float[n]; ch.certT = new float[n]; ch.cP = new Vector3[n][]; ch.cR = new Quaternion[n][]; for (int k = 0; k < n; k++) ch.cert[k] = -1f; }
            int ini = Mathf.Clamp(ch.retomar, 1, nk); float agora = Time.time;
            for (int passo = 0; passo < nk; passo++)
            {
                int k = 1 + (ini - 1 + passo) % nk;
                var pe = ch.pele[k]; if (pe == null || pe.gRho.Length == 0) continue;
                if (gastoPele > tetoPele) { ch.retomar = k; estourou = true; limpa = false; break; }
                if (modo == 1 && ch.limpo && !semIgual && Igual(ch, k, pe)) { custoPulados++; custoIguais++; continue; }   // rev9: mesma pose já provada
                // certificado com folga ainda vale (ninguém que puxa os vértices dele andou mais que a folga): nada a conferir
                if (ch.cert[k] > 0f && ch.cP[k] != null && agora - ch.certT[k] < 0.5f + 0.02f * k && Andou(ch, k, pe, f) < ch.cert[k]) { custoPulados++; continue; }
                // rev6: cápsula do osso (contém todos os vértices dele e o próprio osso): livre com folga = certificado; livre = conferido
                float rCap = CapsulaOsso(ch, k, pe, f, out var cA, out var cB); bool cFio = (cB - cA).sqrMagnitude > 1e-10f;
                custoCapsulas++;
                if (!TocaCapsula(cA, cB, rCap + CL_PELE, mask)) { Certificar(ch, k, pe, CL_PELE); continue; }
                custoCapsulas++;
                if (!TocaCapsula(cA, cB, rCap, mask)) { Certificar(ch, k, pe, -1f); continue; }
                var c0 = ch.p[k]; var n0 = Vector3.zero;
                float pior = PiorPele(ch, k, f, mask, out var nP, out float wP, out bool certo, out bool inc, out bool op);
                for (int it = 0; it < 10 && pior > 0f && !op && !inc; it++)
                {
                    if (n0 != Vector3.zero && Vector3.Dot(nP, n0) < -0.5f) { op = true; break; }           // sair de um lado é entrar no outro
                    var q = ch.p[k] + nP * ((pior + FOLGA_PELE) / Mathf.Max(wP, 0.5f));
                    if (Physics.Linecast(ch.p[k - 1], q, mask, QT) || Physics.CheckSphere(q, 0.003f, mask, QT)) break;   // não há para onde sair por aqui
                    n0 = nP; ch.p[k] = q; pior = PiorPele(ch, k, f, mask, out nP, out wP, out certo, out inc, out op);
                }
                if (ch.p[k] != c0) { ch.prev[k] = Vector3.Lerp(ch.prev[k] + (ch.p[k] - c0), ch.p[k], 0.8f); ch.ok[k] = ch.p[k]; mexeu = true; if (ch.emp != null && k < ch.emp.Length) ch.emp[k] = true; }   // atrito: não acumula queda
                if (inc) { ch.retomar = k; estourou = true; limpa = false; ch.cert[k] = -1f; break; }
                if (pior > 0f || op) { limpa = false; ch.cert[k] = -1f; if (preso < 0 || k < preso) preso = k; continue; }
                Certificar(ch, k, pe, certo ? CL_PELE : -1f);
            }
            return mexeu;
        }"""))
E.append(("Cauda",
"""                largCache[chave] = lg;""",
"""                MedirAmostras(lg);   // 23/11/2026 (T26 b18)
                largCache[chave] = lg;"""))
E.append(("Cauda",
"""                ch.meia = lg.meia[c]; ch.esp = lg.esp[c]; ch.largK = lg.eixo[c];""",
"""                ch.meia = lg.meia[c]; ch.esp = lg.esp[c]; ch.largK = lg.eixo[c];
                if (lg.pele != null && c < lg.pele.Length) { ch.pele = lg.pele[c]; ch.amEscala = lg.escala; }   // 23/11/2026 (T26 b18)"""))
E.append(("Cauda",
"""            public float meia;
        }""",
"""            public float meia;
            /// <summary>23/11/2026 (T26 b18 rev4/rev5): por osso, todos os vértices da fita com os pesos da pele (o que a esfera do osso
            /// não cobre) e a escala da pipa em que foram medidos.</summary>
            public Pele[] pele; public float amEscala = 1f;
            /// <summary>rev5: última pose em que a cadeia inteira foi conferida fora do cenário (pontos, rotações, rotação da pipa).</summary>
            public bool limpo; public Vector3[] limpoP; public Quaternion[] limpoR; public Quaternion limpoK;
            /// <summary>rev5: certificado de cada osso (folga em m; ≤ 0 = sem), quando foi dado e onde estavam os ossos que puxam os vértices dele.</summary>
            public float[] cert, certT; public Vector3[][] cP; public Quaternion[][] cR;
            /// <summary>rev5: raio de colisão com os ossos "apertados" (vão mais estreito que a fita) alargados; nulo = nenhum; raiz quando foi marcado.</summary>
            public float[] rcA; public Vector3 apertoRaiz;
            /// <summary>Osso em que a conferência parou no teto de consultas (o quadro seguinte continua dele).</summary>
            public int retomar = 1;
            /// <summary>rev5: para a fita não ficar parada para sempre, o quadro seguinte a um que bateu no teto tem o dobro do teto (até 8×);
            /// o quadro que fecha a conferência volta a 1×.</summary>
            public int tetoMul = 1;
            /// <summary>rev5: bateu no teto de 8× e não fechou: até este instante a cadeia fica na pose limpa sem consultar nada.</summary>
            public float dormeAte = -1f;
            /// <summary>rev6: 1 = o Reiniciar acabou de pôr a cadeia na pose de repouso; 2 = o Chao já viu se há cenário perto (o Aplicar
            /// seguinte confere a pose de partida); provar = ainda sem pose provada desde o Reiniciar (cauda oculta), há provarQ quadros.</summary>
            public int novo, provarQ; public bool provar;
            /// <summary>rev9: raio largo de cada osso; fino = já promovido; dorme = em repouso desde dormeT; emp = empurrado pela conferência
            /// neste quadro; aperto = em vão mais estreito que a fita (fica largo); quieto = quadros seguidos parado; ultimo = onde estava
            /// no último quadro fechado; limpoCn = normais de contato do último quadro provado; hashLista = lista de colisores de então.</summary>
            public float[] rcL, dormeT; public bool[] fino, dorme, emp, aperto; public int[] quieto; public Vector3[] ultimo, limpoCn; public int hashLista;
        }"""))
E.append(("Cauda",
"""            int mask = Tri.MascaraCenario;
            for (int k = 0; k < n; k++)
            {
                var dir = k < n - 1 ? ch.p[k + 1] - ch.p[k] : ch.p[k] - ch.p[k - 1];""",
"""            int mask = Tri.MascaraCenario;
            // 23/11/2026 (T26 b18): rotação de todos os ossos -> a fita inteira (todos os vértices, com os pesos da pele) sai do cenário ->
            // rotação de novo com os pontos no lugar novo; termina quando nada mais se mexe (a pose final é a que foi conferida) ou em 6 voltas
            float fAm = transform.lossyScale.x / Mathf.Max(1e-4f, ch.amEscala); bool pararPele = false, dobrou = false; gastoPele = 0; tetoPele = TETO_PELE * Mathf.Clamp(ch.tetoMul, 1, TETO_MUL_MAX);
            ticksAp = 0; semIgual = false;
            if (modo == 1 && ch.pele != null && ch.fino != null && ch.fino.Length == n && ch.perto) Repouso(ch, n);   // rev9
            bool partida = ch.novo == 2, andouRaiz = false;
            if (partida)
            {   // rev6: 1º Aplicar depois do Reiniciar
                ch.novo = 0;
                if (ch.pai >= 0)
                {   // a cadeia-mãe pode ter sido refeita agora: a raiz desta acompanha
                    var mae = cadeias[ch.pai]; var r0 = mae.p[ch.osPai] + transform.TransformVector(ch.rest[0] - mae.rest[ch.osPai]);
                    if ((r0 - ch.p[0]).sqrMagnitude > 1e-8f) { ch.p[0] = r0; ch.prev[0] = r0; andouRaiz = true; }
                }
            }
            for (int volta = 0; ; volta++)
            {
            for (int k = 0; k < n; k++)
            {
                var dir = k < n - 1 ? ch.p[k + 1] - ch.p[k] : ch.p[k] - ch.p[k - 1];"""))
E.append(("Cauda",
"""                ch.rw[k] = R;
            }""",
"""                ch.rw[k] = R;
            }
            if (volta == 0) { if (ch.perto && ch.pele != null) ListarProximos(ch, mask); else { listaOk = false; nProx = 0; } }   // rev8
            if (volta == 0 && modo == 1 && listaOk && ch.dorme != null && ch.hashLista != listaHash)
            {   // rev9: colisor entrou, saiu ou andou: todos acordam e este quadro confere tudo
                ch.hashLista = listaHash; semIgual = true;
                for (int k = 1; k < n && k < ch.dorme.Length; k++) { ch.dorme[k] = false; ch.quieto[k] = 0; }
            }
            if (partida)
            {   // rev6: a pose de partida só fica se a conferência (a de todo quadro, sem empurrar) a prova fora do cenário; atravessada, é
                // refeita ANTES de ser desenhada (e conferida de novo neste mesmo quadro)
                // O quadro do Reiniciar tem um orçamento só (prova da partida + pose refeita + conferência): se a conferência não fecha
                // nele, a cauda fica oculta e continua no quadro seguinte.
                partida = false; gastoPartida = 0;
                if (ch.pele != null && (andouRaiz || (ch.perto && PartidaSuja(ch, fAm))))
                { Assentar(ch, fAm, mask); ch.perto = true; tetoPele = Mathf.Max(PARTIDA_MIN, PARTIDA_QUADRO - gastoPele - gastoPartida); gastoPele = 0; continue; }
                tetoPele = Mathf.Max(PARTIDA_MIN, PARTIDA_QUADRO - gastoPele); gastoPele = 0;
            }
            if (pararPele || !ch.perto || ch.pele == null || volta >= 6) break;
            // há uma pose conferida limpa para a mesma raiz (pipa parada)? é para lá que a cadeia volta quando a conferência não fecha
            bool podeVoltar = ch.limpo && ch.limpoP != null && ch.limpoP.Length == n && (ch.p[0] - ch.limpoP[0]).sqrMagnitude < 2.5e-7f && Quaternion.Angle(transform.rotation, ch.limpoK) < 0.3f;
            // descanso: bateu no teto de 8× e não fechou => 0,5 s na pose limpa sem consultar nada; depois tenta de novo em 1×
            if (volta == 0 && podeVoltar && Time.time < ch.dormeAte) { VoltarLimpa(ch); custoVoltas--; break; }
            long t0 = System.Diagnostics.Stopwatch.GetTimestamp(); if (volta == 0) custoVezes++;
            bool mexeu = AmostrasCadeia(ch, fAm, out bool limpa, out bool estourou, out int preso);
            { long dT = System.Diagnostics.Stopwatch.GetTimestamp() - t0; custoTicks += dT; ticksAp += dT; }
            if (preso >= 0)
            {   // vão mais estreito que a fita: o osso não entra mais nele; a cadeia volta para a pose limpa, ou (teleporte) dobra para fora
                Apertar(ch, preso);
                if (podeVoltar) { VoltarLimpa(ch); break; }
                if (!dobrou) { Dobrar(ch, preso); dobrou = true; continue; }
            }
            if (estourou)
            {
                custoTetos++;
                if (ch.tetoMul >= 8) { ch.tetoMul = 1; ch.dormeAte = Time.time + 0.5f; } else ch.tetoMul = Mathf.Min(ch.tetoMul * 2, TETO_MUL_MAX);
                if (podeVoltar) { VoltarLimpa(ch); break; }
                if (mexeu) { pararPele = true; continue; }   // só refaz a rotação e para: continua no quadro seguinte
                break;
            }
            if (mexeu) continue;
            ch.tetoMul = 1;
            if (limpa)
            {
                if (ch.limpoP == null || ch.limpoP.Length != n) { ch.limpoP = new Vector3[n]; ch.limpoR = new Quaternion[n]; }
                System.Array.Copy(ch.p, ch.limpoP, n); System.Array.Copy(ch.rw, ch.limpoR, n); ch.limpoK = transform.rotation; ch.limpo = true;
                if (modo == 1 && ch.fino != null && ch.fino.Length == n) Adormecer(ch, n);   // rev9
            }
            break;
            }
            // rev6: do Reiniciar até aqui a cauda não foi desenhada; aparece quando não há cenário perto, quando a conferência fechou
            // (pose provada limpa) ou, no pior caso, depois de OCULTA_MAX quadros calculados
            if (ticksAp > custoPiorTicks) custoPiorTicks = ticksAp;
            if (ch.provar && ch.novo == 0)
            {
                if (!ch.perto || ch.pele == null || ch.limpo || ++ch.provarQ >= OCULTA_MAX) ch.provar = false;
                else custoOcultos++;
            }"""))

E.append(("Cauda",
"""            ch.perto = ParedeCauda.Solida(ch.p, ch.prev, ch.ok, ch.cn, n, rc, ch.meia + 0.02f, ch.rcK, ch.comp);   // 23/11/2026 (T26)""",
"""            // 24/11/2026 (T26 b18 rev5/rev7): o raio de colisão é o fino (a fita pousa pela pele, a ~4 mm); só os ossos "apertados" (vão
            // mais estreito que a fita) colidem com raio = meia-largura + 2 cm; a marca cai quando a raiz anda 1 m. A cápsula do osso
            // (rev6) vale só como fase larga da conferência.
            if (ch.pele != null) PrepararRaios(ch, n, esc); else ch.rcA = null;   // rev9: raio largo, ou fino para o osso promovido (modo 1)
            ch.perto = ParedeCauda.Solida(ch.p, ch.prev, ch.ok, ch.cn, n, rc, ch.meia + 0.02f, ch.rcA ?? ch.rcK, ch.comp);   // 23/11/2026 (T26)
            if (ch.novo == 1) ch.novo = 2;   // rev6: o Aplicar seguinte confere a pose de partida"""))

# rev6: Reiniciar marca a cadeia (pose de partida a provar, cauda oculta até lá); o quadro do Reiniciar é sempre calculado
E.append(("Cauda",
"""                for (int k = 0; k < n; k++) { ch.p[k] = transform.TransformPoint(ch.rest[k]); ch.prev[k] = ch.p[k]; ch.ok[k] = ch.p[k]; ch.cn[k] = Vector3.zero; }
            }
            iniciado = true;""",
"""                for (int k = 0; k < n; k++) { ch.p[k] = transform.TransformPoint(ch.rest[k]); ch.prev[k] = ch.p[k]; ch.ok[k] = ch.p[k]; ch.cn[k] = Vector3.zero; }
                // 24/11/2026 (T26 b18 rev6): pose de partida ainda sem prova: a cauda não é desenhada até o 1º Aplicar que a prove
                ch.novo = 1; ch.provar = true; ch.provarQ = 0; ch.limpo = false; ch.retomar = 1; ch.tetoMul = 1; ch.dormeAte = -1f;
                if (ch.cert != null) for (int k = 0; k < ch.cert.Length; k++) ch.cert[k] = -1f;
                if (ch.fino != null) for (int k = 0; k < ch.fino.Length; k++) { ch.fino[k] = ch.dorme[k] = ch.aperto[k] = false; ch.quieto[k] = 0; }
            }
            partidaNova = true; MostrarPeles();
            iniciado = true;"""))
E.append(("Cauda",
"""                bool v = sempre; foreach (var r in peles[s]) if (r != null && r.isVisible) { v = true; break; }""",
"""                bool v = sempre || ocultaPele; foreach (var r in peles[s]) if (r != null && r.isVisible) { v = true; break; }   // rev6: oculta à espera da prova = conta como na tela"""))
E.append(("Cauda",
"""            if (quadro % cada != 0) return;""",
"""            if (quadro % cada != 0 && !partidaNova) return;   // rev6: o quadro do Reiniciar é sempre calculado
            partidaNova = false;"""))
E.append(("Cauda",
"""            foreach (var ch in cadeias) Chao(ch, dt);
            foreach (var ch in cadeias) Aplicar(ch);""",
"""            foreach (var ch in cadeias) Chao(ch, dt);
            foreach (var ch in cadeias) Aplicar(ch);
            MostrarPeles();   // 24/11/2026 (T26 b18 rev6)"""))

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

        static readonly System.Collections.Generic.Dictionary<int, Vector3[]> dirsCache = new System.Collections.Generic.Dictionary<int, Vector3[]>();
        /// <summary>23/11/2026 (T26 b18): <paramref name="n"/> direções espalhadas na esfera (espiral de Fibonacci) + as 26 do cubo. Com 1200,
        /// o vértice extremo em qualquer direção fica a menos de 0,3 mm do extremo de uma destas num laço de 14 cm de alcance.</summary>
        public static Vector3[] Dirs(int n)
        {
            if (dirsCache.TryGetValue(n, out var l)) return l;
            l = new Vector3[n + 26]; float ga = Mathf.PI * (3f - Mathf.Sqrt(5f));
            for (int i = 0; i < n; i++) { float y = 1f - 2f * (i + 0.5f) / n; float r = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y)); float a = ga * i; l[i] = new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r); }
            var D = Dirs26; for (int i = 0; i < 26; i++) l[n + i] = D[i];
            dirsCache[n] = l; return l;
        }
        public static Vector3[] DirsN => Dirs(1200);

        /// <summary>23/11/2026 (T26 b18): vértices extremos de <paramref name="m"/> em ~1200 direções (sem malha legível: 8 cantos da caixa).</summary>
        public static Vector3[] Extremos(Mesh m)
        {
            if (m == null) return new Vector3[0];
            var b = m.bounds; var l = new System.Collections.Generic.List<Vector3>();
            if (!m.isReadable)
            {
                for (int q = 0; q < 8; q++) l.Add(new Vector3((q & 1) == 0 ? b.min.x : b.max.x, (q & 2) == 0 ? b.min.y : b.max.y, (q & 4) == 0 ? b.min.z : b.max.z));
                return l.ToArray();
            }
            var v = m.vertices; var D = DirsN; var ja = new System.Collections.Generic.HashSet<int>();
            for (int d = 0; d < D.Length; d++)
            {
                float mx = float.MinValue; int bi = -1;
                for (int i = 0; i < v.Length; i++) { float s = Vector3.Dot(v[i] - b.center, D[d]); if (s > mx) { mx = s; bi = i; } }
                if (bi >= 0 && ja.Add(bi)) l.Add(v[bi]);
            }
            return l.ToArray();
        }

        /// <summary>23/11/2026 (T26 b18): o que conferir numa peça rígida pequena (laço): TODOS os vértices, sem repetir (os extremos
        /// sozinhos não veem a quina que entra pelo meio da asa); malha grande (> 400 vértices) ou ilegível: só os extremos.</summary>
        public static Vector3[] Amostras(Mesh m)
        {
            if (m == null) return new Vector3[0];
            if (!m.isReadable || m.vertexCount > 400) return Extremos(m);
            var ja = new System.Collections.Generic.HashSet<Vector3>(); var l = new System.Collections.Generic.List<Vector3>();
            foreach (var v in m.vertices) if (ja.Add(v)) l.Add(v);
            return l.ToArray();
        }

        /// <summary>23/11/2026 (T26 b18): a amostra que mais entrou no cenário (m; 0 = nenhuma) e a normal por onde sair. Mesma conta
        /// da prova: raio do centro ao vértice; profundidade = (ponto batido − vértice)·normal.</summary>
        static float PiorAmostra(Vector3 p, Quaternion R, Vector3 esc, Vector3[] am, int mask, out Vector3 nP)
        {
            float pior = 0f; nP = Vector3.zero;
            for (int s = 0; s < am.Length; s++)
            {
                var w = p + R * Vector3.Scale(esc, am[s]);
                if (!Physics.Linecast(p, w, out var h, mask, QueryTriggerInteraction.Ignore)) continue;
                float prof = Vector3.Dot(h.point - w, h.normal);
                if (prof > pior) { pior = prof; nP = h.normal; }
            }
            return pior;
        }

        /// <summary>
        /// 23/11/2026 (T26 b18): centro <paramref name="c"/> de uma peça sólida (laço/fita) com rotação <paramref name="R"/> e escala
        /// <paramref name="esc"/>: cada amostra (vértice extremo, espaço local) ligada ao centro por Linecast; a que cruza o cenário empurra
        /// o centro pela normal o que passou + <paramref name="margem"/> (até 8 voltas: quina = 2 superfícies). Só anda para um lugar se o
        /// trecho de <paramref name="cima"/> até ele não cruza nada e ele está livre. Devolve o centro (igual a <paramref name="c"/> se
        /// nada entrou ou não deu para melhorar) e, em <paramref name="resto"/>, o quanto a pior amostra AINDA entra no lugar devolvido
        /// (0 = a peça inteira está fora).
        /// </summary>
        public static Vector3 AmostrasFora(Vector3 c, Quaternion R, Vector3 esc, Vector3[] am, Vector3 cima, float margem, out float resto)
        {
            resto = 0f;
            if (am == null || am.Length == 0) return c;
            int mask = Tri.MascaraCenario; const QueryTriggerInteraction QT = QueryTriggerInteraction.Ignore;
            float pior0 = PiorAmostra(c, R, esc, am, mask, out var nP);
            if (pior0 <= 0f) return c;
            var p = c; float pior = pior0;
            for (int it = 0; it < 8 && pior > 0f; it++)
            {
                var q = p + nP * (pior + margem);
                if (Physics.Linecast(cima, q, mask, QT) || Physics.CheckSphere(q, 0.003f, mask, QT)) break;   // não há para onde sair por aqui
                p = q; pior = PiorAmostra(p, R, esc, am, mask, out nP);
            }
            if (pior >= pior0) { resto = pior0; return c; }
            resto = pior; return p;
        }"""))

# ------------------------------------------------------------------------------------------------ teste: malha que o streaming apagou
# SetorCidade.Atualizar (Scripts/Mundo/SetorCidade.cs:79-84) mostra só o anel mais detalhado que chegou: Ligar(n, n == m) põe
# forceRenderingOff = true nos renderizadores dos outros anéis (linha 75). O Medio_X_Y com o Perto_X_Y carregado continua "enabled" e
# ativo, mas NÃO é desenhado: o teste passa a pular todo renderizador com forceRenderingOff (o que a câmera não vê), e conta quantos.
E.append(("Teste",
"""      if (!NoLod0(mr)) continue;   // 23/11: LOD1/LOD2 (de longe) estão ligados mas o LODGroup não os desenha de perto""",
"""      if (!NoLod0(mr)) continue;   // 23/11: LOD1/LOD2 (de longe) estão ligados mas o LODGroup não os desenha de perto
      if (mr.forceRenderingOff) { naoDesenhado++; continue; }   // 23/11 b18: anel que o streaming apagou (SetorCidade.Ligar): não aparece na tela"""))
E.append(("Teste",
"""  static readonly Dictionary<Renderer, bool> lod0 = new Dictionary<Renderer, bool>();""",
"""  /// <summary>23/11 b18: renderizadores pulados por estarem com forceRenderingOff (anel médio/longe com o perto carregado).</summary>
  static int naoDesenhado;
  /// <summary>24/11 b18 rev9: o teste roda duas passadas (modo 0 e modo 1 da cauda) e escreve o resumo de cada uma.</summary>
  static int passada; static string resumoModos = "", resumoCusto = ""; static readonly List<float> folgasModo = new List<float>();
  static readonly Dictionary<Renderer, bool> lod0 = new Dictionary<Renderer, bool>();"""))
E.append(("Teste",
"""    L($"fim: {porque}; casos {n}, com malha dentro no fim: {dentro}");""",
"""    {   // 23/11 b18 rev4: custo medido da conferência da fita (todos os vértices), desde a última compilação
      double msF = PipaVerse.CaudaFisica.custoTicks * 1000.0 / System.Diagnostics.Stopwatch.Frequency; int vzF = Mathf.Max(1, PipaVerse.CaudaFisica.custoVezes);
      L($"custo da conferência da fita: {vzF} aplicações com cenário perto; {msF / vzF:0.000} ms por aplicação (total {msF:0.0} ms); por aplicação: {PipaVerse.CaudaFisica.custoEsferas / (float)vzF:0} esferas, {PipaVerse.CaudaFisica.custoCapsulas / (float)vzF:0} cápsulas, {PipaVerse.CaudaFisica.custoRaios / (float)vzF:0} raios; ossos dispensados pelo certificado {PipaVerse.CaudaFisica.custoPulados}; quadros no teto {PipaVerse.CaudaFisica.custoTetos}; voltas à pose limpa {PipaVerse.CaudaFisica.custoVoltas}; dobras {PipaVerse.CaudaFisica.custoDobras}; poses de partida refeitas {PipaVerse.CaudaFisica.custoPartidas} (sem direção livre {PipaVerse.CaudaFisica.custoPartidasSemSaida}); quadros com a cauda oculta à espera da prova {PipaVerse.CaudaFisica.custoOcultos}; lista de colisores próximos {(PipaVerse.CaudaFisica.usarLista ? "LIGADA" : "desligada")}: {PipaVerse.CaudaFisica.custoListas} listas, {PipaVerse.CaudaFisica.custoCena} consultas de cena, {PipaVerse.CaudaFisica.custoTestes} testes por colisor");
      resumoCusto = $"{msF / vzF:0.000} ms por aplicação (pior {PipaVerse.CaudaFisica.custoPiorTicks * 1000.0 / System.Diagnostics.Stopwatch.Frequency:0.000} ms) em {vzF} aplicações; voltas à pose limpa (quadros parados) {PipaVerse.CaudaFisica.custoVoltas}; quadros no teto {PipaVerse.CaudaFisica.custoTetos}; ossos pulados por estarem na mesma pose provada {PipaVerse.CaudaFisica.custoIguais}";
      PipaVerse.CaudaFisica.custoPiorTicks = 0; PipaVerse.CaudaFisica.custoIguais = 0;
      PipaVerse.CaudaFisica.custoTicks = 0; PipaVerse.CaudaFisica.custoListas = PipaVerse.CaudaFisica.custoCena = PipaVerse.CaudaFisica.custoTestes = PipaVerse.CaudaFisica.custoOcultos = PipaVerse.CaudaFisica.custoPartidas = PipaVerse.CaudaFisica.custoPartidasSemSaida = PipaVerse.CaudaFisica.custoVezes = PipaVerse.CaudaFisica.custoPulados = PipaVerse.CaudaFisica.custoTetos = PipaVerse.CaudaFisica.custoVoltas = PipaVerse.CaudaFisica.custoDobras = PipaVerse.CaudaFisica.custoEsferas = PipaVerse.CaudaFisica.custoCapsulas = PipaVerse.CaudaFisica.custoRaios = 0;
    }
    L($"fim: {porque}; casos {n}, com malha dentro no fim: {dentro}");"""))


# rev9: folga no pouso por trecho em cada caso; resumo por modo; segunda passada no outro modo
E.append(("Teste",
"""    csv.AppendLine(c.res);""",
"""    csv.AppendLine(c.res);
    {   // 24/11 b18 rev9: folga no pouso por trecho da cauda do modelo (mm; "-" = osso sem vértices; 250 = nada a menos de 25 cm)
      PipaVerse.CaudaFisica cf = null; float dcf = 9f;
      foreach (var x in Object.FindObjectsByType<PipaVerse.CaudaFisica>(FindObjectsSortMode.None)) { float d = (x.transform.position - p).sqrMagnitude; if (d < dcf) { dcf = d; cf = x; } }
      var fg = cf != null ? cf.FolgaPorTrecho() : new float[0];
      if (fg.Length > 0) { L($"    {c.id}: folga no pouso por trecho (mm): " + string.Join(" ", fg.Select(x => x < 0f ? "-" : (x * 1000f).ToString("0")))); folgasModo.AddRange(fg.Where(x => x >= 0f)); }
    }"""))
E.append(("Teste",
"""    System.IO.File.WriteAllText(DIR + nome + "_casos.csv", csv.ToString());
  }""",
"""    System.IO.File.WriteAllText(DIR + nome + "_casos.csv", csv.ToString());
    {   // 24/11 b18 rev9: resumo deste modo e segunda passada no outro modo (a cq12 compara os dois numa rodada só)
      int md = PipaVerse.CaudaFisica.modo; float penMax = casos.Count > 0 ? casos.Max(c => c.penCaudaMax) * 1000f : 0f;
      string fol = folgasModo.Count > 0 ? $"mín {folgasModo.Min() * 1000f:0} / mediana {folgasModo.OrderBy(x => x).ElementAt(folgasModo.Count / 2) * 1000f:0} / máx {folgasModo.Max() * 1000f:0} mm; trechos a <= 8 mm: {folgasModo.Count(x => x <= 0.008f)} de {folgasModo.Count}" : "sem cauda de modelo";
      string res = $"MODO {md} ({(md == 0 ? "raio largo" : "fino + lista + repouso")}), lista {(PipaVerse.CaudaFisica.usarLista ? "ligada" : "desligada")}: casos {n}, com malha dentro no fim {dentro}; penetração máx da cauda {penMax:0.00} mm; folga no pouso por trecho: {fol}; conferência: {resumoCusto}";
      resumoModos += res + System.Environment.NewLine;
      System.IO.File.WriteAllText(DIR + nome + "_modo" + md + "_log.txt", log.ToString() + res + System.Environment.NewLine);
      System.IO.File.WriteAllText(DIR + nome + "_modos.txt", resumoModos);
      if (porque == "ok" && passada == 0 && EditorApplication.isPlaying) { passada = 1; PipaVerse.CaudaFisica.modo = 1 - md; folgasModo.Clear(); Run(); return; }
      PipaVerse.CaudaFisica.modo = passada == 1 ? 1 - md : md; passada = 0; resumoModos = ""; folgasModo.Clear();
    }
  }"""))

# ------------------------------------------------------------------------------------------------ aplicar / conferir / desfazer
ESTADO = "estado_b18.json"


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
    for k, a, d in E:
        n = out[k][0].count(a)
        if n != 1:
            print("NAO BATE", k, n, repr(a[:100])); ok = False; continue
        out[k] = (out[k][0].replace(a, d), out[k][1])
    return out, ok


def copia_de(p): return os.path.join(ANTES, os.path.basename(p)[:-3] + "_2026-11-23_antes_b18.cs")


def desfazer():
    """Devolve os arquivos idênticos (md5) ao que eram antes do aplicar. Só mexe no arquivo que ainda é o que o aplicar gravou:
    se outra sessão alterou depois, NÃO sobrescreve (avisa e sai com erro)."""
    pe = os.path.join(ANTES, ESTADO)
    if not os.path.exists(pe): print("nada a desfazer: %s não existe (o aplicar não rodou aqui)" % pe); sys.exit(1)
    est = json.load(io.open(pe, encoding="utf-8")); ruim = False
    for k, p in ARQ.items():
        e = est[k]; c = copia_de(p); agora = md5(p)
        if agora == e["antes"]: print("já está como antes", p); continue
        if agora != e["depois"]: print("NAO DESFEITO: %s mudou depois do aplicar (md5 %s; o aplicar gravou %s). Resolver à mão." % (p, agora, e["depois"])); ruim = True; continue
        if not os.path.exists(c) or md5(c) != e["antes"]: print("NAO DESFEITO: a cópia %s não confere com o md5 de antes (%s)" % (c, e["antes"])); ruim = True; continue
        shutil.copyfile(c, p)
        print("voltou %s  md5 %s %s" % (p, md5(p), "= antes" if md5(p) == e["antes"] else "DIFERENTE DE ANTES")); ruim |= md5(p) != e["antes"]
    sys.exit(1 if ruim else 0)


def main():
    if MODO == "--desfazer": exigir_trava(); desfazer()
    out, ok = novos()
    if not ok: sys.exit(1)
    if MODO == "--conferir":
        print("ok: %d trechos batem 1 vez em %d arquivos (nada gravado)" % (len(E), len(ARQ)))
        for k, p in ARQ.items(): print("   %-7s md5 %s  %s" % (k, md5(p), p))
        return
    if MODO != "--aplicar": print(USO); sys.exit(2)
    exigir_trava()
    os.makedirs(ANTES, exist_ok=True); est = {}
    for k, p in ARQ.items():
        c = copia_de(p); shutil.copyfile(p, c)                 # cópia do que está no disco AGORA (não a de uma rodada antiga)
        if md5(c) != md5(p): print("cópia não confere", c); sys.exit(1)
        est[k] = {"arquivo": p, "antes": md5(p)}
    for k, p in ARQ.items():
        s, nl = out[k]
        if nl == "\r\n": s = s.replace("\n", "\r\n")
        io.open(p, "w", encoding="utf-8", newline="").write(s); est[k]["depois"] = md5(p); print("gravado", p, est[k]["depois"])
    json.dump(est, io.open(os.path.join(ANTES, ESTADO), "w", encoding="utf-8"), indent=1, ensure_ascii=False)


if __name__ == "__main__":
    main()
