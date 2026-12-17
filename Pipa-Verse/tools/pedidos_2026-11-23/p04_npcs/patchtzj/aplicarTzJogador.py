# -*- coding: utf-8 -*-
"""P04 TORNOZELO_JOGADOR (25/11/2026), sobre o HEAD do PesNoChao.cs (pés do JOGADOR). LEI do Eduardo (CLAUDE.md): tornozelo −35…+20° em TODAS as
animações, jogador incluído. O jogador usa os mesmos clipes de empinar (pipa_parado, puxar_linha, andar) em que os NPCs mediram +24…+58°.
SÓ É APLICADO SE A MEDIDA DA VAGA DER FORA DA LEI (vaga_tz_jogador.sh). Mesma limitação dos NPCs: ângulo (canela × pé) − neutro do esqueleto de
repouso do Avatar; fora de −34…+19°, só o osso do PÉ gira no plano canela–pé, o mínimo (sem girar em volta da canela: o eixo é perpendicular
à canela e ao pé, então inversão/eversão não muda). Roda no FIM do LateUpdate, depois do IK dos pés. Nenhum outro osso é tocado.
Uso: python -I aplicarTzJogador.py [--copia DIR | --desfazer]"""
import os, sys
REPO = r"D:/Pipa Verse/Pipa-Verse"; RAIZ = REPO + "/PipaVerse-Unity63/Assets/PipaVerse/Scripts"; TOOLS = REPO + "/tools"
AQUI = os.path.dirname(os.path.abspath(__file__)); NL = chr(10); REL = "PesNoChao.cs"
TROCAS = [
 ("            if (humanoide != null && humanoide.isHuman)" + NL + "            {" + NL + "                quadril = humanoide.GetBoneTransform(HumanBodyBones.Hips);" + NL,
  "            anTz = humanoide; neutroTz = null;   // 25/11/2026 (P04 TORNOZELO_JOGADOR)" + NL +
  "            if (humanoide != null && humanoide.isHuman)" + NL + "            {" + NL + "                quadril = humanoide.GetBoneTransform(HumanBodyBones.Hips);" + NL),
 ("        void LateUpdate()" + NL + "        {" + NL + "            if (!pronto || raiz == null) return;" + NL,
  "        // 25/11/2026 (P04 TORNOZELO_JOGADOR): LEI −35…+20° em todo quadro, com a mesma medida do censo (canela × pé − neutro do repouso do Avatar)." + NL +
  "        public static float TZ_CIMA = 19f, TZ_BAIXO = -34f;" + NL +
  "        Animator anTz; float[] neutroTz;" + NL +
  "        float[] NeutroTornozelos()" + NL +
  "        {" + NL +
  "            var r = new[] { float.NaN, float.NaN };" + NL +
  "            if (anTz == null || anTz.avatar == null || !anTz.avatar.isHuman) return r;" + NL +
  "            var hd = anTz.avatar.humanDescription; var sk = new System.Collections.Generic.Dictionary<string, SkeletonBone>();" + NL +
  "            foreach (var b in hd.skeleton) sk[b.name] = b;" + NL +
  "            Vector3 Repouso(Transform t)" + NL +
  "            {" + NL +
  "                var cadeia = new System.Collections.Generic.List<Transform>(); for (var x = t; x != null && x != anTz.transform; x = x.parent) cadeia.Add(x);" + NL +
  "                var m = Matrix4x4.identity;" + NL +
  "                for (int i = cadeia.Count - 1; i >= 0; i--) { var x = cadeia[i]; m = sk.TryGetValue(x.name, out var b) ? m * Matrix4x4.TRS(b.position, b.rotation, b.scale) : m * Matrix4x4.TRS(x.localPosition, x.localRotation, x.localScale); }" + NL +
  "                return m.GetColumn(3);" + NL +
  "            }" + NL +
  "            for (int k = 0; k < 2; k++)" + NL +
  "            {" + NL +
  "                var j = anTz.GetBoneTransform(k == 0 ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg);" + NL +
  "                var p = anTz.GetBoneTransform(k == 0 ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot);" + NL +
  "                var d = anTz.GetBoneTransform(k == 0 ? HumanBodyBones.LeftToes : HumanBodyBones.RightToes);" + NL +
  "                if (j == null || p == null || d == null) continue;" + NL +
  "                Vector3 J = Repouso(j), P = Repouso(p), D = Repouso(d); r[k] = Vector3.Angle(P - J, D - P);" + NL +
  "            }" + NL +
  "            return r;" + NL +
  "        }" + NL +
  "        /// <summary>P04 TORNOZELO_JOGADOR: traz cada pé de volta a −34…+19° girando só o osso do pé (o mínimo). Público para a medida da vaga.</summary>" + NL +
  "        public void LimitarTornozelos()" + NL +
  "        {" + NL +
  "            if (anTz == null) return;" + NL +
  "            if (neutroTz == null) neutroTz = NeutroTornozelos();" + NL +
  "            for (int k = 0; k < 2; k++)" + NL +
  "            {" + NL +
  "                if (float.IsNaN(neutroTz[k])) continue;" + NL +
  "                var j = anTz.GetBoneTransform(k == 0 ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg);" + NL +
  "                var p = anTz.GetBoneTransform(k == 0 ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot);" + NL +
  "                var d = anTz.GetBoneTransform(k == 0 ? HumanBodyBones.LeftToes : HumanBodyBones.RightToes); if (j == null || p == null || d == null) continue;" + NL +
  "                Vector3 canela = p.position - j.position, pe = d.position - p.position;" + NL +
  "                float rel = Vector3.Angle(canela, pe) - neutroTz[k];" + NL +
  "                float alvo = rel > TZ_CIMA ? TZ_CIMA : rel < TZ_BAIXO ? TZ_BAIXO : rel; if (Mathf.Abs(alvo - rel) < 0.05f) continue;" + NL +
  "                var eixo = Vector3.Cross(canela, pe); if (eixo.sqrMagnitude < 1e-10f) continue;" + NL +
  "                p.rotation = Quaternion.FromToRotation(pe, Quaternion.AngleAxis(alvo - rel, eixo.normalized) * pe) * p.rotation;" + NL +
  "            }" + NL +
  "        }" + NL + NL +
  "        void LateUpdate()" + NL + "        {" + NL + "            LateUpdateIK();" + NL + "            if (pronto && anTz != null) LimitarTornozelos();   // P04 TORNOZELO_JOGADOR: depois do IK" + NL + "        }" + NL + NL +
  "        void LateUpdateIK()" + NL + "        {" + NL + "            if (!pronto || raiz == null) return;" + NL),
]
def main():
    copia = sys.argv[sys.argv.index("--copia") + 1] if "--copia" in sys.argv else None
    travas = os.path.isdir(TOOLS + "/.trava_unity") and os.path.isdir(TOOLS + "/.trava_codigo")
    alvo = os.path.join(copia or RAIZ, REL) if (copia and os.path.exists(os.path.join(copia, REL))) or not copia else os.path.join(RAIZ, REL)
    if not copia and not travas: print("FALHA: exige as travas"); return 1
    raw = open(alvo, "rb").read(); bom = raw[:3] == b"\xef\xbb\xbf"; t = raw.decode("utf-8-sig"); crlf = "\r\n" in t; t = t.replace("\r\n", NL)
    if "--desfazer" in sys.argv:
        for a, b in reversed(TROCAS):
            if t.count(b) != 1: print(f"FALHA ao desfazer: trecho {t.count(b)}x"); return 1
            t = t.replace(b, a)
    else:
        if "P04 TORNOZELO_JOGADOR" in t: print("já aplicado"); return 0
        for a, b in TROCAS:
            if t.count(a) != 1: print(f"FALHA: trecho {t.count(a)}x: {a[:70]!r}"); return 1
            t = t.replace(a, b)
    p = os.path.join(copia or RAIZ, REL); os.makedirs(os.path.dirname(p), exist_ok=True)
    open(p, "w", encoding="utf-8-sig" if bom else "utf-8", newline="").write(t.replace(NL, "\r\n") if crlf else t)
    print(("desfeito " if "--desfazer" in sys.argv else "gravado ") + p); return 0
if __name__ == "__main__": sys.exit(main())
