# -*- coding: utf-8 -*-
"""P04 patch 6 (25/11/2026): resíduo do deslizar medido no Campão (pisadas 6,7–9,4 cm de mediana; Pai/Mãe 39–44 cm ao levantar).
CAUSAS (dos dados de medidas/passeio.txt e natural_*.txt):
 1. Escala: p04_natural mede em metros do MUNDO no corpo do "Filho no piquenique 2" (escala 1,14): 0,908 / 2,115 m/s. O patch 3 guarda o valor
    "na escala 1" e multiplica pela escala de quem anda — e recebeu 0,91/2,12 sem dividir por 1,14. Certo: 0,797 / 1,855 m/s.
    Ex.: Empinador_Igor (escala 0,91) a 0,80 m/s: tocava 0,80/(0,91×0,91)=0,96× → pé para trás 0,96×0,725 = 0,70 m/s vs corpo 0,80 → ~0,10 m/s × ~0,8 s
    de apoio ≈ 8 cm por pisada (medido 9,4). Com 0,797: 0,80/0,725 = 1,10× → pé 0,80 m/s = corpo → 0 no reto.
 2. Cadência pela velocidade PEDIDA ao agente (agente.velocity), não pelo deslocamento real (curva, empurrão, parada): agora pelo deslocamento
    real do transform, suavizado; "andar" só entra com o corpo saindo do lugar (> 0,15 m/s real).
 3. Levantar/sentar: o corpo era empurrado STAND (0,42 m) para a frente numa curva fixa enquanto o clipe levanta no lugar → os pés escorregam
    junto (39–44 cm). Agora o pé de apoio fica TRAVADO no chão no levantar (o corpo anda o que o pé recua no clipe) e o sentar mistura do
    travado para a curva, terminando exatamente no assento (offset 0) — o assento medido (AssentoNpc) não muda.
Uso: python -I aplicar6.py [--ensaio | --copia DIR]   (sem --ensaio/--copia grava no Assets e exige as travas)"""
import os, sys, shutil
RAIZ = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts"; TOOLS = r"D:/Pipa Verse/Pipa-Verse/tools"
AQUI = os.path.dirname(os.path.abspath(__file__)); NL = chr(10)
def arg(n): return sys.argv[sys.argv.index(n) + 1] if n in sys.argv else None
ANDAR = 0.908 / 1.14; CORRER = 2.115 / 1.14
P = {
 "Personagem.cs": [
  ('{ { "andar", 0.910f }, { "correr", 2.120f } };',
   '{ { "andar", %.3ff }, { "correr", %.3ff } };   // 25/11 (P04 patch 6): medido 0,908/2,115 m/s no corpo de escala 1,14 -> escala 1' % (ANDAR, CORRER)),
 ],
 "Demo/PersonagemMovel.cs": [
  ("        bool indo;" + NL,
   "        bool indo;" + NL +
   "        Vector3 posAnt; float vReal; bool temPosAnt;   // 25/11 (P04 patch 6): deslocamento REAL do corpo para a cadência do clipe" + NL),
  ("            float speedNow = new Vector2(v.x, v.z).magnitude;" + NL,
   "            float speedNow = new Vector2(v.x, v.z).magnitude;" + NL +
   "            // 25/11 (P04 patch 6): a cadência segue o deslocamento REAL (curva, parada, empurrão), não a velocidade pedida ao agente" + NL +
   "            { var dp = transform.position - posAnt; dp.y = 0f; float vr = temPosAnt && dt > 1e-4f ? dp.magnitude / dt : speedNow; if (vr > 6f) vr = speedNow;" + NL +
   "              posAnt = transform.position; temPosAnt = true; vReal = Mathf.Lerp(vReal, vr, 1f - Mathf.Exp(-dt * 12f)); }" + NL),
  ("            if (indo && speedNow <= 0.3f)" + NL,
   "            if (indo && (speedNow <= 0.3f || vReal < 0.15f))   // 25/11 (P04 patch 6): só anda com o corpo saindo do lugar" + NL),
  ("Mathf.Clamp(speedNow / (personagem.VelocidadeNatural(animCorrer) ?? 5f), 0.7f, 1.6f)",
   "Mathf.Clamp(vReal / (personagem.VelocidadeNatural(animCorrer) ?? 5f), 0.5f, 1.6f)"),
  ("Mathf.Clamp(speedNow / (personagem.VelocidadeNatural(a) ?? 1.5f), 0.3f, 1.8f)",
   "Mathf.Clamp(vReal / (personagem.VelocidadeNatural(a) ?? 1.5f), 0.3f, 1.8f)"),
 ],
 "Morador.cs": [
  ("        void AtualizarCadeira(float dt)" + NL,
   "        // 25/11/2026 (P04 patch 6): pé de apoio travado no chão no levantar/sentar (antes o corpo era empurrado 0,42 m numa curva fixa" + NL +
   "        // com o clipe no lugar e os pés escorregavam 39–44 cm). pesoCurva 0 = só o travado; 1 = só a curva (o sentar termina no assento)." + NL +
   "        float pePreso = float.NaN, offEmPe = STAND; int peIdx = -1;" + NL +
   "        float PeFrente()" + NL +
   "        {" + NL +
   "            var an = model != null ? model.Animator : null; if (an == null || !an.isHuman) return float.NaN;" + NL +
   "            var e = an.GetBoneTransform(HumanBodyBones.LeftFoot); var d = an.GetBoneTransform(HumanBodyBones.RightFoot); if (e == null || d == null) return float.NaN;" + NL +
   "            if (peIdx < 0) peIdx = e.position.y <= d.position.y ? 0 : 1;" + NL +
   "            return Vector3.Dot((peIdx == 0 ? e : d).position - basePos, Tri.Frente(yaw));" + NL +
   "        }" + NL +
   "        float OffsetTravado(float curva, float pesoCurva)" + NL +
   "        {" + NL +
   "            float f = PeFrente(); if (float.IsNaN(f)) return curva;" + NL +
   "            if (float.IsNaN(pePreso)) { pePreso = f; return Mathf.Lerp(seatOffset, curva, pesoCurva); }" + NL +
   "            float trav = Mathf.Clamp(seatOffset + (pePreso - f), -0.05f, STAND + 0.2f);" + NL +
   "            return Mathf.Lerp(trav, curva, pesoCurva);" + NL +
   "        }" + NL + NL +
   "        void AtualizarCadeira(float dt)" + NL),
  ("                seatOffset = STAND * Tri.Smooth(Mathf.Min(1f, seatT / Mathf.Max(0.1f, d * 0.8f)));" + NL,
   "                seatOffset = OffsetTravado(STAND * Tri.Smooth(Mathf.Min(1f, seatT / Mathf.Max(0.1f, d * 0.8f))), 0f);   // P04 patch 6" + NL),
  ('if (seatT >= d) { seatPhase = "de_pe"; seatT = 0f; seatNext = 6f + Random.value * 6f; }',
   'if (seatT >= d) { seatPhase = "de_pe"; seatT = 0f; seatNext = 6f + Random.value * 6f; offEmPe = seatOffset; pePreso = float.NaN; peIdx = -1; }'),
  ("                seatOffset = STAND;" + NL,
   "                seatOffset = offEmPe;   // P04 patch 6: onde o levantar travado terminou" + NL),
  ("                seatOffset = STAND * (1f - Tri.Smooth(Mathf.Min(1f, seatT / Mathf.Max(0.1f, d * 0.8f))));" + NL,
   "                { float s = Tri.Smooth(Mathf.Min(1f, seatT / Mathf.Max(0.1f, d * 0.8f))); seatOffset = OffsetTravado(offEmPe * (1f - s), s); }   // P04 patch 6: termina em 0 (assento)" + NL),
  ('if (seatT >= d) { seatPhase = "sentado"; seatT = 0f;',
   'if (seatT >= d) { seatPhase = "sentado"; seatOffset = 0f; pePreso = float.NaN; peIdx = -1; seatT = 0f;'),
 ],
}
def main():
    ensaio = "--ensaio" in sys.argv; destino = arg("--copia") or RAIZ
    if destino == RAIZ and not ensaio and not (os.path.isdir(os.path.join(TOOLS, ".trava_unity")) and os.path.isdir(os.path.join(TOOLS, ".trava_codigo"))):
        print("FALHA: exige as travas"); return 1
    saida = {}
    for rel, trocas in P.items():
        src = os.path.join(destino, rel) if os.path.exists(os.path.join(destino, rel)) else os.path.join(RAIZ, rel)
        raw = open(src, "rb").read(); bom = raw[:3] == b"\xef\xbb\xbf"; t = raw.decode("utf-8-sig"); crlf = "\r\n" in t; t = t.replace("\r\n", NL)
        if "P04 patch 6" in t: print("já aplicado:", rel); continue
        for a, b in trocas:
            n = t.count(a)
            if n != 1: print(f"FALHA {rel}: trecho {n}x: {a[:80]!r}"); return 1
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
