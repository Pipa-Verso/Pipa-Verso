# -*- coding: utf-8 -*-
"""P09 (25/11) — correção D, SÓ para o Cachorro_Mandado (Demo.Cachorro, missão do Cap. 1). Nenhum outro bicho muda.
Suspeita a provar na V5 (rastro quadro a quadro): o raio do centro do ApoioNoChao parte de max(raiz, yVis) + ChaoMundo.ACIMA (1,0 m)
(ApoioNoChao.cs:163-164; ChaoMundo.cs:25) e fica com o colisor MAIS ALTO (ChaoMundo.cs:50-57). Na Escada_1461 isso pega o degrau
de cima/a lateral da escada, o visual sobe (e, como o próximo raio parte do yVis, não desce); a pata fica > 0,20 m acima do chão
e o ajuste fino desiste (PATA_CORRECAO_MAX 0,20, ApoioNoChao.cs:59 e :199) — censo v4_base_vila: +437 mm, ajustePatas 0,000.
  - ApoioNoChao.cs: dois campos novos, padrão = o comportamento de hoje (RaioAcima −1 → ChaoMundo.ACIMA; RaioDaRaiz false →
    raio parte de max(raiz, yVis)). Gatos, cães de rua, galinhas, fauna da mata e cão que persegue não mudam em nada.
  - Demo/Cachorro.cs: o Cachorro_Mandado usa RaioAcima 0,35 m (um degrau e meio) e o raio partindo da RAIZ (NavMesh).
Âncoras únicas e md5 conferidos (cópias em antes/*_2026-11-25_1500.cs).
Uso: python -I aplicar_mandado.py [--ensaio] [--copia DIR] [--fonte DIR] | --desfazer   (gravar no Assets exige as travas)
"""
import os, sys, hashlib, json, shutil

RAIZ = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts"
REPO = r"D:/Pipa Verse/Pipa-Verse"
AQUI = os.path.dirname(os.path.abspath(__file__))
REG = os.path.join(AQUI, "mandado_aplicado.json")
M = "25/11/2026 (P09, D: só o Cachorro_Mandado)"
MD5_FONTE = {"Mundo/ApoioNoChao.cs": "113f3d505275d83eb25fcf161f9ca500", "Demo/Cachorro.cs": "45340858ea1b71f618fa0b606506f366"}
ANTES = {"Mundo/ApoioNoChao.cs": "antes/ApoioNoChao_2026-11-25_1500.cs", "Demo/Cachorro.cs": "antes/Cachorro_2026-11-25_1500.cs"}

def L(s): return s.replace("\r\n", "\n")
def md5(b): return hashlib.md5(b).hexdigest()
def arg(n): return sys.argv[sys.argv.index(n) + 1] if n in sys.argv else None

def apoio(t):
    trocas = [
        ("        public bool TemChao => temChao;\n",
         "        public bool TemChao => temChao;\n"
         "        /// <summary>" + M + ": m acima de onde o raio do centro parte (−1 = ChaoMundo.ACIMA, o de todos os bichos).</summary>\n"
         "        public float RaioAcima = -1f;\n"
         "        /// <summary>" + M + ": true = o raio do centro parte da raiz (NavMesh), não de max(raiz, visual).</summary>\n"
         "        public bool RaioDaRaiz;\n"),
        ("                var de = pos; if (iniciado) de.y = Mathf.Max(pos.y, yVis);\n",
         "                var de = pos; if (iniciado && !RaioDaRaiz) de.y = Mathf.Max(pos.y, yVis);\n"),
        ("                temChao = ChaoMundo.Medir(de, raiz, out chaoY, out chaoNormal, out _);\n",
         "                temChao = ChaoMundo.Medir(de, raiz, out chaoY, out chaoNormal, out _, RaioAcima);\n"),
        ("                    bool a = ChaoMundo.Medir(de + f * meioComprimento, raiz, out var yF, out _, out _);\n",
         "                    bool a = ChaoMundo.Medir(de + f * meioComprimento, raiz, out var yF, out _, out _, RaioAcima);\n"),
        ("                    bool b = ChaoMundo.Medir(de - f * meioComprimento, raiz, out var yT, out _, out _);\n",
         "                    bool b = ChaoMundo.Medir(de - f * meioComprimento, raiz, out var yT, out _, out _, RaioAcima);\n"),
    ]
    for x, y in trocas:
        if t.count(x) != 1: return None, f"âncora {t.count(x)}x: {x.strip()[:70]!r}"
        t = t.replace(x, y)
    return t, ""

def cachorro(t):
    x = "            gameObject.AddComponent<ApoioNoChao>().Usar(inst.transform, true, 0.6f);   // 23/11/2026 (P09): física única de apoio no chão\n"
    y = ("            var apoio = gameObject.AddComponent<ApoioNoChao>(); apoio.Usar(inst.transform, true, 0.6f);   // 23/11/2026 (P09): física única de apoio no chão\n"
         "            apoio.RaioAcima = 0.35f; apoio.RaioDaRaiz = true;   // " + M + ": na escada o raio de 1 m pegava o degrau de cima (+437 mm)\n")
    if t.count(x) != 1: return None, f"âncora {t.count(x)}x: {x.strip()[:70]!r}"
    return t.replace(x, y), ""

def main():
    if "--desfazer" in sys.argv:
        if not os.path.exists(REG): print("nada aplicado"); return 1
        tt = os.path.join(REPO, "tools")
        if not (os.path.isdir(os.path.join(tt, ".trava_unity")) and os.path.isdir(os.path.join(tt, ".trava_codigo"))): print("FALHA: exige as travas"); return 1
        reg = json.load(open(REG, encoding="utf-8"))
        for rel, md5_depois in reg.items():
            if md5(open(os.path.join(RAIZ, rel), "rb").read()) != md5_depois: print("FALHA:", rel, "mudou depois do P09 — desfazer à mão"); return 1
        for rel in reg: shutil.copyfile(os.path.join(AQUI, ANTES[rel]), os.path.join(RAIZ, rel)); print("devolvido", rel)
        os.remove(REG); return 0
    ensaio = "--ensaio" in sys.argv; destino = arg("--copia") or RAIZ; fonte = arg("--fonte") or RAIZ
    if destino == RAIZ and not ensaio:
        tt = os.path.join(REPO, "tools")
        if not (os.path.isdir(os.path.join(tt, ".trava_unity")) and os.path.isdir(os.path.join(tt, ".trava_codigo"))): print("FALHA: exige as travas"); return 1
    saida = {}
    for rel, fn in (("Mundo/ApoioNoChao.cs", apoio), ("Demo/Cachorro.cs", cachorro)):
        p = os.path.join(fonte, rel)
        if not os.path.exists(p): p = os.path.join(RAIZ, rel)
        b = open(p, "rb").read(); txt = b.decode("utf-8-sig")
        if M in txt: print("já aplicado:", rel); continue
        if md5(b) != MD5_FONTE[rel]: print(f"FALHA: {rel} mudou desde 25/11 15:00 (md5 {md5(b)}) — conferir à mão"); return 1
        crlf = "\r\n" in txt; novo, erro = fn(L(txt))
        if novo is None: print(f"FALHA {rel}: {erro}"); return 1
        if crlf: novo = novo.replace("\n", "\r\n")
        saida[rel] = (b"\xef\xbb\xbf" if b.startswith(b"\xef\xbb\xbf") else b"") + novo.encode("utf-8")
    print("conferido:", ", ".join(saida) or "(nada a fazer)")
    if ensaio: return 0
    reg = {}
    for rel, dados in saida.items():
        d = os.path.join(destino, rel); os.makedirs(os.path.dirname(d), exist_ok=True); open(d, "wb").write(dados)
        reg[rel] = md5(dados); print("gravado", d)
    if destino == RAIZ: json.dump(reg, open(REG, "w", encoding="utf-8"), indent=1)
    return 0

if __name__ == "__main__": sys.exit(main())
