# -*- coding: utf-8 -*-
"""P09 (25/11 19:45) — E e G: PatasNoDegrau (IK de 2 ossos por pata, só para quem recebe o componente).
  E = Cachorro_Mandado (Demo/Cachorro.cs, depois da linha da D);   G = galinhas (Animais/GalinhasMundo.cs, depois do ApoioNoChao).
  O arquivo Mundo/PatasNoDegrau.cs (novo) entra com qualquer um dos dois e sai quando os dois saem.
Uso: python -I aplicar_patas.py E|G [--fonte DIR] [--copia DIR] | --desfazer E|G      (md5 conferido; cópias em antes/*_2026-11-25_1945.cs)
"""
import os, sys, hashlib, json, shutil
RAIZ = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts"
AQUI = os.path.dirname(os.path.abspath(__file__)); REG = os.path.join(AQUI, "patas_aplicado.json")
NOVO = os.path.join(AQUI, "novo/Scripts/Mundo/PatasNoDegrau.cs"); REL_N = "Mundo/PatasNoDegrau.cs"
M = "25/11/2026 (P09, PatasNoDegrau)"
ALVO = {
 "E": ("Demo/Cachorro.cs", "fd8ff92486ef8c3bd8f151f189d30f1f", "antes/Cachorro_D_2026-11-25_1945.cs",
       "            apoio.RaioAcima = 0.35f; apoio.RaioDaRaiz = true;",
       "            gameObject.AddComponent<PatasNoDegrau>().Usar(inst.transform, false);   // " + M + ": pata no degrau (+121/−158 mm parado na escada)"),
 "G": ("Animais/GalinhasMundo.cs", "7de0ae7c222edf721c13e477f25dd256", "antes/GalinhasMundo_2026-11-25_1945.cs",
       "            gameObject.AddComponent<ApoioNoChao>().Usar(anim.transform, false, 0.3f);   // 23/11/2026 (P09): parada também, gravidade",
       "            gameObject.AddComponent<PatasNoDegrau>().Usar(anim.transform, true);   // " + M + ": ponta do pé na borda da terra (−33 mm); nada no Bicar"),
}
def md5(b): return hashlib.md5(b).hexdigest()
def arg(n): return sys.argv[sys.argv.index(n) + 1] if n in sys.argv else None
def reg(): return json.load(open(REG, encoding="utf-8")) if os.path.exists(REG) else {}
def main():
    if "--desfazer" in sys.argv:
        k = arg("--desfazer"); r = reg(); rel, _, antes, _, _ = ALVO[k]
        if k not in r: print("nada aplicado:", k); return 1
        if md5(open(os.path.join(RAIZ, rel), "rb").read()) != r[k]: print("FALHA:", rel, "mudou depois do P09"); return 1
        shutil.copyfile(os.path.join(AQUI, antes), os.path.join(RAIZ, rel)); del r[k]; print("devolvido", rel)
        if not r:
            for x in (REL_N, REL_N + ".meta"):
                if os.path.exists(os.path.join(RAIZ, x)): os.remove(os.path.join(RAIZ, x)); print("apagado", x)
            os.remove(REG)
        else: json.dump(r, open(REG, "w", encoding="utf-8"))
        return 0
    k = sys.argv[1]; rel, md5f, antes, ancora, linha = ALVO[k]
    fonte = arg("--fonte") or RAIZ; destino = arg("--copia") or RAIZ
    b = open(os.path.join(fonte, rel), "rb").read(); t = b.decode("utf-8-sig")
    if M in t: print("já aplicado:", k); return 0
    if md5(b) != md5f: print(f"FALHA: {rel} md5 {md5(b)}"); return 1
    crlf = "\r\n" in t; t = t.replace("\r\n", "\n")
    ls = t.split("\n"); idx = [i for i, l in enumerate(ls) if l.startswith(ancora)]
    if len(idx) != 1: print("FALHA: âncora", len(idx)); return 1
    ls.insert(idx[0] + 1, linha); t = "\n".join(ls)
    if crlf: t = t.replace("\n", "\r\n")
    dados = (b"\xef\xbb\xbf" if b.startswith(b"\xef\xbb\xbf") else b"") + t.encode("utf-8")
    if destino == RAIZ: shutil.copyfile(os.path.join(RAIZ, rel), os.path.join(AQUI, antes))
    d = os.path.join(destino, rel); open(d, "wb").write(dados); print("gravado", d)
    shutil.copyfile(NOVO, os.path.join(destino, REL_N)); print("gravado", os.path.join(destino, REL_N))
    if destino == RAIZ: r = reg(); r[k] = md5(dados); json.dump(r, open(REG, "w", encoding="utf-8"))
    return 0
if __name__ == "__main__": sys.exit(main())
