import io
def ed(p, reps):
    s = io.open(p, encoding="utf-8").read()
    for a, b in reps:
        assert s.count(a) == 1, (p, a[:70]); s = s.replace(a, b)
    io.open(p, "w", encoding="utf-8").write(s)
# Wear: roupas Genies nas araras laterais, bonés Genies nos pinos, provador funcional do Unity
ed("fachada_reelo_wear.py", [
 ("    for q in range(6):\n        tipo, c, d = ROUPAS[(q + lado * 3) % len(ROUPAS)]; y = 52.0 + q * 0.42",
  "    for q in range(0):   # (as roupas das araras laterais são as roupas Genies, postas no Unity)\n        tipo, c, d = ROUPAS[(q + lado * 3) % len(ROUPAS)]; y = 52.0 + q * 0.42"),
 ("        L.bone(f\"Loja_Bone_{r}_{c}\"", "        if False: L.bone(f\"Loja_Bone_{r}_{c}\""),
 ('lx("Provador_Lateral", 10.55, 10.6, RY0, 52.5, 0.0, 2.3, "Grafite")', 'pass  # provador: o funcional do Unity (cortina que abre/fecha)\nif False: lx("Provador_Lateral", 10.55, 10.6, RY0, 52.5, 0.0, 2.3, "Grafite")'),
 ('lx("Provador_Varao", RX0, 10.6, 52.47, 52.49, 2.2, 2.22, "MetalEsc")', 'if False: lx("Provador_Varao", RX0, 10.6, 52.47, 52.49, 2.2, 2.22, "MetalEsc")'),
 ("for k in range(9):\n    x = RX0 + 0.04 + k * 0.15", "for k in range(0):\n    x = RX0 + 0.04 + k * 0.15"),
])
# Barbearia: a cadeira da bancada mais perto da porta é a cadeira APROVADA do corte (posta no Unity)
ed("fachada_barbearia.py", [
 ("    cy = RY0 + 1.15           # cadeira: centro, virada para o espelho (−Y); encosto do lado da rua",
  "    if i == 2: continue        # esta é a cadeira aprovada do corte (animação de sentar + capa gravada), posta no Unity\n    cy = RY0 + 1.15           # cadeira: centro, virada para o espelho (−Y); encosto do lado da rua"),
])
print("ok")
