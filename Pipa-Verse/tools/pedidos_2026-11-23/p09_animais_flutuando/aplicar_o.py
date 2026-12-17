# -*- coding: utf-8 -*-
"""P09 (26/11) — O: deslocamento MEDIDO da altura do corpo, por bicho (rodadas de correção do Play 11, no mesmo editor).
Quando o juiz de um bicho reprova com a folga TODA de um lado (tudo acima de +8 mm = flutua; tudo abaixo de −1 mm = enterrado), o
play11.sh mede o deslocamento (para o meio da régua, +3,5 mm) e grava aqui só para AQUELE bicho; recompila e mede de novo (até 3x).
  A  = Mundo/ApoioNoChao.cs: campo DeslocY (m, padrão 0 = como hoje), somado ao visual DEPOIS do ajuste das patas;
  G  = Animais/GalinhasMundo.cs (galinhas);  D = Demo/Cachorro.cs (os dois Demo.Cachorro);  C = Diarias/GatoMissao.cs (com a C aplicada);
  R  = Animais/AnimaisCidade.cs (cães de rua);  P = Mundo/PovoarArena/CaoDoDono.cs (cão do dono).
Uso: python -I aplicar_o.py A | <G|D|C|R|P> <metros> (grava ou TROCA o valor) | --desfazer <chave>
A cópia datada (antes/O_<chave>_2026-11-26.cs) é feita só na 1ª aplicação; o desfazer volta a ela.
"""
import os, sys, hashlib, json, shutil, re
RAIZ = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts"
AQUI = os.path.dirname(os.path.abspath(__file__)); REG = os.path.join(AQUI, "o_aplicado.json"); M_ = "26/11/2026 (P09, O: deslocamento medido)"
ALVO = {
    "A": ("Mundo/ApoioNoChao.cs", None),
    "G": ("Animais/GalinhasMundo.cs", "gameObject.AddComponent<ApoioNoChao>().Usar(anim.transform, false, 0.3f)"),
    "D": ("Demo/Cachorro.cs", "apoio.Usar(inst.transform, true, 0.6f);"),
    "DA": ("Mundo/ApoioNoChao.cs", "            AcharPatas();"),   # Demo.Cachorro pelo ApoioNoChao (o Cachorro.cs aprovado não muda)
    "C": ("Diarias/GatoMissao.cs", "gameObject.AddComponent<ApoioNoChao>().Usar(anim.transform, true, 0.45f)"),
    "R": ("Animais/AnimaisCidade.cs", "gameObject.AddComponent<ApoioNoChao>().Usar(visual, true, 0.6f * esc)"),
    "P": ("Mundo/PovoarArena/CaoDoDono.cs", "gameObject.AddComponent<ApoioNoChao>().Usar(a.transform, true, 0.6f)"),
    "B": ("Animais/BichoMata.cs", "gameObject.AddComponent<ApoioNoChao>().Usar(anim.transform, true, comp * 0.6f)"),   # capivara e fauna da mata
}
def md5(b): return hashlib.md5(b).hexdigest()
def reg(): return json.load(open(REG, encoding="utf-8")) if os.path.exists(REG) else {}
def ler(rel):
    b = open(os.path.join(RAIZ, rel), "rb").read(); t = b.decode("utf-8-sig")
    return b, t.replace("\r\n", "\n"), "\r\n" in t
def gravar(rel, b, t, crlf):
    if crlf: t = t.replace("\n", "\r\n")
    dados = (b"\xef\xbb\xbf" if b.startswith(b"\xef\xbb\xbf") else b"") + t.encode("utf-8")
    open(os.path.join(RAIZ, rel), "wb").write(dados); return md5(dados)
def main():
    global RAIZ
    seco = "--copia" in sys.argv
    if seco: RAIZ = sys.argv[sys.argv.index("--copia") + 1]; sys.argv = sys.argv[:sys.argv.index("--copia")]
    t_ = os.path.join(r"D:/Pipa Verse/Pipa-Verse", "tools")
    if not seco and not (os.path.isdir(os.path.join(t_, ".trava_unity")) and os.path.isdir(os.path.join(t_, ".trava_codigo"))): print("FALHA: exige as travas"); return 1
    if "--desfazer" in sys.argv:
        k = sys.argv[sys.argv.index("--desfazer") + 1]; r = reg(); rel = ALVO[k][0]
        if k not in r: print("nada aplicado:", k); return 1
        if md5(open(os.path.join(RAIZ, rel), "rb").read()) != r[k]: print("FALHA:", rel, "mudou depois do P09"); return 1
        shutil.copyfile(os.path.join(AQUI, f"antes/O_{k}_2026-11-26.cs"), os.path.join(RAIZ, rel)); del r[k]
        json.dump(r, open(REG, "w", encoding="utf-8")); print("devolvido", rel); return 0
    k = sys.argv[1]; rel, ancora = ALVO[k]; r = reg()
    b, t, crlf = ler(rel)
    if seco: r = {}
    elif k not in r: shutil.copyfile(os.path.join(RAIZ, rel), os.path.join(AQUI, f"antes/O_{k}_2026-11-26.cs"))
    elif md5(b) != r[k]: print("FALHA:", rel, "mudou depois do P09"); return 1
    if k == "A":
        if "public float DeslocY" in t: print("já aplicado: A"); return 0
        a1 = "        public float AjustePatas { get; private set; }\n"
        a2 = "                    visual.localPosition += new Vector3(0f, -f / esc, 0f);\n                }\n            }\n"
        if t.count(a1) != 1 or t.count(a2) != 1: print("FALHA: âncora A"); return 1
        t = t.replace(a1, a1 + "        /// <summary>" + M_ + ": m somados ao visual depois do ajuste das patas (padrão 0).</summary>\n        public float DeslocY;\n")
        t = t.replace(a2, a2 + "            var caO = GetComponent(\"CaoAtras\") as Behaviour;   // " + M_ + ": o deslocamento vale só no bicho SOLTO (no cão que persegue, não)\n"
                              "            if (DeslocY != 0f && (caO == null || !caO.enabled)) visual.localPosition += new Vector3(0f, DeslocY / Mathf.Max(0.0001f, transform.lossyScale.y), 0f);   // " + M_ + "\n")
    else:
        v = float(sys.argv[2]); marca = "/* P09 O */"
        if marca in t: t = re.sub(r"apoioO\.DeslocY = -?[0-9.]+f; \} " + re.escape(marca), f"apoioO.DeslocY = {v:.4f}f; }} {marca}", t)
        else:
            ls = t.split("\n"); idx = [n for n, l in enumerate(ls) if ancora in l]
            if len(idx) != 1: print("FALHA: âncora", k, len(idx)); return 1
            ind = ls[idx[0]][:len(ls[idx[0]]) - len(ls[idx[0]].lstrip())]
            if k == "DA": ls.insert(idx[0] + 1, ind + f"{{ var apoioO = this; if (GetComponent<PipaVerse.Demo.Cachorro>() != null) apoioO.DeslocY = {v:.4f}f; }} {marca}   // " + M_)
            else: ls.insert(idx[0] + 1, ind + f"{{ var apoioO = GetComponent<ApoioNoChao>(); if (apoioO != null) apoioO.DeslocY = {v:.4f}f; }} {marca}   // " + M_)
            t = "\n".join(ls)
    h = gravar(rel, b, t, crlf); print("gravado", rel)
    if not seco: r[k] = h; json.dump(r, open(REG, "w", encoding="utf-8"))
    return 0
if __name__ == "__main__": sys.exit(main())
