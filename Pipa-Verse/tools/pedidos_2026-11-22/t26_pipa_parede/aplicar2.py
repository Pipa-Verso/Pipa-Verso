# T26 (22/11/2026): edições pontuais em Pipa.cs e CaudaFisica.cs (relê do disco, troca trechos exatos, cada um 1 vez só).
import sys, io
S = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts/"

def trocar(arq, pares):
    p = S + arq
    raw = io.open(p, "rb").read(); bom = raw.startswith(bytes([0xEF,0xBB,0xBF]))
    s = io.open(p, encoding="utf-8-sig").read()
    for a, b in pares:
        n = s.count(a)
        if n != 1:
            print("FALHOU", arq, n, repr(a[:80])); sys.exit(1)
        s = s.replace(a, b)
    io.open(p, "w", encoding="utf-8-sig" if bom else "utf-8", newline="").write(s)
    print("ok", arq, len(pares))

NL = "\r\n" if "\r\n" in io.open(S + "Pipa.cs", encoding="utf-8-sig", newline="").read() else "\n"
def L(*linhas): return NL.join(linhas)

trocar("Pipa.cs", [
    (L("            lineObj.SetPositions(linePts);",
       "            if (LinhaPx > 0f) LarguraNaTela();",
       "            if (tail) rabiola.Update(dt, position + nose * (-0.45f * ESCALA));",
       "            GuardarVista();   // 18/11/2026 (T2)"),
     L("            if (state == EstadoPipa.Caida) LinhaNoChao(dt);   // 22/11/2026 (T26): a linha da pipa caída não entra no chão",
       "            lineObj.SetPositions(linePts);",
       "            if (LinhaPx > 0f) LarguraNaTela();",
       "            if (tail) rabiola.Update(dt, position + nose * (-0.45f * ESCALA));",
       "            GuardarVista();   // 18/11/2026 (T2)")),
])
