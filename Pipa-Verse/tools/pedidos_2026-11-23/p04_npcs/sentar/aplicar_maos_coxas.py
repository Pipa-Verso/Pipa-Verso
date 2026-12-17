# 26/11/2026 (P04 SENTAR): maos pousadas sobre as COXAS, como o pedido manda (substitui o "mao sobe e pousa em cima do braco da cadeira" do
# aplicar_apoio.py, que nao foi pedido). Sentado, com a pose real sentada, cada mao vai por IK de dois ossos (ombro/cotovelo; a mao guarda o giro
# do clipe) para cima da coxa do mesmo lado: a MAO_NA_COXA do caminho quadril->joelho, MAO_ACIMA_COXA x humanScale acima do osso.
# O medidor continua olhando o BRACO e o ENCOSTO da cadeira, mas agora so CONTA (CadeiraConferida.NoBraco): se o antebraco/mao cruza o braco da
# cadeira, o cotovelo fecha 10 cm por medida (o minimo, ate encostar no tronco) e a medida so congela com NoBraco = 0.
# Os angulos de ombro, cotovelo e punho so se conferem no Play (sonda p04_biomec.cs): o despejo de malha nao tem ossos.
# Uso: python -I aplicar_maos_coxas.py <CadeiraConferida.cs da variante> <Morador.cs da variante>
import io, sys


def edit(f, pares):
    s = io.open(f, encoding="utf-8", newline="").read()
    crlf = "\r\n" in s
    s = s.replace("\r\n", "\n")
    for a, b in pares:
        if b in s:
            continue
        assert s.count(a) == 1, (f, a[:80], s.count(a))
        s = s.replace(a, b)
    io.open(f, "w", encoding="utf-8", newline="").write(s.replace("\n", "\r\n") if crlf else s)


edit(sys.argv[1], [
    ("                    // braço/encosto da cadeira: mão ou antebraço até APOIO_MAX abaixo de uma face de cima sobe para ficar pousado em cima dela\n"
     "                    if (g.Apoio(l.x, l.y + dl.y, l.z, APOIO_MAX, out float ap) && ap + FOLGA > mao[lado[i]]) mao[lado[i]] = ap + FOLGA;\n",
     "                    // braço/encosto da cadeira: mão ou antebraço até APOIO_MAX abaixo de uma face de cima está atravessando a peça (só conta;\n"
     "                    // quem afasta o braço é o Morador, fechando o cotovelo — as mãos ficam sobre as coxas)\n"
     "                    if (g.Apoio(l.x, l.y + dl.y, l.z, APOIO_MAX, out _)) NoBraco++;\n"),
    ("            delta = Vector3.zero; pelveMm = float.NaN; coxaGraus = float.NaN; if (mao != null) mao[0] = mao[1] = 0f;\n",
     "            delta = Vector3.zero; pelveMm = float.NaN; coxaGraus = float.NaN; if (mao != null) mao[0] = mao[1] = 0f; NoBraco = 0;\n"),
    ("        public static float APOIO_MAX = 0.05f;\n",
     "        public static float APOIO_MAX = 0.05f;\n"
     "        /// <summary>Da última medida na malha: vértices de mão/antebraço atravessando o braço ou o encosto da cadeira.</summary>\n"
     "        public static int NoBraco;\n"),
])
edit(sys.argv[2], [
    ("                        bool pronto = sentarPassos >= 2 && falta.magnitude < 0.001f && maoFunda[0] <= 0f && maoFunda[1] <= 0f;\n",
     "                        if (CadeiraConferida.NoBraco > 0) cotoveloFora = Mathf.Max(0f, cotoveloFora - 0.10f);   // antebraço no braço da cadeira: fecha o cotovelo o mínimo\n"
     "                        bool pronto = sentarPassos >= 2 && falta.magnitude < 0.001f && maoFunda[0] <= 0f && maoFunda[1] <= 0f && CadeiraConferida.NoBraco == 0;\n"),
    ("        string Componentes()\n",
     "        /// <summary>26/11/2026 (P04 SENTAR): mãos sobre as coxas — fração do caminho quadril→joelho onde a mão pousa, e altura (× humanScale) acima do osso da coxa.</summary>\n"
     "        public static float MAO_NA_COXA = 0.60f, MAO_ACIMA_COXA = 0.085f;\n"
     "        float cotoveloFora = 0.30f;   // m que a dica do cotovelo fica para fora do corpo; fecha se o antebraço cruza o braço da cadeira\n\n"
     "        /// <summary>Sentado: cada mão vai, pelo ombro e pelo cotovelo (IK de dois ossos), para cima da coxa do mesmo lado; a mão guarda o giro do clipe.</summary>\n"
     "        void MaosNasCoxas(Animator an)\n"
     "        {\n"
     "            float hs = an.humanScale; var fr = Tri.Frente(yaw); var direita = Vector3.Cross(Vector3.up, fr);\n"
     "            for (int k = 0; k < 2; k++)\n"
     "            {\n"
     "                var a = an.GetBoneTransform(k == 0 ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm);\n"
     "                var b = an.GetBoneTransform(k == 0 ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm);\n"
     "                var c = an.GetBoneTransform(k == 0 ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);\n"
     "                var cx = an.GetBoneTransform(k == 0 ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg);\n"
     "                var jx = an.GetBoneTransform(k == 0 ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg);\n"
     "                if (a == null || b == null || c == null || cx == null || jx == null) continue;\n"
     "                var alvo = Vector3.Lerp(cx.position, jx.position, MAO_NA_COXA) + Vector3.up * (MAO_ACIMA_COXA * hs);\n"
     "                var fora = direita * (k == 0 ? -1f : 1f);\n"
     "                var giro = c.rotation;\n"
     "                IK.DoisOssos(a, b, c, alvo, b.position + fora * cotoveloFora - fr * 0.25f, 1f);\n"
     "                c.rotation = giro;\n"
     "            }\n"
     "        }\n\n"
     "        string Componentes()\n"),
    ("            // 26/11/2026 (P04 SENTAR): recuo do referencial dos clipes cadeira_* pelo peso REAL deles no mixer (depois do Personagem.Update,\n",
     "            // 26/11/2026 (P04 SENTAR): sentado de vez, com a pose real sentada, as mãos pousam sobre as coxas (antes do PesNoChaoNpc, que só translada o corpo)\n"
     "            if (pes != null && pes.suspenso && model != null && model.Animator != null && model.Animator.isHuman) MaosNasCoxas(model.Animator);\n"
     "            // 26/11/2026 (P04 SENTAR): recuo do referencial dos clipes cadeira_* pelo peso REAL deles no mixer (depois do Personagem.Update,\n"),
    ("        void EsquecerSentar()\n        {\n",
     "        void EsquecerSentar()\n        {\n            cotoveloFora = 0.30f;\n"),
])
print("mãos sobre as coxas aplicado")
