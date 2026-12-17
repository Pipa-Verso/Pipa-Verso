# -*- coding: utf-8 -*-
"""P04 COTOVELO (25/11, ordem do coordenador): Dono da oficina "ao telefone" com cotovelo 151° (LEI 0…145°). No mesmo lugar do limite do
tornozelo (PesNoChaoNpc, só NPCs, sem tocar no clipe): flexão = 180 − ângulo (braço, antebraço) no cotovelo; acima de 144°, só o ANTEBRAÇO gira
no plano braço–antebraço o mínimo para voltar a 144°, e a mão fica com a mesma rotação no mundo. Aplica sobre o PesNoChaoNpc em Assets (exige as
travas) ou numa cópia (--copia DIR); --desfazer tira só este trecho."""
import os, sys
RAIZ = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts"; TOOLS = r"D:/Pipa Verse/Pipa-Verse/tools"; NL = chr(10); REL = "Avatar/PesNoChaoNpc.cs"
TROCAS = [
 ("            LimitarTornozelos();   // 25/11/2026 (P04 TORNOZELO): LEI −35…+20° antes do ajuste de altura" + NL,
  "            LimitarTornozelos();   // 25/11/2026 (P04 TORNOZELO): LEI −35…+20° antes do ajuste de altura" + NL +
  "            LimitarCotovelos();   // 25/11/2026 (P04 COTOVELO): LEI 0…145°" + NL),
 ("        /// <summary>P04 TORNOZELO: quantas vezes um pé foi trazido de volta à LEI (para o censo).</summary>" + NL,
  "        /// <summary>25/11/2026 (P04 COTOVELO): flexão do cotovelo ≤ 144° (LEI 145°): só o antebraço gira no plano braço–antebraço; a mão mantém a rotação.</summary>" + NL +
  "        void LimitarCotovelos()" + NL +
  "        {" + NL +
  "            if (anim == null) return;" + NL +
  "            for (int k = 0; k < 2; k++)" + NL +
  "            {" + NL +
  "                var a = anim.GetBoneTransform(k == 0 ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm);" + NL +
  "                var b = anim.GetBoneTransform(k == 0 ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm);" + NL +
  "                var c = anim.GetBoneTransform(k == 0 ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);" + NL +
  "                if (a == null || b == null || c == null) continue;" + NL +
  "                Vector3 u = a.position - b.position, f = c.position - b.position; float flex = 180f - Vector3.Angle(u, f);" + NL +
  "                if (flex <= 144f) continue; var eixo = Vector3.Cross(u, f); if (eixo.sqrMagnitude < 1e-10f) continue;" + NL +
  "                var mao = c.rotation; b.rotation = Quaternion.AngleAxis(flex - 144f, eixo.normalized) * b.rotation; c.rotation = mao;" + NL +
  "            }" + NL +
  "        }" + NL +
  "        /// <summary>P04 TORNOZELO: quantas vezes um pé foi trazido de volta à LEI (para o censo).</summary>" + NL),
]
def main():
    copia = sys.argv[sys.argv.index("--copia") + 1] if "--copia" in sys.argv else None
    if not copia and not (os.path.isdir(TOOLS + "/.trava_unity") and os.path.isdir(TOOLS + "/.trava_codigo")): print("FALHA: exige as travas"); return 1
    alvo = os.path.join(copia or RAIZ, REL); src = alvo if os.path.exists(alvo) else os.path.join(RAIZ, REL)
    raw = open(src, "rb").read(); bom = raw[:3] == b"\xef\xbb\xbf"; t = raw.decode("utf-8-sig"); crlf = "\r\n" in t; t = t.replace("\r\n", NL)
    pares = [(b, a) for a, b in reversed(TROCAS)] if "--desfazer" in sys.argv else TROCAS
    if "--desfazer" not in sys.argv and "P04 COTOVELO" in t: print("já aplicado"); return 0
    for a, b in pares:
        if t.count(a) != 1: print(f"FALHA: trecho {t.count(a)}x: {a[:70]!r}"); return 1
        t = t.replace(a, b)
    os.makedirs(os.path.dirname(alvo), exist_ok=True)
    open(alvo, "w", encoding="utf-8-sig" if bom else "utf-8", newline="").write(t.replace(NL, "\r\n") if crlf else t); print("gravado", alvo); return 0
if __name__ == "__main__": sys.exit(main())
