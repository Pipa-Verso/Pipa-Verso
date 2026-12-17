# -*- coding: utf-8 -*-
"""P04 patch 4 (24/11/2026): adulto põe o pé no chão no banco/cadeira descendo a COXA por cima da borda (prova sintética:
Malandro 1,80 m, coxa 14–16°, 0 vértices no banco, pé a 2–3 mm, ponta 31–32°, joelho 104–106°). Criança: pé pendurado natural.
Edita a CÓPIA em patch4/novo/Mundo/AssentoNpc.cs (arquivo novo do P04) e gera patch4/bloco_coxa.cs.txt para o PesNoChaoNpc."""
import os, sys
AQUI = os.path.dirname(os.path.abspath(__file__)); NL = chr(10)
p = os.path.join(AQUI, "novo", "Mundo", "AssentoNpc.cs"); s = open(p, encoding="utf-8").read().replace("\r\n", NL)
def troca(a, b):
    global s
    assert s.count(a) == 1, ("trecho", s.count(a), a[:80]); s = s.replace(a, b)

troca("        Vector3 origem; Quaternion rot; float hipY, hipZ, joelhoY;" + NL,
      "        Vector3 origem; Quaternion rot; float hipY, hipZ, joelhoY;" + NL +
      "        // 24/11/2026 (P04, patch 4): juntas da perna no referencial do lugar (quadril, joelho, tornozelo, dedo; E e D) e o lado de cada" + NL +
      "        // vértice (0 perna esquerda, 1 direita, -1 resto) para descer a coxa por cima da borda" + NL +
      "        readonly Vector3[] qJ = new Vector3[2], jJ = new Vector3[2], tJ = new Vector3[2], dJ = new Vector3[2];" + NL +
      "        readonly Dictionary<SkinnedMeshRenderer, int[]> lados = new Dictionary<SkinnedMeshRenderer, int[]>();" + NL +
      "        float coxaMed, coxaSuave;" + NL +
      "        /// <summary>P04: graus que a coxa desce por cima da borda (0 = como o clipe; só quando assim o pé alcança o chão).</summary>" + NL +
      "        public float Coxa { get; private set; }" + NL +
      "        public static float COXA_MAX = 18f, COXA_PASSO = 2f, CANELA_GIRO = 12f, PONTA_MAX = 33f;" + NL)

troca("                hipY = lh.y; hipZ = lh.z; joelhoY = Mathf.Min(le.y, ld.y);" + NL,
      "                hipY = lh.y; hipZ = lh.z; joelhoY = Mathf.Min(le.y, ld.y);" + NL +
      "                for (int k = 0; k < 2; k++)" + NL +
      "                {" + NL +
      "                    var bq = an.GetBoneTransform(k == 0 ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg);" + NL +
      "                    var bj = an.GetBoneTransform(k == 0 ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg);" + NL +
      "                    var bt = an.GetBoneTransform(k == 0 ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot);" + NL +
      "                    var bd = an.GetBoneTransform(k == 0 ? HumanBodyBones.LeftToes : HumanBodyBones.RightToes);" + NL +
      "                    qJ[k] = inv0 * (bq.position - desfaz - origem); jJ[k] = inv0 * (bj.position - desfaz - origem); tJ[k] = inv0 * (bt.position - desfaz - origem);" + NL +
      "                    dJ[k] = bd != null ? inv0 * (bd.position - desfaz - origem) : tJ[k] + Vector3.forward * 0.12f;" + NL +
      "                }" + NL)

troca("                    minimo[smr] = mn;" + NL,
      "                    minimo[smr] = mn;" + NL +
      "                    // lado de cada vértice pelo osso de maior peso (descendente da coxa esquerda/direita)" + NL +
      "                    var bones = smr.bones; var bw = smr.sharedMesh.boneWeights; var lado = new int[vs.Length];" + NL +
      "                    var cE = an.GetBoneTransform(HumanBodyBones.LeftUpperLeg); var cD = an.GetBoneTransform(HumanBodyBones.RightUpperLeg);" + NL +
      "                    for (int i = 0; i < lado.Length; i++)" + NL +
      "                    {" + NL +
      "                        lado[i] = -1; if (i >= bw.Length || bw[i].boneIndex0 >= bones.Length) continue; var b = bones[bw[i].boneIndex0]; if (b == null) continue;" + NL +
      "                        if (cE != null && (b == cE || b.IsChildOf(cE))) lado[i] = 0; else if (cD != null && (b == cD || b.IsChildOf(cD))) lado[i] = 1;" + NL +
      "                    }" + NL +
      "                    lados[smr] = lado;" + NL)

# Medir: pontos com lado; busca coxa × frente; alcance do pé
troca("            var pts = new List<Vector3>(); var bumbum = new List<Vector3>();" + NL +
      "            foreach (var kv in minimo)" + NL +
      "                foreach (var l in kv.Value)" + NL +
      "                {" + NL +
      "                    if (float.IsInfinity(l.y) || l.y < joelhoY - ABAIXO_JOELHO || l.y > hipY + ACIMA_QUADRIL) continue;" + NL +
      "                    pts.Add(l);" + NL +
      "                    if (l.z < hipZ + BUMBUM_FRENTE && l.y < hipY + 0.05f) bumbum.Add(l);" + NL +
      "                }" + NL,
      "            var pts = new List<Vector3>(); var ladoPt = new List<int>(); var bumbum = new List<Vector3>();" + NL +
      "            foreach (var kv in minimo)" + NL +
      "            {" + NL +
      "                lados.TryGetValue(kv.Key, out var lado);" + NL +
      "                for (int i = 0; i < kv.Value.Length; i++)" + NL +
      "                {" + NL +
      "                    var l = kv.Value[i];" + NL +
      "                    if (float.IsInfinity(l.y) || l.y < joelhoY - ABAIXO_JOELHO || l.y > hipY + ACIMA_QUADRIL) continue;" + NL +
      "                    pts.Add(l); ladoPt.Add(lado != null && i < lado.Length ? lado[i] : -1);" + NL +
      "                    if (l.z < hipZ + BUMBUM_FRENTE && l.y < hipY + 0.05f) bumbum.Add(l);" + NL +
      "                }" + NL +
      "            }" + NL)

troca("            int menos = int.MaxValue; float melhorS = 0f, melhorF = 0f, melhorB = float.NaN; bool achou = false;" + NL,
      "            int menos = int.MaxValue; float melhorS = 0f, melhorF = 0f, melhorB = float.NaN, melhorC = 0f; bool achou = false;" + NL +
      "            // 24/11 (patch 4): primeiro a coxa como o clipe (0°); se assim o pé NÃO alcança o chão, a coxa desce de 2 em 2° por cima da" + NL +
      "            // borda até alcançar sem nenhum vértice no assento; nada alcança (criança) = coxa 0°, pé pendurado natural" + NL +
      "            float sol0S = 0f, sol0F = 0f, sol0B = float.NaN; bool tem0 = false;" + NL +
      "            for (float coxa = 0f; coxa <= COXA_MAX + 1e-3f && !achou; coxa += COXA_PASSO)" + NL +
      "            {" + NL +
      "            var rq = Quaternion.AngleAxis(coxa, Vector3.right);" + NL +
      "            System.Func<int, Vector3, Vector3> Perna = (lado, l) => lado < 0 || coxa <= 0f ? l : qJ[lado] + rq * (l - qJ[lado]);" + NL)

troca("                foreach (var l in pts) if (g.Dentro(Mundo(l, s, f))) dentro++;" + NL,
      "                for (int i = 0; i < pts.Count; i++) if (g.Dentro(Mundo(Perna(ladoPt[i], pts[i]), s, f))) dentro++;" + NL)

troca("                if (dentro < menos) { menos = dentro; melhorS = s; melhorF = f; melhorB = bmin; }" + NL +
      "                achou = dentro == 0;" + NL +
      "            }" + NL,
      "                if (dentro == 0 && coxa <= 0f && !tem0) { tem0 = true; sol0S = s; sol0F = f; sol0B = bmin; }" + NL +
      "                bool alcanca = dentro == 0 && PeAlcanca(rq, s);" + NL +
      "                if (dentro < menos || alcanca) { menos = dentro; melhorS = s; melhorF = f; melhorB = bmin; melhorC = coxa; }" + NL +
      "                if (dentro == 0 && coxa <= 0f && !alcanca) break;       // 0°: achou o lugar, mas o pé não alcança -> tenta descer a coxa" + NL +
      "                achou = alcanca;" + NL +
      "            }" + NL +
      "            }" + NL +
      "            if (!achou && tem0) { menos = 0; melhorS = sol0S; melhorF = sol0F; melhorB = sol0B; melhorC = 0f; achou = true; }   // pendurado natural" + NL)

troca("            subidaMed = menos == int.MaxValue ? Provisoria(medidoEm) : melhorS; frenteMed = melhorF; Dentro = menos == int.MaxValue ? -1 : menos;" + NL,
      "            subidaMed = menos == int.MaxValue ? Provisoria(medidoEm) : melhorS; frenteMed = melhorF; Dentro = menos == int.MaxValue ? -1 : menos;" + NL +
      "            coxaMed = achou ? melhorC : 0f;" + NL)

troca("            Debug.Log($\"[Assento] {name} em {lugar.nome}: {(achou ? \"ok\" : \"SEM SOLUÇÃO\")} subida {subidaMed * 100f:F1} cm, frente {frenteMed * 100f:F0} cm |",
      "            Debug.Log($\"[Assento] {name} em {lugar.nome}: {(achou ? \"ok\" : \"SEM SOLUÇÃO\")} subida {subidaMed * 100f:F1} cm, frente {frenteMed * 100f:F0} cm, coxa {coxaMed:F0}° |")

troca("        Vector3 Mundo(Vector3 l, float subida, float frente) => origem + rot * (l + new Vector3(0f, subida, frente));" + NL,
      "        Vector3 Mundo(Vector3 l, float subida, float frente) => origem + rot * (l + new Vector3(0f, subida, frente));" + NL + NL +
      "        /// <summary>24/11 (patch 4): com a coxa girada <paramref name=\"rq\"/> e o corpo subido <paramref name=\"s\"/>, os dois pés alcançam o chão" + NL +
      "        /// (no referencial do lugar o chão é y = 0) só com a canela (≤ CANELA_GIRO°) e a ponta do pé (≤ PONTA_MAX° abaixo)?</summary>" + NL +
      "        bool PeAlcanca(Quaternion rq, float s)" + NL +
      "        {" + NL +
      "            for (int k = 0; k < 2; k++)" + NL +
      "            {" + NL +
      "                var joelho = qJ[k] + rq * (jJ[k] - qJ[k]);" + NL +
      "                float canela = Vector3.Distance(jJ[k], tJ[k]), sola = tJ[k].y;          // no clipe o pé está no chão: tornozelo = altura da sola" + NL +
      "                float pe = new Vector2(dJ[k].x - tJ[k].x, dJ[k].z - tJ[k].z).magnitude;" + NL +
      "                float tornozeloY = joelho.y + s - canela * Mathf.Cos(CANELA_GIRO * Mathf.Deg2Rad);" + NL +
      "                float sobra = tornozeloY - sola - pe * Mathf.Sin(PONTA_MAX * Mathf.Deg2Rad);" + NL +
      "                if (sobra > 0.004f) return false;" + NL +
      "            }" + NL +
      "            return true;" + NL +
      "        }" + NL)

# Update: aplica a coxa
troca("            pes.plantarSentado = sentado && vale;" + NL,
      "            pes.plantarSentado = sentado && vale;" + NL +
      "            coxaSuave = Mathf.MoveTowards(coxaSuave, vale ? coxaMed : 0f, 40f * Time.deltaTime);" + NL +
      "            pes.coxaSentado = vale ? peso * coxaSuave : 0f; Coxa = pes.coxaSentado;" + NL)
troca("                if (subidaSuave != 0f || frenteSuave != 0f || pes.suspenso) { pes.elevacao = 0f; pes.frente = Vector3.zero; pes.suspenso = false; pes.plantarSentado = false; }",
      "                if (subidaSuave != 0f || frenteSuave != 0f || pes.suspenso) { pes.elevacao = 0f; pes.frente = Vector3.zero; pes.suspenso = false; pes.plantarSentado = false; pes.coxaSentado = 0f; }")
troca("            if (an != medidoEm) { medidoEm = an; Medido = false; minimo.Clear(); feitas = 0; sentadoHa = 0f; }",
      "            if (an != medidoEm) { medidoEm = an; Medido = false; minimo.Clear(); lados.Clear(); feitas = 0; sentadoHa = 0f; }")
open(p, "w", encoding="utf-8", newline="").write(s.replace(NL, "\r\n"))

bloco = (NL +
"        // ------------------------------------------------------------------ 24/11/2026 (P04, patch 4): COXA por cima da borda" + NL +
"        /// <summary>P04: graus que as coxas descem (em volta do quadril, eixo lateral do corpo) sentado; quem calcula é o AssentoNpc.</summary>" + NL +
"        [System.NonSerialized] public float coxaSentado;" + NL +
"        void DescerCoxas()" + NL +
"        {" + NL +
"            if (coxaSentado <= 0.01f || anim == null) return;" + NL +
"            var eixo = transform.right;" + NL +
"            foreach (var hb in new[] { HumanBodyBones.LeftUpperLeg, HumanBodyBones.RightUpperLeg })" + NL +
"            {" + NL +
"                var c = anim.GetBoneTransform(hb); if (c == null) continue;" + NL +
"                c.rotation = Quaternion.AngleAxis(coxaSentado, eixo) * c.rotation;" + NL +
"            }" + NL +
"        }" + NL)
open(os.path.join(AQUI, "bloco_coxa.cs.txt"), "w", encoding="utf-8").write(bloco)
print("ok")
