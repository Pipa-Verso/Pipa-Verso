import io
p = "preparar_texturas.py"; s = io.open(p, encoding="utf-8").read()
s = s.replace('de_arquivos("reboco", os.path.join(CONV, "muro_cor.jpg"), os.path.join(CONV, "muro_normal.jpg"), os.path.join(CONV, "muro_rugosidade.jpg"))\n', '')
s = s.replace('os.path.join(CONV, "metal_pintado_rugosidade.jpg"), contraste=0.9)', 'os.path.join(CONV, "metal_pintado_rugosidade.jpg"), media=0.92, contraste=0.4)')
s = s.replace('print("texturas em", SAI)', '''# reboco pintado: grão de massa fina + manchas largas de tinta + pontinhos (sem blocos nem juntas)
grao = ruido(S, 1.0, 11) * 0.6 + ruido(S, 3.0, 12) * 0.4
mancha = ruido(S, 40, 13); ponto = (np.random.default_rng(14).random((S, S)) > 0.9985).astype(np.float32)
ponto = np.asarray(Image.fromarray((ponto * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(1.2)), dtype=np.float32) / 255.0
salvar_gerada("reboco", 0.92 + 0.025 * mancha + 0.012 * grao - 0.25 * ponto, grao * 0.6, 2.2, 0.88 + 0.04 * grao)
# pintura esmaltada (letras, ícones): quase lisa, casca de laranja leve, brilho variando pouco
casca = ruido(S, 2.5, 21)
salvar_gerada("pintura", 0.95 + 0.012 * ruido(S, 30, 22) + 0.006 * casca, casca * 0.25, 1.0, 0.42 + 0.05 * ruido(S, 20, 23))
print("texturas em", SAI)''')
io.open(p, "w", encoding="utf-8").write(s)
p = "texturizar_fachadas.py"; s = io.open(p, encoding="utf-8").read()
s = s.replace('ESCALA = {"reboco": 2.0,', 'ESCALA = {"pintura": 1.0, "reboco": 1.5,').replace('NORMAL = {"reboco": 0.8,', 'NORMAL = {"pintura": 0.5, "reboco": 0.9,')
s = s.replace('''    if on.startswith("Piso_Xadrez"): return None
    return "metal_pintado"''', '''    if on.startswith("Piso_Xadrez"): return None
    if any(a.startswith(("Frame", "BackPanel", "Mounting_Brackets", "Marquise", "Moldura_Porta", "Toldo_Listrado")) for a in anc): return "metal_pintado"
    return "pintura"          # letras, logo, ícones, decoração e produtos: tinta esmaltada quase lisa''')
io.open(p, "w", encoding="utf-8").write(s); print("ok")
