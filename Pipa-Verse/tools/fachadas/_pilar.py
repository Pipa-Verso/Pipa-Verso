import io
p = "fachada_barbearia.py"; s = io.open(p, encoding="utf-8").read()
i = s.index('caixa("Pilar_Fundo"'); j = s.index('caixa("Rodape_Marinho_Esq"')
s = s[:i] + '''caixa("Pilar_Marinho", 35.6, 36.88, YP, YP + 0.03, 0.0, 2.8, "Marinho", pai=pw)      # pilar liso, igual ao resto da parede
caixa("Pilar_Filete", 35.6, 36.88, YP + 0.03, YP + 0.036, 1.12, 1.17, "Creme", pai=pw)
''' + s[j:]
io.open(p, "w", encoding="utf-8").write(s); print("ok")
