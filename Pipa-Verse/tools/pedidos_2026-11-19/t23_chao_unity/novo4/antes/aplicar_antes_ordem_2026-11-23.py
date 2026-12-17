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

Uso:
    python aplicar.py --conferir   # só confere que os trechos batem (não grava)
    python aplicar.py              # grava (trava do Unity pega; NUNCA com o Play rodando)
    python aplicar.py --desfazer   # volta as cópias de novo4/antes/*_2026-11-23.cs
Prova: bash ../rodada.sh r17 "Adolescente no topo da escadaria"   (ver PROVA.txt)
"""
import os, sys, shutil

RAIZ = r"D:\Pipa Verse\Pipa-Verse"
S = os.path.join(RAIZ, r"PipaVerse-Unity63\Assets\PipaVerse\Scripts")
AQUI = os.path.dirname(os.path.abspath(__file__))
ANTES = os.path.join(AQUI, "antes")
ARQ = {
    "Corpo": os.path.join(S, r"Mundo\CorpoLuta.cs"),
    "Reacao": os.path.join(S, r"ReacaoNpc.cs"),
    "Diag": os.path.join(RAIZ, r"tools\ue\rs\t23_chao_diag.cs"),
}
E = []  # (arquivo, antes, depois)

# 1) custo real do PassoNoChao (medido dentro dele)
E.append(("Corpo",
"""            passo = Vector3.zero; folga = float.PositiveInfinity;
            if (vitima == null || pePorQuadro == null || !MapaDeitado(vitima)) return false;
""",
"""            passo = Vector3.zero; folga = float.PositiveInfinity;
            passoSw.Restart(); int medidos0 = MapasMedidos; int prep0 = prepFase;   // 23/11/2026 (T23 novo4): custo real do golpe
            try {
            if (vitima == null || pePorQuadro == null || !MapaDeitado(vitima)) return false;
"""))

# 2) busca fina com Lipschitz + fim do try
E.append(("Corpo",
"""                    float sFim = Mathf.Min(PASSO_MAX, sOk + AVANCO_EXATO); PassoParou = "limite_avanco";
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
""",
"""                    float sFim = Mathf.Min(PASSO_MAX, sOk + AVANCO_EXATO); PassoParou = "limite_avanco";
                    float s = sOk + 0.001f;
                    while (s <= sFim + 1e-5f)
                    {
                        if (!Livre(s)) { PassoParou = "distancia_min"; break; }
                        if (PertoExato(p0 + frente * s, n, MARGEM_EXATA, true, out var dmin, CORTE_EXATO)) { PassoParou = "malha_exata"; break; }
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
                            if (DentroExato(p0 + frente * s, n, MARGEM_EXATA)) { PassoParou = "malha_exata"; parou = true; break; }
                            sOk = s; s += 0.001f;
                        }
                        if (parou) break;
                    }
                }
            }
            passo = frente * sOk;
            Penetra(p0 + passo, n, margem, out folga);
            PertoExato(p0 + passo, n, 0.03f, false, out var fx);   // folga prevista = a mesma medida da prova (3D; < 0 = dentro)
            if (!float.IsInfinity(fx)) folga = fx;
            return bateu;
            }
            finally
            {
                UltimoPassoMs = passoSw.Elapsed.TotalMilliseconds;
                UltimoPassoMontou = MapasMedidos != medidos0 ? "mapa inteiro no golpe" : prep0 != 4 && prepFase == 4 ? "terminou o preparo no golpe" : "mapa já pronto";
            }
        }

        /// <summary>23/11/2026 (T23 novo4, prova): ms do último PassoNoChao (o do Golpes = custo REAL do golpe) e o que ele teve de montar.</summary>
        public static double UltimoPassoMs; public static string UltimoPassoMontou = "-";
        static readonly System.Diagnostics.Stopwatch passoSw = new System.Diagnostics.Stopwatch();
        /// <summary>m até onde a busca fina mede a distância exata para saltar passos (≤ 1 cm: vizinhança 3×3 de colunas).</summary>
        const float CORTE_EXATO = 0.008f;
"""))

# 3) MapaDeitado por partes, sem alocar
E.append(("Corpo",
"""        /// <summary>Grade da faixa de altura da superfície da malha visível de 'vitima' (guardada enquanto a pose deitada não muda).</summary>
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
""",
"""        /// <summary>Grade da faixa de altura da superfície da malha visível de 'vitima' (guardada enquanto a pose deitada não muda).
        /// 23/11/2026 (T23 novo4): normalmente já foi montada por partes nos quadros em que o morador ficou deitado (PrepararDeitado);
        /// se o golpe vier antes, termina aqui só o que falta.</summary>
        static bool MapaDeitado(Animator vitima)
        {
            var q = vitima.GetBoneTransform(HumanBodyBones.Hips);
            if (q == null) return false;
            if (MapaValido(vitima, q)) return true;
            Montar(vitima, q, double.PositiveInfinity);
            return mapaDe == vitima;
        }

        /// <summary>O mapa guardado é de 'v' e ele continua na MESMA pose (revisão novo4: antes só o quadril a 1 cm/1° — com o mapa
        /// feito antes do golpe isso aceitaria um mapa até 1 cm fora; agora quadril, cabeça, mãos e pés a 0,5 mm).</summary>
        static bool MapaValido(Animator v, Transform q) => mapaDe == v && (q.position - mapaQuadril).sqrMagnitude < 1e-4f && Quaternion.Angle(q.rotation, mapaRotQuadril) < 1f && PoseIgual(v, prepPose);

        static readonly HumanBodyBones[] POSE_OSSOS = { HumanBodyBones.Hips, HumanBodyBones.Head, HumanBodyBones.LeftHand, HumanBodyBones.RightHand, HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot };
        /// <summary>(0,5 mm)²: quanto cada osso da assinatura da pose pode ter saído do lugar para o mapa ainda valer.</summary>
        const float POSE_TOL2 = 2.5e-7f;
        static readonly Vector3[] prepPose = new Vector3[6], vistaPose = new Vector3[6]; static Animator vistaDe;   // pose do mapa / do último quadro visto
        static bool PoseIgual(Animator v, Vector3[] p)
        {
            for (int i = 0; i < POSE_OSSOS.Length; i++)
            {
                var t = v.GetBoneTransform(POSE_OSSOS[i]);
                if (((t != null ? t.position : Vector3.zero) - p[i]).sqrMagnitude >= POSE_TOL2) return false;
            }
            return true;
        }
        static void GuardarPose(Animator v, Vector3[] p)
        {
            for (int i = 0; i < POSE_OSSOS.Length; i++) { var t = v.GetBoneTransform(POSE_OSSOS[i]); p[i] = t != null ? t.position : Vector3.zero; }
        }

        // ------------------------------------------------------------------ 23/11/2026 (T23 novo4): mapa montado por partes, sem alocar
        /// <summary>ms por quadro que o preparo do mapa do deitado pode gastar.</summary>
        public static float PREPARO_MS = 2f;
        /// <summary>m do jogador ao quadril do deitado para preparar o mapa (o golpe no chão procura deitado até 2,4 m).</summary>
        public static float PREPARO_RAIO = 3.5f;
        /// <summary>Para a prova: em quantos quadros o último mapa foi montado e o maior custo (ms) de um quadro.</summary>
        public static int PreparoQuadros; public static double PreparoMsMax;
        static Animator prepDe; static Vector3 prepQuadril; static Quaternion prepRot; static int prepFase, prepI;   // fase 4 = pronto
        static readonly System.Collections.Generic.List<SkinnedMeshRenderer> prepSmrs = new System.Collections.Generic.List<SkinnedMeshRenderer>();
        static readonly System.Collections.Generic.List<Vector3> lv = new System.Collections.Generic.List<Vector3>();
        static readonly System.Collections.Generic.List<int> lt = new System.Collections.Generic.List<int>();
        static Mesh prepMesh;
        static readonly System.Diagnostics.Stopwatch prepSw = new System.Diagnostics.Stopwatch();
        static Vector3[] tbMin = new Vector3[0], tbMax = new Vector3[0];   // caixa de cada triângulo (busca fina)

        /// <summary>23/11/2026 (T23 novo4): chamado a cada quadro enquanto o morador está deitado parado (ReacaoNpc) — monta o mapa dele
        /// por partes (≤ PREPARO_MS por quadro) para o 1º chute/pisão não pagar a montagem. Só o deitado mais perto do jogador.</summary>
        public static void PrepararDeitado(Animator vitima, Vector3 jogador)
        {
            if (vitima == null) return;
            var q = vitima.GetBoneTransform(HumanBodyBones.Hips); if (q == null) return;
            float dist = DistXZ(q.position, jogador);
            if (dist > PREPARO_RAIO || MapaValido(vitima, q)) return;
            for (int o = 0; o < 2; o++)   // outro deitado mais perto já tem (ou está montando) o mapa: fica com ele
            {
                var outro = o == 0 ? prepDe : mapaDe;
                if (outro == null || outro == vitima || !outro.isActiveAndEnabled || !Deitado(outro)) continue;
                var qo = outro.GetBoneTransform(HumanBodyBones.Hips);
                if (qo != null && DistXZ(qo.position, jogador) < dist) return;
            }
            // só começa/continua com o corpo PARADO (igual ao quadro anterior): enquanto a correção do deitado (PesNoChaoNpc) ainda
            // está entrando, ou ele se mexe, não assa malha de pose que não vai ser a do golpe
            bool parado = vistaDe == vitima && PoseIgual(vitima, vistaPose);
            vistaDe = vitima; GuardarPose(vitima, vistaPose);
            if (!parado) return;
            Montar(vitima, q, PREPARO_MS);
        }

        static float DistXZ(Vector3 a, Vector3 b) { a.y = 0f; b.y = 0f; return Vector3.Distance(a, b); }

        /// <summary>Continua a montar o mapa de 'vitima' por até 'ms' (recomeça se for outro morador ou a pose mudou).</summary>
        static void Montar(Animator vitima, Transform q, double ms)
        {
            prepSw.Restart();
            // mexeu no meio do preparo (malhas assadas em quadros diferentes têm de ser da MESMA pose) ou é outro morador: recomeça
            bool mudou = prepDe != vitima || (q.position - prepQuadril).sqrMagnitude >= 1e-4f || Quaternion.Angle(q.rotation, prepRot) >= 1f || !PoseIgual(vitima, prepPose);
            if (mudou || prepFase == 0)
            {
                prepDe = vitima; prepQuadril = q.position; prepRot = q.rotation; GuardarPose(vitima, prepPose); prepFase = 1; prepI = 0; MapasMedidos++;
                PreparoQuadros = 0; PreparoMsMax = 0;
                mapaDe = null;   // a grade vai ser reescrita
                gOrigem = q.position - new Vector3(NG * CELULA * 0.5f, 0f, NG * CELULA * 0.5f);
                for (int i = 0; i < gCima.Length; i++) { gCima[i] = float.NegativeInfinity; gBaixo[i] = float.PositiveInfinity; }
                for (int i = 0; i < cCab.Length; i++) { cCab[i] = -1; cMin[i] = float.PositiveInfinity; cMax[i] = float.NegativeInfinity; }
                nTv = 0; nTt = 0; nE = 0;
                vitima.GetComponentsInChildren(false, prepSmrs);
                if (prepMesh == null) prepMesh = new Mesh();
            }
            if (prepFase < 4) PreparoQuadros++;
            while (prepFase < 4 && prepSw.Elapsed.TotalMilliseconds < ms)
            {
                if (prepFase == 1)
                {
                    if (prepI >= prepSmrs.Count) { prepFase = 2; prepI = 0; continue; }
                    var smr = prepSmrs[prepI++];
                    if (smr == null || !smr.enabled || smr.sharedMesh == null || !smr.gameObject.activeInHierarchy) continue;
                    smr.BakeMesh(prepMesh, true); GuardarMalha(prepMesh, smr.transform.localToWorldMatrix);
                }
                else if (prepFase == 2)
                {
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
            if (prepFase == 4 && prepDe == vitima) { mapaDe = vitima; mapaQuadril = prepQuadril; mapaRotQuadril = prepRot; }
        }

        /// <summary>Vértices (mundo) e triângulos da malha assada entram em tv/tt sem alocar (mesma ordem de mesh.triangles).</summary>
        static void GuardarMalha(Mesh mesh, Matrix4x4 m)
        {
            mesh.GetVertices(lv); int nv = lv.Count;
            if (tv.Length < nTv + nv) System.Array.Resize(ref tv, Mathf.Max(nTv + nv, tv.Length * 2));
            for (int i = 0; i < nv; i++) tv[nTv + i] = m.MultiplyPoint3x4(lv[i]);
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
"""))

# 4) fim do antigo laço de amostragem
E.append(("Corpo",
"""                        if (y > gCima[k]) gCima[k] = y;
                        if (y < gBaixo[k]) gBaixo[k] = y;
                    }
                }
            }
            Object.Destroy(mesh);
            MontarColunas();   // 23/11/2026 (T23 novo3)
            return true;
        }
""",
"""                        if (y > gCima[k]) gCima[k] = y;
                        if (y < gBaixo[k]) gBaixo[k] = y;
                    }
                }
            }
        }
"""))

# 5) GuardarTris antigo sai (substituído por GuardarMalha); MontarColunas por partes + caixa do triângulo
E.append(("Corpo",
"""        static void GuardarTris(Vector3[] w, int[] tr)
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
""",
"""        /// <summary>Cada triângulo entra nas colunas de 1 cm que a caixa XZ dele toca; cada coluna guarda o y mín/máx dessas caixas.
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
"""))

# 6) PertoExato: corte (para o salto) e caixa do triângulo
E.append(("Corpo",
"""        static bool PertoExato(Vector3 raiz, int n, float limite, bool parar, out float menor)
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
""",
"""        /// 23/11/2026 (T23 novo4): 'corte' (≤ 1 cm) alarga a vizinhança olhada para que min('menor', corte) seja um piso garantido da
        /// distância de TODOS os vértices (a busca fina salta os passos seguros); triângulo cuja caixa já está além do que importa não é
        /// medido (mesmo resultado).
        static bool PertoExato(Vector3 raiz, int n, float limite, bool parar, out float menor, float corte = 0f)
        {
            menor = float.PositiveInfinity; bool falhou = false;
            float faixa = Mathf.Max(limite, corte);
            for (int i = 0; i < n; i++)
            {
                var w = raiz + pe[i];
                int ix = Mathf.FloorToInt((w.x - gOrigem.x) / CELULA), iz = Mathf.FloorToInt((w.z - gOrigem.z) / CELULA);
                if (ix < 1 || ix >= NG - 1 || iz < 1 || iz >= NG - 1) continue;
                bool perto = false;
                for (int dx = -1; dx <= 1 && !perto; dx++) for (int dz = -1; dz <= 1; dz++)
                {
                    int k = (ix + dx) * NG + iz + dz;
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
"""))

# 7) DentroExato + PertoColunas (antes do RaioCima)
E.append(("Corpo",
"""        /// <summary>O raio de 'p' para +Y cruza o triângulo t (p dentro dele no plano XZ e o triângulo acima de p)?</summary>
""",
"""        /// <summary>23/11/2026 (T23 novo4): a vizinhança 3×3 de colunas tem triângulo a menos de 'limite' na vertical de 'w'?</summary>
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
        }

        /// <summary>O raio de 'p' para +Y cruza o triângulo t (p dentro dele no plano XZ e o triângulo acima de p)?</summary>
"""))

# 8) ReacaoNpc: deitado parado no fim da queda -> prepara o mapa por partes.
#    REVISÃO novo4: a chamada fica ANTES do graph.Evaluate. O Evaluate reescreve o esqueleto com a pose CRUA do clipe; a correção do
#    deitado (PesNoChaoNpc.LateUpdate: gira ≤ 10° e sobe ≤ 15 cm para o corpo encostar no chão) só volta no LateUpdate. Depois do
#    Evaluate o mapa sairia da pose crua (≠ a que se vê e a que o golpe mede): ou "mapa inteiro no golpe" sempre, ou mapa fora do lugar.
E.append(("Reacao",
"""                espera -= dt;
                if (espera <= 0f) { var lg = GetComponent<PipaVerse.GTA4.LutadorGTA>(); if (lg != null && lg.Vida != null && lg.Vida.Nocauteado) espera = 0.25f; else Comecar(LEVANTAR); }   // GTA4: nocauteado fica no chão;          // levantar começa na pose final da queda (mesmo lugar)
                graph.Evaluate(0f);
                return;
""",
"""                espera -= dt;
                // 23/11/2026 (T23 novo4): deitado parado — mapa da malha para o chute/pisão montado por partes (≤ 2 ms/quadro), não no golpe.
                // ANTES do Evaluate: aqui o corpo ainda está na pose do fim do quadro anterior (já com a correção do deitado do PesNoChaoNpc)
                if (clipe == CAIR && Jogador.Atual != null) CorpoLuta.PrepararDeitado(CorpoLuta.Anim(morador), Jogador.Atual.transform.position);
                if (espera <= 0f) { var lg = GetComponent<PipaVerse.GTA4.LutadorGTA>(); if (lg != null && lg.Vida != null && lg.Vida.Nocauteado) espera = 0.25f; else Comecar(LEVANTAR); }   // GTA4: nocauteado fica no chão;          // levantar começa na pose final da queda (mesmo lugar)
                graph.Evaluate(0f);
                return;
"""))

# 9) prova: custo REAL do 1º golpe (o PassoNoChao do Golpes) e o preparo; o pior caso forçado zera também o preparo
E.append(("Diag",
"""            int medidos = PipaVerse.CorpoLuta.MapasMedidos; var sw = System.Diagnostics.Stopwatch.StartNew();""",
"""            string real = $"1º golpe REAL (Golpes) {Campo2("UltimoPassoMs")} ms ({Campo2("UltimoPassoMontou")}); preparo deitado {Campo2("PreparoQuadros")} quadros, maior {Campo2("PreparoMsMax")} ms/quadro";   // 23/11 (T23 novo4)
            int medidos = PipaVerse.CorpoLuta.MapasMedidos; var sw = System.Diagnostics.Stopwatch.StartNew();"""))
E.append(("Diag",
"""            typeof(PipaVerse.CorpoLuta).GetField("mapaDe", BindingFlags.NonPublic | BindingFlags.Static).SetValue(null, null); sw.Restart();""",
"""            typeof(PipaVerse.CorpoLuta).GetField("mapaDe", BindingFlags.NonPublic | BindingFlags.Static).SetValue(null, null); typeof(PipaVerse.CorpoLuta).GetField("prepDe", BindingFlags.NonPublic | BindingFlags.Static)?.SetValue(null, null); sw.Restart();"""))
E.append(("Diag",
"""            L($"   custo do passo pela malha: com o mapa guardado {guardado:0.0} ms""",
"""            L($"   {real}");
            L($"   custo do passo pela malha: com o mapa guardado {guardado:0.0} ms"""))
E.append(("Diag",
"""  static string Exata() => Campo("MARGEM_EXATA");
""",
"""  static string Exata() => Campo("MARGEM_EXATA");
  // 23/11/2026 (T23 novo4): campo cru (ms/quadros/texto) por reflexão
  static string Campo2(string n) { var f = typeof(PipaVerse.CorpoLuta).GetField(n, BindingFlags.Public | BindingFlags.Static); var v = f != null ? f.GetValue(null) : null; return v is double d ? d.ToString("0.0") : v != null ? v.ToString() : "-"; }
"""))


def ler(c):
    b = open(c, "rb").read()
    bom = b.startswith(bytes([0xEF, 0xBB, 0xBF]))
    t = b.decode("utf-8-sig")
    crlf = "\r\n" in t
    return t.replace("\r\n", "\n"), bom, crlf


def novos():
    """Textos novos (sem gravar): ({chave: (texto, bom, crlf)}, ok)."""
    textos = {k: ler(c) for k, c in ARQ.items()}
    novo = {k: v[0] for k, v in textos.items()}
    erros = 0
    for i, (k, a, d) in enumerate(E):
        n = novo[k].count(a)
        if n != 1:
            print(f"FALHA edição {i} ({k}): trecho aparece {n} vezes:\n{a[:160]}"); erros += 1; continue
        novo[k] = novo[k].replace(a, d)
    return {k: (novo[k], textos[k][1], textos[k][2]) for k in ARQ}, erros == 0


def main():
    if "--desfazer" in sys.argv:
        for k, c in ARQ.items():
            src = os.path.join(ANTES, os.path.basename(c)[:-3] + "_2026-11-23.cs")
            shutil.copy2(src, c); print("voltou", c)
        return 0
    o, ok = novos()
    if not ok:
        print("trecho(s) não bateram: NADA gravado."); return 1
    print(f"ok: {len(E)} edições batem em {len(ARQ)} arquivos")
    if "--conferir" in sys.argv: return 0
    for k, c in ARQ.items():
        t, bom, crlf = o[k]
        s = t.replace("\n", "\r\n") if crlf else t
        open(c, "wb").write((b"\xef\xbb\xbf" if bom else b"") + s.encode("utf-8"))
        print("gravado", c)
    return 0


if __name__ == "__main__":
    sys.exit(main())
