# -*- coding: utf-8 -*-
# T26 b33 — aplicar.py: POUSO GEOMÉTRICO da fita da rabiola caída, num passo, sobre os ORIGINAIS:
#   CaudaFisica.cs ORIGINAL (md5 f93e3085…)                        -> + pouso b33 (8 trechos)
#   tools/ue/rs/t26_teste.cs (md5 d35f157f…, laço + corpo aplicados) -> + medida e veredito b33 (4 trechos)
# Não usa b19/b28/b31 (a esfera de raio variável foi abandonada: ver PROVA.txt). Não mexe em Pipa.cs nem em PipaParede.cs.
# NÃO combina com b32_fita/coleta_aplicar.py (os dois exigem o t26_teste.cs d35f157f…): a rodada aplica um, desfaz, aplica o outro.
#
#   python aplicar.py --conferir             SÓ LEITURA: md5 esperados? cada âncora bate 1 vez e fora de comentário? mostra os md5
#   python aplicar.py --aplicar              grava os 2 (tudo ou nada; guarda os de antes em antes/); exige a trava (dono.txt com "T26" ou "RODADA")
#   python aplicar.py --desfazer             devolve idênticos (md5) os 2 arquivos; recusa (tudo ou nada) se algum mudou depois
#   (qualquer um) --copia PASTA              trabalha em PASTA (CaudaFisica.cs e t26_teste.cs), sem tocar no projeto; a trava só vale se
#                                            existir PASTA/dono.txt (aí tem de conter "T26" ou "RODADA")
# Sem modo, modo errado ou dois modos: só mostra o uso (código 2) e não grava. Códigos: 0 ok; 1 erro; 2 uso; 3 recusado.
import os, sys, io, re, json, hashlib, datetime
AQUI = os.path.dirname(os.path.abspath(__file__)); RAIZ = r"D:\Pipa Verse\Pipa-Verse"
ESPERADO = {"Cauda": "f93e3085d8fc8dc0fdf36a1a0d1e83a5", "Teste": "d35f157f31c65a0fb646fc325f1b2ffa"}
USO = "uso: python aplicar.py --conferir | --aplicar | --desfazer   [--copia PASTA]"

# =====================================================================================================================  JOGO
G_CAMPOS_CADEIA = ("campos por cadeia", "            public float meia;\n        }\n", r'''            public float meia;
            /// <summary>25/11/2026 (T26 b33): pouso — pose que o resolvedor deixou (posição, último lugar livre, rotação), posição do
            /// passo anterior (para saber se parou), escala de cada osso, e o plano do apoio de cada trecho pousado (normal zero = sem chão).</summary>
            public Vector3[] pS33, okS33, pA33, sK33, nP33, pP33; public Quaternion[] rS33;
        }
''')

G_ESTADO = ("estado e números do pouso", "        bool pronto, iniciado;\n", r'''        bool pronto, iniciado;

        // ------------------------------------------------------------ 25/11/2026 (T26 b33): POUSO GEOMÉTRICO da fita caída
        // Eduardo (T26): a fita da rabiola caída não pode entrar no cenário nem flutuar. Quatro rodadas com "uma esfera por osso"
        // (original, b19, b28, b31) falharam: um raio só vale para UMA orientação sobre UM plano. Aqui o contato do pouso é a PELE:
        // quando a cauda da pipa caída para, cada trecho é deitado e pousado pelos vértices DELE (os de maior peso naquele osso),
        // conferido contra o cenário, e a cadeia DORME (nenhuma consulta de física por quadro) até alguma coisa acordá-la.
        // Valores PROVISÓRIOS (tools/pedidos_2026-11-22/t26_pipa_parede/b33_fita/PROVA.txt, item 1):
        /// <summary>"Parou" = nenhum osso andou mais que VEL33 (m/s) por QUIETOS33 passos seguidos; sem isso, TETO33 s de pipa caída com a
        /// cauda a menos de VEL_TETO33 m/s, ou TETO_FIM33 s de qualquer jeito.</summary>
        const float VEL33 = 0.05f, TETO33 = 4f, TETO_FIM33 = 8f, VEL_TETO33 = 0.5f;
        /// <summary>Folga da pele sobre o apoio (m); alcance do chão embaixo do osso (m); a pipa andou/girou isto = acorda; erro máximo de comprimento de um trecho.</summary>
        const float ALVO33 = 0.003f, ALC33 = 0.30f, MOVEU33 = 0.01f, GIROU33 = 2f, COMP33 = 0.05f;
        /// <summary>Passos parados para começar; trechos e consultas de física por quadro durante o pouso; vértices por trecho (medida / conferência).</summary>
        const int QUIETOS33 = 12, TRECHOS33 = 2, CONS33 = 60, VERT33 = 96, CONF33 = 24;
        /// <summary>0 = solta (física normal), 1 = pousando (espalhado em quadros), 2 = dormindo.</summary>
        int fase33, quietos33, passo33, ci33, k33, cons33; float tPousada33; bool naoPousa33;
        Vector3 raiz33; Quaternion rot33; Transform pai33; readonly List<Collider> apoios33 = new List<Collider>();
        /// <summary>T26 b33: a cauda pousou e dorme (nenhuma consulta de física por quadro).</summary>
        public bool b33Dormindo => fase33 == 2;
        /// <summary>T26 b33: 0 = solta, 1 = pousando, 2 = dormindo.</summary>
        public int b33Fase => fase33;
        /// <summary>T26 b33 (prova no log do teste): do último pouso — trechos vistos, pousados pela regra, sem chão a 0,3 m (só conferidos),
        /// sem lugar (ficaram como o resolvedor deixou), empurrados para fora pela conferência, ainda dentro depois dela, consultas de
        /// física gastas, quadro em que começou e em que dormiu; e quantas vezes acordou desde que existe.</summary>
        public int b33Trechos, b33Pousados, b33SemChao, b33Corredor, b33Empurrados, b33Conflito, b33Consultas, b33QuadroComecou, b33QuadroDormiu, b33Acordou;
        /// <summary>T26 b33: pior erro de comprimento de trecho do último pouso (0,05 = 5%); segundos de pipa caída quando o pouso começou.</summary>
        public float b33PiorComp, b33TempoComecou;
        /// <summary>T26 b33: por que o pouso começou ("parada"/"teto de tempo") e por que acordou da última vez.</summary>
        public string b33Gatilho = "", b33Motivo = "";
        /// <summary>T26 b33: a malha da cauda não tem pesos legíveis — a regra não age (fica o resolvedor).</summary>
        public bool b33SemPele;
        /// <summary>T26 b33: custo do LateUpdate com a pipa caída, por fase (0 solta, 1 pousando, 2 dormindo): tiques do Stopwatch e quadros.</summary>
        public readonly long[] b33Ticks = new long[3]; public readonly int[] b33Quadros = new int[3];
''')

G_REINICIAR = ("Reiniciar zera o pouso", "            iniciado = true;\n",
               "            iniciado = true;\n            fase33 = 0; quietos33 = 0; tPousada33 = 0f; naoPousa33 = false;   // 25/11/2026 (T26 b33): teleporte/início = cauda solta de novo\n")

G_LATE = ("LateUpdate mede o custo", "        void LateUpdate() => Avancar(Time.deltaTime);\n", r'''        void LateUpdate()
        {
            if (!pousada) { Avancar(Time.deltaTime); return; }
            // 25/11/2026 (T26 b33): custo com a pipa caída, separado por fase (solta / pousando / dormindo)
            int f33 = fase33; long t33 = System.Diagnostics.Stopwatch.GetTimestamp();
            Avancar(Time.deltaTime);
            b33Ticks[f33] += System.Diagnostics.Stopwatch.GetTimestamp() - t33; b33Quadros[f33]++;
        }
''')

A_APARECEU = "            if (apareceu && iniciado) foreach (var ch in cadeias) Aplicar(ch);   // o LOD que acabou de aparecer já entra na pose atual\n"
G_AVANCAR = ("Avancar: pousando/dormindo não roda a física", A_APARECEU,
             A_APARECEU + "            if (Pouso33(sempre)) return;   // 25/11/2026 (T26 b33): pousando ou dormindo — sem Passo nem Chao\n")

G_FIM_AVANCAR = ("Avancar: a cauda parou?", "            foreach (var ch in cadeias) Aplicar(ch);\n        }\n",
                 "            foreach (var ch in cadeias) Aplicar(ch);\n            Assentou33(dt);   // 25/11/2026 (T26 b33): pipa caída e cauda parada -> começa o pouso\n        }\n")

A_LACO = "            for (int k = 0; k < n; k++)\n            {\n                var dir = k < n - 1 ? ch.p[k + 1] - ch.p[k] : ch.p[k] - ch.p[k - 1];\n                var restW = rot * ch.restDir[k];\n"
G_APLICAR = ("Aplicar: a rotação do pouso fica", A_LACO, A_LACO.replace("            for (int k = 0; k < n; k++)\n", "            for (int k = 0; k < n && fase33 == 0; k++)   // 25/11/2026 (T26 b33): pousando/dormindo a rotação é a do pouso (não recalcula)\n"))

A_APLICAR = "        void Aplicar(Cadeia ch)\n"
G_METODOS = ("métodos do pouso", A_APLICAR, r'''        // ------------------------------------------------------------ 25/11/2026 (T26 b33): pouso geométrico — métodos
        /// <summary>T26 b33: a pele por osso. Por cadeia e osso, os vértices em que ESSE osso tem o maior peso (os mais longe do osso
        /// primeiro); por vértice, até 4 influências (cadeia/osso ou −2 = osso fora das cadeias, −1 = vazia), peso e a posição do
        /// vértice no espaço do osso (bindpose · vértice; para osso de fora, no espaço da pipa).</summary>
        class Pele33 { public int[][][] dono; public int[] vC, vK; public float[] vW; public Vector3[] vD, dDom; }
        static readonly Dictionary<int, Pele33> pele33Cache = new Dictionary<int, Pele33>();
        static readonly Vector3[] u33 = new Vector3[VERT33];
        Pele33 pele33;

        static float Peso33(BoneWeight w, int j) => j == 0 ? w.weight0 : j == 1 ? w.weight1 : j == 2 ? w.weight2 : w.weight3;
        static int Osso33(BoneWeight w, int j) => j == 0 ? w.boneIndex0 : j == 1 ? w.boneIndex1 : j == 2 ? w.boneIndex2 : w.boneIndex3;

        /// <summary>T26 b33: monta (uma vez por malha, cache) a pele por osso a partir dos pesos do LOD0. Nulo = malha sem pesos legíveis.</summary>
        Pele33 MontarPele33()
        {
            if (peles.Count == 0 || peles[0].Length == 0 || peles[0][0] == null || peles[0][0].sharedMesh == null) return null;
            int chave = peles[0][0].sharedMesh.GetInstanceID(), nc = cadeias.Count;
            if (pele33Cache.TryGetValue(chave, out var pl) && pl.dono.Length == nc) return pl;
            var mapa = new Dictionary<Transform, int>();
            var porOsso = new List<int>[nc][];
            for (int c = 0; c < nc; c++)
            {
                var os = cadeias[c].conjuntos[0]; porOsso[c] = new List<int>[os.Length];
                for (int k = 0; k < os.Length; k++) { mapa[os[k]] = c * 1000 + k; porOsso[c][k] = new List<int>(); }
            }
            var lC = new List<int>(); var lK = new List<int>(); var lW = new List<float>(); var lD = new List<Vector3>(); var lDom = new List<Vector3>();
            var vs = new List<Vector3>();
            foreach (var smr in peles[0])
            {
                if (smr == null || smr.sharedMesh == null || !smr.sharedMesh.isReadable) continue;
                var sm = smr.sharedMesh; var bw = sm.boneWeights; var bind = sm.bindposes; var bones = smr.bones; sm.GetVertices(vs);
                if (bw == null || bw.Length != vs.Count || bind == null || bones == null || bind.Length != bones.Length) continue;
                for (int i = 0; i < vs.Count; i++)
                {
                    var w = bw[i]; int b0 = w.boneIndex0;
                    if (w.weight0 <= 0f || b0 < 0 || b0 >= bones.Length || bones[b0] == null || !mapa.TryGetValue(bones[b0], out int id0)) continue;   // vértice de osso fora das cadeias
                    float tot = 0f;
                    for (int j = 0; j < 4; j++) { float pw = Peso33(w, j); int bi = Osso33(w, j); if (pw > 0f && bi >= 0 && bi < bones.Length && bones[bi] != null) tot += pw; }
                    porOsso[id0 / 1000][id0 % 1000].Add(lDom.Count); lDom.Add(bind[b0].MultiplyPoint3x4(vs[i]));
                    for (int j = 0; j < 4; j++)
                    {
                        float pw = Peso33(w, j); int bi = Osso33(w, j);
                        if (pw <= 0f || bi < 0 || bi >= bones.Length || bones[bi] == null) { lC.Add(-1); lK.Add(0); lW.Add(0f); lD.Add(Vector3.zero); continue; }
                        var d = bind[bi].MultiplyPoint3x4(vs[i]);
                        if (mapa.TryGetValue(bones[bi], out int id)) { lC.Add(id / 1000); lK.Add(id % 1000); lD.Add(d); }
                        else { lC.Add(-2); lK.Add(0); lD.Add(transform.InverseTransformPoint(bones[bi].TransformPoint(d))); }
                        lW.Add(pw / tot);
                    }
                }
            }
            if (lDom.Count == 0) return null;
            pl = new Pele33 { vC = lC.ToArray(), vK = lK.ToArray(), vW = lW.ToArray(), vD = lD.ToArray(), dDom = lDom.ToArray(), dono = new int[nc][][] };
            var dd = pl.dDom;
            for (int c = 0; c < nc; c++)
            {
                pl.dono[c] = new int[porOsso[c].Length][];
                for (int k = 0; k < porOsso[c].Length; k++)
                {
                    var l = porOsso[c][k]; l.Sort((a, b) => dd[b].sqrMagnitude.CompareTo(dd[a].sqrMagnitude));   // os mais longe do osso primeiro (a borda do trecho)
                    if (l.Count > VERT33)
                    {   // metade = os mais longe; a outra metade espalhada pelo resto
                        var r = new List<int>(l.GetRange(0, VERT33 / 2)); int resto = l.Count - VERT33 / 2, quer = VERT33 - VERT33 / 2;
                        for (int i = 0; i < quer; i++) r.Add(l[VERT33 / 2 + (int)((long)i * resto / quer)]);
                        l = r;
                    }
                    pl.dono[c][k] = l.ToArray();
                }
            }
            pele33Cache[chave] = pl; return pl;
        }

        /// <summary>T26 b33: posição no mundo do vértice <paramref name="v"/> na pose atual da física (soma peso · (osso + R · escala · d)) —
        /// a mesma conta da pele desenhada, com a posição e a rotação que os ossos vão receber.</summary>
        Vector3 Vert33(int v)
        {
            var pl = pele33; var s = Vector3.zero; int o = 4 * v;
            for (int j = 0; j < 4; j++)
            {
                int c = pl.vC[o + j]; if (c == -1) continue;
                if (c == -2) { s += pl.vW[o + j] * transform.TransformPoint(pl.vD[o + j]); continue; }
                var ch = cadeias[c]; int k = pl.vK[o + j];
                s += pl.vW[o + j] * (ch.p[k] + ch.rw[k] * Vector3.Scale(ch.sK33[k], pl.vD[o + j]));
            }
            return s;
        }

        /// <summary>T26 b33 (fim de cada passo da física solta): a pipa está caída e a cauda parou? Então começa o pouso.</summary>
        void Assentou33(float dt)
        {
            if (fase33 != 0) return;
            if (!pousada || presa != null || naoPousa33 || dt <= 0f) { quietos33 = 0; tPousada33 = 0f; return; }
            tPousada33 += dt; float v2 = 0f; bool perto = false;
            foreach (var ch in cadeias)
            {
                int n = ch.p.Length; perto |= ch.perto;
                if (ch.pA33 == null || ch.pA33.Length != n) { ch.pA33 = (Vector3[])ch.p.Clone(); v2 = float.MaxValue; continue; }
                for (int k = 1; k < n; k++) { float d2 = (ch.p[k] - ch.pA33[k]).sqrMagnitude; if (d2 > v2) v2 = d2; ch.pA33[k] = ch.p[k]; }
            }
            float lim = VEL33 * dt, limT = VEL_TETO33 * dt;
            quietos33 = v2 <= lim * lim ? quietos33 + 1 : 0;
            if (!perto) return;   // longe do cenário: não há onde pousar
            if (quietos33 >= QUIETOS33) Comecar33("parada");
            else if ((tPousada33 >= TETO33 && v2 <= limT * limT) || tPousada33 >= TETO_FIM33) Comecar33("teto de tempo");
        }

        void Comecar33(string gatilho)
        {
            if (pele33 == null) pele33 = MontarPele33();
            if (pele33 == null) { naoPousa33 = true; b33SemPele = true; return; }
            foreach (var ch in cadeias) if (ch.rw == null || ch.rw.Length != ch.p.Length || ch.ok == null) { naoPousa33 = true; return; }
            foreach (var ch in cadeias)
            {
                int n = ch.p.Length;
                if (ch.pS33 == null || ch.pS33.Length != n)
                {
                    ch.pS33 = new Vector3[n]; ch.okS33 = new Vector3[n]; ch.rS33 = new Quaternion[n]; ch.sK33 = new Vector3[n]; ch.nP33 = new Vector3[n]; ch.pP33 = new Vector3[n];
                    for (int k = 0; k < n; k++) ch.sK33[k] = ch.conjuntos[0][k].lossyScale;
                }
                for (int k = 0; k < n; k++) { ch.pS33[k] = ch.p[k]; ch.okS33[k] = ch.ok[k]; ch.rS33[k] = ch.rw[k]; ch.nP33[k] = Vector3.zero; }
            }
            b33Trechos = b33Pousados = b33SemChao = b33Corredor = b33Empurrados = b33Conflito = b33Consultas = 0; b33PiorComp = 0f;
            apoios33.Clear(); raiz33 = transform.position; rot33 = transform.rotation; pai33 = transform.parent;
            passo33 = 0; ci33 = 0; k33 = 1; fase33 = 1; b33Gatilho = gatilho; b33QuadroComecou = quadro; b33TempoComecou = tPousada33;
        }

        /// <summary>T26 b33: pousando ou dormindo? (verdadeiro = a física solta NÃO roda neste quadro). Acorda — volta à pose que o
        /// resolvedor tinha deixado e à física solta — se a pipa deixou de estar caída, a cauda foi presa, a pipa andou/girou/mudou
        /// de pai, ou um colisor de apoio sumiu (destruído, desligado, setor descarregado). Dormindo não faz consulta de física.</summary>
        bool Pouso33(bool sempre)
        {
            if (fase33 == 0) return false;
            string porque = null;
            if (!pousada) porque = "a pipa deixou de estar caída";
            else if (presa != null) porque = "a cauda foi presa";
            else if ((transform.position - raiz33).sqrMagnitude > MOVEU33 * MOVEU33 || Quaternion.Angle(transform.rotation, rot33) > GIROU33) porque = "a pipa andou ou girou";
            else if (transform.parent != pai33) porque = "a pipa mudou de pai";
            else foreach (var col in apoios33) if (col == null || !col.enabled || !col.gameObject.activeInHierarchy) { porque = "o apoio sumiu"; break; }
            if (porque != null) { Acordar33(porque); return false; }
            if (fase33 == 1) { Pousar33(); foreach (var ch in cadeias) Aplicar(ch); }
            else if (sempre) foreach (var ch in cadeias) Aplicar(ch);
            return true;
        }

        void Acordar33(string porque)
        {
            foreach (var ch in cadeias)
            {
                if (ch.pS33 == null) continue;
                for (int k = 0; k < ch.p.Length; k++) { ch.p[k] = ch.pS33[k]; ch.prev[k] = ch.pS33[k]; ch.ok[k] = ch.okS33[k]; }
            }
            fase33 = 0; quietos33 = 0; tPousada33 = 0f; b33Acordou++; b33Motivo = porque;
        }

        /// <summary>T26 b33: o pouso, espalhado em quadros (TRECHOS33 trechos ou CONS33 consultas por quadro). 1ª volta: cada trecho,
        /// da raiz para a ponta (<see cref="Trecho33"/>); 2ª volta: acerto fino e conferência final de TODOS (<see cref="Acabar33"/>).
        /// No fim a cadeia fica sem velocidade e dorme.</summary>
        void Pousar33()
        {
            int feitos = 0; cons33 = 0;
            while (true)
            {
                if (ci33 >= cadeias.Count)
                {
                    if (passo33 == 0) { passo33 = 1; ci33 = 0; k33 = 1; continue; }
                    break;
                }
                var ch = cadeias[ci33]; int n = ch.p.Length;
                if (k33 >= n) { ci33++; k33 = 1; continue; }
                if (feitos >= TRECHOS33 || cons33 >= CONS33) return;
                if (passo33 == 0)
                {
                    if (k33 == 1 && ch.pai >= 0) { var m = cadeias[ch.pai]; ch.p[0] = m.p[ch.osPai] + transform.TransformVector(ch.rest[0] - m.rest[ch.osPai]); }
                    Trecho33(ch, ci33, k33);
                }
                else Acabar33(ch, ci33, k33);
                feitos++; k33++;
            }
            foreach (var ch in cadeias) for (int k = 0; k < ch.p.Length; k++) { ch.prev[k] = ch.p[k]; ch.ok[k] = ch.p[k]; }
            fase33 = 2; b33QuadroDormiu = quadro;
        }

        /// <summary>T26 b33, 1ª volta, trecho <paramref name="k"/>: segue o osso anterior no comprimento; com chão a até ALC33 embaixo
        /// (raio para baixo, <see cref="Tri.MascaraCenario"/>): DEITA (gira em volta do trecho até a pele DELE ter a menor altura sobre o
        /// plano), POUSA (o vértice mais baixo dele a ALVO33 do plano) e volta ao comprimento andando NO PLANO. Depois a conferência
        /// "nunca dentro". Não coube (ainda dentro, ou o trecho mudaria mais de COMP33): fica como o resolvedor deixou, só conferido.
        /// Sem chão embaixo (pendurado na beira, encostado na parede): não deita, só conferido.</summary>
        void Trecho33(Cadeia ch, int c, int k)
        {
            int n = ch.p.Length, mask = Tri.MascaraCenario; const QueryTriggerInteraction QT = QueryTriggerInteraction.Ignore;
            float L = ch.L[k] * transform.lossyScale.x; var a = ch.p[k - 1]; var rot = transform.rotation;
            var dv = ch.p[k] - a; float len = dv.magnitude;
            ch.p[k] = len > 1e-6f ? a + dv * (L / len) : a + Vector3.down * L;
            var dono = pele33.dono[c][k]; bool pousado = false; b33Trechos++; ch.nP33[k] = Vector3.zero;
            cons33++; b33Consultas++;
            if (dono.Length > 0 && Physics.Raycast(ch.p[k] + Vector3.up * 0.05f, Vector3.down, out var h, ALC33 + 0.05f, mask, QT) && h.normal.y > 0.5f)
            {
                var nS = h.normal;
                var dir = k < n - 1 ? ch.p[k + 1] - ch.p[k] : ch.p[k] - a;
                var dP = Vector3.ProjectOnPlane(dir, nS);
                if (dP.sqrMagnitude <= 0.03f * dir.sqrMagnitude) dP = Vector3.ProjectOnPlane(ch.p[k] - a, nS);   // trecho quase em pé: deita ao longo do anterior
                if (dP.sqrMagnitude <= 1e-8f) dP = Vector3.ProjectOnPlane(Mathf.Abs(nS.x) < 0.9f ? Vector3.right : Vector3.forward, nS);
                var dN = dP.normalized; var restW = rot * ch.restDir[k];
                var R0 = (restW.sqrMagnitude > 1e-10f ? Quaternion.FromToRotation(restW, dN) : Quaternion.identity) * (rot * ch.restRot[k]);
                int m = Mathf.Min(dono.Length, VERT33);
                for (int i = 0; i < m; i++) u33[i] = Vector3.Scale(ch.sK33[k], pele33.dDom[dono[i]]);
                float melhor = float.MaxValue; var Rm = R0;
                for (int g = 0; g < 36; g++)
                {   // DEITAR: o giro em volta do trecho que dá a menor altura da pele dele; empate (0° e 180°) = o mais perto da rotação atual
                    var Rg = Quaternion.AngleAxis(g * 10f, dN) * R0; float mn = float.MaxValue, mx = float.MinValue;
                    for (int i = 0; i < m; i++) { float alt = Vector3.Dot(nS, Rg * u33[i]); if (alt < mn) mn = alt; if (alt > mx) mx = alt; }
                    float nota = (mx - mn) + 1e-5f * Quaternion.Angle(Rg, ch.rw[k]);
                    if (nota < melhor) { melhor = nota; Rm = Rg; }
                }
                ch.rw[k] = Rm;
                float s = float.MaxValue;   // POUSAR: pela pele de verdade (vértices misturados com os vizinhos na pose atual)
                for (int i = 0; i < m; i++) s = Mathf.Min(s, Vector3.Dot(nS, Vert33(dono[i]) - h.point));
                ch.p[k] += nS * Mathf.Max(ALVO33 - s, -(ALC33 + 0.05f));
                dv = ch.p[k] - a; float hn = Vector3.Dot(dv, nS); var dp = dv - nS * hn; float tem = dp.magnitude, quer = Mathf.Sqrt(Mathf.Max(L * L - hn * hn, 0f));
                if (tem > 1e-5f && quer > 1e-4f) ch.p[k] = a + nS * hn + dp * (quer / tem);   // CORRENTE: comprimento do trecho, andando no plano
                pousado = true; ch.nP33[k] = nS; ch.pP33[k] = h.point;
                if (h.collider != null && !apoios33.Contains(h.collider)) apoios33.Add(h.collider);
            }
            else b33SemChao++;
            bool limpo = Conferir33(ch, k, dono);
            float erro = L > 1e-6f ? Mathf.Abs((ch.p[k] - a).magnitude - L) / L : 0f;
            if (pousado && (!limpo || erro > COMP33))
            {   // corredor mais estreito que a fita, pé de parede sem lugar: o trecho fica como o resolvedor deixou, com a conferência
                ch.p[k] = a + (ch.pS33[k] - ch.pS33[k - 1]); ch.rw[k] = ch.rS33[k]; ch.nP33[k] = Vector3.zero; pousado = false; b33Corredor++;
                Conferir33(ch, k, dono);
            }
            if (pousado) b33Pousados++;
        }

        /// <summary>T26 b33, 2ª volta (todos os trechos já na pose final dos vizinhos): o trecho pousado acerta de novo a folga da pele
        /// DELE sobre o plano (os vértices misturados mudaram quando o vizinho pousou) e TODO trecho passa pela conferência final.</summary>
        void Acabar33(Cadeia ch, int c, int k)
        {
            var dono = pele33.dono[c][k]; int m = Mathf.Min(dono.Length, VERT33);
            if (ch.nP33[k] != Vector3.zero && m > 0)
            {
                float s = float.MaxValue;
                for (int i = 0; i < m; i++) s = Mathf.Min(s, Vector3.Dot(ch.nP33[k], Vert33(dono[i]) - ch.pP33[k]));
                if (Mathf.Abs(ALVO33 - s) > 0.0003f) ch.p[k] += ch.nP33[k] * Mathf.Clamp(ALVO33 - s, -0.05f, 0.05f);
            }
            if (!Conferir33(ch, k, dono)) b33Conflito++;
            float L = ch.L[k] * transform.lossyScale.x;
            if (L > 1e-6f) b33PiorComp = Mathf.Max(b33PiorComp, Mathf.Abs((ch.p[k] - ch.p[k - 1]).magnitude - L) / L);
        }

        /// <summary>T26 b33, "NUNCA DENTRO": do osso até cada vértice da borda do trecho (os CONF33 mais longe do osso), 1 raio contra o
        /// cenário — a mesma medida do teste. Vértice atrás de uma face: o osso é empurrado para fora pela normal dela, o que falta
        /// mais ALVO33 (até 3 vezes). Devolve se terminou limpo.</summary>
        bool Conferir33(Cadeia ch, int k, int[] dono)
        {
            int mask = Tri.MascaraCenario, m = Mathf.Min(dono.Length, CONF33); bool mexeu = false;
            for (int it = 0; it < 3; it++)
            {
                float pior = 0f; var emp = Vector3.zero; var o = ch.p[k];
                for (int i = 0; i < m; i++)
                {
                    var v = Vert33(dono[i]); cons33++; b33Consultas++;
                    if (!Physics.Linecast(o, v, out var hl, mask, QueryTriggerInteraction.Ignore)) continue;
                    float d = Vector3.Dot(hl.normal, hl.point - v);
                    if (d > pior) { pior = d; emp = hl.normal * (d + ALVO33); }
                }
                if (pior <= 0.0005f) { if (mexeu) b33Empurrados++; return true; }
                ch.p[k] += emp; mexeu = true;
            }
            b33Empurrados++; return false;
        }

        /// <summary>T26 b33 (só para o teste): comprimento de repouso no mundo (m) de cada trecho, pelo nome do osso da ponta dele.</summary>
        public Dictionary<string, float> ComprimentosB33()
        {
            Preparar(); var d = new Dictionary<string, float>(); float esc = transform.lossyScale.x;
            foreach (var ch in cadeias) for (int k = 1; k < ch.p.Length; k++) d[ch.conjuntos[0][k].name] = ch.L[k] * esc;
            return d;
        }

''' + A_APLICAR)

JOGO = [G_CAMPOS_CADEIA, G_ESTADO, G_REINICIAR, G_LATE, G_AVANCAR, G_FIM_AVANCAR, G_APLICAR, G_METODOS]
PROVAS_JOGO = ["if (Pouso33(sempre)) return;", "Assentou33(dt);", "for (int k = 0; k < n && fase33 == 0; k++)", "void Trecho33(Cadeia ch, int c, int k)", "void Acabar33(Cadeia ch, int c, int k)",
               "bool Conferir33(Cadeia ch, int k, int[] dono)", "fase33 = 2; b33QuadroDormiu = quadro;", "if (porque != null) { Acordar33(porque); return false; }",
               "if (quietos33 >= QUIETOS33) Comecar33(\"parada\");", "b33Ticks[f33] += System.Diagnostics.Stopwatch.GetTimestamp() - t33; b33Quadros[f33]++;",
               "fase33 = 0; quietos33 = 0; tPousada33 = 0f; naoPousa33 = false;", "public Vector3[] pS33, okS33, pA33, sK33, nP33, pP33; public Quaternion[] rS33;"]

# =====================================================================================================================  TESTE
A_T_PEN = "    float pc = PenCorpo(k, 1), pca = PenCauda(k), pl = PenLinha(k, c.mao);\n"
T_ANTES = ("antes da medida: a regra agiu sozinha? (senão, passos extras)", A_T_PEN,
           '    try { B33Antes(c); } catch (System.Exception e33) { L($"    {c.id} b33 ERRO antes da medida: {e33.GetType().Name} {e33.Message}"); }   // 25/11/2026 (T26 b33)\n' + A_T_PEN)
A_T_PIOR = "    pior = piorCaudaCol;\n"
T_DEPOIS = ("depois da medida: folga por trecho, comprimento, custo", A_T_PIOR,
            A_T_PIOR + '    try { B33Depois(c, pca, vca); } catch (System.Exception e33) { L($"    {c.id} b33 ERRO na medida: {e33.GetType().Name} {e33.Message}"); }   // 25/11/2026 (T26 b33)\n')
A_T_FIM = "  static void Fim(string porque) {\n"
T_METODOS = ("métodos da medida b33", A_T_FIM, r'''  // ------------------------------------------------------------------ 25/11/2026 (T26 b33): prova do POUSO GEOMÉTRICO da fita
  // Por caso: a regra agiu sozinha (dormindo na hora da medida) ou precisou de passos extras; trechos pousados pela regra; e a
  // medida INDEPENDENTE do jogo (malha assada, osso de maior peso): folga de cada trecho com chão embaixo, trecho DENTRO não
  // conta como assentado, comprimento dos trechos, custo por quadro solta/pousando/dormindo.
  static int casos33, dorm33, extra33, naoDorm33, pous33, trechos33, semChao33, corr33, emp33, conf33, acord33, semPele33, apoio33, ok33, dentro33;
  static float penCol33, penMalha33, piorComp33, piorFolga33; static readonly long[] tk33 = new long[3]; static readonly int[] q33 = new int[3];
  static readonly Dictionary<PipaVerse.CaudaFisica, long[]> visto33 = new Dictionary<PipaVerse.CaudaFisica, long[]>();
  static PipaVerse.CaudaFisica Cf33(Caso c) { var km = Get(c.k, "kiteMesh") as Transform; return km != null ? km.GetComponentInChildren<PipaVerse.CaudaFisica>(false) : null; }
  static void B33Antes(Caso c) {
    var cf = Cf33(c); if (cf == null || !cf.TemCauda) return;
    bool ja = cf.b33Dormindo; int fase = cf.b33Fase, passos = 0;
    while (!cf.b33Dormindo && passos < 900) { cf.Avancar(1f / 60f, true); passos++; }
    if (ja) dorm33++; else extra33 += passos; if (!cf.b33Dormindo) naoDorm33++;
    L($"    {c.id} b33 na hora da medida: dormindo: {(ja ? "sim" : "não")} (fase {fase}: 0 solta, 1 pousando, 2 dormindo){(ja ? "" : $"; passos extras de 1/60 s até dormir: {passos}{(cf.b33Dormindo ? "" : " — NÃO DORMIU")}")}; pouso começou no quadro {cf.b33QuadroComecou} aos {cf.b33TempoComecou:0.00} s de pipa caída por \"{cf.b33Gatilho}\", dormiu no quadro {cf.b33QuadroDormiu}; acordou {cf.b33Acordou} vez(es){(cf.b33Acordou > 0 ? " (última: " + cf.b33Motivo + ")" : "")}{(cf.b33SemPele ? "; MALHA SEM PESOS LEGÍVEIS: a regra não age" : "")}");
  }
  static void B33Depois(Caso c, float pca, float vca) {
    var cf = Cf33(c); if (cf == null || !cf.TemCauda) return;
    var km = Get(c.k, "kiteMesh") as Transform; var comp = cf.ComprimentosB33(); casos33++;
    int nA = 0, nOk = 0, nDentro = 0, nSem = 0; float piorF = 0f, piorC = 0f; var sb = new System.Text.StringBuilder(); var feito = new HashSet<string>();
    foreach (var smr in km.GetComponentsInChildren<SkinnedMeshRenderer>(false)) {
      if (!smr.isVisible && !smr.enabled) continue;
      var bones = smr.bones; var sm = smr.sharedMesh; if (bones == null || bones.Length == 0 || sm == null) continue;
      BoneWeight[] bw = null; try { if (sm.isReadable) bw = sm.boneWeights; } catch { }
      if (bw == null) { semPele33++; continue; }
      var mesh = new Mesh(); smr.BakeMesh(mesh, false); mesh.GetVertices(vs); var M = Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one);
      var porOsso = new Dictionary<int, List<Vector3>>(); var porNome = new Dictionary<string, Transform>();
      if (bw.Length == vs.Count)
        for (int i = 0; i < vs.Count; i++) {
          int b = bw[i].boneIndex0; if (b < 0 || b >= bones.Length || bones[b] == null) continue;
          if (!porOsso.TryGetValue(b, out var l)) porOsso[b] = l = new List<Vector3>();
          l.Add(M.MultiplyPoint3x4(vs[i]));
        }
      Object.Destroy(mesh);
      for (int b = 0; b < bones.Length; b++) if (bones[b] != null) porNome[bones[b].name] = bones[b];
      foreach (int b in Enumerable.Range(0, bones.Length).Where(x => bones[x] != null && System.Text.RegularExpressions.Regex.IsMatch(bones[x].name, @"^c\d\d_\d\d$")).OrderBy(x => bones[x].name)) {
        var t = bones[b]; string nm = t.name; if (nm.EndsWith("_00") || !porOsso.ContainsKey(b) || !feito.Add(nm)) continue;   // a raiz é da pipa; cada osso uma vez (os LODs repetem os nomes)
        string ant = nm.Substring(0, 4) + (int.Parse(nm.Substring(4, 2)) - 1).ToString("00");
        if (comp.TryGetValue(nm, out float L0) && L0 > 1e-6f && porNome.TryGetValue(ant, out var ta)) piorC = Mathf.Max(piorC, Mathf.Abs(Vector3.Distance(t.position, ta.position) - L0) / L0);
        if (!Physics.Raycast(t.position + Vector3.up * 0.05f, Vector3.down, out var h, 0.35f, Mask, QueryTriggerInteraction.Ignore) || h.normal.y <= 0.5f) { nSem++; continue; }
        float folga = float.MaxValue; var n = h.normal;
        foreach (var v in porOsso[b]) if (Physics.Raycast(v + n * 0.10f, -n, out var hv, 0.40f, Mask, QueryTriggerInteraction.Ignore)) folga = Mathf.Min(folga, hv.distance - 0.10f);
        if (folga == float.MaxValue) folga = 0.30f;   // nenhum vértice com superfície embaixo: conta como alto
        nA++; bool dentro = folga < -0.001f; if (dentro) nDentro++; else if (folga <= 0.008f) nOk++;
        piorF = Mathf.Max(piorF, folga); sb.Append(' ').Append((folga * 1000f).ToString("0"));
      }
    }
    apoio33 += nA; ok33 += nOk; dentro33 += nDentro; piorFolga33 = Mathf.Max(piorFolga33, piorF); piorComp33 = Mathf.Max(piorComp33, piorC);
    penCol33 = Mathf.Max(penCol33, pca); penMalha33 = Mathf.Max(penMalha33, vca);
    pous33 += cf.b33Pousados; trechos33 += cf.b33Trechos; semChao33 += cf.b33SemChao; corr33 += cf.b33Corredor; emp33 += cf.b33Empurrados; conf33 += cf.b33Conflito; acord33 += cf.b33Acordou;
    if (!visto33.TryGetValue(cf, out var antes)) visto33[cf] = antes = new long[6];
    double ms = 1000.0 / System.Diagnostics.Stopwatch.Frequency; var custo = new System.Text.StringBuilder();
    for (int f = 0; f < 3; f++) {
      long dt_ = cf.b33Ticks[f] - antes[f]; int dq = cf.b33Quadros[f] - (int)antes[3 + f]; tk33[f] += dt_; q33[f] += dq; antes[f] = cf.b33Ticks[f]; antes[3 + f] = cf.b33Quadros[f];
      custo.Append(f == 0 ? "solta " : f == 1 ? "; pousando " : "; dormindo ").Append(dq > 0 ? (dt_ * ms / dq).ToString("0.000") : "-").Append(" ms em ").Append(dq).Append(" quadros");
    }
    L($"    {c.id} b33 pouso: trechos pousados pela regra nova: {cf.b33Pousados} de {cf.b33Trechos}; sem chão a <= 0,3 m (só conferidos): {cf.b33SemChao}; sem lugar (ficaram como o resolvedor deixou): {cf.b33Corredor}; empurrados para fora pela conferência: {cf.b33Empurrados}; AINDA dentro pela conferência: {cf.b33Conflito}; consultas de física do pouso: {cf.b33Consultas}; dormindo: {(cf.b33Dormindo ? "sim" : "não")}, quadro {cf.b33QuadroDormiu}");
    L($"    {c.id} b33 medida (malha assada, independente do jogo): ossos com chão embaixo (<= 0,3 m) {nA}, com a pele a <= 8 mm {nOk}, DENTRO {nDentro} (não contam como assentados), pior folga {piorF * 1000f:0} mm; sem chão {nSem} (fora da conta); pior trecho esticado/encolhido {piorC * 100f:0.0}%; penetração colisor {pca * 1000f:0.0} mm, malha desenhada {vca * 1000f:0.0} mm; custo por quadro: {custo}");
    L($"    {c.id} b33 folga por trecho com chão (mm):{sb}");
  }
  static void FimB33() {
    double ms = 1000.0 / System.Diagnostics.Stopwatch.Frequency; float pct = apoio33 > 0 ? 100f * ok33 / apoio33 : 0f;
    L($"RESUMO b33 regra: casos com cauda {casos33}; já dormindo na hora da medida {dorm33} (os outros precisaram de {extra33} passos extras; não dormiram: {naoDorm33}); trechos pousados pela regra nova {pous33} de {trechos33}; sem chão (só conferidos) {semChao33}; sem lugar {corr33}; empurrados para fora {emp33}; AINDA dentro pela conferência {conf33}; acordou {acord33} vez(es); malhas sem pesos legíveis {semPele33}");
    L($"RESUMO b33 medida: penetração máx no colisor {penCol33 * 1000f:0.0} mm, na malha desenhada {penMalha33 * 1000f:0.0} mm; ossos com chão embaixo (<= 0,3 m): {apoio33}, com a pele a <= 8 mm: {ok33} ({pct:0.0}%), DENTRO (não contam): {dentro33}, pior folga {piorFolga33 * 1000f:0} mm; pior trecho esticado/encolhido {piorComp33 * 100f:0.0}%");
    L($"RESUMO b33 custo (LateUpdate da cauda, pipa caída): solta {(q33[0] > 0 ? tk33[0] * ms / q33[0] : 0):0.000} ms por quadro em {q33[0]} quadros; pousando {(q33[1] > 0 ? tk33[1] * ms / q33[1] : 0):0.000} ms em {q33[1]}; dormindo {(q33[2] > 0 ? tk33[2] * ms / q33[2] : 0):0.000} ms em {q33[2]}");
    bool agiu = casos33 > 0 && pous33 > 0;
    bool passa = agiu && naoDorm33 == 0 && penCol33 <= 0.0005f && penMalha33 <= 0.0005f && dentro33 == 0 && apoio33 > 0 && ok33 >= 0.95f * apoio33 && piorComp33 <= 0.05f;
    L("VEREDITO b33: " + (!agiu ? "REGRA NÃO AGIU (0 trechos pousados pela regra nova) — NÃO PASSA" : passa ? "PASSA" : "NÃO PASSA")
      + " (critério: 0 mm dentro no colisor e na malha desenhada, nenhum trecho DENTRO, >= 95% dos ossos com chão embaixo com a pele a <= 8 mm, trecho sem esticar/encolher mais de 5%, todas as caudas dormindo)");
    casos33 = dorm33 = extra33 = naoDorm33 = pous33 = trechos33 = semChao33 = corr33 = emp33 = conf33 = acord33 = semPele33 = apoio33 = ok33 = dentro33 = 0;
    penCol33 = penMalha33 = piorComp33 = piorFolga33 = 0f; System.Array.Clear(tk33, 0, 3); System.Array.Clear(q33, 0, 3); visto33.Clear();
  }

''' + A_T_FIM)
A_T_GRAVA = '    System.IO.File.WriteAllText(DIR + nome + "_log.txt", log.ToString());\n'
T_FIM = ("resumo e veredito no Fim", A_T_GRAVA,
         '    try { FimB33(); } catch (System.Exception e33) { L("b33 ERRO no resumo: " + e33.Message); }   // 25/11/2026 (T26 b33)\n' + A_T_GRAVA)
TESTE = [T_ANTES, T_DEPOIS, T_METODOS, T_FIM]
PROVAS_TESTE = ["try { B33Antes(c); }", "try { B33Depois(c, pca, vca); }", "try { FimB33(); }", "static void B33Depois(Caso c, float pca, float vca) {", "REGRA NÃO AGIU (0 trechos pousados pela regra nova)"]

TRECHOS = {"Cauda": JOGO, "Teste": TESTE}; PROVAS = {"Cauda": PROVAS_JOGO, "Teste": PROVAS_TESTE}
ROTULO = {"Cauda": "CaudaFisica.cs ORIGINAL", "Teste": "t26_teste.cs com laço + corpo, sem b19 fita/b31/coleta b32/lote/fotos"}


def md5b(b): return hashlib.md5(b).hexdigest()
def ler(p): return io.open(p, "rb").read()
def sem_comentarios(t): return "\n".join(re.sub(r"//.*$", "", l) for l in t.split("\n"))


def modo(args):
    modos = []; copia = None; i = 0
    while i < len(args):
        a = args[i]
        if a == "--copia":
            if i + 1 >= len(args) or args[i + 1].startswith("--") or copia is not None: return None
            copia = args[i + 1]; i += 2; continue
        if a in ("--conferir", "--aplicar", "--desfazer"): modos.append(a); i += 1; continue
        return None
    return (modos[0], copia) if len(modos) == 1 else None


def novo(k, bruto):
    """(bytes novos, erros). Cada âncora 1 vez e fora de comentário; o código novo existe 1 vez fora de comentário; mantém LF/CRLF."""
    crlf = b"\r\n" in bruto; t = bruto.decode("utf-8").replace("\r\n", "\n"); erros = []
    if crlf and bruto.count(b"\n") != bruto.count(b"\r\n"): erros.append("%s mistura LF e CRLF" % k)
    for nome, a, n in TRECHOS[k]:
        q = t.count(a)
        if q != 1: erros.append("%s: âncora \"%s\" bate %d vez(es) (tem de ser 1)" % (k, nome, q)); continue
        pos = t.index(a); ini = t.rfind("\n", 0, pos) + 1
        if "//" in t[ini:pos] or "/*" in t[ini:pos]: erros.append("%s: âncora \"%s\" está dentro de um comentário" % (k, nome)); continue
        t = t.replace(a, n)
    if not erros:
        s = sem_comentarios(t)
        for p in PROVAS[k]:
            if s.count(p) != 1: erros.append("%s: depois de aplicar, \"%s\" aparece %d vez(es) fora de comentário (tem de ser 1)" % (k, p, s.count(p)))
    return (t.replace("\n", "\r\n") if crlf else t).encode("utf-8"), erros


def main():
    m = modo(sys.argv[1:])
    if m is None: print(USO); sys.exit(2)
    qual, copia = m
    if copia:
        copia = os.path.abspath(copia); baixo = copia.replace("\\", "/").lower()
        if "pipaverse-unity63" in baixo or "pipaverse-web" in baixo or "/tools/ue" in baixo: print("RECUSADO: --copia não pode apontar para o projeto do Unity, o PipaVerse-Web nem tools/ue."); sys.exit(3)
        arq = {"Cauda": os.path.join(copia, "CaudaFisica.cs"), "Teste": os.path.join(copia, "t26_teste.cs")}
        antes = os.path.join(copia, "antes_b33"); dono = os.path.join(copia, "dono.txt"); exige = os.path.exists(dono)
    else:
        arq = {"Cauda": os.path.join(RAIZ, r"PipaVerse-Unity63\Assets\PipaVerse\Scripts\CaudaFisica.cs"), "Teste": os.path.join(RAIZ, r"tools\ue\rs\t26_teste.cs")}
        antes = os.path.join(AQUI, "antes"); dono = os.path.join(RAIZ, r"tools\.trava_unity\dono.txt"); exige = True
    reg = os.path.join(antes, "b33_md5.json")
    def guarda(k): return os.path.join(antes, os.path.basename(arq[k])[:-3] + "_2026-11-25_antes_b33.cs")
    for k in arq:
        if not os.path.exists(arq[k]): print("ERRO: não existe " + arq[k]); sys.exit(1)
    atual = {k: md5b(ler(arq[k])) for k in arq}

    def trava():
        if not exige: return
        txt = io.open(dono, encoding="utf-8", errors="replace").read() if os.path.exists(dono) else ""
        if "T26" not in txt and "RODADA" not in txt:
            print("RECUSADO: a trava (%s) não é nossa — precisa conter \"T26\" ou \"RODADA\". Está: %s. Nada foi gravado." % (dono, txt.strip() or "(sem trava)")); sys.exit(3)

    if qual == "--desfazer":
        if not os.path.exists(reg):
            ok = all(atual[k] == ESPERADO[k] for k in arq)
            print("nada a desfazer (não há registro em %s); Cauda md5 %s, Teste md5 %s%s" % (reg, atual["Cauda"], atual["Teste"], "" if ok else " — NÃO são os originais")); sys.exit(0 if ok else 1)
        r = json.load(io.open(reg, encoding="utf-8"))
        if all(atual[k] == r[k]["antes"] for k in arq): os.remove(reg); print("já estava desfeito: Cauda %s, Teste %s" % (atual["Cauda"], atual["Teste"])); sys.exit(0)
        for k in arq:
            if atual[k] != r[k]["depois"]: print("RECUSADO (tudo ou nada): %s mudou depois do --aplicar (md5 %s, esperado %s). Nada foi gravado." % (arq[k], atual[k], r[k]["depois"])); sys.exit(3)
            if not os.path.exists(guarda(k)) or md5b(ler(guarda(k))) != r[k]["antes"]: print("RECUSADO: a cópia de antes de %s não confere. Nada foi gravado." % arq[k]); sys.exit(3)
        trava()
        for k in arq:
            io.open(arq[k], "wb").write(ler(guarda(k)))
            print("desfeito %s -> md5 %s (%s)" % (arq[k], md5b(ler(arq[k])), "igual ao de antes" if md5b(ler(arq[k])) == r[k]["antes"] else "DIFERENTE"))
        ok = all(md5b(ler(arq[k])) == r[k]["antes"] for k in arq)
        if ok: os.remove(reg)
        sys.exit(0 if ok else 1)

    ruim = [k for k in arq if atual[k] != ESPERADO[k]]
    if ruim:
        for k in ruim: print("RECUSADO: %s tem md5 %s; o b33 só entra sobre %s (%s). Nada foi gravado." % (arq[k], atual[k], ESPERADO[k], ROTULO[k]))
        sys.exit(3)
    saida = {}; erros = []
    for k in arq:
        saida[k], e = novo(k, ler(arq[k])); erros += e
    if erros:
        for e in erros: print("RECUSADO: " + e)
        print("Nada foi gravado."); sys.exit(3)
    dep = {k: md5b(saida[k]) for k in arq}
    if qual == "--conferir":
        print("conferido (só leitura): %d + %d trechos, cada âncora 1 vez e fora de comentário; %d + %d instruções novas fora de comentário" % (len(JOGO), len(TESTE), len(PROVAS_JOGO), len(PROVAS_TESTE)))
        for k in arq: print("   %-6s md5 %s -> ficaria %s  %s" % (k, atual[k], dep[k], arq[k]))
        sys.exit(0)
    trava()
    if not os.path.isdir(antes): os.makedirs(antes)
    for k in arq:
        io.open(guarda(k), "wb").write(ler(arq[k]))
        if md5b(ler(guarda(k))) != atual[k]: print("ERRO: a cópia de antes não confere: " + guarda(k)); sys.exit(1)
    json.dump({k: {"antes": atual[k], "depois": dep[k], "arquivo": arq[k]} for k in arq}, io.open(reg, "w", encoding="utf-8"))
    for k in arq:
        io.open(arq[k], "wb").write(saida[k]); print("gravado %s  md5 %s (antes %s)" % (arq[k], md5b(ler(arq[k])), atual[k]))
    print("desfazer: python aplicar.py --desfazer%s" % ((' --copia "%s"' % copia) if copia else "")); sys.exit(0)


if __name__ == "__main__":
    main()
