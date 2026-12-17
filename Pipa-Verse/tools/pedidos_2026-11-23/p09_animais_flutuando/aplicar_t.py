# -*- coding: utf-8 -*-
"""P09 (25/11 23:55) — T: BaixarParado só no Demo.Cachorro (26/11: a troca de escala da malha assada SAIU — BakeMesh(true)+localToWorldMatrix já aplica a escala uma vez; medido pelo P04 em a518aadfb). Texto antigo da K abaixo. K: o ajuste das patas NÃO BAIXA o corpo com o bicho andando acima de VelSemBaixar (só quem liga).
Medido: "Cachorro" do Campão −45 mm CORRENDO em Campao_grama_terra com ajustePatas −0,063 (p10_praca_censo.txt); Cachorro_Mandado
−15 mm correndo com −0,041 (p8_vila.txt); gato da diária −7/−18 mm com −0,033 (p5/p7). Na passada (galope: fase de voo) as patas
ficam no ar de verdade; baixar o corpo para a pata mais baixa tocar o chão enfia outra parte da malha no chão. Com K ligado, acima da
velocidade dada o ajuste só SOBE (nada entra no chão); parado/devagar continua subindo e descendo como hoje.
  A = Mundo/ApoioNoChao.cs (campo VelSemBaixar, padrão infinito = como hoje);  D = Demo/Cachorro.cs (os dois Demo.Cachorro: 1,0 m/s);
  C3 = Diarias/GatoMissao.cs, com a C aplicada (0,3 m/s).
Uso: python -I aplicar_k.py A|D|C3 [--fonte DIR] [--copia DIR] | --desfazer A|D|C3
"""
import os, sys, hashlib, json, shutil
RAIZ = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts"
AQUI = os.path.dirname(os.path.abspath(__file__)); REG = os.path.join(AQUI, "t_aplicado.json"); M_ = "25/11/2026 (P09, T)"
def troca(a, b):
    def f(t):
        if t.count(a) != 1: return None, f"âncora {t.count(a)}x: {a.strip()[:60]!r}"
        return t.replace(a, b), ""
    return f
def linha_apos(prefixo, nova):
    def f(t):
        ls = t.split("\n"); idx = [i for i, l in enumerate(ls) if l.startswith(prefixo)]
        if len(idx) != 1: return None, f"âncora {len(idx)}x: {prefixo.strip()[:60]!r}"
        ls.insert(idx[0] + 1, nova); return "\n".join(ls), ""
    return f
def A(t):
    tro = [
        ("        public bool SolaMalha; public float CorrecaoMax = -1f;\n",
         "        public bool SolaMalha; public float CorrecaoMax = -1f;\n"
         "        /// <summary>" + M_ + ": parado, o ajuste das patas também BAIXA o corpo (cão de pé; quem deita não liga isto).</summary>\n"
         "        public bool BaixarParado;\n"
         "        /// <summary>" + M_ + ": inclinação máxima do corpo neste bicho (graus; 0 = ChaoMundo.INCLINACAO_MAX). Escada de 34° com limite de 30°:\n"
         "        /// o corpo não acompanhava, o ajuste subia o corpo 92 mm pela pata de trás e a da frente ficava +22 mm (q11r1_mandado_escada 2,16 s).</summary>\n"
         "        public float InclinacaoMax;\n"),
        ("                if (f > 0f && vel < 0.05f) f = 0f;\n", "                if (f > 0f && vel < 0.05f && !BaixarParado) f = 0f;   // " + M_ + "\n"),
        ("            var normal = inclinar && temChao ? ChaoMundo.Limitar(chaoNormal) : Vector3.up;\n",
         "            var normal = inclinar && temChao ? (InclinacaoMax > 0f && Vector3.Angle(chaoNormal, Vector3.up) > InclinacaoMax ? Vector3.RotateTowards(Vector3.up, chaoNormal, InclinacaoMax * Mathf.Deg2Rad, 0f) : InclinacaoMax > 0f ? chaoNormal : ChaoMundo.Limitar(chaoNormal)) : Vector3.up;   // " + M_ + "\n"),
    ]
    for a, b in tro:
        if t.count(a) != 1: return None, f"âncora {t.count(a)}x: {a.strip()[:70]!r}"
        t = t.replace(a, b)
    return t, ""
def A2(t):
    a = "            AcharPatas();\n            return this;\n"
    if t.count(a) != 1: return None, f"âncora {t.count(a)}x"
    return t.replace(a, "            AcharPatas();\n            if (GetComponent<PipaVerse.Demo.Cachorro>() != null) { BaixarParado = true; InclinacaoMax = 40f; }   // " + M_ + " (A2): só os Demo.Cachorro, sem mexer no Cachorro.cs aprovado\n            return this;\n"), ""
ALVO = {"A2": ("Mundo/ApoioNoChao.cs", A2),
        "A": ("Mundo/ApoioNoChao.cs", A),
        "D": ("Demo/Cachorro.cs", linha_apos("            apoio.RaioAcima = 0.35f; apoio.RaioDaRaiz = true;", "            apoio.BaixarParado = true; apoio.InclinacaoMax = 40f;   // " + M_ + ": parado fora do degrau a pata ficava +10…+17 mm (q10_mandado_escada); escada de 34° pede > 30°"))}
def md5(b): return hashlib.md5(b).hexdigest()
def arg(n): return sys.argv[sys.argv.index(n) + 1] if n in sys.argv else None
def reg(): return json.load(open(REG, encoding="utf-8")) if os.path.exists(REG) else {}
def main():
    if "--desfazer" in sys.argv:
        k = arg("--desfazer"); r = reg(); rel = ALVO[k][0]
        if k not in r: print("nada aplicado:", k); return 1
        if md5(open(os.path.join(RAIZ, rel), "rb").read()) != r[k]: print("FALHA:", rel, "mudou depois do P09"); return 1
        shutil.copyfile(os.path.join(AQUI, f"antes/T_{k}_2026-11-25.cs"), os.path.join(RAIZ, rel)); del r[k]
        json.dump(r, open(REG, "w", encoding="utf-8")); print("devolvido", rel); return 0
    k = sys.argv[1]; rel, fn = ALVO[k]; fonte = arg("--fonte") or RAIZ; destino = arg("--copia") or RAIZ
    b = open(os.path.join(fonte, rel), "rb").read(); t = b.decode("utf-8-sig")
    if M_ + (" (A2)" if k == "A2" else "") in t and (k != "A" or "public bool BaixarParado" in t): print("já aplicado:", k); return 0
    crlf = "\r\n" in t; novo, erro = fn(t.replace("\r\n", "\n"))
    if novo is None: print(f"FALHA {k}: {erro}"); return 1
    if crlf: novo = novo.replace("\n", "\r\n")
    dados = (b"\xef\xbb\xbf" if b.startswith(b"\xef\xbb\xbf") else b"") + novo.encode("utf-8")
    if destino == RAIZ: shutil.copyfile(os.path.join(RAIZ, rel), os.path.join(AQUI, f"antes/T_{k}_2026-11-25.cs"))
    d = os.path.join(destino, rel); open(d, "wb").write(dados); print("gravado", d)
    if destino == RAIZ: r = reg(); r[k] = md5(dados); json.dump(r, open(REG, "w", encoding="utf-8"))
    return 0
if __name__ == "__main__": sys.exit(main())
