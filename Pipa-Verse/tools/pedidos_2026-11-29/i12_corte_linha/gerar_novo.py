# -*- coding: utf-8 -*-
# i12 (29/11/2026): gera novo/CombateLinha.cs a partir de antes/CombateLinha.cs (a mudança do corte, conferível linha a linha).
import io, os
AQUI = os.path.dirname(os.path.abspath(__file__))
s = io.open(os.path.join(AQUI, "antes", "CombateLinha.cs"), encoding="utf-8").read()


def rep(old, new):
    global s
    assert s.count(old) == 1, old[:80]
    s = s.replace(old, new)


# 1) a regra das pipas na mesma altura (T25) só com a chave ligada
rep("""        public bool MesmaAltura(Pipa a, Pipa b) { float lim = Aj.difAlturaCorte; return lim <= 0f || DifAltura(a, b) <= lim; }""",
"""        /// <remarks>29/11/2026 (i12): só vale com <see cref="AjustesCorteLinha.exigirMesmaAlturaPipas"/> ligado; desligado (padrão), linha
        /// que cruza de verdade em 3D sempre pode cortar, qualquer que seja a altura das pipas.</remarks>
        public bool MesmaAltura(Pipa a, Pipa b) { if (!Aj.exigirMesmaAlturaPipas) return true; float lim = Aj.difAlturaCorte; return lim <= 0f || DifAltura(a, b) <= lim; }""")

io.open(os.path.join(AQUI, "novo", "CombateLinha.cs"), "w", encoding="utf-8", newline=chr(13) + chr(10)).write(s)   # o original é CRLF
print("novo/CombateLinha.cs gerado")
