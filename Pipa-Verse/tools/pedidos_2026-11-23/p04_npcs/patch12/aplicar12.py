# -*- coding: utf-8 -*-
"""P04 patch 12 (25/11/2026) — REGRA DO BANCO + PELVE PELOS OSSOS + COXA ALTA MEDIDA (substitui o patch 11, que nunca foi aplicado).
Sobre AssentoNpc 33938966, PesNoChaoNpc 9c2b2412 e AgendaNpc atual.
 1. Bumbum = só a PELVE: vértice cujo osso dominante (peles Genies "<Osso>Bind") é Hips ou a raiz da coxa (UpLeg) — o filtro antigo (AssentoNpc.cs:171)
    juntava as MÃOS, que na pose "sentado" ficam abaixo das nádegas, e a subida passava a ser decidida por elas (corpo flutuando 25–28 cm).
 2. Tampo = só faces a ±3 cm da altura medida do assento do lugar (nunca a travessa do encosto).
 3. Teto da subida 0,32 m; pés SOLTOS do plantio sempre que sentado (o ajuste dos pés nunca puxa o quadril de quem está sentado).
 4. COXA ALTA medida: sem solução com 0 vértices dentro, a coxa sobe 10 -> 15 -> 20 -> 25° (PesNoChaoNpc.LevantarCoxas: gira o osso UpperLeg em volta do
    eixo lateral do quadril e devolve a canela à MESMA orientação no mundo — o joelho dobra os mesmos graus a mais, o tornozelo não muda) e mede de novo
    (V5c: a pele ATRÁS DO JOELHO afundava 0–4 cm no tampo do Banco/passeio). Biomecanica: quadril −20…125°, joelho 0…140° (sentado ~90° + até 25° = ~115°).
 5. Sem solução nem com 25°: lugar RECUSADO em tempo de jogo (o NPC levanta e o lugar sai da lista) — nunca "aplica 0 e fica afundado".
Uso: python -I aplicar12.py [--ensaio | --copia DIR]   (sem --ensaio/--copia grava no Assets e exige as travas)"""
import os, sys, shutil
RAIZ = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts"; TOOLS = r"D:/Pipa Verse/Pipa-Verse/tools"
AQUI = os.path.dirname(os.path.abspath(__file__)); NL = chr(10)
P = {
 "Mundo/AssentoNpc.cs": [
  ("SUBIDA_MIN = -0.04f, SUBIDA_MAX = 0.20f;", "SUBIDA_MIN = -0.04f, SUBIDA_MAX = 0.40f;   // 25/11/2026 (P04 patch 12 v2): era 0,20; o passeio pede 38,3 cm (pele real, skin_coxa)"),
  ("        public bool Valendo { get; private set; }" + NL,
   "        public bool Valendo { get; private set; }" + NL +
   "        /// <summary>25/11/2026 (P04 patch 12): medido, sem solução nem com a coxa alta máxima — o NPC não senta neste lugar.</summary>" + NL +
   "        public bool Recusado => Medido && !Valendo && (pes == null || pes.coxaAlto >= COXA_MAX - 0.01f);" + NL +
   "        public static float COXA_MAX = 25f;   // P04 patch 12: graus máximos da coxa alta" + NL +
   "        bool TampoDoAssento(float topo) => lugar == null || float.IsNaN(lugar.alturaAssento) || Mathf.Abs(topo - lugar.alturaAssento) < 0.03f;   // nunca o encosto" + NL +
   "        readonly Dictionary<SkinnedMeshRenderer, bool[]> pelve = new Dictionary<SkinnedMeshRenderer, bool[]>();   // P04 patch 12: vértice da pelve pelo osso" + NL +
   "        static bool[] Pelve(SkinnedMeshRenderer r)" + NL +
   "        {" + NL +
   "            var m = r.sharedMesh; BoneWeight[] bw = null; try { bw = m.boneWeights; } catch { } var bs = r.bones;" + NL +
   "            if (bw == null || bw.Length != m.vertexCount || bs == null) return null;" + NL +
   "            var ehPelve = new bool[bs.Length];" + NL +
   "            for (int i = 0; i < bs.Length; i++) { if (bs[i] == null) continue; var n = bs[i].name.EndsWith(\"Bind\") ? bs[i].name.Substring(0, bs[i].name.Length - 4) : bs[i].name; ehPelve[i] = n == \"Hips\" || n.EndsWith(\"UpLeg\") || n.Contains(\"UpLegTwist\"); }" + NL +
   "            var o = new bool[bw.Length]; for (int i = 0; i < bw.Length; i++) o[i] = bw[i].boneIndex0 < ehPelve.Length && ehPelve[bw[i].boneIndex0]; return o;" + NL +
   "        }" + NL +
   "        /// <summary>P04 patch 12 v2: vértice da MÃO (osso dominante LeftHand*/RightHand*): 0 nenhum, 1 esquerda, 2 direita. A mão não decide a altura" + NL +
   "        /// do corpo; ela sai do tampo pela pose do BRAÇO (PesNoChaoNpc.AfastarMaos, IK de dois ossos, rotação da mão mantida).</summary>" + NL +
   "        readonly Dictionary<SkinnedMeshRenderer, byte[]> maos = new Dictionary<SkinnedMeshRenderer, byte[]>();" + NL +
   "        static byte[] Maos(SkinnedMeshRenderer r)" + NL +
   "        {" + NL +
   "            var m = r.sharedMesh; BoneWeight[] bw = null; try { bw = m.boneWeights; } catch { } var bs = r.bones;" + NL +
   "            if (bw == null || bw.Length != m.vertexCount || bs == null) return null;" + NL +
   "            var lado = new byte[bs.Length];" + NL +
   "            for (int i = 0; i < bs.Length; i++) { if (bs[i] == null) continue; var n = bs[i].name; lado[i] = (byte)(n.StartsWith(\"LeftHand\") ? 1 : n.StartsWith(\"RightHand\") ? 2 : 0); }" + NL +
   "            var o = new byte[bw.Length]; for (int i = 0; i < bw.Length; i++) o[i] = bw[i].boneIndex0 < lado.Length ? lado[bw[i].boneIndex0] : (byte)0; return o;" + NL +
   "        }" + NL +
   "        int remedidasMao;" + NL +
   "        readonly float[] fundMao = new float[2];" + NL),
  ("            pes.suspenso = sentado && vale;" + NL,
   "            pes.suspenso = sentado;   // 25/11/2026 (P04 patch 12): sentado = pés soltos do plantio" + NL),
  ("                    minimo[smr] = mn;" + NL,
   "                    minimo[smr] = mn; pelve[smr] = Pelve(smr); maos[smr] = Maos(smr);   // P04 patch 12" + NL),
  ("            foreach (var kv in minimo)" + NL +
   "                foreach (var l in kv.Value)" + NL +
   "                {" + NL +
   "                    if (float.IsInfinity(l.y) || l.y < joelhoY - ABAIXO_JOELHO || l.y > hipY + ACIMA_QUADRIL) continue;" + NL +
   "                    pts.Add(l);" + NL +
   "                    if (l.z < hipZ + BUMBUM_FRENTE && l.y < hipY + 0.05f) bumbum.Add(l);" + NL +
   "                }" + NL,
   "            var maoE = new List<Vector3>(); var maoD = new List<Vector3>();   // P04 patch 12 v2" + NL +
   "            foreach (var kv in minimo)" + NL +
   "            {" + NL +
   "                pelve.TryGetValue(kv.Key, out var pv);   // P04 patch 12: bumbum = só a pelve (osso Hips/UpLeg), nunca mão/antebraço" + NL +
   "                maos.TryGetValue(kv.Key, out var mv);" + NL +
   "                for (int i = 0; i < kv.Value.Length; i++)" + NL +
   "                {" + NL +
   "                    var l = kv.Value[i];" + NL +
   "                    if (float.IsInfinity(l.y) || l.y < joelhoY - ABAIXO_JOELHO || l.y > hipY + ACIMA_QUADRIL) continue;" + NL +
   "                    if (mv != null && i < mv.Length && mv[i] != 0) { (mv[i] == 1 ? maoE : maoD).Add(l); continue; }   // P04 patch 12 v2: mão à parte" + NL +
   "                    pts.Add(l);" + NL +
   "                    if (l.z < hipZ + BUMBUM_FRENTE && l.y < hipY + 0.05f && (pv == null || (i < pv.Length && pv[i]))) bumbum.Add(l);" + NL +
   "                }" + NL +
   "            }" + NL),
  ("if (!g.TopoAbaixo(w, 0.30f, out float topo)) continue;", "if (!g.TopoAbaixo(w, 0.30f, out float topo) || !TampoDoAssento(topo)) continue;"),
  ("if (g.TopoAbaixo(w, 0.05f, out float topo)) bmin = Mathf.Min(bmin, w.y - topo);", "if (g.TopoAbaixo(w, 0.05f, out float topo) && TampoDoAssento(topo)) bmin = Mathf.Min(bmin, w.y - topo);"),
  ("            Bumbum = melhorB; SemSolucao = !achou;" + NL,
   "            Bumbum = melhorB; SemSolucao = !achou;" + NL +
   "            // P04 patch 12 v2: quanto cada mão está DENTRO do tampo na solução do corpo (o mais fundo + 1 mm); 0 = fora" + NL +
   "            fundMao[0] = fundMao[1] = 0f;" + NL +
   "            for (int k = 0; k < 2 && achou; k++) foreach (var l in (k == 0 ? maoE : maoD)) { var w = Mundo(l, melhorS, melhorF); if (g.Dentro(w) && g.TopoAbaixo(w + Vector3.up * 0.10f, 0.12f, out float tp) && TampoDoAssento(tp)) fundMao[k] = Mathf.Max(fundMao[k], tp - w.y + 0.001f); }" + NL),
  ("            Medir();" + NL + "            Medido = true; minimo.Clear(); feitas = 0;" + NL,
   "            Medir();" + NL +
   "            // 25/11/2026 (P04 patch 12): sem solução -> sobe a coxa (10, 15, 20, 25°) e mede de novo com a pose nova; só depois de 25° o lugar é recusado" + NL +
   "            if (SemSolucao && pes != null && pes.coxaAlto < COXA_MAX - 0.01f) { pes.coxaAlto = Mathf.Min(COXA_MAX, pes.coxaAlto < 1f ? 10f : pes.coxaAlto + 5f); minimo.Clear(); feitas = 0; sentadoHa = 0f; return; }" + NL +
   "            // P04 patch 12 v2: mão dentro do tampo -> o braço sobe a mão (IK) o que falta e mede de novo (até 4 vezes, máx. 10 cm); a pose nova vem na amostra" + NL +
   "            if (!SemSolucao && pes != null && (fundMao[0] > 0f || fundMao[1] > 0f))" + NL +
   "            {" + NL +
   "                if (remedidasMao < 4) { for (int k = 0; k < 2; k++) pes.maoSobe[k] = Mathf.Min(0.10f, pes.maoSobe[k] + fundMao[k]); remedidasMao++; minimo.Clear(); feitas = 0; sentadoHa = 0f; return; }" + NL +
   "                SemSolucao = true; Debug.Log($\"[Assento] {name}: mão ainda {fundMao[0]*1000:F0}/{fundMao[1]*1000:F0} mm dentro de {lugar.nome} depois de 4 medidas\");" + NL +
   "            }" + NL +
   "            Medido = true; minimo.Clear(); feitas = 0;" + NL),
  ("            if (l != lugar) { lugar = l; Medido = false; minimo.Clear(); feitas = 0; sentadoHa = 0f; Dentro = -1; SemSolucao = false; }",
   "            if (l != lugar) { lugar = l; Medido = false; minimo.Clear(); feitas = 0; sentadoHa = 0f; Dentro = -1; SemSolucao = false; if (pes != null) { pes.coxaAlto = 0f; pes.maoSobe[0] = pes.maoSobe[1] = 0f; } remedidasMao = 0; }"),
  ("                if (subidaSuave != 0f || frenteSuave != 0f || pes.suspenso) { pes.elevacao = 0f; pes.frente = Vector3.zero; pes.suspenso = false; pes.plantarSentado = false; }",
   "                if (subidaSuave != 0f || frenteSuave != 0f || pes.suspenso) { pes.elevacao = 0f; pes.frente = Vector3.zero; pes.suspenso = false; pes.plantarSentado = false; pes.coxaAlto = 0f; pes.maoSobe[0] = pes.maoSobe[1] = 0f; }"),
 ],
 "Avatar/PesNoChaoNpc.cs": [
  ("        [System.NonSerialized] public bool suspenso;" + NL,
   "        [System.NonSerialized] public bool suspenso;" + NL +
   "        /// <summary>25/11/2026 (P04 patch 12): graus que a coxa sobe sentado (o AssentoNpc mede e sobe 10–25° quando a pele atrás do joelho entraria no tampo).</summary>" + NL +
   "        [System.NonSerialized] public float coxaAlto;" + NL +
   "        /// <summary>P04 patch 12 v2: metros que cada mão (0 esq., 1 dir.) sobe sentado para sair do tampo — pelo braço (IK), a mão mantém a rotação.</summary>" + NL +
   "        [System.NonSerialized] public float[] maoSobe = new float[2];" + NL),
  ("                Elevar();" + NL + "                LimitarSentado();",
   "                Elevar();" + NL + "                LevantarCoxas();   // 25/11/2026 (P04 patch 12)" + NL + "                AfastarMaos();   // P04 patch 12 v2" + NL + "                LimitarSentado();"),
  ("        void Elevar()" + NL,
   "        /// <summary>25/11/2026 (P04 patch 12): sobe as duas coxas coxaAlto graus em volta do eixo lateral do quadril (o joelho SOBE) e devolve a canela à" + NL +
   "        /// mesma orientação no mundo (o joelho dobra os mesmos graus a mais; o pé, filho da canela, não muda). Biomecanica: quadril −20…125°, joelho 0…140°.</summary>" + NL +
   "        void LevantarCoxas()" + NL +
   "        {" + NL +
   "            if (coxaAlto <= 0.01f || anim == null || quadril == null) return;" + NL +
   "            var lado = quadril.right;" + NL +
   "            for (int k = 0; k < 2; k++)" + NL +
   "            {" + NL +
   "                var cx = anim.GetBoneTransform(k == 0 ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg);" + NL +
   "                var jx = anim.GetBoneTransform(k == 0 ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg);" + NL +
   "                if (cx == null || jx == null) continue;" + NL +
   "                var canela = jx.rotation; float yAntes = jx.position.y;" + NL +
   "                cx.rotation = Quaternion.AngleAxis(-coxaAlto, lado) * cx.rotation;" + NL +
   "                if (jx.position.y < yAntes) cx.rotation = Quaternion.AngleAxis(2f * coxaAlto, lado) * cx.rotation;   // o joelho tem de SUBIR" + NL +
   "                jx.rotation = canela;" + NL +
   "            }" + NL +
   "        }" + NL + NL +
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
   "        void Elevar()" + NL),
 ],
 "Mundo/AgendaNpc.cs": [
  ("                        AssentoNpc.Sentar(gameObject, lugar, u);   // 23/11/2026 (P04): corpo no assento medido na malha, pés no chão" + NL,
   "                        AssentoNpc.Sentar(gameObject, lugar, u);   // 23/11/2026 (P04): corpo no assento medido na malha, pés no chão" + NL +
   "                        // 25/11/2026 (P04 patch 12): lugar sem solução na malha nem com a coxa alta: RECUSADO — levanta e o lugar sai da lista" + NL +
   "                        { var asn = GetComponent<AssentoNpc>(); if (asn != null && asn.Recusado && lugar != null) { lugar.cap = 0; Debug.Log($\"[Assento] {name}: {lugar.nome} recusado (sem solução na malha)\"); p?.Tocar(\"levantar\", 0.2f); gestos?.Parar(); ComecarLevantar(); return; } }" + NL),
 ],
}
def main():
    ensaio = "--ensaio" in sys.argv; destino = sys.argv[sys.argv.index("--copia") + 1] if "--copia" in sys.argv else RAIZ
    if destino == RAIZ and not ensaio and not (os.path.isdir(os.path.join(TOOLS, ".trava_unity")) and os.path.isdir(os.path.join(TOOLS, ".trava_codigo"))):
        print("FALHA: exige as travas"); return 1
    saida = {}
    for rel, trocas in P.items():
        src = os.path.join(destino, rel) if os.path.exists(os.path.join(destino, rel)) else os.path.join(RAIZ, rel)
        raw = open(src, "rb").read(); bom = raw[:3] == b"\xef\xbb\xbf"; t = raw.decode("utf-8-sig"); crlf = "\r\n" in t; t = t.replace("\r\n", NL)
        if "P04 patch 12" in t: print("já aplicado:", rel); continue
        for a, b in trocas:
            n = t.count(a)
            if n != 1: print(f"FALHA {rel}: trecho {n}x: {a[:90]!r}"); return 1
            t = t.replace(a, b)
        saida[rel] = (t.replace(NL, "\r\n") if crlf else t, bom); print("conferido:", rel)
    if ensaio: return 0
    for rel, (t, bom) in saida.items():
        if destino == RAIZ:
            d = os.path.join(AQUI, "antes", os.path.dirname(rel)); os.makedirs(d, exist_ok=True); shutil.copyfile(os.path.join(RAIZ, rel), os.path.join(AQUI, "antes", rel))
        pf = os.path.join(destino, rel); os.makedirs(os.path.dirname(pf), exist_ok=True)
        open(pf, "w", encoding="utf-8-sig" if bom else "utf-8", newline="").write(t); print("gravado", pf)
    return 0
if __name__ == "__main__": sys.exit(main())
