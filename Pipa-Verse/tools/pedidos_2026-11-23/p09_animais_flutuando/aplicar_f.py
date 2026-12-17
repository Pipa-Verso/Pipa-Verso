# -*- coding: utf-8 -*-
"""P09 (25/11 20:00) — F: a SOLA de cada pata guardada no ESPAÇO DO OSSO (gira com a pata), só em quem liga SolaNoOsso.
Causa (Play de 19:29, lida nos rastros/censos):
  - Cachorro_Mandado correndo na grama plana: ajustePatas −0,020 e FrontPaw.R 12 mm DENTRO (p6_mandado_livre.txt, QUADRO DO MÍNIMO);
  - gato da diária −18 mm com ajustePatas −0,033 (p5_cao_atras.txt);
  - galinhas −19…−24 mm no caminho de pedra plano, clipe Andar, ajustePatas 0 (p6_gato_foge.txt / p6_gato_segue.txt).
  O ApoioNoChao guarda a sola como UMA altura (osso − vértice, medida no 1º quadro): com a pata girada na passada, o ponto de baixo
  da malha fica abaixo dessa altura e o ajuste baixa o corpo demais (ou não sobe). Com SolaNoOsso a sola é um PONTO no espaço do
  osso (TransformPoint a cada quadro). Padrão false: cães de rua, gatos, fauna da mata e cão que persegue NÃO mudam.
Chaves (cada uma com cópia antes/ e desfazer próprio):
  N = Mundo/ApoioNoChao.cs: SolaNoOsso + D2 (com RaioDaRaiz o visual fica preso ao chão sob a raiz, sem queda livre);
  M = Demo/Cachorro.cs: Cachorro_Mandado liga SolaNoOsso;   G = Animais/GalinhasMundo.cs: galinhas ligam SolaNoOsso;
  C2 = Diarias/GatoMissao.cs (com a C aplicada antes): gato da diária liga SolaNoOsso.
Uso: python -I aplicar_f.py N|M|G|C2 [--fonte DIR] [--copia DIR] | --desfazer N|M|G|C2
"""
import os, sys, hashlib, json, shutil
RAIZ = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts"
AQUI = os.path.dirname(os.path.abspath(__file__)); REG = os.path.join(AQUI, "f_aplicado.json")
M_ = "25/11/2026 (P09, F)"

def N(t):
    tro = [
        ("        public bool RaioDaRaiz;\n",
         "        public bool RaioDaRaiz;\n"
         "        /// <summary>" + M_ + ": true = a sola de cada pata é um PONTO no espaço do osso (gira com a pata na passada).</summary>\n"
         "        public bool SolaNoOsso;\n        Vector3[] solaLocal = new Vector3[0];\n"),
        ("            var minP = new float[patas.Length]; for (int i = 0; i < minP.Length; i++) minP[i] = float.MaxValue;\n",
         "            var minP = new float[patas.Length]; for (int i = 0; i < minP.Length; i++) minP[i] = float.MaxValue;\n"
         "            var minW = new Vector3[patas.Length];   // " + M_ + "\n"),
        ("w.y < minP[perto]) minP[perto] = w.y;\n", "w.y < minP[perto]) { minP[perto] = w.y; minW[perto] = w; }\n"),
        ("                if (patas[i] != null && minP[i] < float.MaxValue) solaPata[i] = Mathf.Max(0f, patas[i].position.y - minP[i]);\n",
         "                if (patas[i] != null && minP[i] < float.MaxValue) solaPata[i] = Mathf.Max(0f, patas[i].position.y - minP[i]);\n"
         "            solaLocal = new Vector3[patas.Length];   // " + M_ + "\n"
         "            for (int i = 0; i < patas.Length; i++) if (patas[i] != null && minP[i] < float.MaxValue) solaLocal[i] = patas[i].InverseTransformPoint(minW[i]);\n"),
        ("                f = Mathf.Min(f, pp.y - solaPata[i] - patChao[i]);\n",
         "                float solaY = SolaNoOsso && i < solaLocal.Length && solaLocal[i] != Vector3.zero ? p.TransformPoint(solaLocal[i]).y : pp.y - solaPata[i];   // " + M_ + "\n"
         "                f = Mathf.Min(f, solaY - patChao[i]);\n"),
        ("            if (temChao) ChaoMundo.Passo(ref yVis, ref vy, chaoY, Time.deltaTime);\n",
         "            if (temChao && RaioDaRaiz) { yVis = chaoY; vy = 0f; }   // " + M_ + " (D2): preso ao chão sob a raiz, sem queda livre (+781 mm correndo na escada)\n"
         "            else if (temChao) ChaoMundo.Passo(ref yVis, ref vy, chaoY, Time.deltaTime);\n"),
    ]
    for a, b in tro:
        if t.count(a) != 1: return None, f"âncora {t.count(a)}x: {a.strip()[:70]!r}"
        t = t.replace(a, b)
    return t, ""
def linha_apos(prefixo, nova):
    def f(t):
        ls = t.split("\n"); idx = [i for i, l in enumerate(ls) if l.startswith(prefixo)]
        if len(idx) != 1: return None, f"âncora {len(idx)}x: {prefixo.strip()[:60]!r}"
        ls.insert(idx[0] + 1, nova); return "\n".join(ls), ""
    return f
def troca(a, b):
    def f(t):
        if t.count(a) != 1: return None, f"âncora {t.count(a)}x: {a.strip()[:60]!r}"
        return t.replace(a, b), ""
    return f
ALVO = {
    "N": ("Mundo/ApoioNoChao.cs", N),
    "M": ("Demo/Cachorro.cs", linha_apos("            apoio.RaioAcima = 0.35f; apoio.RaioDaRaiz = true;", "            apoio.SolaNoOsso = true;   // " + M_)),
    "G": ("Animais/GalinhasMundo.cs", troca("gameObject.AddComponent<ApoioNoChao>().Usar(anim.transform, false, 0.3f);", "gameObject.AddComponent<ApoioNoChao>().Usar(anim.transform, false, 0.3f).SolaNoOsso = true;   /* " + M_ + " */")),
    "C2": ("Diarias/GatoMissao.cs", troca("gameObject.AddComponent<ApoioNoChao>().Usar(anim.transform, true, 0.45f);", "gameObject.AddComponent<ApoioNoChao>().Usar(anim.transform, true, 0.45f).SolaNoOsso = true;   /* " + M_ + " */")),
}
def md5(b): return hashlib.md5(b).hexdigest()
def arg(n): return sys.argv[sys.argv.index(n) + 1] if n in sys.argv else None
def reg(): return json.load(open(REG, encoding="utf-8")) if os.path.exists(REG) else {}
def main():
    if "--desfazer" in sys.argv:
        k = arg("--desfazer"); r = reg(); rel = ALVO[k][0]
        if k not in r: print("nada aplicado:", k); return 1
        if md5(open(os.path.join(RAIZ, rel), "rb").read()) != r[k]: print("FALHA:", rel, "mudou depois do P09"); return 1
        shutil.copyfile(os.path.join(AQUI, f"antes/F_{k}_2026-11-25.cs"), os.path.join(RAIZ, rel)); del r[k]
        json.dump(r, open(REG, "w", encoding="utf-8")); print("devolvido", rel); return 0
    k = sys.argv[1]; rel, fn = ALVO[k]; fonte = arg("--fonte") or RAIZ; destino = arg("--copia") or RAIZ
    b = open(os.path.join(fonte, rel), "rb").read(); t = b.decode("utf-8-sig")
    if M_ in t: print("já aplicado:", k); return 0
    crlf = "\r\n" in t; novo, erro = fn(t.replace("\r\n", "\n"))
    if novo is None: print(f"FALHA {k}: {erro}"); return 1
    if crlf: novo = novo.replace("\n", "\r\n")
    dados = (b"\xef\xbb\xbf" if b.startswith(b"\xef\xbb\xbf") else b"") + novo.encode("utf-8")
    if destino == RAIZ: shutil.copyfile(os.path.join(RAIZ, rel), os.path.join(AQUI, f"antes/F_{k}_2026-11-25.cs"))
    d = os.path.join(destino, rel); open(d, "wb").write(dados); print("gravado", d)
    if destino == RAIZ: r = reg(); r[k] = md5(dados); json.dump(r, open(REG, "w", encoding="utf-8"))
    return 0
if __name__ == "__main__": sys.exit(main())
