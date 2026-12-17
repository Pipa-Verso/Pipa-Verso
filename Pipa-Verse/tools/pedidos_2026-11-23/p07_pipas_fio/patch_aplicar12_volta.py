# Uma vez (25/11, 3ª): volta mais curta no aplicar12 — corre até o lugar (4,5 m/s; o PersonagemMovel toca "correr" acima de 3,2 m/s),
# relança 3 s depois de voltar ao posto com a pipa na mão (eram 7 s), a volta do chão ao posto também correndo (era 2,4 m/s) e o
# replanejar do céu tenta de novo em 2 s (eram 15 s parada).
import os
AQ = os.path.dirname(os.path.abspath(__file__)); f = os.path.join(AQ, "aplicar12.py")
s = open(f, encoding="utf-8").read()
n = s.count("e.movel.Ir(e.posto, 1.8f, () => ChegouAoLugar(ee, false));")
s = s.replace("e.movel.Ir(e.posto, 1.8f, () => ChegouAoLugar(ee, false));", "e.movel.Ir(e.posto, 4.5f, () => ChegouAoLugar(ee, false));")
NL = "\\n"
extra = (
    "RIVAL += [\n"
    " (\"            relaunchAt = lost ? 7f : 0f;" + NL + "\",\n"
    "  \"            relaunchAt = lost ? 3f : 0f;   // 25/11 (P07): já no posto, com a mesma pipa na mão: 3 s (eram 7 s)" + NL + "\"),\n"
    "]\n"
    "MISSAO += [\n"
    " (\"                    vv.movel.Ir(vv.posto, 2.4f, () => {\",\n"
    "  \"                    vv.movel.Ir(vv.posto, 4.5f, () => {\"),\n"
    " (\"                yield return new WaitForSeconds(15f);" + NL + "\",\n"
    "  \"                yield return new WaitForSeconds(2f);   // 25/11 (P07): sem lugar ainda: tenta de novo em 2 s (eram 15 s parada)" + NL + "\"),\n"
    "]\n")
i = s.index("def aplicar(f, edits):")
s = s[:i] + extra + "\n" + s[i:]
open(f, "w", encoding="utf-8").write(s)
print("aplicar12: correr", n, "lugares; + 3 edições da volta")
