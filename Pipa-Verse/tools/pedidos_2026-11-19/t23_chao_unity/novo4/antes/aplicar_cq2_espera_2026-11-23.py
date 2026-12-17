# -*- coding: utf-8 -*-
"""
23/11/2026 (T23 novo4): CUSTO do 1º chute/pisão no morador deitado (r16: 33–53 ms; meta ≤ 40, ideal ≤ 16). Folgas NÃO mudam.

CAUSA (CorpoLuta.cs, novo3):
  (1) No 1º golpe em cada deitado o PassoNoChao monta o mapa inteiro NA HORA do golpe (MapaDeitado): GetComponentsInChildren,
      BakeMesh, mesh.vertices / new Vector3[] / mesh.triangles (alocação por malha), amostragem dos triângulos na grade de 1 cm,
      cópia dos triângulos e MontarColunas — ~20–25 ms só isso.
  (2) A busca fina (novo3) avança de 1 em 1 mm (até 40 passos) e em cada passo mede a distância 3D de TODOS os vértices do sapato
      (4 quadros) a TODOS os triângulos das 9 colunas vizinhas — 12–29 ms mesmo com o mapa guardado.
O QUE MUDA:
  (a) O mapa é montado POR PARTES enquanto o morador está deitado parado (ReacaoNpc, último quadro da queda, a cada quadro,
      ≤ PREPARO_MS = 2 ms por quadro, só o deitado mais perto do jogador até 3,5 m). O golpe usa o mapa pronto; se o golpe vier
      antes de terminar, termina só o que falta. Mesmo mapa de antes (mesmas malhas, mesma ordem dos triângulos).
  (b) Sem alocar: malha assada, listas de vértices/triângulos e componentes reaproveitadas (GetVertices/GetTriangles).
  (c) Busca fina: (c1) caixa de cada triângulo guardada; triângulo cuja caixa já está mais longe que a menor distância achada não é
      medido (resultado idêntico); (c2) a distância muda no máximo 1 mm por mm de passo (Lipschitz): se no passo s a menor distância
      é D, os próximos floor(D − 3 mm) mm estão a ≥ 3 mm com certeza — neles só confere o "dentro" (raio) e a distância ao tronco,
      sem medir triângulos. Mesmo resultado do passo de 1 mm.
  (d) Prova: CorpoLuta guarda o custo REAL do PassoNoChao chamado pelo Golpes (UltimoPassoMs / UltimoPassoMontou) e o preparo
      (PreparoQuadros / PreparoMsMax); a prova escreve "1º golpe REAL" além do "medindo o mapa de uma vez" (pior caso forçado).
Arquivos: CorpoLuta.cs, ReacaoNpc.cs (1 linha), tools/ue/rs/t23_chao_diag.cs (prova).
REVISÃO (REV_T23, 23/11): (r1) preparo chamado ANTES do graph.Evaluate do ReacaoNpc (pose corrigida do PesNoChaoNpc, não a crua do clipe);
  (r2) validade do mapa e do preparo pela pose (quadril, cabeça, mãos, pés a 0,5 mm) e preparo só com o corpo parado — malhas assadas em
  quadros diferentes são sempre da mesma pose; (r3) salto da busca fina com sobra de 0,25 mm (float longe da origem). Cópia de antes:
  antes/aplicar_antes_rev_2026-11-23.py

ORDEM (23/11 noite, sem Unity) — golpe do jogador × reação do morador no mesmo quadro (cópia de antes: antes/aplicar_antes_ordem_2026-11-23.py):
  (o1) ReacaoNpc ganha [DefaultExecutionOrder(10)]: o golpe (Jogo.Update / Golpes.Update, ordem 0) SEMPRE roda antes de o ReacaoNpc.Update
       reescrever o esqueleto com a pose crua do clipe. Antes os dois estavam na ordem 0 (ordem indefinida).
  (o2) trava que não depende da ordem: o PrepararDeitado (chamado pelo ReacaoNpc antes do Evaluate) carimba o quadro e o resultado da
       conferência da pose; se um golpe chegar depois dele no mesmo quadro, MapaValido/Montar/centro usam o carimbo e NÃO leem o esqueleto
       — o mapa pronto não é jogado fora. A prova escreve "[golpe DEPOIS da reação no mesmo quadro]" se isso acontecer (esperado: nunca).
  (o3 dos "dois deitados perto" foi RETIRADO: não era pedido.)

CQ2 (23/11 noite, sem Unity) — O GOLPE NUNCA MONTA MAPA E NÃO EXISTE CAMINHO BARATO (cópias de antes: antes/aplicar_ordem_ok_2026-11-23.py
  = só a ordem; antes/aplicar_cq1_capsulas_2026-11-23.py = versão com cápsulas, abandonada):
  (q1) CorpoLuta.PassoNoChao só usa o mapa PRONTO da pose atual (MapaDeitado não monta, não termina, não assa). Sem mapa devolve false
       sem passo — e isso não acontece no jogo, porque:
  (q2) Golpes.cs: o chute/pisão em quem está deitado só COMEÇA com CorpoLuta.MapaValido. Sem mapa pronto o clique fica guardado (até
       ESPERA_MAPA_S = 1,2 s) e o golpe sai quando o mapa fica pronto; passou disso, é descartado. Levantando não é mais alvo de golpe
       no chão. Do começo do golpe até o impacto o morador é segurado no chão (ReacaoNpc.SegurarNoChao / CorpoAtivo.SegurarNoChao).
  (q3) a pose do mapa vale EM RELAÇÃO AO QUADRIL (cabeça, mãos e pés a 1 mm): as malhas são assadas a partir do 2º quadro deitado, mesmo
       com a correção do deitado entrando; a grade é feita quando o quadril para, no referencial final. Se o quadril girar depois
       (> 0,25°, corpo parado) a grade é refeita sem assar de novo; giro menor: o pé é levado ao referencial do mapa.
  (q4) CorpoAtivo (corpo físico caído) também chama o PrepararDeitado; clique esperando o mapa dá prioridade e 5 ms/quadro ao preparo.
  (q5) prova: espera o mapa válido antes do 1º clique e escreve se ficou; "1º golpe REAL (...)" diz com que mapa o golpe saiu.
  As edições abaixo são GERADAS de novo4/trabalho/*.cs (como os arquivos ficam) contra os arquivos do disco: 20 trechos em 6 arquivos
  (CorpoLuta 6, ReacaoNpc 3, Golpes 7, CorpoAtivo 1, CorpoAtivo.Quedas 1, t23_chao_diag 2).

Uso:
    python aplicar.py --conferir   # SÓ LEITURA: diz, trecho por trecho, se casa; não grava nada (nem cópia, nem estado)
    python aplicar.py              # grava (exige a trava do Unity com "T23" em tools/.trava_unity/dono.txt; NUNCA com o Play rodando)
    python aplicar.py --desfazer   # devolve os arquivos IDÊNTICOS aos de antes de aplicar (md5 conferido); recusa se alguém mexeu depois
    python aplicar.py --raiz <pasta> [--conferir|--desfazer]   # o mesmo sobre uma CÓPIA (mesmos caminhos relativos); cópias de antes e
                                                               # estado ficam em <pasta>/_t23_antes; não exige a trava
    --forcar : no --desfazer, devolve mesmo que o arquivo tenha mudado depois de aplicar (perde o que mudou)
Ao aplicar, guarda antes/<arquivo>_antes_aplicar.cs (os bytes exatos daquele momento) e antes/aplicado.json (md5 de antes e de depois).
Prova: bash ../rodada.sh r17 "Adolescente no topo da escadaria"   (ver PROVA.txt)
"""
import os, sys, json, hashlib

RAIZ_REAL = r"D:\Pipa Verse\Pipa-Verse"
AQUI = os.path.dirname(os.path.abspath(__file__))


def _arg(nome):
    return sys.argv[sys.argv.index(nome) + 1] if nome in sys.argv and sys.argv.index(nome) + 1 < len(sys.argv) else None


RAIZ = os.path.abspath(_arg("--raiz")) if _arg("--raiz") else RAIZ_REAL
COPIA = os.path.normcase(RAIZ) != os.path.normcase(RAIZ_REAL)
S = os.path.join(RAIZ, r"PipaVerse-Unity63\Assets\PipaVerse\Scripts")
ANTES = os.path.join(RAIZ, "_t23_antes") if COPIA else os.path.join(AQUI, "antes")
ESTADO = os.path.join(ANTES, "aplicado.json")
ARQ = {
    "Corpo": os.path.join(S, r"Mundo\CorpoLuta.cs"),
    "Reacao": os.path.join(S, r"ReacaoNpc.cs"),
    "Golpes": os.path.join(S, r"Golpes.cs"),
    "Ativo": os.path.join(S, r"GTA4\Corpo\CorpoAtivo.cs"),
    "Quedas": os.path.join(S, r"GTA4\Corpo\CorpoAtivo.Quedas.cs"),
    "Diag": os.path.join(RAIZ, r"tools\ue\rs\t23_chao_diag.cs"),
}
E = []  # (arquivo, antes, depois) - GERADO de novo4/trabalho/*.cs (copias de trabalho = como os arquivos ficam) contra os arquivos do disco

# 1) CorpoLuta.cs — trecho 1 de 6
E.append(('Corpo',
"""            passo = Vector3.zero; folga = float.PositiveInfinity;
            if (vitima == null || pePorQuadro == null || !MapaDeitado(vitima)) return false;
            var frente = rot * Vector3.forward; frente.y = 0f; frente.Normalize();
            // pé já girado uma vez só (antes: rot * l a cada passo, em cada vértice — 100 ms por golpe no editor, r14)
            int n = 0; foreach (var l in pePorQuadro) if (l != null) n += l.Count;
            if (pe == null || pe.Length < n) pe = new Vector3[n];
            n = 0; foreach (var l in pePorQuadro) if (l != null) foreach (var v in l) pe[n++] = rot * v;
            var centro = CentroDeitado(vitima, p0, out _);
            bool Livre(float s) { var dc = p0 + frente * s - centro; dc.y = 0f; return dc.magnitude >= DIST_MIN; }   // raiz a ≥ 0,46 m do tronco
            float sOk = -RECUO_MAX; bool bateu = false;
            for (float s = -RECUO_MAX; s <= PASSO_MAX + 1e-4f; s += 0.02f)
            {
                if (Penetra(p0 + frente * s, n, margem, out _)) { bateu = true; break; }
                if (!Livre(s)) break;
                sOk = s;
            }
            if (bateu) for (float s = sOk + 0.0025f; s < sOk + 0.02f; s += 0.0025f) { if (Penetra(p0 + frente * s, n, margem, out _) || !Livre(s)) break; sOk = s; }
            // 23/11/2026 (T23 novo3, r15: chute parava 16–18 mm e pisão 9 mm antes): a faixa por coluna é segura mas grossa (célula vazia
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
        }

        const float CELULA = 0.01f;        // 1 cm
        const int NG = 260;                // 2,6 m de lado
        static readonly float[] gBaixo = new float[NG * NG], gCima = new float[NG * NG];
        static Vector3 gOrigem; static Vector3[] pe;
        static Animator mapaDe; static Vector3 mapaQuadril; static Quaternion mapaRotQuadril;
        /// <summary>22/11/2026 (T23): quantas vezes a grade foi medida de novo (para a prova do custo).</summary>""",
"""            passo = Vector3.zero; folga = float.PositiveInfinity;
            passoSw.Restart(); string como = "-";   // 23/11/2026 (T23 novo4): custo real do golpe
            // 23/11/2026 (T23 novo4, ORDEM): a reação deste morador JÁ rodou neste quadro (o PrepararDeitado conferiu a pose e, logo depois,
            // o graph.Evaluate pode ter deixado o esqueleto na pose crua do clipe): daqui em diante não se lê o esqueleto dele — vale a
            // conferência feita lá. Com o [DefaultExecutionOrder(10)] do ReacaoNpc isto não acontece (o golpe roda antes); fica como trava.
            bool depois = vitima != null && Conferido(vitima);
            try {
            if (vitima == null || pePorQuadro == null) return false;
            var q = vitima.GetBoneTransform(HumanBodyBones.Hips); if (q == null) return false;
            Vector3 qp = depois ? confPos : q.position; Quaternion qr = depois ? confRot : q.rotation;
            // 23/11/2026 (T23 novo4, CQ): o golpe NUNCA monta mapa nem assa malha — só usa o mapa pronto desta pose. Quem monta é o
            // PrepararDeitado, nos quadros antes; o Golpes só começa o golpe no chão com MapaValido (o clique espera o mapa).
            bool temMapa = MapaDeitado(vitima, qp, qr);
            if (!temMapa) { como = "SEM MAPA: golpe sem passo pela malha (não devia acontecer — AVISAR)"; PassoParou = "sem_mapa"; return false; }
            var frente = rot * Vector3.forward; frente.y = 0f; frente.Normalize();
            // o mapa fica no referencial em que foi montado (quadril em prepQuadril/prepRot). Se o quadril saiu de lá (correção do deitado
            // entrando, corpo levantando), o PÉ é levado para o referencial do mapa — movimento rígido, distâncias iguais; o mapa não é refeito
            Vector3 pm = p0, fm = frente; Quaternion rm = rot; bool ajustado = false;
            if (qp != prepQuadril || !MesmoQ(qr, prepRot))
            { var aj = prepRot * Quaternion.Inverse(qr); pm = prepQuadril + aj * (p0 - qp); fm = aj * frente; rm = aj * rot; ajustado = true; }
            // pé já girado uma vez só (antes: rot * l a cada passo, em cada vértice — 100 ms por golpe no editor, r14)
            int n = 0; foreach (var l in pePorQuadro) if (l != null) n += l.Count;
            if (pe == null || pe.Length < n) pe = new Vector3[n];
            n = 0; foreach (var l in pePorQuadro) if (l != null) foreach (var v in l) pe[n++] = rm * v;
            var centro = depois ? qp + qr * prepCentroRel : CentroDeitado(vitima, p0, out _);   // ORDEM: sem ler o esqueleto
            bool Livre(float s) { var dc = p0 + frente * s - centro; dc.y = 0f; return dc.magnitude >= DIST_MIN; }   // raiz a ≥ 0,46 m do tronco
            como = "mapa já pronto" + (ajustado ? ", pé levado ao referencial do mapa" : "");
            float sOk = -RECUO_MAX; bool bateu = false;
            for (float s = -RECUO_MAX; s <= PASSO_MAX + 1e-4f; s += 0.02f)
            {
                if (Penetra(pm + fm * s, n, margem, out _)) { bateu = true; break; }
                if (!Livre(s)) break;
                sOk = s;
            }
            if (bateu) for (float s = sOk + 0.0025f; s < sOk + 0.02f; s += 0.0025f) { if (Penetra(pm + fm * s, n, margem, out _) || !Livre(s)) break; sOk = s; }
            // 23/11/2026 (T23 novo3, r15: chute parava 16–18 mm e pisão 9 mm antes): a faixa por coluna é segura mas grossa (célula vazia
            // herda a vizinha = corpo 1 cm mais gordo na silhueta; parede lateral enche a coluna inteira). Ajuste EXATO como a prova mede:
            // distância 3D vértice do sapato × triângulos do corpo e "dentro" pelo raio vertical; 1 mm por vez.
            PassoParou = bateu ? "malha" : "nao_alcanca";
            if (bateu)
            {
                int volta = 0;
                while (volta < 30 && PertoExato(pm + fm * sOk, n, MARGEM_EXATA, true, out _)) { sOk -= 0.001f; volta++; }
                if (volta > 0) PassoParou = "recuou_" + volta + "mm";
                else
                {
                    float sFim = Mathf.Min(PASSO_MAX, sOk + AVANCO_EXATO); PassoParou = "limite_avanco";
                    float s = sOk + 0.001f;
                    while (s <= sFim + 1e-5f)
                    {
                        if (!Livre(s)) { PassoParou = "distancia_min"; break; }
                        if (PertoExato(pm + fm * s, n, MARGEM_EXATA, true, out var dmin, CORTE_EXATO)) { PassoParou = "malha_exata"; break; }
                        sOk = s; s += 0.001f;
                        // 23/11/2026 (T23 novo4): a distância do sapato à malha muda no máximo 1 mm por mm de passo — os próximos k mm ficam
                        // a ≥ MARGEM_EXATA com certeza; neles só confere o "dentro" (raio) e a distância ao tronco (mesmo resultado do 1 em 1 mm)
                        // (o pé aqui é uma nuvem RÍGIDA — os 4 quadros do contato já juntos — que só translada por 'frente'; a distância de
                        // um ponto a um conjunto fixo é 1-Lipschitz). Sobra de 0,25 mm: arredondamento do float a 1–2 km da origem (~0,1 mm).
                        int k = Mathf.FloorToInt((Mathf.Min(dmin, CORTE_EXATO) - MARGEM_EXATA) / 0.001f - 0.25f);
                        bool parou = false;
                        for (int j = 0; j < k && s <= sFim + 1e-5f; j++)
                        {
                            if (!Livre(s)) { PassoParou = "distancia_min"; parou = true; break; }
                            if (DentroExato(pm + fm * s, n, MARGEM_EXATA)) { PassoParou = "malha_exata"; parou = true; break; }
                            sOk = s; s += 0.001f;
                        }
                        if (parou) break;
                    }
                }
            }
            passo = frente * sOk;
            Penetra(pm + fm * sOk, n, margem, out folga);
            PertoExato(pm + fm * sOk, n, 0.03f, false, out var fx);   // folga prevista = a mesma medida da prova (3D; < 0 = dentro)
            if (!float.IsInfinity(fx)) folga = fx;
            return bateu;
            }
            finally
            {
                UltimoPassoMs = passoSw.Elapsed.TotalMilliseconds;
                UltimoPassoMontou = como + (depois ? " [golpe DEPOIS da reação no mesmo quadro]" : "");
            }
        }

        /// <summary>23/11/2026 (T23 novo4, prova): ms do último PassoNoChao (o do Golpes = custo REAL do golpe) e com que mapa ele saiu.</summary>
        public static double UltimoPassoMs; public static string UltimoPassoMontou = "-";
        static readonly System.Diagnostics.Stopwatch passoSw = new System.Diagnostics.Stopwatch();
        /// <summary>m até onde a busca fina mede a distância exata para saltar passos (≤ 1 cm: vizinhança 3×3 de colunas).</summary>
        const float CORTE_EXATO = 0.008f;

        const float CELULA = 0.01f;        // 1 cm
        const int NG = 260;                // 2,6 m de lado
        static readonly float[] gBaixo = new float[NG * NG], gCima = new float[NG * NG];
        static Vector3 gOrigem; static Vector3[] pe;
        /// <summary>22/11/2026 (T23): quantas vezes a grade foi medida de novo (para a prova do custo).</summary>"""))

# 2) CorpoLuta.cs — trecho 2 de 6
E.append(('Corpo',
"""
        /// <summary>Grade da faixa de altura da superfície da malha visível de 'vitima' (guardada enquanto a pose deitada não muda).</summary>
        static bool MapaDeitado(Animator vitima)
        {
            var q = vitima.GetBoneTransform(HumanBodyBones.Hips);
            if (q == null) return false;
            if (mapaDe == vitima && (q.position - mapaQuadril).sqrMagnitude < 1e-4f && Quaternion.Angle(q.rotation, mapaRotQuadril) < 1f) return true;
            mapaDe = vitima; mapaQuadril = q.position; mapaRotQuadril = q.rotation; MapasMedidos++;
            gOrigem = q.position - new Vector3(NG * CELULA * 0.5f, 0f, NG * CELULA * 0.5f);
            for (int i = 0; i < gCima.Length; i++) { gCima[i] = float.NegativeInfinity; gBaixo[i] = float.PositiveInfinity; }
            nTv = 0; nTt = 0;   // 23/11/2026 (T23 novo3): triângulos do corpo para o ajuste exato
            var mesh = new Mesh();
            foreach (var smr in vitima.GetComponentsInChildren<SkinnedMeshRenderer>(false))
            {
                if (!smr.enabled || smr.sharedMesh == null || !smr.gameObject.activeInHierarchy) continue;
                smr.BakeMesh(mesh, true); var m = smr.transform.localToWorldMatrix; var v = mesh.vertices;
                var w = new Vector3[v.Length];
                for (int i = 0; i < v.Length; i++) w[i] = m.MultiplyPoint3x4(v[i]);
                // a SUPERFÍCIE (triângulos amostrados a cada ≤ 1 cm), não só os vértices (prova r9: o pisão entrava 15 mm só com vértices)
                var tr = mesh.triangles;
                GuardarTris(w, tr);   // 23/11/2026 (T23 novo3)
                for (int i = 0; i < tr.Length; i += 3)
                {
                    Vector3 a = w[tr[i]], b = w[tr[i + 1]], c = w[tr[i + 2]];
                    float lado = Mathf.Max((b - a).sqrMagnitude, Mathf.Max((c - b).sqrMagnitude, (a - c).sqrMagnitude));""",
"""
        /// <summary>23/11/2026 (T23 novo4, CQ): há mapa PRONTO de 'vitima' e ela continua na pose dele (em relação ao quadril)? Não monta,
        /// não termina, não assa nada: quem monta é só o PrepararDeitado. 'qp'/'qr' = quadril (lido agora, ou o da conferência do quadro).</summary>
        static bool MapaDeitado(Animator vitima, Vector3 qp, Quaternion qr)
        {
            if (prepDe != vitima || prepFase != 4) return false;
            return Conferido(vitima) ? confIgual : PoseRel(vitima, qp, qr, prepPose);
        }

        /// <summary>23/11/2026 (T23 novo4, CQ): o golpe no chão pela malha pode começar AGORA em 'v' (mapa pronto e pose igual à dele).
        /// O Golpes só começa chute/pisão em quem está deitado com isto verdadeiro; senão guarda o clique e espera.</summary>
        public static bool MapaValido(Animator v)
        {
            if (v == null) return false;
            var q = v.GetBoneTransform(HumanBodyBones.Hips); if (q == null) return false;
            bool cf = Conferido(v);
            return MapaDeitado(v, cf ? confPos : q.position, cf ? confRot : q.rotation);
        }

        /// <summary>O jogador clicou para bater em 'v' deitado e o mapa dele ainda não está pronto: por 1 s o preparo é dele (mesmo com
        /// outro deitado mais perto) e com orçamento maior (PREPARO_MS_CLIQUE).</summary>
        public static void Querer(Animator v) { querDe = v; querAte = Time.time + 1f; }
        static Animator querDe; static float querAte = -99f;

        // ------------------------------------------------------------------ 23/11/2026 (T23 novo4, ORDEM): golpe × reação no mesmo quadro
        // O esqueleto do morador deitado só está na pose que se VÊ (com a correção do PesNoChaoNpc.LateUpdate) do fim de um quadro até o
        // ReacaoNpc.Update do quadro seguinte reescrevê-lo com a pose crua do clipe (graph.Evaluate). O PrepararDeitado é chamado pelo
        // ReacaoNpc logo ANTES desse Evaluate: é o ponto fixo em que a pose é conferida. Se um golpe chegar depois dele no mesmo quadro,
        // usa essa conferência (pose igual? onde estava o quadril) e NÃO lê o esqueleto.
        static Animator confDe; static int confQuadro = -1; static bool confIgual; static Vector3 confPos; static Quaternion confRot = Quaternion.identity;
        /// <summary>Costela do deitado (CentroDeitado) em relação ao quadril, na pose do mapa.</summary>
        static Vector3 prepCentroRel;
        /// <summary>O PrepararDeitado de 'v' já rodou NESTE quadro (a reação pode ter reescrito o esqueleto depois dele).</summary>
        static bool Conferido(Animator v) => confDe == v && confQuadro == Time.frameCount;
        static bool MesmoQ(Quaternion a, Quaternion b) => a.x == b.x && a.y == b.y && a.z == b.z && a.w == b.w;

        // A pose do mapa é guardada EM RELAÇÃO AO QUADRIL (cabeça, mãos e pés): a correção do deitado (PesNoChaoNpc) e o começo do levantar
        // só giram/sobem o quadril com o corpo inteiro junto — a pose relativa não muda, o mapa continua valendo e o pé é levado ao
        // referencial do mapa. Só mudança de verdade na pose (braço, perna, tronco) invalida.
        static readonly HumanBodyBones[] POSE_OSSOS = { HumanBodyBones.Head, HumanBodyBones.LeftHand, HumanBodyBones.RightHand, HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot };
        /// <summary>(1 mm)²: quanto cada osso da assinatura pode ter saído do lugar em relação ao quadril (a 2 km da origem o float anda de
        /// 0,24 em 0,24 mm; menos que isso acusaria mudança que não houve).</summary>
        const float POSE_TOL2 = 1e-6f;
        static readonly Vector3[] prepPose = new Vector3[5], vistaPose = new Vector3[5]; static Animator vistaDe;   // pose do mapa / do último quadro visto
        static Vector3 donoP; static Quaternion donoR = Quaternion.identity;                                         // quadril do dono do mapa no quadro anterior
        static bool PoseRel(Animator v, Vector3 qp, Quaternion qr, Vector3[] p)
        {
            var inv = Quaternion.Inverse(qr);
            for (int i = 0; i < POSE_OSSOS.Length; i++)
            {
                var t = v.GetBoneTransform(POSE_OSSOS[i]);
                if (((t != null ? inv * (t.position - qp) : Vector3.zero) - p[i]).sqrMagnitude >= POSE_TOL2) return false;
            }
            return true;
        }
        static void GuardarPoseRel(Animator v, Vector3 qp, Quaternion qr, Vector3[] p)
        {
            var inv = Quaternion.Inverse(qr);
            for (int i = 0; i < POSE_OSSOS.Length; i++) { var t = v.GetBoneTransform(POSE_OSSOS[i]); p[i] = t != null ? inv * (t.position - qp) : Vector3.zero; }
        }

        // ------------------------------------------------------------------ 23/11/2026 (T23 novo4): mapa montado por partes, sem alocar
        /// <summary>ms por quadro que o preparo do mapa do deitado pode gastar.</summary>
        public static float PREPARO_MS = 2f;
        /// <summary>ms por quadro do preparo quando há um clique de golpe no chão esperando o mapa (Querer).</summary>
        public static float PREPARO_MS_CLIQUE = 5f;
        /// <summary>m do jogador ao quadril do deitado para preparar o mapa (o golpe no chão procura deitado até 2,4 m).</summary>
        public static float PREPARO_RAIO = 3.5f;
        /// <summary>° de giro do quadril (em relação ao referencial do mapa) a partir dos quais, com o corpo parado, a grade é refeita no
        /// referencial novo (as malhas já assadas são só giradas; nada é assado de novo).</summary>
        public static float REBASE_GRAUS = 0.25f;
        /// <summary>Para a prova: em quantos quadros o último mapa foi montado, o maior custo (ms) de um quadro e quantas vezes a grade foi
        /// passada para um referencial novo.</summary>
        public static int PreparoQuadros; public static double PreparoMsMax; public static int Rebases;
        static Animator prepDe; static Vector3 prepQuadril; static Quaternion prepRot = Quaternion.identity; static int prepFase, prepI;   // fase 4 = pronto
        static readonly System.Collections.Generic.List<SkinnedMeshRenderer> prepSmrs = new System.Collections.Generic.List<SkinnedMeshRenderer>();
        static readonly System.Collections.Generic.List<Vector3> lv = new System.Collections.Generic.List<Vector3>();
        static readonly System.Collections.Generic.List<int> lt = new System.Collections.Generic.List<int>();
        static Mesh prepMesh;
        static readonly System.Diagnostics.Stopwatch prepSw = new System.Diagnostics.Stopwatch();
        static Vector3[] tbMin = new Vector3[0], tbMax = new Vector3[0];   // caixa de cada triângulo (busca fina)
        static bool gradeLiberada;   // a grade e as colunas só são feitas com o quadril parado, no referencial final

        /// <summary>23/11/2026 (T23 novo4): chamado a cada quadro enquanto o morador está deitado (ReacaoNpc, ANTES do graph.Evaluate; e
        /// CorpoAtivo, corpo físico caído) — monta o mapa dele por partes (≤ PREPARO_MS por quadro). As malhas são assadas a partir do
        /// 2º quadro deitado (1 quadro para conferir que a pose parou em relação ao quadril), mesmo com a correção do deitado ainda
        /// entrando; a grade é feita quando o quadril para, já no referencial final. Só o deitado mais perto do jogador (ou o do clique).</summary>
        public static void PrepararDeitado(Animator vitima, Vector3 jogador)
        {
            if (vitima == null) return;
            var q = vitima.GetBoneTransform(HumanBodyBones.Hips); if (q == null) return;
            Vector3 qp = q.position; Quaternion qr = q.rotation;
            bool dono = prepDe == vitima && prepFase != 0;
            bool igual = dono && PoseRel(vitima, qp, qr, prepPose);
            // ORDEM: conferência do quadro, com o esqueleto ainda na pose do fim do quadro anterior (quem chama é o ReacaoNpc, antes do Evaluate)
            if (dono) { confDe = vitima; confQuadro = Time.frameCount; confIgual = igual; confPos = qp; confRot = qr; }
            float dist = DistXZ(qp, jogador);
            if (dist > PREPARO_RAIO) return;
            bool querido = querDe == vitima && Time.time < querAte;
            double ms = querido ? PREPARO_MS_CLIQUE : PREPARO_MS;
            if (!igual)
            {
                // outro deitado já tem (ou está montando) o mapa: fica com ele se é o do clique, ou se está mais perto do jogador
                if (!dono && !querido && prepDe != null && prepDe.isActiveAndEnabled && Deitado(prepDe))
                {
                    if (querDe == prepDe && Time.time < querAte) return;
                    var qo = prepDe.GetBoneTransform(HumanBodyBones.Hips);
                    if (qo != null && DistXZ(qo.position, jogador) < dist) return;
                }
                // só (re)começa com a pose PARADA em relação ao quadril (igual à do quadro anterior): malhas assadas em quadros diferentes
                // têm de ser da mesma pose
                bool parado = vistaDe == vitima && PoseRel(vitima, qp, qr, vistaPose);
                vistaDe = vitima; GuardarPoseRel(vitima, qp, qr, vistaPose);
                if (!parado) return;
                Recomecar(vitima, qp, qr);
                Continuar(qp, qr, ms);
                donoP = qp; donoR = qr;
                return;
            }
            bool quieto = qp == donoP && MesmoQ(qr, donoR); donoP = qp; donoR = qr;
            if (prepFase == 1) { Continuar(qp, qr, ms); return; }   // assando (o quadril pode estar entrando na correção do deitado)
            if (prepFase == 2 && !gradeLiberada)
            {
                // malhas prontas: a grade espera o quadril parar e é feita no referencial em que ele parou (teste por coluna na vertical
                // de verdade; o golpe com o corpo parado não precisa levar o pé a outro referencial)
                if (!quieto) return;
                if (qp != prepQuadril || !MesmoQ(qr, prepRot)) Rebasear(qp, qr);
                gradeLiberada = true;
                return;
            }
            if (prepFase < 4) { Continuar(qp, qr, ms); return; }
            // pronto e o quadril girou depois (PesNoChaoNpc mediu de novo): com o corpo parado, passa a grade para o referencial de agora
            if (quieto && Quaternion.Angle(qr, prepRot) > REBASE_GRAUS) Rebasear(qp, qr);
        }

        static float DistXZ(Vector3 a, Vector3 b) { a.y = 0f; b.y = 0f; return Vector3.Distance(a, b); }

        static void LimparGrade()
        {
            gOrigem = prepQuadril - new Vector3(NG * CELULA * 0.5f, 0f, NG * CELULA * 0.5f);
            for (int i = 0; i < gCima.Length; i++) { gCima[i] = float.NegativeInfinity; gBaixo[i] = float.PositiveInfinity; }
            for (int i = 0; i < cCab.Length; i++) { cCab[i] = -1; cMin[i] = float.PositiveInfinity; cMax[i] = float.NegativeInfinity; }
            nE = 0;
        }

        /// <summary>Mapa novo de 'vitima' (só o PrepararDeitado chama): referencial = quadril de agora.</summary>
        static void Recomecar(Animator vitima, Vector3 qp, Quaternion qr)
        {
            prepDe = vitima; prepQuadril = qp; prepRot = qr; GuardarPoseRel(vitima, qp, qr, prepPose); prepFase = 1; prepI = 0; MapasMedidos++;
            var pn = vitima.GetBoneTransform(HumanBodyBones.Neck);
            prepCentroRel = Quaternion.Inverse(qr) * ((pn != null ? Vector3.Lerp(qp, pn.position, 0.4f) : qp) - qp);
            confDe = vitima; confQuadro = Time.frameCount; confIgual = true; confPos = qp; confRot = qr;   // o preparo novo É a pose conferida neste quadro
            PreparoQuadros = 0; PreparoMsMax = 0; gradeLiberada = false;
            LimparGrade();
            nTv = 0; nTt = 0;
            vitima.GetComponentsInChildren(false, prepSmrs);
            if (prepMesh == null) prepMesh = new Mesh();
        }

        /// <summary>Corpo parado com o quadril girado em relação ao referencial do mapa: gira os vértices já guardados para o referencial
        /// de agora e refaz só a grade e as colunas (por partes). Nada é assado de novo.</summary>
        static void Rebasear(Vector3 qp, Quaternion qr)
        {
            prepSw.Restart();
            var aj = qr * Quaternion.Inverse(prepRot);
            for (int i = 0; i < nTv; i++) tv[i] = qp + aj * (tv[i] - prepQuadril);
            prepQuadril = qp; prepRot = qr; LimparGrade(); prepFase = 2; prepI = 0; gradeLiberada = true; Rebases++;
            double gasto = prepSw.Elapsed.TotalMilliseconds; if (gasto > PreparoMsMax) PreparoMsMax = gasto;
        }

        /// <summary>Continua o mapa do dono por até 'ms' (nunca recomeça). 'qp'/'qr' = quadril de agora: a malha assada agora é levada
        /// para o referencial do mapa (o corpo pode ter girado/subido inteiro desde que o preparo começou).</summary>
        static void Continuar(Vector3 qp, Quaternion qr, double ms)
        {
            prepSw.Restart();
            if (prepFase < 4) PreparoQuadros++;
            bool levar = qp != prepQuadril || !MesmoQ(qr, prepRot); var aj = prepRot * Quaternion.Inverse(qr);
            while (prepFase < 4 && prepSw.Elapsed.TotalMilliseconds < ms)
            {
                if (prepFase == 1)
                {
                    if (prepI >= prepSmrs.Count) { prepFase = 2; prepI = 0; if (!gradeLiberada) break; continue; }
                    var smr = prepSmrs[prepI++];
                    if (smr == null || !smr.enabled || smr.sharedMesh == null || !smr.gameObject.activeInHierarchy) continue;
                    smr.BakeMesh(prepMesh, true); GuardarMalha(prepMesh, smr.transform.localToWorldMatrix, levar, aj, qp);
                }
                else if (prepFase == 2)
                {
                    if (!gradeLiberada) break;
                    int fim = Mathf.Min(nTt, prepI + 3 * 512); AmostrarFaixa(prepI, fim); prepI = fim;
                    if (prepI >= nTt)
                    {
                        prepFase = 3; prepI = 0;
                        if (tbMin.Length < nTt / 3) { tbMin = new Vector3[nTt / 3 + 1024]; tbMax = new Vector3[tbMin.Length]; }
                    }
                }
                else
                {
                    int fim = Mathf.Min(nTt, prepI + 3 * 1024); MontarColunas(prepI, fim); prepI = fim;
                    if (prepI >= nTt) prepFase = 4;
                }
            }
            double gasto = prepSw.Elapsed.TotalMilliseconds; if (gasto > PreparoMsMax) PreparoMsMax = gasto;
        }

        /// <summary>Vértices (mundo, no referencial do mapa) e triângulos da malha assada entram em tv/tt sem alocar (mesma ordem de mesh.triangles).</summary>
        static void GuardarMalha(Mesh mesh, Matrix4x4 m, bool levar, Quaternion aj, Vector3 qp)
        {
            mesh.GetVertices(lv); int nv = lv.Count;
            if (tv.Length < nTv + nv) System.Array.Resize(ref tv, Mathf.Max(nTv + nv, tv.Length * 2));
            for (int i = 0; i < nv; i++) { var w = m.MultiplyPoint3x4(lv[i]); tv[nTv + i] = levar ? prepQuadril + aj * (w - qp) : w; }
            for (int sm = 0; sm < mesh.subMeshCount; sm++)
            {
                if (mesh.GetTopology(sm) != MeshTopology.Triangles) continue;
                mesh.GetTriangles(lt, sm); int nt = lt.Count;
                if (tt.Length < nTt + nt) System.Array.Resize(ref tt, Mathf.Max(nTt + nt, tt.Length * 2));
                for (int i = 0; i < nt; i++) tt[nTt + i] = lt[i] + nTv;
                nTt += nt;
            }
            nTv += nv;
        }

        /// <summary>A SUPERFÍCIE (triângulos amostrados a cada ≤ 1 cm) na faixa de altura de cada coluna (prova r9: o pisão entrava
        /// 15 mm só com vértices). Triângulos tt[t0..t1).</summary>
        static void AmostrarFaixa(int t0, int t1)
        {
            {
                for (int i = t0; i < t1; i += 3)
                {
                    Vector3 a = tv[tt[i]], b = tv[tt[i + 1]], c = tv[tt[i + 2]];
                    float lado = Mathf.Max((b - a).sqrMagnitude, Mathf.Max((c - b).sqrMagnitude, (a - c).sqrMagnitude));"""))

# 3) CorpoLuta.cs — trecho 3 de 6
E.append(('Corpo',
"""            }
            Object.Destroy(mesh);
            MontarColunas();   // 23/11/2026 (T23 novo3)
            return true;
        }""",
"""            }
        }"""))

# 4) CorpoLuta.cs — trecho 4 de 6
E.append(('Corpo',
"""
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
                int ix0 = Mathf.Max(0, Mathf.FloorToInt((x0 - gOrigem.x) / CELULA)), ix1 = Mathf.Min(NG - 1, Mathf.FloorToInt((x1 - gOrigem.x) / CELULA));""",
"""
        /// <summary>Cada triângulo entra nas colunas de 1 cm que a caixa XZ dele toca; cada coluna guarda o y mín/máx dessas caixas.
        /// 23/11/2026 (T23 novo4): por partes (triângulos tt[t0..t1), mesma ordem) e guarda a caixa 3D do triângulo.</summary>
        static void MontarColunas(int t0, int t1)
        {
            for (int t = t0; t < t1; t += 3)
            {
                Vector3 a = tv[tt[t]], b = tv[tt[t + 1]], c = tv[tt[t + 2]];
                float x0 = Mathf.Min(a.x, Mathf.Min(b.x, c.x)), x1 = Mathf.Max(a.x, Mathf.Max(b.x, c.x));
                float z0 = Mathf.Min(a.z, Mathf.Min(b.z, c.z)), z1 = Mathf.Max(a.z, Mathf.Max(b.z, c.z));
                float y0 = Mathf.Min(a.y, Mathf.Min(b.y, c.y)), y1 = Mathf.Max(a.y, Mathf.Max(b.y, c.y));
                tbMin[t / 3] = new Vector3(x0, y0, z0); tbMax[t / 3] = new Vector3(x1, y1, z1);
                int ix0 = Mathf.Max(0, Mathf.FloorToInt((x0 - gOrigem.x) / CELULA)), ix1 = Mathf.Min(NG - 1, Mathf.FloorToInt((x1 - gOrigem.x) / CELULA));"""))

# 5) CorpoLuta.cs — trecho 5 de 6
E.append(('Corpo',
"""        /// 'limite' na vertical (o resto está a ≥ 'limite' com certeza, para limite ≤ 1 cm). 'parar' = sai no primeiro que falhar.</summary>
        static bool PertoExato(Vector3 raiz, int n, float limite, bool parar, out float menor)
        {
            menor = float.PositiveInfinity; bool falhou = false;
            for (int i = 0; i < n; i++)""",
"""        /// 'limite' na vertical (o resto está a ≥ 'limite' com certeza, para limite ≤ 1 cm). 'parar' = sai no primeiro que falhar.</summary>
        /// 23/11/2026 (T23 novo4): 'corte' (≤ 1 cm) alarga a vizinhança olhada para que min('menor', corte) seja um piso garantido da
        /// distância de TODOS os vértices (a busca fina salta os passos seguros); triângulo cuja caixa já está além do que importa não é
        /// medido (mesmo resultado).
        static bool PertoExato(Vector3 raiz, int n, float limite, bool parar, out float menor, float corte = 0f)
        {
            menor = float.PositiveInfinity; bool falhou = false;
            float faixa = Mathf.Max(limite, corte);
            for (int i = 0; i < n; i++)"""))

# 6) CorpoLuta.cs — trecho 6 de 6
E.append(('Corpo',
"""                    int k = (ix + dx) * NG + iz + dz;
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
        }""",
"""                    int k = (ix + dx) * NG + iz + dz;
                    if (cCab[k] >= 0 && w.y >= cMin[k] - faixa && w.y <= cMax[k] + faixa) { perto = true; break; }
                }
                if (!perto) continue;
                // dentro: raio para cima cruza a superfície um nº ímpar de vezes (só triângulos da própria coluna)
                bool pertoLimite = faixa <= limite || PertoColunas(w, ix, iz, limite);
                if (pertoLimite)
                {
                    int cruz = 0;
                    for (int e = cCab[ix * NG + iz]; e >= 0; e = eProx[e]) if (RaioCima(w, eTri[e])) cruz++;
                    if ((cruz & 1) == 1) { menor = -0.001f; return true; }
                }
                for (int dx = -1; dx <= 1; dx++) for (int dz = -1; dz <= 1; dz++)
                    for (int e = cCab[(ix + dx) * NG + iz + dz]; e >= 0; e = eProx[e])
                    {
                        int t = eTri[e];
                        float cut = parar ? Mathf.Min(menor, faixa) : menor;
                        Vector3 mn = tbMin[t / 3], mx = tbMax[t / 3];
                        float ex = Mathf.Max(0f, Mathf.Max(mn.x - w.x, w.x - mx.x)), ey = Mathf.Max(0f, Mathf.Max(mn.y - w.y, w.y - mx.y)), ez = Mathf.Max(0f, Mathf.Max(mn.z - w.z, w.z - mx.z));
                        if (ex * ex + ey * ey + ez * ez >= cut * cut) continue;
                        float d = DistTri(w, tv[tt[t]], tv[tt[t + 1]], tv[tt[t + 2]]);
                        if (d < menor) menor = d;
                    }
                if (menor < limite) { falhou = true; if (parar) return true; }
            }
            return falhou;
        }

        /// <summary>23/11/2026 (T23 novo4): a vizinhança 3×3 de colunas tem triângulo a menos de 'limite' na vertical de 'w'?</summary>
        static bool PertoColunas(Vector3 w, int ix, int iz, float limite)
        {
            for (int dx = -1; dx <= 1; dx++) for (int dz = -1; dz <= 1; dz++)
            {
                int k = (ix + dx) * NG + iz + dz;
                if (cCab[k] >= 0 && w.y >= cMin[k] - limite && w.y <= cMax[k] + limite) return true;
            }
            return false;
        }

        /// <summary>23/11/2026 (T23 novo4): só o "dentro" do PertoExato (mesmo filtro por 'limite' e mesmo raio), para os passos em
        /// que a distância já é garantida ≥ limite.</summary>
        static bool DentroExato(Vector3 raiz, int n, float limite)
        {
            for (int i = 0; i < n; i++)
            {
                var w = raiz + pe[i];
                int ix = Mathf.FloorToInt((w.x - gOrigem.x) / CELULA), iz = Mathf.FloorToInt((w.z - gOrigem.z) / CELULA);
                if (ix < 1 || ix >= NG - 1 || iz < 1 || iz >= NG - 1) continue;
                if (!PertoColunas(w, ix, iz, limite)) continue;
                int cruz = 0;
                for (int e = cCab[ix * NG + iz]; e >= 0; e = eProx[e]) if (RaioCima(w, eTri[e])) cruz++;
                if ((cruz & 1) == 1) return true;
            }
            return false;
        }"""))

# 7) ReacaoNpc.cs — trecho 1 de 3
E.append(('Reacao',
"""    /// </summary>
    public class ReacaoNpc : MonoBehaviour""",
"""    /// </summary>
    // 23/11/2026 (T23 novo4, ORDEM): depois de Jogo/Jogador/Golpes (ordem 0) — o golpe do jogador sempre vê o morador deitado na pose do
    // fim do quadro anterior (a que se vê), antes de o Update daqui reescrever o esqueleto com a pose crua do clipe (graph.Evaluate).
    // Era 0 = ordem indefinida em relação ao golpe (o mapa do deitado podia ser refeito inteiro no golpe).
    [DefaultExecutionOrder(10)]
    public class ReacaoNpc : MonoBehaviour"""))

# 8) ReacaoNpc.cs — trecho 2 de 3
E.append(('Reacao',
"""        public bool Caido => ativo && (clipe == CAIR || clipe == LEVANTAR);
        public string Clipe => clipe;""",
"""        public bool Caido => ativo && (clipe == CAIR || clipe == LEVANTAR);
        /// <summary>23/11/2026 (T23 novo4): já está levantando (o chute/pisão no chão não começa mais nele: o corpo sai do lugar antes do impacto).</summary>
        public bool Levantando => ativo && clipe == LEVANTAR;
        /// <summary>23/11/2026 (T23 novo4): um chute/pisão no chão está a caminho — deitado no fim da queda, continua deitado pelo menos
        /// mais 's' segundos (o impacto renova para NO_CHAO, linha do Atingir). Não faz nada se já está levantando ou ainda caindo.</summary>
        public void SegurarNoChao(float s) { if (ativo && clipe == CAIR && espera > 0f) espera = Mathf.Max(espera, s); }
        public string Clipe => clipe;"""))

# 9) ReacaoNpc.cs — trecho 3 de 3
E.append(('Reacao',
"""                espera -= dt;
                if (espera <= 0f) { var lg = GetComponent<PipaVerse.GTA4.LutadorGTA>(); if (lg != null && lg.Vida != null && lg.Vida.Nocauteado) espera = 0.25f; else Comecar(LEVANTAR); }   // GTA4: nocauteado fica no chão;          // levantar começa na pose final da queda (mesmo lugar)""",
"""                espera -= dt;
                // 23/11/2026 (T23 novo4): deitado parado — mapa da malha para o chute/pisão montado por partes (≤ 2 ms/quadro), não no golpe.
                // ANTES do Evaluate: aqui o corpo ainda está na pose do fim do quadro anterior (já com a correção do deitado do PesNoChaoNpc)
                if (clipe == CAIR && Jogador.Atual != null) CorpoLuta.PrepararDeitado(CorpoLuta.Anim(morador), Jogador.Atual.transform.position);
                if (espera <= 0f) { var lg = GetComponent<PipaVerse.GTA4.LutadorGTA>(); if (lg != null && lg.Vida != null && lg.Vida.Nocauteado) espera = 0.25f; else Comecar(LEVANTAR); }   // GTA4: nocauteado fica no chão;          // levantar começa na pose final da queda (mesmo lugar)"""))

# 10) Golpes.cs — trecho 1 de 7
E.append(('Golpes',
"""        Morador alvo; Animator animAlvo; Transform ossoPonta; Vector3 pontaLocal, origem0, passoFeito; bool temPonta, passoOk;
""",
"""        Morador alvo; Animator animAlvo; Transform ossoPonta; Vector3 pontaLocal, origem0, passoFeito; bool temPonta, passoOk;
        // 23/11/2026 (T23 novo4): o golpe no chão pela malha só COMEÇA com o mapa do deitado pronto (CorpoLuta.MapaValido) — o golpe nunca
        // monta o mapa. Se o mapa ainda não está pronto (acabou de cair), o clique fica guardado até ESPERA_MAPA_S e o golpe sai quando
        // ficar; passou disso, o clique é descartado. Do começo do golpe até o impacto o morador é segurado no chão (SEGURA_S por quadro).
        public static float ESPERA_MAPA_S = 1.2f, SEGURA_S = 0.25f;
        string pendenteClipe; float pendenteAte; Morador pendenteAlvo; ReacaoNpc seguraR; PipaVerse.GTA4.CorpoAtivo seguraC;
        /// <summary>O golpe no chão em 'm' iria pela malha (ele está deitado de verdade) e o mapa dele ainda não está pronto.</summary>
        bool EsperaMapa(Morador m)
        {
            var a = CorpoLuta.Anim(m);
            if (a == null || !CorpoLuta.Deitado(a) || CorpoLuta.MapaValido(a)) return false;
            var an = CorpoLuta.Anim(j); if (an == null || an.GetComponentInParent<PoseCalculadaGenies>() == null) return false;   // sem malha do pé: não vai pela malha
            CorpoLuta.Querer(a); return true;
        }
"""))

# 11) Golpes.cs — trecho 2 de 7
E.append(('Golpes',
"""            // 19/11/2026 (T21): chute no chão — vira para a costela de quem está deitado (não para os pés, onde ficou a raiz dele)
            centroDeitado = NoChao(c) && CorpoLuta.Deitado(animAlvo);
            if (centroDeitado) { dd = CorpoLuta.CentroDeitado(animAlvo, p, out _) - p; dd.y = 0f; }
            if (dd.sqrMagnitude > 1e-4f) { j.facing = Tri.YawDe(dd); rot = Tri.Rot(j.facing); }
            var an = CorpoLuta.Anim(j); var pc = an != null ? an.GetComponentInParent<PoseCalculadaGenies>() : null;
            if (pc != null && animAlvo != null && pc.PontaDoGolpe(c, Impacto(c), 1f, out pontaLocal, out var nome)) { ossoPonta = pc.Osso(nome); temPonta = ossoPonta != null; }
            // 22/11/2026 (T23): golpe no chão — o passo vem da MALHA: o pé (sapato) dos quadros do contato encosta no topo da malha de quem
            // está deitado, sem entrar (antes a mira fixa a 11 cm do meio do tronco punha a ponta do sapato 5–6 cm dentro do corpo)
            passoMalha = false; contatoMalha = false;
            if (centroDeitado && temPonta && pc != null)
            {
                int qi = Mathf.RoundToInt(Impacto(c));
                var pes = new System.Collections.Generic.List<Vector3>[4];
                for (int k = 0; k < pes.Length; k++) pes[k] = pc.MalhaPeNoQuadro(c, qi - 1 + k);
                if (pes[1] != null && pes[1].Count > 0) { contatoMalha = CorpoLuta.PassoNoChao(animAlvo, transform.position, rot, pes, c == PISAO_CHAO ? MARGEM_PISAO : MARGEM_CHUTE, out passoChao, out folgaMalha); passoMalha = true; }
            }
        }

        /// <summary>19/11/2026 (T21): o morador está no chão (reação de queda animada ou corpo físico caído).</summary>
        public static bool Deitado(Morador m)
        {
            if (m == null) return false;
            if (m.GetComponent<ReacaoNpc>() is ReacaoNpc r && r != null && r.Caido) return true;
            return m.GetComponent<PipaVerse.GTA4.CorpoAtivo>() is PipaVerse.GTA4.CorpoAtivo c && c != null && c.NoChao;""",
"""            // 19/11/2026 (T21): chute no chão — vira para a costela de quem está deitado (não para os pés, onde ficou a raiz dele)
            centroDeitado = NoChao(c) && Deitado(alvo) && CorpoLuta.Deitado(animAlvo);   // 23/11 (T23 novo4): só em quem conta como deitado (não levantando)
            if (centroDeitado) { dd = CorpoLuta.CentroDeitado(animAlvo, p, out _) - p; dd.y = 0f; }
            if (dd.sqrMagnitude > 1e-4f) { j.facing = Tri.YawDe(dd); rot = Tri.Rot(j.facing); }
            var an = CorpoLuta.Anim(j); var pc = an != null ? an.GetComponentInParent<PoseCalculadaGenies>() : null;
            if (pc != null && animAlvo != null && pc.PontaDoGolpe(c, Impacto(c), 1f, out pontaLocal, out var nome)) { ossoPonta = pc.Osso(nome); temPonta = ossoPonta != null; }
            // 22/11/2026 (T23): golpe no chão — o passo vem da MALHA: o pé (sapato) dos quadros do contato encosta no topo da malha de quem
            // está deitado, sem entrar (antes a mira fixa a 11 cm do meio do tronco punha a ponta do sapato 5–6 cm dentro do corpo)
            passoMalha = false; contatoMalha = false; seguraR = null; seguraC = null;
            if (centroDeitado && temPonta && pc != null)
            {
                int qi = Mathf.RoundToInt(Impacto(c));
                var pes = new System.Collections.Generic.List<Vector3>[4];
                for (int k = 0; k < pes.Length; k++) pes[k] = pc.MalhaPeNoQuadro(c, qi - 1 + k);
                if (pes[1] != null && pes[1].Count > 0) { contatoMalha = CorpoLuta.PassoNoChao(animAlvo, transform.position, rot, pes, c == PISAO_CHAO ? MARGEM_PISAO : MARGEM_CHUTE, out passoChao, out folgaMalha); passoMalha = true;
                    seguraR = alvo.GetComponent<ReacaoNpc>(); seguraC = alvo.GetComponent<PipaVerse.GTA4.CorpoAtivo>();   // fica no chão até o impacto
                    if (seguraR != null) seguraR.SegurarNoChao(SEGURA_S); if (seguraC != null) seguraC.SegurarNoChao(SEGURA_S); }
            }
        }

        /// <summary>19/11/2026 (T21): o morador está no chão (reação de queda animada ou corpo físico caído).</summary>
        public static bool Deitado(Morador m)
        {
            if (m == null) return false;
            if (m.GetComponent<ReacaoNpc>() is ReacaoNpc r && r != null && r.Caido) return !r.Levantando;   // 23/11 (T23 novo4): levantando não é mais alvo de golpe no chão
            return m.GetComponent<PipaVerse.GTA4.CorpoAtivo>() is PipaVerse.GTA4.CorpoAtivo c && c != null && c.NoChao;"""))

# 12) Golpes.cs — trecho 3 de 7
E.append(('Golpes',
"""            if (apanhando) return false;
            if (ativo && !emGuarda)""",
"""            if (apanhando) return false;
            if (pendenteClipe != null) return true;   // T23 novo4: já há um golpe no chão esperando o mapa
            if (ativo && !emGuarda)"""))

# 13) Golpes.cs — trecho 4 de 7
E.append(('Golpes',
"""            if (string.IsNullOrEmpty(c) || PoseCalculadaGenies.Quadros(c) == 0) return false;
            entrando = !ativo;                 // vindo da animação normal: mistura a entrada""",
"""            if (string.IsNullOrEmpty(c) || PoseCalculadaGenies.Quadros(c) == 0) return false;
            // 23/11/2026 (T23 novo4): golpe no chão em quem está deitado e ainda sem mapa pronto — guarda e espera (Update)
            if (NoChao(c) && DeitadoAFrente(2.4f) is Morador mEsp && mEsp != null && EsperaMapa(mEsp)) { pendenteClipe = c; pendenteAlvo = mEsp; pendenteAte = Time.time + ESPERA_MAPA_S; filaClipe = null; return true; }
            entrando = !ativo;                 // vindo da animação normal: mistura a entrada"""))

# 14) Golpes.cs — trecho 5 de 7
E.append(('Golpes',
"""            { ativo = true; emGuarda = true; tGuarda = 0f; peso = 0f; origem = transform.position; rot = Tri.Rot(j.facing); soTronco = Andando(); Pernas(); }   // GTA4 LUT-11
            if (apanhando) { AtualizarApanhando(Time.deltaTime); return; }""",
"""            { ativo = true; emGuarda = true; tGuarda = 0f; peso = 0f; origem = transform.position; rot = Tri.Rot(j.facing); soTronco = Andando(); Pernas(); }   // GTA4 LUT-11
            // 23/11/2026 (T23 novo4): golpe no chão guardado à espera do mapa do deitado — sai quando o mapa fica pronto; descartado se
            // passou ESPERA_MAPA_S, se o jogador apanhou/não pode bater, ou se não há mais ninguém deitado à frente
            if (pendenteClipe != null)
            {
                if (apanhando || Time.time > pendenteAte || (ativo && !emGuarda) || (!ativo && (j == null || j.congelado || j.Escalando)) || pendenteAlvo == null || !Deitado(pendenteAlvo)) pendenteClipe = null;
                else if (!EsperaMapa(pendenteAlvo))   // mapa pronto (enquanto espera não varre os moradores: só olha o alvo guardado)
                {
                    var cp = pendenteClipe; float ate = pendenteAte; pendenteClipe = null;
                    if (DeitadoAFrente(2.4f) == pendenteAlvo) { Comecar(cp); if (pendenteClipe != null) pendenteAte = ate; }   // ainda é ele à frente
                }
            }
            if (apanhando) { AtualizarApanhando(Time.deltaTime); return; }"""))

# 15) Golpes.cs — trecho 6 de 7
E.append(('Golpes',
"""            float imp = Impacto(clipe);
            // independente do FPS (o editor chega a pular 6 quadros da animação de uma vez): o passo sempre se completa e o contato""",
"""            float imp = Impacto(clipe);
            if (passoMalha && !acertou) { if (seguraR != null) seguraR.SegurarNoChao(SEGURA_S); if (seguraC != null) seguraC.SegurarNoChao(SEGURA_S); }   // T23 novo4: deitado até o impacto
            // independente do FPS (o editor chega a pular 6 quadros da animação de uma vez): o passo sempre se completa e o contato"""))

# 16) Golpes.cs — trecho 7 de 7
E.append(('Golpes',
"""            if (filaClipe != null && NoChao(filaClipe))   // T23: o golpe no chão guardado sai como foi escolhido (se o morador ainda está deitado)
            { if (DeitadoAFrente(2.4f) != null) { Comecar(filaClipe); return; } filaClipe = null; }
            if (filaClipe != null) { var c = PipaVerse.GTA4.PonteLuta.ClipeDoJogador(gameObject, filaBotaoSoco ? PipaVerse.GTA4.BotaoLuta.Ataque : PipaVerse.GTA4.BotaoLuta.Chute, false) ?? filaClipe; if (PoseCalculadaGenies.Quadros(c) == 0) c = filaClipe; Comecar(c); return; }   // GTA4: combo só segue se acertou
            // golpe terminou na guarda: fica em guarda viva (a guarda em laço começa no mesmo quadro 0)""",
"""            if (filaClipe != null && NoChao(filaClipe))   // T23: o golpe no chão guardado sai como foi escolhido (se o morador ainda está deitado)
            { if (DeitadoAFrente(2.4f) != null) { Comecar(filaClipe); if (pendenteClipe == null) return; } filaClipe = null; }   // T23 novo4: guardado à espera do mapa = segue para a guarda
            if (filaClipe != null) { var c = PipaVerse.GTA4.PonteLuta.ClipeDoJogador(gameObject, filaBotaoSoco ? PipaVerse.GTA4.BotaoLuta.Ataque : PipaVerse.GTA4.BotaoLuta.Chute, false) ?? filaClipe; if (PoseCalculadaGenies.Quadros(c) == 0) c = filaClipe; Comecar(c); if (pendenteClipe == null) return; }   // GTA4: combo só segue se acertou
            // golpe terminou na guarda: fica em guarda viva (a guarda em laço começa no mesmo quadro 0)"""))

# 17) CorpoAtivo.cs — trecho 1 de 1
E.append(('Ativo',
"""            if (Estado == EstadoCorpo.Levantando) SegurarQuadroJogador();
        }""",
"""            if (Estado == EstadoCorpo.Levantando) SegurarQuadroJogador();
            // 23/11/2026 (T23 novo4): morador caído (corpo físico) — mapa da malha para o chute/pisão montado por partes, antes do golpe.
            // No Update os ossos ainda estão como o LateUpdate do quadro anterior deixou (Escrever); o preparo só anda com a pose parada.
            if (Estado == EstadoCorpo.Caido && mor != null && PipaVerse.Jogador.Atual != null) PipaVerse.CorpoLuta.PrepararDeitado(PipaVerse.CorpoLuta.Anim(mor), PipaVerse.Jogador.Atual.transform.position);
        }"""))

# 18) CorpoAtivo.Quedas.cs — trecho 1 de 1
E.append(('Quedas',
"""        [ContextMenu("Teste: derrubar (nocaute)")]
        public void Derrubar()""",
"""        [ContextMenu("Teste: derrubar (nocaute)")]
        /// <summary>23/11/2026 (T23 novo4): um chute/pisão no chão está a caminho — caído, continua deitado pelo menos mais 's' segundos.</summary>
        public void SegurarNoChao(float s) { if (Estado == EstadoCorpo.Caido) tDeitadoAlvo = Mathf.Max(tDeitadoAlvo, tDeitado + s); }

        public void Derrubar()"""))

# 19) t23_chao_diag.cs — trecho 1 de 2
E.append(('Diag',
"""  static string Exata() => Campo("MARGEM_EXATA");
  static string tag, nomeNpc = ""; static string pasta = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-19/t23_chao_unity/medidas/";""",
"""  static string Exata() => Campo("MARGEM_EXATA");
  // 23/11/2026 (T23 novo4): campo cru (ms/quadros/texto) por reflexão
  static string Campo2(string n) { var f = typeof(PipaVerse.CorpoLuta).GetField(n, BindingFlags.Public | BindingFlags.Static); var v = f != null ? f.GetValue(null) : null; return v is double d ? d.ToString("0.0") : v != null ? v.ToString() : "-"; }
  static string tag, nomeNpc = ""; static string pasta = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-19/t23_chao_unity/medidas/";"""))

# 20) t23_chao_diag.cs — trecho 2 de 2
E.append(('Diag',
"""          { var pes4 = new List<Vector3>[4]; for (int k4 = 0; k4 < 4; k4++) pes4[k4] = pcj.MalhaPeNoQuadro(cl, 8 + k4); float mg = cl == PipaVerse.Golpes.PISAO_CHAO ? PipaVerse.Golpes.MARGEM_PISAO : PipaVerse.Golpes.MARGEM_CHUTE;
            int medidos = PipaVerse.CorpoLuta.MapasMedidos; var sw = System.Diagnostics.Stopwatch.StartNew(); PipaVerse.CorpoLuta.PassoNoChao(an, j.transform.position, PipaVerse.Tri.Rot(j.facing), pes4, mg, out _, out _); double guardado = sw.Elapsed.TotalMilliseconds; bool mediu = medidos != PipaVerse.CorpoLuta.MapasMedidos;
            typeof(PipaVerse.CorpoLuta).GetField("mapaDe", BindingFlags.NonPublic | BindingFlags.Static).SetValue(null, null); sw.Restart(); PipaVerse.CorpoLuta.PassoNoChao(an, j.transform.position, PipaVerse.Tri.Rot(j.facing), pes4, mg, out _, out _); double novo = sw.Elapsed.TotalMilliseconds;
            var pnc = npc.GetComponent<PipaVerse.Avatares.PesNoChaoNpc>();
            L($"   custo do passo pela malha: com o mapa guardado {guardado:0.0} ms (teve de medir de novo: {(mediu ? "sim" : "não")}); medindo o mapa {novo:0.0} ms; margem {mg * 1000f:0.0} mm, exata {Exata()}, passo parou: {Parou()} | deitado: folga malha×chão {(pnc != null ? (pnc.FolgaDeitado * 1000f).ToString("0.0") : "-")} mm"); }
          L($"{t:0.00} === GOLPE {golpeN}: {cl} (reação {re}, vida {vida:0}) | sola no clipe (q10, malha assada) {(mp != null && mp.Count > 0 ? (mp.Min(v => v.y) * 1000f).ToString("0") : "-")} mm; jogador.y − chão {(j.transform.position.y - Chao(j.transform.position)) * 1000f:0} mm"); }
      }
      clipeAnt = noChao ? cl : (cl == "pose_kb_guarda" ? clipeAnt : cl);
      // cliques: 1º agora; 2º e 3º guardados durante o golpe (fila); 4º depois do fim, já na guarda
      double tt = t - tFase;
      if (cliques == 0 && t < tFase) return;   // 0,6 s para o jogador assentar no chão
      if (cliques == 0) { Time.timeScale = 0.12f; L($"{t:0.00} assentado: sola de apoio × chão {(MenorY(ja, w => (w - ja.GetBoneTransform(HumanBodyBones.LeftFoot).position).sqrMagnitude < 0.04f) - Chao(j.transform.position)) * 1000f:0.0} mm; timeScale 0,12"); bool ok = g.Chutar(); cliques++; L($"{t:0.00} clique 1 -> {ok}"); }
      else if (cliques == 1 && golpeN == 1 && q > 4) { bool ok = g.Chutar(); cliques++; L($"{t:0.00} clique 2 (fila, durante {cl} q{q:0}) -> {ok}"); }""",
"""          { var pes4 = new List<Vector3>[4]; for (int k4 = 0; k4 < 4; k4++) pes4[k4] = pcj.MalhaPeNoQuadro(cl, 8 + k4); float mg = cl == PipaVerse.Golpes.PISAO_CHAO ? PipaVerse.Golpes.MARGEM_PISAO : PipaVerse.Golpes.MARGEM_CHUTE;
            string real = $"1º golpe REAL (Golpes) {Campo2("UltimoPassoMs")} ms ({Campo2("UltimoPassoMontou")}); preparo deitado {Campo2("PreparoQuadros")} quadros, maior {Campo2("PreparoMsMax")} ms/quadro";   // 23/11 (T23 novo4)
            int medidos = PipaVerse.CorpoLuta.MapasMedidos; var sw = System.Diagnostics.Stopwatch.StartNew(); PipaVerse.CorpoLuta.PassoNoChao(an, j.transform.position, PipaVerse.Tri.Rot(j.facing), pes4, mg, out _, out _); double guardado = sw.Elapsed.TotalMilliseconds; string parouMapa = Parou(); bool mediu = medidos != PipaVerse.CorpoLuta.MapasMedidos;
            var pnc = npc.GetComponent<PipaVerse.Avatares.PesNoChaoNpc>();
            L($"   {real}");
            L($"   custo do passo pela malha: com o mapa guardado {guardado:0.0} ms (teve de medir de novo: {(mediu ? "sim" : "não")}); mapa válido agora: {PipaVerse.CorpoLuta.MapaValido(an)}; margem {mg * 1000f:0.0} mm, exata {Exata()}, passo parou: {parouMapa} | deitado: folga malha×chão {(pnc != null ? (pnc.FolgaDeitado * 1000f).ToString("0.0") : "-")} mm"); }
          L($"{t:0.00} === GOLPE {golpeN}: {cl} (reação {re}, vida {vida:0}) | sola no clipe (q10, malha assada) {(mp != null && mp.Count > 0 ? (mp.Min(v => v.y) * 1000f).ToString("0") : "-")} mm; jogador.y − chão {(j.transform.position.y - Chao(j.transform.position)) * 1000f:0} mm"); }
      }
      clipeAnt = noChao ? cl : (cl == "pose_kb_guarda" ? clipeAnt : cl);
      // cliques: 1º agora; 2º e 3º guardados durante o golpe (fila); 4º depois do fim, já na guarda
      double tt = t - tFase;
      if (cliques == 0 && (t < tFase || !PipaVerse.CorpoLuta.MapaValido(an) && t < tFase + 1.5)) return;   // 0,6 s para o jogador assentar no chão; 23/11 (T23 novo4, CQ): e o mapa do deitado pronto (até 1,5 s a mais)
      if (cliques == 0) { Time.timeScale = 0.12f; L($"{t:0.00} assentado: sola de apoio × chão {(MenorY(ja, w => (w - ja.GetBoneTransform(HumanBodyBones.LeftFoot).position).sqrMagnitude < 0.04f) - Chao(j.transform.position)) * 1000f:0.0} mm; timeScale 0,12"); L($"{t:0.00} mapa do deitado antes do 1º clique: {(PipaVerse.CorpoLuta.MapaValido(an) ? "PRONTO" : "NÃO ficou pronto em 1,5 s (o clique vai esperar até 1,2 s e, sem mapa, ser descartado: AVISAR)")}; preparo {Campo2("PreparoQuadros")} quadros, maior {Campo2("PreparoMsMax")} ms/quadro, {Campo2("Rebases")} troca(s) de referencial"); bool ok = g.Chutar(); cliques++; L($"{t:0.00} clique 1 -> {ok}"); }
      else if (cliques == 1 && golpeN == 1 && q > 4) { bool ok = g.Chutar(); cliques++; L($"{t:0.00} clique 2 (fila, durante {cl} q{q:0}) -> {ok}"); }"""))


def md5(b):
    return hashlib.md5(b).hexdigest()


def ler(c):
    b = open(c, "rb").read()
    bom = b.startswith(bytes([0xEF, 0xBB, 0xBF]))
    t = b.decode("utf-8-sig")
    crlf = "\r\n" in t
    return t.replace("\r\n", "\n"), bom, crlf


def bytes_de(t, bom, crlf):
    s = t.replace("\n", "\r\n") if crlf else t
    return (b"\xef\xbb\xbf" if bom else b"") + s.encode("utf-8")


def novos(falar=False):
    """Textos novos (sem gravar NADA): ({chave: (texto, bom, crlf)}, ok)."""
    textos = {k: ler(c) for k, c in ARQ.items()}
    novo = {k: v[0] for k, v in textos.items()}
    erros = 0
    for i, (k, a, d) in enumerate(E):
        n = novo[k].count(a)
        nome = os.path.basename(ARQ[k])
        if n == 1:
            if falar: print(f"  [casa]   edição {i + 1:2d}/{len(E)} {nome}: trecho aparece 1 vez")
            novo[k] = novo[k].replace(a, d)
            continue
        erros += 1
        ja = n == 0 and novo[k].count(d) == 1
        print(f"  [FALHA]  edição {i + 1:2d}/{len(E)} {nome}: trecho aparece {n} vezes" + (" (o trecho NOVO já está lá: já aplicado?)" if ja else "") + f":\n{a[:200]}")
    # o arquivo tem de voltar byte a byte ao ser relido e regravado (BOM e fins de linha): senão a gravação mexeria fora dos trechos
    for k, c in ARQ.items():
        igual = bytes_de(*textos[k]) == open(c, "rb").read()
        if falar or not igual: print(f"  [{'casa' if igual else 'FALHA'}]   ida e volta de {os.path.basename(c)} (BOM {'sim' if textos[k][1] else 'não'}, {'CRLF' if textos[k][2] else 'LF'}): {'idêntica' if igual else 'DIFERENTE (fins de linha misturados)'}")
        if not igual: erros += 1
    return {k: (novo[k], textos[k][1], textos[k][2]) for k in ARQ}, erros == 0


def trava_minha():
    """Gravar no projeto de verdade só com a trava do Unity em nosso nome (T23)."""
    if COPIA: return True
    dono = os.path.join(RAIZ, r"tools\.trava_unity\dono.txt")
    quem = open(dono, encoding="utf-8", errors="replace").read().strip() if os.path.isfile(dono) else None
    if quem is not None and "T23" in quem.upper(): return True
    print("NADA gravado: a trava do Unity " + (f"é de outra tarefa ({quem!r})" if quem is not None else "não está pega") + ". Pegue-a com \"T23\" em tools/.trava_unity/dono.txt (Unity fora do Play).")
    return False


def copia_de(c):
    return os.path.join(ANTES, os.path.basename(c)[:-3] + "_antes_aplicar.cs")


def desfazer():
    if not os.path.isfile(ESTADO):
        print(f"nada a desfazer: não há {ESTADO} (o aplicar.py não gravou nesta raiz)."); return 1
    if not trava_minha(): return 1
    est = json.load(open(ESTADO, encoding="utf-8"))
    forcar = "--forcar" in sys.argv
    plano = []
    for k, c in ARQ.items():
        e = est[k]; src = copia_de(c)
        antes = open(src, "rb").read(); agora = open(c, "rb").read()
        if md5(antes) != e["md5_antes"]:
            print(f"NADA devolvido: a cópia {src} não é a que foi guardada (md5 {md5(antes)} ≠ {e['md5_antes']})."); return 1
        if md5(agora) == e["md5_antes"]:
            print(f"  já está como antes: {c}"); continue
        if md5(agora) != e["md5_depois"] and not forcar:
            print(f"NADA devolvido: {c} mudou depois de aplicar (md5 {md5(agora)} ≠ {e['md5_depois']}). Outra sessão mexeu nele; use --forcar só se for para perder isso."); return 1
        plano.append((c, antes, e["md5_antes"]))
    for c, antes, m in plano:
        open(c, "wb").write(antes)
        ok = md5(open(c, "rb").read()) == m
        print(f"  {'voltou' if ok else 'FALHA ao voltar'} {c}  md5 {m}")
        if not ok: return 1
    os.remove(ESTADO)
    print("desfeito: arquivos idênticos aos de antes de aplicar.")
    return 0


def main():
    try: sys.stdout.reconfigure(encoding="utf-8")
    except Exception: pass
    print(f"raiz: {RAIZ}" + ("  (CÓPIA de teste)" if COPIA else ""))
    if "--desfazer" in sys.argv: return desfazer()
    conferir = "--conferir" in sys.argv
    o, ok = novos(falar=True)
    for k, c in ARQ.items():
        print(f"  md5 atual {md5(open(c, 'rb').read())}  {c}")
    if not ok:
        print("trecho(s) não bateram: NADA gravado."); return 1
    print(f"ok: {len(E)} edições casam em {len(ARQ)} arquivos" + (" — só conferência, NADA gravado." if conferir else ""))
    if conferir: return 0
    if os.path.isfile(ESTADO):
        print(f"NADA gravado: {ESTADO} diz que já foi aplicado (use --desfazer antes)."); return 1
    if not trava_minha(): return 1
    os.makedirs(ANTES, exist_ok=True)
    est = {}
    for k, c in ARQ.items():
        antes = open(c, "rb").read(); depois = bytes_de(*o[k])
        open(copia_de(c), "wb").write(antes)
        est[k] = {"arquivo": c, "md5_antes": md5(antes), "md5_depois": md5(depois)}
    json.dump(est, open(ESTADO, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    for k, c in ARQ.items():
        open(c, "wb").write(bytes_de(*o[k]))
        print(f"  gravado {c}  md5 {est[k]['md5_antes']} -> {est[k]['md5_depois']}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
