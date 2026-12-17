# 26/11/2026 (P04 SENTAR v3, banco): leva para o BANCO (caminho AssentoNpc) a regra da cadeira.
#  aplicar(c, m, rep): generaliza no CadeiraConferida/Morador da v3 a conta das pernas para qualquer assento (cadeira ou banco):
#     CadeiraConferida.MedirPerna(Transform raizVisual, ...);  Morador.CalcularPernas(raizVisual, tampo, chao, borda);  Morador.PesNoBanco(...)
#  Uso direto:  python -I v3_banco.py <Mundo/AssentoNpc.cs ja com aplicar_banco.py + aplicar_banco2.py>
#     - a altura, a ida a frente e as maos saem de UMA medida (a ida a frente e procurada na memoria, com a mesma malha assada, de 1 em 1 cm, sem
#       esperar novos quadros) e ficam CONGELADAS: sai o ajuste por passos de 2 cm;
#     - pes ao chao pela mesma conta fechada da perna (Morador.PesNoBanco), com o tampo e a borda do proprio lugar.
#  No banco a RAIZ (transform) ja tem um dono so: a AgendaNpc a poe em lugar.pos em todo quadro sentado; o que e medido uma vez e congelado e o
#  deslocamento do corpo sobre essa raiz (PesNoChaoNpc.elevacao/frente), que deixa de variar.
import io, sys


def aplicar(c, m, rep):
    c = rep(c, "        public static bool MedirPerna(Objetos.ObjetoPreso cadeira, out float hp, out float rt, out float hF)\n"
               "        {\n"
               "            hp = rt = hF = float.NaN;\n"
               "            if (cadeira == null || cadeira.raizVisual == null) return false;\n"
               "            Animator an = null; foreach (var x in cadeira.raizVisual.GetComponentsInChildren<Animator>()) if (x.isHuman) { an = x; break; }\n",
            "        public static bool MedirPerna(Objetos.ObjetoPreso cadeira, out float hp, out float rt, out float hF)\n"
            "        {\n"
            "            hp = rt = hF = float.NaN;\n"
            "            return cadeira != null && MedirPerna(cadeira.raizVisual, out hp, out rt, out hF);\n"
            "        }\n\n"
            "        /// <summary>O mesmo, para qualquer assento (banco): <paramref name=\"raizVisual\"/> é a raiz do avatar visível.</summary>\n"
            "        public static bool MedirPerna(Transform raizVisual, out float hp, out float rt, out float hF)\n"
            "        {\n"
            "            hp = rt = hF = float.NaN;\n"
            "            if (raizVisual == null) return false;\n"
            "            Animator an = null; foreach (var x in raizVisual.GetComponentsInParent<Animator>()) if (x.isHuman) { an = x; break; }\n"
            "            if (an == null) foreach (var x in raizVisual.GetComponentsInChildren<Animator>()) if (x.isHuman) { an = x; break; }\n")
    c = rep(c, "            foreach (var smr in cadeira.raizVisual.GetComponentsInChildren<SkinnedMeshRenderer>())\n"
               "            {\n"
               "                if (!smr.enabled || !smr.gameObject.activeInHierarchy || smr.sharedMesh == null) continue;\n"
               "                BoneWeight[] bw = null; try { bw = smr.sharedMesh.boneWeights; } catch { }\n"
               "                var bs = smr.bones; if (bw == null || bs == null) continue;\n"
               "                var reg = new byte[bs.Length];   // 1 pelve, 2 coxa esquerda, 3 pé esquerdo\n",
            "            foreach (var smr in an.GetComponentsInChildren<SkinnedMeshRenderer>())\n"
            "            {\n"
            "                if (!smr.enabled || !smr.gameObject.activeInHierarchy || smr.sharedMesh == null) continue;\n"
            "                BoneWeight[] bw = null; try { bw = smr.sharedMesh.boneWeights; } catch { }\n"
            "                var bs = smr.bones; if (bw == null || bs == null) continue;\n"
            "                var reg = new byte[bs.Length];   // 1 pelve, 2 coxa esquerda, 3 pé esquerdo\n")
    m = rep(m, "        void CalcularPernas(Objetos.ObjetoPreso cadeira)\n"
               "        {\n"
               "            var an = model.Animator; if (an == null || !an.isHuman || cadeira.pivot == null) return;\n",
            "        void CalcularPernas(Objetos.ObjetoPreso cadeira)\n"
            "        {\n"
            "            if (cadeira.pivot == null) return;\n"
            "            CalcularPernas(cadeira.raizVisual, cadeira.pivot.position.y + cadeira.topoAssento, basePos.y, BORDA_QUADRIL);\n"
            "            sentaNaBordaCadeira = sentaNaBorda;\n"
            "        }\n\n"
            "        bool pesNoBanco, sentaNaBordaCadeira; float pernaChao;\n"
            "        /// <summary>26/11/2026 (P04 SENTAR v3, banco): o AssentoNpc pede os pés ao chão de quem senta no banco — a mesma conta fechada da cadeira, com o\n"
            "        /// tampo (y do mundo), o chão e a distância da junta do quadril à borda do próprio lugar. Uma vez por sentada.</summary>\n"
            "        public void PesNoBanco(bool sentado, Transform raizVisual, float tampo, float chao, float borda)\n"
            "        {\n"
            "            if (usaClipesCadeira) return;   // morador da cadeira de plástico: o caminho é o dele\n"
            "            if (!sentado) { pesNoBanco = false; pernaCalculada = false; return; }\n"
            "            pesNoBanco = true;\n"
            "            if (!pernaCalculada) CalcularPernas(raizVisual, tampo, chao, borda);\n"
            "        }\n\n"
            "        void CalcularPernas(Transform raizVisual, float tampo, float chao, float borda)\n"
            "        {\n"
            "            var an = model.Animator; if (an == null || !an.isHuman) return;\n")
    m = rep(m, "            if (!CadeiraConferida.MedirPerna(cadeira, out float hp, out float rt, out float hF)) return;\n",
            "            if (!CadeiraConferida.MedirPerna(raizVisual, out float hp, out float rt, out float hF)) return;\n")
    m = rep(m, "            float tampo = cadeira.pivot.position.y + cadeira.topoAssento, chao = basePos.y;\n", "            pernaChao = chao;\n")
    m = rep(m, "                float thMax = Mathf.Clamp(Mathf.Atan2(hp - rt, BORDA_QUADRIL) * Mathf.Rad2Deg, 0f, COXA_CAI_MAX);\n",
            "                float thMax = Mathf.Clamp(Mathf.Atan2(hp - rt, Mathf.Max(0.02f, borda)) * Mathf.Rad2Deg, 0f, COXA_CAI_MAX);\n")
    m = rep(m, "            var fr = Tri.Frente(yaw); var lat = Vector3.Cross(Vector3.up, fr); float chao = basePos.y;\n",
            "            var fr = Tri.Frente(yaw); var lat = Vector3.Cross(Vector3.up, fr); float chao = pernaChao;\n")
    m = rep(m, "            CadeiraConferida.BordaD = pernaCalculada && sentaNaBorda ? BORDA_QUADRIL : float.NaN;\n",
            "            CadeiraConferida.BordaD = pernaCalculada && sentaNaBordaCadeira ? BORDA_QUADRIL : float.NaN;\n")
    m = rep(m, "                if (pernaCalculada) PesAoChao(model.Animator);   // pés primeiro (a coxa cai), mãos depois (pousam na coxa já no lugar)\n"
               "                MaosNasCoxas(model.Animator);\n"
               "            }\n",
            "                if (pernaCalculada) PesAoChao(model.Animator);   // pés primeiro (a coxa cai), mãos depois (pousam na coxa já no lugar)\n"
            "                MaosNasCoxas(model.Animator);\n"
            "            }\n"
            "            else if (pesNoBanco && pernaCalculada && pes != null && pes.suspenso && model != null && model.Animator != null && model.Animator.isHuman)\n"
            "                PesAoChao(model.Animator);   // banco: só os pés (as mãos do banco ficam com o clipe e sobem pelo PesNoChaoNpc.maoSobe se entrarem no tampo)\n")
    # mãos nas coxas e pés ao chão só SENTADO de vez (com o suspenso valendo também nos clipes cadeira_sentar/levantar, o IK não pode agir de pé)
    m = rep(m, "            if (usaClipesCadeira && pes != null && pes.suspenso && model != null && model.Animator != null && model.Animator.isHuman)\n            {\n",
            "            if (usaClipesCadeira && pes != null && pes.suspenso && (seatPhase == null || seatPhase == \"sentado\") && model != null && model.Animator != null && model.Animator.isHuman)\n            {\n")
    return c, m


if __name__ == "__main__":
    f = sys.argv[1]
    s = io.open(f, encoding="utf-8", newline="").read()
    crlf = "\r\n" in s
    s = s.replace("\r\n", "\n")

    def rep(a, b):
        global s
        if b in s:
            return
        assert s.count(a) == 1, (a[:90], s.count(a))
        s = s.replace(a, b)

    rep("                    bool limpo = Mathf.Abs(d) < 0.001f && dentroCorpo == 0 && fundoMao[0] <= 0f && fundoMao[1] <= 0f;\n"
        "                    if (Mathf.Abs(d) < 0.005f)\n"
        "                    {\n"
        "                        if (dentroCorpo > 0) frenteDireta = Mathf.Min(FRENTE_MAX, frenteDireta + 0.02f);\n"
        "                        for (int k = 0; k < 2; k++) if (fundoMao[k] > 0f) pes.maoSobe[k] = Mathf.Min(0.10f, pes.maoSobe[k] + fundoMao[k]);\n"
        "                    }\n"
        "                    if ((alturaPassos >= 2 && limpo) || alturaPassos >= 16) alturaResolvida = true;\n",
        "                    // v3: UMA medida — altura, ida à frente (procurada na memória, com a mesma malha assada) e mãos — e CONGELA\n"
        "                    frenteDireta = Mathf.Min(FRENTE_MAX, Vector3.Dot(pes.FrenteAplicada, FrenteDoLugar()) + frenteNecessaria);\n"
        "                    for (int k = 0; k < 2; k++) if (fundoMao[k] > 0f) pes.maoSobe[k] = Mathf.Min(0.10f, pes.maoSobe[k] + fundoMao[k]);\n"
        "                    alturaResolvida = true; tCongelou = Time.time; reconferido = false;\n")
    # conferência 1 s depois de congelar, com o BVH do próprio jogo (o despejo de fora nem sempre acha a malha do banco): vai para o log
    rep("            float alvoS = vale ? subidaMed : alturaPassos > 0 ? alturaDireta : (sentado ? Provisoria(an) : 0f), alvoF = vale ? frenteMed : alturaPassos > 0 ? frenteDireta : 0f;",
        "            if (alturaResolvida && !reconferido && sentado && Time.time >= tCongelou + 1f && Mathf.Abs(subidaSuave - alturaDireta) < 1e-4f && Mathf.Abs(frenteSuave - frenteDireta) < 1e-4f)\n"
        "            {\n"
        "                reconferido = true;\n"
        "                if (ResolverAltura(an, out float f2, out int n2)) Debug.Log($\"[Assento] {name} em {lugar.nome}: conferência 1 s depois: pelve {-f2 * 1000f:F1} mm do tampo ({n2} vértices), corpo dentro {dentroCorpo}, mãos {fundoMao[0] * 1000f:F0}/{fundoMao[1] * 1000f:F0} mm abaixo do tampo, subida {pes.ElevacaoAplicada * 100f:F1} cm, frente {frenteSuave * 100f:F0} cm\");\n"
        "            }\n"
        "            float alvoS = vale ? subidaMed : alturaPassos > 0 ? alturaDireta : (sentado ? Provisoria(an) : 0f), alvoF = vale ? frenteMed : alturaPassos > 0 ? frenteDireta : 0f;")
    rep("        float alturaDireta, alturaProx, frenteDireta; int alturaPassos, dentroCorpo; bool alturaResolvida; readonly float[] fundoMao = new float[2];\n",
        "        float alturaDireta, alturaProx, frenteDireta, frenteNecessaria; int alturaPassos, dentroCorpo; bool alturaResolvida; readonly float[] fundoMao = new float[2];\n"
        "        /// <summary>Para a prova: a medida única do banco está congelada.</summary>\n"
        "        public bool Congelado => alturaResolvida;\n"
        "        float tCongelou; bool reconferido;\n"
        "        Vector3 FrenteDoLugar() { var F = lugar.olhar; F.y = 0f; return F.sqrMagnitude > 1e-6f ? F.normalized : transform.forward; }\n")
    rep("            var sobe = Vector3.up * (falta + ALTURA_FOLGA);\n",
        "            var sobe = Vector3.up * (falta + ALTURA_FOLGA); var corpo = new List<Vector3>();\n")
    rep("                    if (g.Dentro(w)) dentroCorpo++;\n"
        "                }\n"
        "            }\n"
        "            return true;\n",
        "                    corpo.Add(w); if (g.Dentro(w)) dentroCorpo++;\n"
        "                }\n"
        "            }\n"
        "            // a menor ida à frente (0, 1, 2 … cm) em que NENHUM vértice do corpo (sem as mãos) fica dentro do banco: procurada aqui, de uma vez\n"
        "            frenteNecessaria = 0f;\n"
        "            if (dentroCorpo > 0)\n"
        "            {\n"
        "                var F = FrenteDoLugar();\n"
        "                for (float f = 0.01f; f <= FRENTE_MAX + 1e-4f; f += 0.01f)\n"
        "                {\n"
        "                    bool algum = false; var df = F * f;\n"
        "                    for (int i = 0; i < corpo.Count; i++) if (g.Dentro(corpo[i] + df)) { algum = true; break; }\n"
        "                    frenteNecessaria = f; if (!algum) break;\n"
        "                }\n"
        "            }\n"
        "            return true;\n")
    # 26/11 (Play sentarh4, log [Assento]): "pelve 165,2 mm do tampo -> subida -4,0 cm" (a descida parava no piso de −4 cm: o clipe de cadeira senta mais
    # alto que o banco) e "pelve 102,5 mm" na medida × "−213,1 mm" 1 s depois (medida antes de a pose assentar). Piso de −30 cm para a medida única e
    # espera de 3 s com o clipe sentado dominante.
    rep("float d = falta + ALTURA_FOLGA; alturaDireta = Mathf.Clamp(pes.ElevacaoAplicada + d, SUBIDA_MIN, SUBIDA_MAX); alturaPassos++;",
        "float d = falta + ALTURA_FOLGA; alturaDireta = Mathf.Clamp(pes.ElevacaoAplicada + d, ALTURA_MIN, SUBIDA_MAX); alturaPassos++;")
    rep("        public static float ALTURA_ESPERA = 1.0f, ALTURA_FOLGA = 0.002f;\n",
        "        public static float ALTURA_ESPERA = 3.0f, ALTURA_FOLGA = 0.002f, ALTURA_MIN = -0.30f;\n")
    rep("            if (!vale && sentado && sentadoHa >= ALTURA_ESPERA && !alturaResolvida",
        "            if (!vale && sentado && sentadoHa >= ALTURA_ESPERA && (p == null || !p.Animacao.StartsWith(\"cadeira_\") || p.PesoDoClipe(\"cadeira_sentado\") >= 0.99f) && !alturaResolvida")
    # pés ao chão no banco: a mesma conta da perna (Morador.PesNoBanco), com o tampo e a borda do lugar
    rep("            sentadoHa = sentado ? sentadoHa + Time.deltaTime : 0f;\n",
        "            sentadoHa = sentado ? sentadoHa + Time.deltaTime : 0f;\n"
        "            if (m != null && !float.IsNaN(lugar.alturaAssento))\n"
        "            {\n"
        "                var junta = an.GetBoneTransform(HumanBodyBones.LeftUpperLeg);\n"
        "                float borda = junta != null && !float.IsNaN(lugar.borda.x) ? Mathf.Max(0.02f, Vector3.Dot(lugar.borda - junta.position, FrenteDoLugar())) : 0.06f;\n"
        "                m.PesNoBanco(sentado && sentadoHa >= ALTURA_ESPERA * 0.5f && pes.Assentado, an.transform, lugar.alturaAssento, transform.position.y, borda);\n"
        "            }\n")
    rep("                subidaSuave = frenteSuave = 0f; sentadoHa = 0f; alturaPassos = 0; alturaResolvida = false; frenteDireta = 0f;\n",
        "                subidaSuave = frenteSuave = 0f; sentadoHa = 0f; alturaPassos = 0; alturaResolvida = false; frenteDireta = 0f;\n"
        "                if (m != null) m.PesNoBanco(false, null, 0f, 0f, 0f);\n")
    io.open(f, "w", encoding="utf-8", newline="").write(s.replace("\n", "\r\n") if crlf else s)
    print("banco v3: medida única congelada e pés ao chão")
