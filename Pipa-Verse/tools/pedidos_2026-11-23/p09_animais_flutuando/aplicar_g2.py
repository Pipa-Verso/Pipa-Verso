# -*- coding: utf-8 -*-
"""P09 (25/11 23:30) — G2: galinha não anda na BORDA de desnível (só GalinhasMundo.CaminhoBom).
Medido: Galinhas da Vila −28…−43 mm (p7/p8: ponta do pé sobre o caminho de pedra a 3,000 m e a terra embaixo dela a 3,03–3,04 m);
as da Laje Nova (sem essa borda) −1…+2 mm (p11_laje_censo.txt). O caminho da galinha passa a recusar ponto onde o chão a ±20 cm (8 direções; Play 10: −14 mm na borda com ±12 cm) muda
mais de 1 cm (borda de terra sobre pedra, meio-fio): ela anda num nível só. Nenhuma pose nova; nada muda nos outros bichos.
Uso: python -I aplicar_g2.py [--fonte DIR] [--copia DIR] | --desfazer
"""
import os, sys, hashlib, json, shutil
RAIZ = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts"
AQUI = os.path.dirname(os.path.abspath(__file__)); REG = os.path.join(AQUI, "g2_aplicado.json")
REL = "Animais/GalinhasMundo.cs"; ANTES = "antes/G2_GalinhasMundo_2026-11-25.cs"; M_ = "25/11/2026 (P09, G2: sem borda de desnível)"
A = "                if (Mathf.Abs(h.point.y - de.y) > 0.25f || h.normal.y < 0.9f) return false;\n"
B = (A + "                foreach (var o in new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right, new Vector3(0.7f, 0f, 0.7f), new Vector3(-0.7f, 0f, 0.7f), new Vector3(0.7f, 0f, -0.7f), new Vector3(-0.7f, 0f, -0.7f) })   // " + M_ + "\n"
     "                    if (Physics.Raycast(q + o * 0.2f + Vector3.up * 0.6f, Vector3.down, out var h2, 1.2f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore) && Mathf.Abs(h2.point.y - h.point.y) > 0.01f) return false;\n")
def md5(b): return hashlib.md5(b).hexdigest()
def arg(n): return sys.argv[sys.argv.index(n) + 1] if n in sys.argv else None
def main():
    if "--desfazer" in sys.argv:
        r = json.load(open(REG, encoding="utf-8")) if os.path.exists(REG) else {}
        if REL not in r: print("nada aplicado"); return 1
        if md5(open(os.path.join(RAIZ, REL), "rb").read()) != r[REL]: print("FALHA: mudou depois do P09"); return 1
        shutil.copyfile(os.path.join(AQUI, ANTES), os.path.join(RAIZ, REL)); os.remove(REG); print("devolvido", REL); return 0
    fonte = arg("--fonte") or RAIZ; destino = arg("--copia") or RAIZ
    b = open(os.path.join(fonte, REL), "rb").read(); t = b.decode("utf-8-sig")
    if M_ in t: print("já aplicado"); return 0
    crlf = "\r\n" in t; t = t.replace("\r\n", "\n")
    if t.count(A) != 1: print("FALHA: âncora", t.count(A)); return 1
    t = t.replace(A, B)
    if crlf: t = t.replace("\n", "\r\n")
    dados = (b"\xef\xbb\xbf" if b.startswith(b"\xef\xbb\xbf") else b"") + t.encode("utf-8")
    if destino == RAIZ: shutil.copyfile(os.path.join(RAIZ, REL), os.path.join(AQUI, ANTES))
    d = os.path.join(destino, REL); open(d, "wb").write(dados); print("gravado", d)
    if destino == RAIZ: json.dump({REL: md5(dados)}, open(REG, "w", encoding="utf-8"))
    return 0
if __name__ == "__main__": sys.exit(main())
