# -*- coding: utf-8 -*-
"""P04 TORNOZELO (25/11/2026), sobre o HEAD do PesNoChaoNpc. LEI do Eduardo (CLAUDE.md, 14/10): ponta do pé no máximo 20° para cima e 35° para
baixo em TODO quadro. Medido no Play (censos V3/V4): empinadores com 24–58° para cima nos clipes pipa_parado/puxar_linha e o Moço com o cachorro
fora em 30 de 31 quadros. A V4 (A/B com o PesNoChaoNpc desligado) provou que é a POSE DOS CLIPES do jogador (Resources/AnimacoesJogadorGenies,
"APROVADAS 11/10" em CarretelNaMao.cs:87 — antes da LEI de 14/10 e sem aprovação dos ângulos). Os clipes são do jogador e não são tocados: a
correção é CALCULADA, só nos NPCs, com a MESMA medida do censo (p04_censo.cs:286–330): ângulo (canela × pé) − neutro do esqueleto de repouso do
Avatar; + = ponta para cima. Fora de −35…+20° (margem 1°), só o osso do PÉ gira no plano canela–pé o mínimo para voltar ao limite (nunca a
matriz de outro objeto; o dedo vai junto por ser filho). Roda ANTES do ajuste de altura (o contato usa o pé já corrigido). Idempotente.
Uso: python -I aplicarTz.py [--copia DIR | --desfazer]"""
import os, sys, shutil
REPO = r"D:/Pipa Verse/Pipa-Verse"; RAIZ = REPO + "/PipaVerse-Unity63/Assets/PipaVerse/Scripts"; TOOLS = REPO + "/tools"
AQUI = os.path.dirname(os.path.abspath(__file__)); NL = chr(10); REL = "Avatar/PesNoChaoNpc.cs"
TROCAS = [
 ("            var antes = quadril.localPosition;" + NL + "            Ajustar();" + NL,
  "            LimitarTornozelos();   // 25/11/2026 (P04 TORNOZELO): LEI −35…+20° antes do ajuste de altura" + NL +
  "            var antes = quadril.localPosition;" + NL + "            Ajustar();" + NL),
 ("        Vector3? quadrilDeixado; Quaternion rotDeixada;" + NL,
  "        Vector3? quadrilDeixado; Quaternion rotDeixada;" + NL + NL +
  "        // 25/11/2026 (P04 TORNOZELO): LEI do Eduardo (14/10) — ponta do pé ≤ 20° para cima e ≤ 35° para baixo em todo quadro. A mesma medida do" + NL +
  "        // censo (canela × pé − neutro do esqueleto de repouso do Avatar; + = ponta para cima). Fora do limite, só o PÉ gira no plano canela–pé." + NL +
  "        public static float TZ_CIMA = 19f, TZ_BAIXO = -34f;   // 1° de margem dentro da LEI" + NL +
  "        float[] neutroTz; Animator neutroTzDe;" + NL +
  "        float[] NeutroTornozelos()" + NL +
  "        {" + NL +
  "            var r = new[] { float.NaN, float.NaN };" + NL +
  "            if (anim == null || anim.avatar == null || !anim.avatar.isHuman) return r;" + NL +
  "            var hd = anim.avatar.humanDescription; var sk = new System.Collections.Generic.Dictionary<string, SkeletonBone>();" + NL +
  "            foreach (var b in hd.skeleton) sk[b.name] = b;" + NL +
  "            Vector3 Repouso(Transform t)" + NL +
  "            {" + NL +
  "                var cadeia = new System.Collections.Generic.List<Transform>(); for (var x = t; x != null && x != anim.transform; x = x.parent) cadeia.Add(x);" + NL +
  "                var m = Matrix4x4.identity;" + NL +
  "                for (int i = cadeia.Count - 1; i >= 0; i--) { var x = cadeia[i]; m = sk.TryGetValue(x.name, out var b) ? m * Matrix4x4.TRS(b.position, b.rotation, b.scale) : m * Matrix4x4.TRS(x.localPosition, x.localRotation, x.localScale); }" + NL +
  "                return m.GetColumn(3);" + NL +
  "            }" + NL +
  "            for (int k = 0; k < 2; k++)" + NL +
  "            {" + NL +
  "                var j = anim.GetBoneTransform(k == 0 ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg);" + NL +
  "                var p = k == 0 ? peE : peD; var d = k == 0 ? dedoE : dedoD;" + NL +
  "                if (j == null || p == null || d == null) continue;" + NL +
  "                Vector3 J = Repouso(j), P = Repouso(p), D = Repouso(d); r[k] = Vector3.Angle(P - J, D - P);" + NL +
  "            }" + NL +
  "            return r;" + NL +
  "        }" + NL +
  "        void LimitarTornozelos()" + NL +
  "        {" + NL +
  "            if (anim == null) return;" + NL +
  "            if (neutroTzDe != anim || neutroTz == null) { neutroTz = NeutroTornozelos(); neutroTzDe = anim; }" + NL +
  "            for (int k = 0; k < 2; k++)" + NL +
  "            {" + NL +
  "                if (float.IsNaN(neutroTz[k])) continue;" + NL +
  "                var j = anim.GetBoneTransform(k == 0 ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg);" + NL +
  "                var p = k == 0 ? peE : peD; var d = k == 0 ? dedoE : dedoD; if (j == null || p == null || d == null) continue;" + NL +
  "                Vector3 canela = p.position - j.position, pe = d.position - p.position;" + NL +
  "                float rel = Vector3.Angle(canela, pe) - neutroTz[k];" + NL +
  "                float alvo = rel > TZ_CIMA ? TZ_CIMA : rel < TZ_BAIXO ? TZ_BAIXO : rel; if (Mathf.Abs(alvo - rel) < 0.05f) continue;" + NL +
  "                var eixo = Vector3.Cross(canela, pe); if (eixo.sqrMagnitude < 1e-10f) continue;" + NL +
  "                var novo = Quaternion.AngleAxis(alvo - rel, eixo.normalized) * pe;   // + abre o ângulo (ponta para cima)" + NL +
  "                p.rotation = Quaternion.FromToRotation(pe, novo) * p.rotation;" + NL +
  "                CorrigidosTz++;" + NL +
  "            }" + NL +
  "        }" + NL +
  "        /// <summary>P04 TORNOZELO: quantas vezes um pé foi trazido de volta à LEI (para o censo).</summary>" + NL +
  "        public static int CorrigidosTz;" + NL),
]
def main():
    copia = sys.argv[sys.argv.index("--copia") + 1] if "--copia" in sys.argv else None
    travas = os.path.isdir(TOOLS + "/.trava_unity") and os.path.isdir(TOOLS + "/.trava_codigo")
    if "--desfazer" in sys.argv:   # reverte SÓ os trechos deste patch (o outro patch no mesmo arquivo fica)
        if not copia and not travas: print("FALHA: exige as travas"); return 1
        alvo = os.path.join(copia or RAIZ, REL); raw = open(alvo, "rb").read(); bom = raw[:3] == b"\xef\xbb\xbf"; t = raw.decode("utf-8-sig"); crlf = "\r\n" in t; t = t.replace("\r\n", NL)
        for a, b in reversed(TROCAS):
            if t.count(b) != 1: print(f"FALHA ao desfazer: trecho {t.count(b)}x: {b[:60]!r}"); return 1
            t = t.replace(b, a)
        open(alvo, "w", encoding="utf-8-sig" if bom else "utf-8", newline="").write(t.replace(NL, "\r\n") if crlf else t); print("desfeito (só este patch):", REL); return 0
    if not copia and not travas: print("FALHA: exige as travas"); return 1
    src = os.path.join(copia, REL) if copia and os.path.exists(os.path.join(copia, REL)) else os.path.join(RAIZ, REL)
    raw = open(src, "rb").read(); bom = raw[:3] == b"\xef\xbb\xbf"; t = raw.decode("utf-8-sig"); crlf = "\r\n" in t; t = t.replace("\r\n", NL)
    if "P04 TORNOZELO" in t: print("já aplicado"); return 0
    for a, b in TROCAS:
        n = t.count(a)
        if n != 1: print(f"FALHA: trecho {n}x: {a[:80]!r}"); return 1
        t = t.replace(a, b)
    if not copia: os.makedirs(os.path.join(AQUI, "antes"), exist_ok=True); shutil.copyfile(os.path.join(RAIZ, REL), os.path.join(AQUI, "antes", "PesNoChaoNpc.cs"))
    p = os.path.join(copia or RAIZ, REL); os.makedirs(os.path.dirname(p), exist_ok=True)
    open(p, "w", encoding="utf-8-sig" if bom else "utf-8", newline="").write(t.replace(NL, "\r\n") if crlf else t); print("gravado", p); return 0
if __name__ == "__main__": sys.exit(main())
