# -*- coding: utf-8 -*-
"""P09 (25/11 20:05) — H (substitui a F, reprovada no Play 7: o ponto fixo no osso não é o vértice mais baixo da malha a cada quadro; e −257 mm do cachorro na escada = correção de pata limitada a 0,20 m). Texto da F, abaixo, para histórico. F: a SOLA de cada pata guardada no ESPAÇO DO OSSO (gira com a pata), só em quem liga SolaNoOsso.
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
AQUI = os.path.dirname(os.path.abspath(__file__)); REG = os.path.join(AQUI, "h_aplicado.json")
M_ = "25/11/2026 (P09, H)"

def N(t):
    tro = [
        ("        public bool RaioDaRaiz;\n",
         "        public bool RaioDaRaiz;\n"
         "        /// <summary>" + M_ + ": true = a sola de cada pata é, A CADA QUADRO, o vértice mais baixo da MALHA daquela pata (BakeMesh),\n"
         "        /// e o chão é medido embaixo DESSE vértice. CorrecaoMax: correção máxima das patas neste bicho (−1 = PATA_CORRECAO_MAX).</summary>\n"
         "        public bool SolaMalha; public float CorrecaoMax = -1f;\n"
         "        SkinnedMeshRenderer smrSola; int[][] idxPata = new int[0][];\n"),
        ("            var minP = new float[patas.Length]; for (int i = 0; i < minP.Length; i++) minP[i] = float.MaxValue;\n",
         "            var minP = new float[patas.Length]; for (int i = 0; i < minP.Length; i++) minP[i] = float.MaxValue;\n"
         "            var listas = new System.Collections.Generic.List<int>[patas.Length]; for (int i = 0; i < listas.Length; i++) listas[i] = new System.Collections.Generic.List<int>();   // " + M_ + "\n"),
        ("                if (smr.sharedMesh == null || !smr.gameObject.activeInHierarchy) continue;\n                smr.BakeMesh(assada, true);\n",
         "                if (smr.sharedMesh == null || !smr.gameObject.activeInHierarchy) continue;\n                smr.BakeMesh(assada, true);\n"
         "                bool primeiro = smrSola == null; if (primeiro) smrSola = smr;   // " + M_ + ": os vértices de cada pata (1ª malha)\n"),
        ("                    if (perto >= 0 && dPerto <= r2 && w.y <= patas[perto].position.y + 0.01f && w.y < minP[perto]) minP[perto] = w.y;\n",
         "                    if (perto >= 0 && dPerto <= r2 && w.y <= patas[perto].position.y + 0.01f && primeiro) listas[perto].Add(k);   // " + M_ + "\n"
         "                    if (perto >= 0 && dPerto <= r2 && w.y <= patas[perto].position.y + 0.01f && w.y < minP[perto]) minP[perto] = w.y;\n"),
        ("                if (patas[i] != null && minP[i] < float.MaxValue) solaPata[i] = Mathf.Max(0f, patas[i].position.y - minP[i]);\n",
         "                if (patas[i] != null && minP[i] < float.MaxValue) solaPata[i] = Mathf.Max(0f, patas[i].position.y - minP[i]);\n"
         "            idxPata = new int[patas.Length][]; for (int i = 0; i < patas.Length; i++) idxPata[i] = listas[i].ToArray();   // " + M_ + "\n"),
        ("            float f = float.MaxValue; int q = Time.frameCount;\n",
         "            float f = float.MaxValue; int q = Time.frameCount;\n"
         "            if (SolaMalha && smrSola != null && idxPata.Length == patas.Length)   // " + M_ + ": vértice mais baixo da pata AGORA × chão embaixo dele\n"
         "            {\n"
         "                smrSola.BakeMesh(assada, true); var vv = assada.vertices; var MM = smrSola.transform.localToWorldMatrix;\n"
         "                for (int i = 0; i < patas.Length; i++)\n"
         "                {\n"
         "                    float my = float.MaxValue; Vector3 mw = Vector3.zero;\n"
         "                    foreach (int k in idxPata[i]) { if (k >= vv.Length) continue; var w = MM.MultiplyPoint3x4(vv[k]); if (w.y < my) { my = w.y; mw = w; } }\n"
         "                    if (my == float.MaxValue) continue;\n"
         "                    if (ChaoMundo.Medir(mw + Vector3.up * 0.3f, transform, out var yc, out _, out _, 0.5f)) f = Mathf.Min(f, mw.y - yc);\n"
         "                }\n"
         "                return f;\n"
         "            }\n"),
        ("                if (f != float.MaxValue && Mathf.Abs(f) <= PATA_CORRECAO_MAX)\n",
         "                if (f != float.MaxValue && Mathf.Abs(f) <= (CorrecaoMax > 0f ? CorrecaoMax : PATA_CORRECAO_MAX))   // " + M_ + "\n"),
        ("            if (temChao) ChaoMundo.Passo(ref yVis, ref vy, chaoY, Time.deltaTime);\n",
         "            if (temChao && RaioDaRaiz) { yVis = chaoY; vy = 0f; }   // " + M_ + " (D2): preso ao chão sob a raiz, sem queda livre\n"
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
    "M": ("Demo/Cachorro.cs", linha_apos("            apoio.RaioAcima = 0.35f; apoio.RaioDaRaiz = true;", "            apoio.SolaMalha = true; apoio.CorrecaoMax = 0.35f;   // " + M_ + ": pata na malha; na escada a pata de cima sobe o corpo até 35 cm (era −257 mm com o limite de 0,20)")),
    "G": ("Animais/GalinhasMundo.cs", troca("gameObject.AddComponent<ApoioNoChao>().Usar(anim.transform, false, 0.3f);", "gameObject.AddComponent<ApoioNoChao>().Usar(anim.transform, false, 0.3f).SolaMalha = true;   /* " + M_ + " */")),
    "R": ("Animais/AnimaisCidade.cs", troca("gameObject.AddComponent<ApoioNoChao>().Usar(visual, true, 0.6f * esc);", "gameObject.AddComponent<ApoioNoChao>().Usar(visual, true, 0.6f * esc).SolaMalha = true;   /* " + M_ + ": cão de rua −5 mm correndo (p7_gato_segue) */")),
    "C2": ("Diarias/GatoMissao.cs", troca("gameObject.AddComponent<ApoioNoChao>().Usar(anim.transform, true, 0.45f);", "gameObject.AddComponent<ApoioNoChao>().Usar(anim.transform, true, 0.45f).SolaMalha = true;   /* " + M_ + " */")),
}
def md5(b): return hashlib.md5(b).hexdigest()
def arg(n): return sys.argv[sys.argv.index(n) + 1] if n in sys.argv else None
def reg(): return json.load(open(REG, encoding="utf-8")) if os.path.exists(REG) else {}
def main():
    if "--desfazer" in sys.argv:
        k = arg("--desfazer"); r = reg(); rel = ALVO[k][0]
        if k not in r: print("nada aplicado:", k); return 1
        if md5(open(os.path.join(RAIZ, rel), "rb").read()) != r[k]: print("FALHA:", rel, "mudou depois do P09"); return 1
        shutil.copyfile(os.path.join(AQUI, f"antes/H_{k}_2026-11-25.cs"), os.path.join(RAIZ, rel)); del r[k]
        json.dump(r, open(REG, "w", encoding="utf-8")); print("devolvido", rel); return 0
    k = sys.argv[1]; rel, fn = ALVO[k]; fonte = arg("--fonte") or RAIZ; destino = arg("--copia") or RAIZ
    b = open(os.path.join(fonte, rel), "rb").read(); t = b.decode("utf-8-sig")
    if M_ in t: print("já aplicado:", k); return 0
    crlf = "\r\n" in t; novo, erro = fn(t.replace("\r\n", "\n"))
    if novo is None: print(f"FALHA {k}: {erro}"); return 1
    if crlf: novo = novo.replace("\n", "\r\n")
    dados = (b"\xef\xbb\xbf" if b.startswith(b"\xef\xbb\xbf") else b"") + novo.encode("utf-8")
    if destino == RAIZ: shutil.copyfile(os.path.join(RAIZ, rel), os.path.join(AQUI, f"antes/H_{k}_2026-11-25.cs"))
    d = os.path.join(destino, rel); open(d, "wb").write(dados); print("gravado", d)
    if destino == RAIZ: r = reg(); r[k] = md5(dados); json.dump(r, open(REG, "w", encoding="utf-8"))
    return 0
if __name__ == "__main__": sys.exit(main())
