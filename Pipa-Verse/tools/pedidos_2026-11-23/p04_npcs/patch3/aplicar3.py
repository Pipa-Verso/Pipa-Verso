# -*- coding: utf-8 -*-
"""P04 patch 3 (24/11/2026): DESLIZAMENTO na causa — o passo segue o deslocamento.
 - Personagem.VelocidadeNatural: os clipes do jogador usados pelos NPCs Genies ("andar", "correr") não têm meta; cada chamador chutava
   1,4–1,5 m/s. Agora a velocidade natural MEDIDA no Play (p04_natural.cs: velocidade para trás do pé de apoio no quadril) vale para
   todos: --andar X --correr Y (m/s, na escala 1 do avatar; multiplicada pela escala do corpo visível).
 - PersonagemMovel, NavegacaoNpc, Morador: o piso do ritmo do clipe (0,5–0,6×) fazia o pé andar mais que o corpo a 0,8 m/s; agora 0,3×.
 - EmpinarComoJogador: "pernas andando" pelo deslocamento REAL do corpo (antes só pela velocidade do agente).
Uso: python -I aplicar3.py --andar X --correr Y [--ensaio | --copia DIR]   (sem --ensaio/--copia grava no Assets com as travas)
"""
import os, sys, shutil
RAIZ = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts"
TOOLS = r"D:/Pipa Verse/Pipa-Verse/tools"
AQUI = os.path.dirname(os.path.abspath(__file__))
NL = chr(10)
def arg(n, d=None): return sys.argv[sys.argv.index(n) + 1] if n in sys.argv else d
ANDAR = float(arg("--andar", "0")); CORRER = float(arg("--correr", "0"))
def patches():
    return {
 "Personagem.cs": [
  ("            if (real != null && meta.TryGetValue(real, out var m)) return m.velocidadeNatural;" + NL + "            return null;" + NL,
   "            if (real != null && meta.TryGetValue(real, out var m)) return m.velocidadeNatural;" + NL +
   "            // 24/11/2026 (P04): clipe do jogador no NPC Genies sem meta — velocidade natural MEDIDA (pé de apoio no quadril), na escala do corpo" + NL +
   "            if (real != null && NaturalGenies.TryGetValue(real, out var vg) && vg > 0.05f) return vg * (animator != null ? animator.transform.lossyScale.y : 1f);" + NL +
   "            return null;" + NL),
  ("        public bool npcGenies;" + NL,
   "        public bool npcGenies;" + NL +
   f"        /// <summary>24/11/2026 (P04): velocidade natural medida (m/s, avatar na escala 1) dos clipes do jogador usados pelos NPCs.</summary>" + NL +
   f"        public static readonly Dictionary<string, float> NaturalGenies = new Dictionary<string, float> {{ {{ \"andar\", {ANDAR:.3f}f }}, {{ \"correr\", {CORRER:.3f}f }} }};" + NL),
 ],
 "Demo/PersonagemMovel.cs": [
  ("Mathf.Clamp(speedNow / (personagem.VelocidadeNatural(a) ?? 1.5f), 0.6f, 1.8f)",
   "Mathf.Clamp(speedNow / (personagem.VelocidadeNatural(a) ?? 1.5f), 0.3f, 1.8f)   /* 24/11 P04: o pé acompanha o corpo devagar */"),
 ],
 "Mundo/NavegacaoNpc.cs": [
  ("p.Tocar(a, 0.3f, Mathf.Clamp(vel / Mathf.Max(0.3f, nat), 0.5f, 1.6f));",
   "p.Tocar(a, 0.3f, Mathf.Clamp(vel / Mathf.Max(0.3f, nat), 0.3f, 1.8f));   // 24/11 P04: ritmo do passo = deslocamento"),
 ],
 "Morador.cs": [
  ("m.Tocar(a, 0.35f, Mathf.Clamp(speedNow / natural, 0.6f, 1.8f));",
   "m.Tocar(a, 0.35f, Mathf.Clamp(speedNow / natural, 0.3f, 1.8f));   // 24/11 P04: ritmo do passo = deslocamento"),
 ],
 "EmpinarComoJogador.cs": [
  ("            bool pernasAndam = andando && movel.agente != null && movel.agente.enabled && movel.agente.velocity.sqrMagnitude > 0.09f;" + NL,
   "            // 24/11/2026 (P04): pelo deslocamento REAL do corpo (o agente pode mover sem velocity, ou o roteiro mover a raiz)" + NL +
   "            var dPos = transform.position - posAntes; dPos.y = 0f; posAntes = transform.position;" + NL +
   "            float vReal = dt > 1e-4f ? dPos.magnitude / dt : 0f;" + NL +
   "            bool pernasAndam = andando && (vReal > 0.3f || (movel.agente != null && movel.agente.enabled && movel.agente.velocity.sqrMagnitude > 0.09f));" + NL),
  ("        float pernas = 1f;" + NL, "        float pernas = 1f;" + NL + "        Vector3 posAntes;   // 24/11/2026 (P04)" + NL),
 ],
    }
def L(s): return s.replace("\r\n", "\n")
def main():
    if ANDAR <= 0 or CORRER <= 0: print("FALHA: passe --andar e --correr medidos (p04_natural.cs)"); return 1
    ensaio = "--ensaio" in sys.argv; destino = arg("--copia") or RAIZ
    if destino == RAIZ and not ensaio and not (os.path.isdir(os.path.join(TOOLS, ".trava_unity")) and os.path.isdir(os.path.join(TOOLS, ".trava_codigo"))):
        print("FALHA: exige as travas"); return 1
    novos = {}
    for rel, pares in patches().items():
        p = os.path.join(RAIZ, rel); raw = open(p, "rb").read(); bom = raw[:3] == b"\xef\xbb\xbf"
        txt = raw.decode("utf-8-sig"); crlf = "\r\n" in txt; t = L(txt)
        if "(P04)" in t and ("NaturalGenies" in t or "posAntes" in t) or "24/11 P04" in t: print("já aplicado:", rel); continue
        for a, b in pares:
            n = t.count(L(a))
            if n != 1: print(f"FALHA {rel}: trecho {n}x: {a[:70]!r}"); return 1
            t = t.replace(L(a), L(b))
        novos[rel] = (p, t.replace("\n", "\r\n") if crlf else t, bom)
    print("conferido:", ", ".join(novos))
    if ensaio: return 0
    os.makedirs(os.path.join(AQUI, "antes"), exist_ok=True)
    for rel, (p, t, bom) in novos.items():
        if destino == RAIZ: shutil.copyfile(p, os.path.join(AQUI, "antes", os.path.basename(rel)))
        d = os.path.join(destino, rel); os.makedirs(os.path.dirname(d), exist_ok=True)
        open(d, "w", encoding="utf-8-sig" if bom else "utf-8", newline="").write(t); print("gravado", d)
    return 0
if __name__ == "__main__": sys.exit(main())
