# 07/10 ~21h: tirar as portas laterais de casa (Pipas x 20,5..21,71 e Wear x 9,5..10,71) — a entrada agora é a porta de
# vidro — e cobrir o vidro escuro da frente da barbearia com a parede marinho (na frente do vidro, y 55,01). Python comum.
import io

def ed(p, reps):
    s = io.open(p, encoding="utf-8").read()
    for a, b in reps:
        assert s.count(a) == 1, (p, a[:70]); s = s.replace(a, b)
    io.open(p, "w", encoding="utf-8").write(s)

def corta(p, a0, a1, novo=""):
    s = io.open(p, encoding="utf-8").read(); i = s.index(a0); j = s.index(a1, i); s = s[:i] + novo + s[j:]
    io.open(p, "w", encoding="utf-8").write(s)

OC_A = '"_Viga", "_Sacada", "_PlacaAntiga_SAI", "_Vidro_Alto"))'
OC_B = '"_Viga", "_Sacada", "_PlacaAntiga_SAI", "_Vidro_Alto", "_Porta", "_Vidros"))'

ed("fachada_reelo_pipas.py", [
    ('caixa("Parede_Lateral_Esq", 20.0, 20.5, 55.0, 55.025, 0.0, 3.2, "CeuParede", pai=pw)\ncaixa("Parede_Lateral_Meio", 21.71, 22.2, 55.0, 55.025, 0.0, 3.2, "CeuParede", pai=pw)',
     'caixa("Parede_Lateral_Esq", 20.0, 22.2, 55.0, 55.03, 0.0, 3.2, "CeuParede", pai=pw)      # fecha o vão da antiga porta de casa (sai no Unity)'),
    ('caixa("Rodape_Laranja_Esq", 19.98, 20.52, 55.0, 55.04, 0.0, 0.4, "Laranja", pai=pw)\ncaixa("Rodape_Laranja_Meio", 21.69, 22.22, 55.0, 55.04, 0.0, 0.4, "Laranja", pai=pw)',
     'caixa("Rodape_Laranja_Esq", 19.98, 22.22, 55.0, 55.045, 0.0, 0.4, "Laranja", pai=pw)'),
    (OC_A, OC_B)])
corta("fachada_reelo_pipas.py", 'mp = grupo("Moldura_Porta")', "\n\n")

ed("fachada_reelo_wear.py", [
    ('caixa("Parede_Lateral_Esq", 9.0, 9.5, 55.0, 55.025, 0.0, 3.2, "AmareloParede", pai=pw)\ncaixa("Parede_Lateral_Meio", 10.71, 11.2, 55.0, 55.025, 0.0, 3.2, "AmareloParede", pai=pw)',
     'caixa("Parede_Lateral_Esq", 9.0, 11.2, 55.0, 55.03, 0.0, 3.2, "AmareloParede", pai=pw)      # fecha o vão da antiga porta de casa (sai no Unity)'),
    ('caixa("Rodape_Turquesa_Esq", 8.98, 9.52, 55.0, 55.04, 0.0, 0.4, "Turquesa", pai=pw)\ncaixa("Rodape_Turquesa_Meio", 10.69, 11.22, 55.0, 55.04, 0.0, 0.4, "Turquesa", pai=pw)',
     'caixa("Rodape_Turquesa_Esq", 8.98, 11.22, 55.0, 55.045, 0.0, 0.4, "Turquesa", pai=pw)'),
    (OC_A, OC_B)])
corta("fachada_reelo_wear.py", 'mp = grupo("Moldura_Porta")', "\n\n")

# barbearia: parede marinho NA FRENTE do vidro escuro (y 55,01..55,04), filete creme contínuo, retornos nas quinas
corta("fachada_barbearia.py", 'caixa("Pilar_Marinho"', '\n# ------------------------------------------------ frente da laje',
'''YF2 = 55.01            # frente nova da parede baixa: na frente do vidro escuro original (y 54,64..55,0), que sai no Unity
for i, (a, b) in enumerate(((35.6, 39.15), (40.4, 41.69))):
    caixa(f"Parede_Frente_{i}", a, b, YF2, YF2 + 0.03, 0.0, 2.8, "Marinho", pai=pw)
    caixa(f"Rodape_Filete_{i}", a, b, YF2 + 0.03, YF2 + 0.036, 1.12, 1.17, "Creme", pai=pw)
for i, x in enumerate((35.6, 41.66)):          # retornos das quinas até a parede da casa
    caixa(f"Parede_Retorno_{i}", x, x + 0.03, YP, YF2 + 0.03, 0.0, 2.8, "Marinho", pai=pw)
''')
corta("fachada_barbearia.py", 'mp = grupo("Moldura_Porta")', "\n\n")
ed("fachada_barbearia.py", [(OC_A, OC_B)])
print("ok")
