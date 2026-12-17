# t19 rodada 3 (13/11/2026): batida forte de frente não derrubava a 60 fps.
# Prova2 (Fase C 00:49, relógio 1/60): DEPOIS_parede_frente80_forte a 9,2 m/s → batida_real=True (UltimoImpactoReal marcado) mas
# continuou na bike (vigia_DEPOIS_parede_frente80_forte.txt). Causa: Pedalar.Batida() roda em TODO quadro de contato; no quadro da
# batida faz tAbsorveu = -9 (para a QuedaBicicleta derrubar), mas no quadro SEGUINTE, ainda encostado (W apertado), passa de novo
# por "tAbsorveu = Time.time" (Pedalar.cs:503) → AbsorveuBatida = true → QuedaBicicleta.cs:41 trata como raspão e não derruba.
# No quadro da batida em si a QuedaBicicleta ainda mede 5,2 m/s (> 0,35 × 9,2), então a queda nunca acontece a 60 fps; a ~13 fps
# (editor carregado) o quadro da batida já mostrava a parada e caía — por isso a Fase B (ANTES, 10 m/s) caiu.
# Correção mínima: até 0,3 s depois de uma batida de verdade o contato não marca "absorveu". Raspão e frente devagar não mudam
# (UltimoImpactoReal só é marcado de frente — > 60° — com componente contra a parede ≥ 5,5 m/s).
# Uso: python patch_queda.py aplicar|conferir|desfazer <pasta Scripts>
import sys, io, os
modo, S = sys.argv[1], sys.argv[2]
TROCAS = {
 "Pedalar.cs": [
  ("""            tAbsorveu = Time.time;
            encostado = ENCOSTADO_TEMPO;""",
   """            if (Time.time - UltimoImpactoReal > 0.3f) tAbsorveu = Time.time;   // 13/11 (t19): o contato logo depois da batida real não a desfaz
            encostado = ENCOSTADO_TEMPO;"""),
 ],
}
ok = True; novos = {}
for arq, trocas in TROCAS.items():
    p = os.path.join(S, arq); txt = io.open(p, encoding="utf-8-sig", newline="").read(); bom = io.open(p, "rb").read(3) == b"\xef\xbb\xbf"
    eol = "\r\n" if "\r\n" in txt else "\n"   # mantém o fim de linha do arquivo
    for a, b in trocas:
        a, b = a.replace("\n", eol), b.replace("\n", eol)
        na, nb = txt.count(a), txt.count(b)
        if modo == "desfazer":
            if nb == 1: txt = txt.replace(b, a); print(f"{arq}: trecho desfeito")
            else: print(f"{arq}: trecho não está aplicado (achou {nb}) — nada a desfazer")
            continue
        if nb >= 1: print(f"{arq}: já aplicado"); continue
        if na != 1: print(f"{arq}: trecho não bate 1 vez (achou {na}) — NÃO aplico"); ok = False; continue
        txt = txt.replace(a, b); print(f"{arq}: trecho ok")
    novos[p] = (txt, bom)
if not ok: sys.exit(1)
if modo in ("aplicar", "desfazer"):
    for p, (txt, bom) in novos.items():
        with io.open(p, "w", encoding="utf-8-sig" if bom else "utf-8", newline="") as f: f.write(txt)
    print("APLICADO" if modo == "aplicar" else "DESFEITO")
else:
    print("CONFERIDO (nada gravado)")
