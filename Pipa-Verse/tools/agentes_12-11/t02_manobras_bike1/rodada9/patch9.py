# t02 rodada9 (13/11) — patch por TRECHO ÚNICO no Pedalar.cs (independe da linha 640 que a rodada8 mudou). Uso: python patch9.py <Pedalar.cs>
# 1) TOQUE no chão do bunny hop: não anda no quadro do toque; q30,5→q33 no ritmo do clipe aprovado (30 q/s), depois aj.qpsPouso (60).
#    No ar o clipe segura em q30,5 (era q30, com volta q31→q30); no chão, entre q30,5 e q31 (o clipe ainda tem a bike 19→0 mm no ar), corpo e
#    bike descem juntos a altura da roda MAIS BAIXA do clipe → nenhuma roda dentro do chão, a outra ≤ 4,5 mm acima.
# 2) DECOLAGEM (pop q11→q16): no ritmo do clipe aprovado (min(aj.qpsPop, 30)); era 75 q/s = 2,5× (cotovelo 32–36°/quadro).
#    DegrauNaHora (meio-fio) usa o mesmo ritmo, para o pulo automático continuar caindo no lugar certo.
# 3) POSE PARADA: sola no chão de verdade embaixo dos pés (a pose vai no chão da LINHA DAS RODAS; ao lado a rua pode ser mais alta):
#    sobe o corpo inteiro o necessário (≤ 2 cm), depois da pose e ANTES do IK das mãos nas manoplas.
import sys
p = sys.argv[1]; s = open(p, encoding="utf-8-sig", newline="").read()
if "rodada9" in s: print("JA_APLICADO"); sys.exit(0)
N = "\n"
SOLA = N.join([
 "        /// <summary>t02 13/11 rodada9 (Play: pose parada aprovada com a sola ESQ 1,8 mm DENTRO do chão; no Blender 0,4 mm acima em chão plano):",
 "        /// a pose parada é posta no chão da LINHA DAS RODAS (Bicicleta.NoChao), mas os pés ficam ~0,2–0,3 m para o lado, onde a rua pode ser",
 "        /// mais alta. Sobe o corpo inteiro (sem mudar a pose) o que o chão de verdade embaixo dos pés estiver acima da linha das rodas, até",
 "        /// SOLA_SOBE_MAX; o pé do lado mais baixo fica no máximo isso acima do chão.</summary>",
 "        void SolaNoChao(Transform quadril)",
 "        {",
 "            if (pesoPar <= 0.001f || quadroPar != Time.frameCount) return;",
 "            var an = quadril.GetComponentInParent<Animator>(); if (an == null || !an.isHuman) return;",
 "            float sobe = 0f;",
 "            foreach (var h in PES_SOLA) { var o = an.GetBoneTransform(h); if (o != null && Bicicleta.ChaoY(o.position, out float y)) sobe = Mathf.Max(sobe, y - chaoParY); }",
 "            if (sobe > 0f) quadril.position += Vector3.up * (Mathf.Min(sobe, SOLA_SOBE_MAX) * pesoPar);",
 "        }",
 "        static readonly HumanBodyBones[] PES_SOLA = { HumanBodyBones.LeftFoot, HumanBodyBones.LeftToes, HumanBodyBones.RightFoot, HumanBodyBones.RightToes };",
 "        const float SOLA_SOBE_MAX = 0.02f; float chaoParY, pesoPar; int quadroPar = -1;",
 "", ""])
T = [
 ("const float Q_INICIO_PULO = 7f, Q_AGACHA = 11f;",
  "const float Q_INICIO_PULO = 7f, Q_AGACHA = 11f, QPS_CLIPE = 30f;   // t02 13/11 rodada9: QPS_CLIPE = fps do clipe aprovado do bunny hop (pose_bmx_bunnyhop.json)", 1),
 ("else if (!segurando) qPulo += aj.qpsPop * dt;",
  "else if (!segurando) qPulo += Mathf.Min(aj.qpsPop, QPS_CLIPE) * dt;   // t02 13/11 rodada9: pop no ritmo do clipe aprovado (75 q/s = 2,5× dava 32–36°/quadro no cotovelo)", 1),
 ("Mathf.Max(1f, aj.qpsPop)", "Mathf.Max(1f, Mathf.Min(aj.qpsPop, QPS_CLIPE))", 2),
 ("qPulo = Mathf.Lerp(Q_DECOLA, Q_POUSO, Mathf.Clamp01(tAr / tVoo)); if (tAr > tVoo) qPulo = Q_POUSO - 1f;",
  "qPulo = Mathf.Min(Mathf.Lerp(Q_DECOLA, Q_POUSO, Mathf.Clamp01(tAr / tVoo)), Q_POUSO - 0.5f);   // t02 13/11 rodada9: segura em q30,5 (era q30, voltando de q31)", 1),
 ("if (pulando && noAr && cc.isGrounded && vy <= 0f) { noAr = false; vy = -1f; qPulo = Mathf.Max(qPulo, Q_POUSO); vLadoAr = Vector3.zero; }",
  "bool tocou = false;   // t02 13/11 rodada9: no quadro do toque o clipe NÃO anda (antes: q30→q32 num quadro, cotovelo −58°, quadril −10 cm)" + N +
  "            if (pulando && noAr && cc.isGrounded && vy <= 0f) { noAr = false; vy = -1f; qPulo = Mathf.Max(qPulo, Q_POUSO - 0.5f); vLadoAr = Vector3.zero; tocou = true; }", 1),
 ("if (pulando && !noAr && decolou && qPulo >= Q_POUSO)",
  "if (pulando && !noAr && decolou && !tocou && qPulo >= Q_POUSO - 0.5f)", 1),
 ("qPulo += aj.qpsPouso * dt;",
  "qPulo += (qPulo < Q_POUSO + 2f ? QPS_CLIPE : aj.qpsPouso) * dt;   // t02 13/11 rodada9: q30,5→q33 (o grosso do amortecer) no ritmo do clipe aprovado", 1),
 ("rotCaimento = caimentoVoo * rotCorpo; }",
  "rotCaimento = caimentoVoo * rotCorpo; }" + N +
  "                else if (decolou && qP < Q_POUSO) noChao -= Vector3.up * Mathf.Min(AlturaPulo(qP), Interp(dadosPulo.altura_frente, qP));   // t02 13/11 rodada9: toque em q30,5 — corpo e bike juntos, a roda mais baixa no chão", 1),
 ("var noChao = bike.NoChao(transform.position, rotCorpo, out var rotCaimento);",
  "var noChao = bike.NoChao(transform.position, rotCorpo, out var rotCaimento);" + N +
  "            chaoParY = noChao.y; pesoPar = man == null && !pulando && empina <= 0.001f ? p : 0f; quadroPar = Time.frameCount;   // t02 13/11 rodada9: sola no chão de verdade na pose parada (SolaNoChao)", 1),
 ("guidaoBike.MaosNasManoplas(quadril.GetComponentInParent<Animator>());",
  "SolaNoChao(quadril);   // t02 13/11 rodada9: antes das mãos (o IK das mãos volta a pôr as mãos nas manoplas)" + N +
  "            guidaoBike.MaosNasManoplas(quadril.GetComponentInParent<Animator>());", 1),
 ("        /// <summary>12/11/2026 (t31): manobra em andamento cujo clipe não mexe no guidão",
  SOLA + "        /// <summary>12/11/2026 (t31): manobra em andamento cujo clipe não mexe no guidão", 1),
]
for a, b, n in T:
    c = s.count(a)
    if c != n: print("TRECHO MUDOU (%d x, esperado %d): %s" % (c, n, a[:80])); sys.exit(1)
    s = s.replace(a, b)
open(p, "w", encoding="utf-8-sig", newline="").write(s); print("ok")
