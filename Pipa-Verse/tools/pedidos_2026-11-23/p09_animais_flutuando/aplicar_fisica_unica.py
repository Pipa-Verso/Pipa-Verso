# -*- coding: utf-8 -*-
"""P09 — física única (item 9 do Eduardo), parte do JOGADOR e das PESSOAS (24/11). Edições PONTUAIS por âncora, reversíveis.
  - ChaoMundo.cs <- novo/ (acrescenta ChaoMundo.Raio: o raio para baixo de pé/roda com a regra única, e MascaraVisual), só se o
    Assets ainda for o do commit fe025aeaa.
  - Jogador.cs: os 3 Physics.Raycast para baixo (fundo da água, folga do corpo visível no chão, topo da laje na escalada) passam a
    ChaoMundo.Raio — mesma origem, mesma distância, mesmo "1º colisor abaixo"; a máscara deixa de ver a camada 13 (corpo físico do
    GTA4, o próprio corpo do jogador montado). O CharacterController (Move, isGrounded, stepOffset, slopeLimit) NÃO muda.
  - PesNoChao.cs (pés do jogador): a máscara Tri.MascaraCamera vira ChaoMundo.MascaraVisual (= a mesma, sem a camada 13). O filtro
    de degrau (sobe/desce máx.) e a escada continuam iguais.
  - PesNoChaoNpc.ChaoSemMovel (pés das pessoas; o que pula banco/mesa/lixeira): o Physics.Raycast vira ChaoMundo.Raio com o próprio
    corpo pulado. O patch2 do P04 (sola medida na malha) não é tocado nem duplicado.
Uso: python -I aplicar_fisica_unica.py [--ensaio] [--copia DIR] [--fonte DIR] | --desfazer
     Gravar no Assets exige tools/.trava_unity + tools/.trava_codigo e Unity fora do Play.
"""
import os, sys, hashlib, json, shutil, subprocess, datetime

RAIZ = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts"
REPO = r"D:/Pipa Verse/Pipa-Verse"
AQUI = os.path.dirname(os.path.abspath(__file__))
ANTES = os.path.join(AQUI, "fisica_unica", "antes"); REG = os.path.join(AQUI, "fisica_unica", "aplicado.json")
COMMIT = "fe025aeaa"
M = "24/11/2026 (P09, física única)"

PATCHES = {
 "Jogador.cs": [
  ("            Physics.Raycast(new Vector3(p.x, agua + 0.3f, p.z), Vector3.down, out var h, 40f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore) ? h.point.y : agua - 40f;",
   "            ChaoMundo.Raio(new Vector3(p.x, agua + 0.3f, p.z), 40f, out var h) ? h.point.y : agua - 40f;   // " + M),
  ("            if (grounded && Physics.Raycast(transform.position + Vector3.up * 0.1f, Vector3.down, out var h, 0.25f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore))",
   "            if (grounded && ChaoMundo.Raio(transform.position + Vector3.up * 0.1f, 0.25f, out var h, transform))   // " + M),
  ("            if (!Physics.Raycast(new Vector3(hitX + w.x * 0.35f, top0, hitZ + w.z * 0.35f), Vector3.down, out var top, EscaladaLaje.MAX + 0.4f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) return false;",
   "            if (!ChaoMundo.Raio(new Vector3(hitX + w.x * 0.35f, top0, hitZ + w.z * 0.35f), EscaladaLaje.MAX + 0.4f, out var top, transform)) return false;   // " + M),
 ],
 "PesNoChao.cs": [
  ("            if (mascara == 0) mascara = Tri.MascaraCamera;",
   "            if (mascara == 0) mascara = ChaoMundo.MascaraVisual;   // " + M + ": a mesma Tri.MascaraCamera, sem o corpo físico (13)"),
 ],
 "Avatar/PesNoChaoNpc.cs": [
  ("                if (!Physics.Raycast(de, Vector3.down, out var h, falta, MascaraChao, QueryTriggerInteraction.Ignore)) return float.NaN;",
   "                if (!ChaoMundo.Raio(de, falta, out var h, transform)) return float.NaN;   // " + M),
 ],
}

def L(s): return s.replace("\r\n", "\n")
def md5(b): return hashlib.md5(b).hexdigest()
def arg(n): return sys.argv[sys.argv.index(n) + 1] if n in sys.argv else None
def ler(p):
    b = open(p, "rb").read(); t = b.decode("utf-8-sig"); return b, t, "\r\n" in t, b.startswith(b"\xef\xbb\xbf")
def montar(t, crlf, bom): t = t.replace("\n", "\r\n") if crlf else t; return (b"\xef\xbb\xbf" if bom else b"") + t.encode("utf-8")

def travas():
    t = os.path.join(REPO, "tools"); return os.path.isdir(os.path.join(t, ".trava_unity")) and os.path.isdir(os.path.join(t, ".trava_codigo"))

def desfazer():
    if not os.path.exists(REG): print("nada aplicado"); return 1
    if not travas(): print("FALHA: desfazer no Assets exige as travas"); return 1
    reg = json.load(open(REG, encoding="utf-8"))
    for rel, (md5_depois, copia) in reg.items():
        atual = md5(open(os.path.join(RAIZ, rel), "rb").read())
        if atual != md5_depois: print(f"FALHA: {rel} mudou depois do P09 (md5 {atual}) — desfazer à mão a partir de {copia}"); return 1
    for rel, (_, copia) in reg.items(): shutil.copyfile(copia, os.path.join(RAIZ, rel)); print("devolvido", rel)
    os.remove(REG); return 0

def main():
    if "--desfazer" in sys.argv: return desfazer()
    ensaio = "--ensaio" in sys.argv; destino = arg("--copia") or RAIZ; fonte = arg("--fonte") or RAIZ
    if destino == RAIZ and not ensaio and not travas(): print("FALHA: gravar no Assets exige tools/.trava_unity e .trava_codigo"); return 1
    saida = {}
    # ChaoMundo inteiro (arquivo do P09)
    rel = "Mundo/ChaoMundo.cs"; p = os.path.join(fonte, rel)
    atual = open(p, "rb").read()
    if b"ChaoMundo.Raio" in atual or b"public static bool Raio(" in atual: print("já aplicado:", rel)
    else:
        noCommit = subprocess.run(["git", "-C", REPO, "show", f"{COMMIT}:PipaVerse-Unity63/Assets/PipaVerse/Scripts/{rel}"], capture_output=True).stdout
        if L(atual.decode("utf-8-sig")) != L(noCommit.decode("utf-8-sig")): print(f"FALHA: {rel} mudou desde {COMMIT} — conferir à mão"); return 1
        saida[rel] = open(os.path.join(AQUI, "novo/Scripts", rel), "rb").read()
    for rel, pares in PATCHES.items():
        p = os.path.join(fonte, rel)
        if not os.path.exists(p): p = os.path.join(RAIZ, rel)
        b, t, crlf, bom = ler(p); t = L(t)
        if M in t: print("já aplicado:", rel); continue
        for a, n in pares:
            c = t.count(L(a))
            if c != 1: print(f"FALHA {rel}: âncora {c}x: {a.strip()[:80]!r}"); return 1
            t = t.replace(L(a), L(n))
        saida[rel] = montar(t, crlf, bom)
    print("conferido:", ", ".join(saida) or "(nada a fazer)")
    if ensaio: return 0
    reg = json.load(open(REG, encoding="utf-8")) if (destino == RAIZ and os.path.exists(REG)) else {}
    os.makedirs(ANTES, exist_ok=True); h = datetime.datetime.now().strftime("%Y-%m-%d_%H%M")
    for rel, dados in saida.items():
        d = os.path.join(destino, rel); os.makedirs(os.path.dirname(d), exist_ok=True)
        if destino == RAIZ:
            copia = os.path.join(ANTES, rel.replace("/", "_") + "." + h); shutil.copyfile(d, copia); reg[rel] = (md5(dados), copia)
        open(d, "wb").write(dados); print("gravado", d)
    if destino == RAIZ: json.dump(reg, open(REG, "w", encoding="utf-8"), indent=1)
    return 0

if __name__ == "__main__": sys.exit(main())
