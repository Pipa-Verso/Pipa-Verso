# 26/11/2026 (P04 SENTAR): o vaga_clipes.sh passa a juntar o que outro agente deixou em Morador.cs e CadeiraConferida.cs antes de copiar.
import io
f = "sentar/vaga_clipes.sh"; s = io.open(f, encoding="utf-8", newline="").read()
a = 'cp sentar/Morador.cs "$S/Morador.cs"; cp sentar/CadeiraConferida.cs "$S/Mundo/CadeiraConferida.cs"; '
b = 'bash sentar/juntar_outros.sh Morador.cs sentar/Morador.cs sentar/Morador_aplicar.cs | tee -a "$LOGF" && bash sentar/juntar_outros.sh Mundo/CadeiraConferida.cs sentar/CadeiraConferida.cs sentar/CadeiraConferida_aplicar.cs | tee -a "$LOGF" || exit 1; [ -f sentar/Morador_aplicar.cs ] && [ -f sentar/CadeiraConferida_aplicar.cs ] || exit 1; cp "$S/Morador.cs" "antes/Morador_antes_clipes_$(date +%Y-%m-%d_%H%M).cs"; cp sentar/Morador_aplicar.cs "$S/Morador.cs"; cp sentar/CadeiraConferida_aplicar.cs "$S/Mundo/CadeiraConferida.cs"; '
if b not in s:
    assert s.count(a) == 1, s.count(a)
    s = s.replace(a, b)
    io.open(f, "w", encoding="utf-8", newline="").write(s)
print("juntar ligado")
