# -*- coding: utf-8 -*-
"""P04 (25/11): gera o patch 12 v2 a partir do aplicar12.py (v1 guardado em aplicar12_v1.py): teto 0,40 m; mãos fora da conta do corpo;
fundura da mão medida na solução e mão subida pelo IK do braço (PesNoChaoNpc.AfastarMaos), re-medindo até 4 vezes."""
import os
AQUI = os.path.dirname(os.path.abspath(__file__))
p = os.path.join(AQUI, "aplicar12.py"); s = open(os.path.join(AQUI, "aplicar12_v1.py"), encoding="utf-8").read()
def troca(a, b):
    global s
    assert s.count(a) == 1, ("âncora", s.count(a), a[:80])
    s = s.replace(a, b)
troca('"SUBIDA_MIN = -0.04f, SUBIDA_MAX = 0.32f;   // 25/11/2026 (P04 patch 12): era 0,20"',
      '"SUBIDA_MIN = -0.04f, SUBIDA_MAX = 0.40f;   // 25/11/2026 (P04 patch 12 v2): era 0,20; o passeio pede 38,3 cm (pele real, skin_coxa)"')
troca('''   "            var o = new bool[bw.Length]; for (int i = 0; i < bw.Length; i++) o[i] = bw[i].boneIndex0 < ehPelve.Length && ehPelve[bw[i].boneIndex0]; return o;" + NL +
   "        }" + NL),''', '''   "            var o = new bool[bw.Length]; for (int i = 0; i < bw.Length; i++) o[i] = bw[i].boneIndex0 < ehPelve.Length && ehPelve[bw[i].boneIndex0]; return o;" + NL +
   "        }" + NL +
   "        /// <summary>P04 patch 12 v2: vértice da MÃO (osso dominante LeftHand*/RightHand*): 0 nenhum, 1 esquerda, 2 direita. A mão não decide a altura" + NL +
   "        /// do corpo; ela sai do tampo pela pose do BRAÇO (PesNoChaoNpc.AfastarMaos, IK de dois ossos, rotação da mão mantida).</summary>" + NL +
   "        readonly Dictionary<SkinnedMeshRenderer, byte[]> maos = new Dictionary<SkinnedMeshRenderer, byte[]>();" + NL +
   "        static byte[] Maos(SkinnedMeshRenderer r)" + NL +
   "        {" + NL +
   "            var m = r.sharedMesh; BoneWeight[] bw = null; try { bw = m.boneWeights; } catch { } var bs = r.bones;" + NL +
   "            if (bw == null || bw.Length != m.vertexCount || bs == null) return null;" + NL +
   "            var lado = new byte[bs.Length];" + NL +
   "            for (int i = 0; i < bs.Length; i++) { if (bs[i] == null) continue; var n = bs[i].name; lado[i] = (byte)(n.StartsWith(\\"LeftHand\\") ? 1 : n.StartsWith(\\"RightHand\\") ? 2 : 0); }" + NL +
   "            var o = new byte[bw.Length]; for (int i = 0; i < bw.Length; i++) o[i] = bw[i].boneIndex0 < lado.Length ? lado[bw[i].boneIndex0] : (byte)0; return o;" + NL +
   "        }" + NL +
   "        int remedidasMao;" + NL +
   "        readonly float[] fundMao = new float[2];" + NL),''')
troca('''"                    minimo[smr] = mn; pelve[smr] = Pelve(smr);   // P04 patch 12" + NL),''',
      '''"                    minimo[smr] = mn; pelve[smr] = Pelve(smr); maos[smr] = Maos(smr);   // P04 patch 12" + NL),''')
troca('''   "            foreach (var kv in minimo)" + NL +
   "            {" + NL +
   "                pelve.TryGetValue(kv.Key, out var pv);   // P04 patch 12: bumbum = só a pelve (osso Hips/UpLeg), nunca mão/antebraço" + NL +
   "                for (int i = 0; i < kv.Value.Length; i++)" + NL +
   "                {" + NL +
   "                    var l = kv.Value[i];" + NL +
   "                    if (float.IsInfinity(l.y) || l.y < joelhoY - ABAIXO_JOELHO || l.y > hipY + ACIMA_QUADRIL) continue;" + NL +''', '''   "            var maoE = new List<Vector3>(); var maoD = new List<Vector3>();   // P04 patch 12 v2" + NL +
   "            foreach (var kv in minimo)" + NL +
   "            {" + NL +
   "                pelve.TryGetValue(kv.Key, out var pv);   // P04 patch 12: bumbum = só a pelve (osso Hips/UpLeg), nunca mão/antebraço" + NL +
   "                maos.TryGetValue(kv.Key, out var mv);" + NL +
   "                for (int i = 0; i < kv.Value.Length; i++)" + NL +
   "                {" + NL +
   "                    var l = kv.Value[i];" + NL +
   "                    if (float.IsInfinity(l.y) || l.y < joelhoY - ABAIXO_JOELHO || l.y > hipY + ACIMA_QUADRIL) continue;" + NL +
   "                    if (mv != null && i < mv.Length && mv[i] != 0) { (mv[i] == 1 ? maoE : maoD).Add(l); continue; }   // P04 patch 12 v2: mão à parte" + NL +''')
troca('''  ("            Medir();" + NL + "            Medido = true; minimo.Clear(); feitas = 0;" + NL,''', '''  ("            Bumbum = melhorB; SemSolucao = !achou;" + NL,
   "            Bumbum = melhorB; SemSolucao = !achou;" + NL +
   "            // P04 patch 12 v2: quanto cada mão está DENTRO do tampo na solução do corpo (o mais fundo + 1 mm); 0 = fora" + NL +
   "            fundMao[0] = fundMao[1] = 0f;" + NL +
   "            for (int k = 0; k < 2 && achou; k++) foreach (var l in (k == 0 ? maoE : maoD)) { var w = Mundo(l, melhorS, melhorF); if (g.Dentro(w) && g.TopoAbaixo(w + Vector3.up * 0.10f, 0.12f, out float tp) && TampoDoAssento(tp)) fundMao[k] = Mathf.Max(fundMao[k], tp - w.y + 0.001f); }" + NL),
  ("            Medir();" + NL + "            Medido = true; minimo.Clear(); feitas = 0;" + NL,''')
troca('''   "            if (SemSolucao && pes != null && pes.coxaAlto < COXA_MAX - 0.01f) { pes.coxaAlto = Mathf.Min(COXA_MAX, pes.coxaAlto < 1f ? 10f : pes.coxaAlto + 5f); minimo.Clear(); feitas = 0; sentadoHa = 0f; return; }" + NL +''',
      '''   "            if (SemSolucao && pes != null && pes.coxaAlto < COXA_MAX - 0.01f) { pes.coxaAlto = Mathf.Min(COXA_MAX, pes.coxaAlto < 1f ? 10f : pes.coxaAlto + 5f); minimo.Clear(); feitas = 0; sentadoHa = 0f; return; }" + NL +
   "            // P04 patch 12 v2: mão dentro do tampo -> o braço sobe a mão (IK) o que falta e mede de novo (até 4 vezes, máx. 10 cm); a pose nova vem na amostra" + NL +
   "            if (!SemSolucao && pes != null && (fundMao[0] > 0f || fundMao[1] > 0f))" + NL +
   "            {" + NL +
   "                if (remedidasMao < 4) { for (int k = 0; k < 2; k++) pes.maoSobe[k] = Mathf.Min(0.10f, pes.maoSobe[k] + fundMao[k]); remedidasMao++; minimo.Clear(); feitas = 0; sentadoHa = 0f; return; }" + NL +
   "                SemSolucao = true; Debug.Log($\\"[Assento] {name}: mão ainda {fundMao[0]*1000:F0}/{fundMao[1]*1000:F0} mm dentro de {lugar.nome} depois de 4 medidas\\");" + NL +
   "            }" + NL +''')
troca('''if (pes != null) pes.coxaAlto = 0f; }"),''', '''if (pes != null) { pes.coxaAlto = 0f; pes.maoSobe[0] = pes.maoSobe[1] = 0f; } remedidasMao = 0; }"),''')
troca('''pes.plantarSentado = false; pes.coxaAlto = 0f; }"),''', '''pes.plantarSentado = false; pes.coxaAlto = 0f; pes.maoSobe[0] = pes.maoSobe[1] = 0f; }"),''')
troca('''   "        [System.NonSerialized] public float coxaAlto;" + NL),''', '''   "        [System.NonSerialized] public float coxaAlto;" + NL +
   "        /// <summary>P04 patch 12 v2: metros que cada mão (0 esq., 1 dir.) sobe sentado para sair do tampo — pelo braço (IK), a mão mantém a rotação.</summary>" + NL +
   "        [System.NonSerialized] public float[] maoSobe = new float[2];" + NL),''')
troca('''"                Elevar();" + NL + "                LevantarCoxas();   // 25/11/2026 (P04 patch 12)" + NL + "                LimitarSentado();"),''',
      '''"                Elevar();" + NL + "                LevantarCoxas();   // 25/11/2026 (P04 patch 12)" + NL + "                AfastarMaos();   // P04 patch 12 v2" + NL + "                LimitarSentado();"),''')
troca('''   "        }" + NL + NL +
   "        void Elevar()" + NL),''', '''   "        }" + NL + NL +
   "        /// <summary>P04 patch 12 v2: a mão sai do tampo pela pose do BRAÇO — IK de dois ossos (ombro/cotovelo) leva o pulso maoSobe para cima, cotovelo" + NL +
   "        /// para fora do corpo, rotação da mão mantida. Medido fora do Unity no Banco_027 (pele real): +6 cm zera, cotovelo 7° -> 67° (lei 0–145).</summary>" + NL +
   "        void AfastarMaos()" + NL +
   "        {" + NL +
   "            if (anim == null || maoSobe == null) return;" + NL +
   "            for (int k = 0; k < 2; k++)" + NL +
   "            {" + NL +
   "                if (maoSobe[k] <= 0.0005f) continue;" + NL +
   "                var a = anim.GetBoneTransform(k == 0 ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm);" + NL +
   "                var b = anim.GetBoneTransform(k == 0 ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm);" + NL +
   "                var c = anim.GetBoneTransform(k == 0 ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);" + NL +
   "                if (a == null || b == null || c == null) continue;" + NL +
   "                var rotMao = c.rotation; var meio = (a.position + c.position) * 0.5f; var fora = b.position - meio; if (fora.sqrMagnitude < 1e-6f) fora = (k == 0 ? -1f : 1f) * transform.right;" + NL +
   "                IK.DoisOssos(a, b, c, c.position + Vector3.up * maoSobe[k], b.position + fora.normalized * 0.3f, 1f);" + NL +
   "                c.rotation = rotMao;" + NL +
   "            }" + NL +
   "        }" + NL + NL +
   "        void Elevar()" + NL),''')
s = s.replace('if "P04 patch 12" in t: print("já aplicado:", rel); continue', 'if "P04 patch 12" in t: print("já aplicado:", rel); continue')
open(p, "w", encoding="utf-8").write(s); print("aplicar12.py = v2")
