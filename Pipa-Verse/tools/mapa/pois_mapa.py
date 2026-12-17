# Lugares do mapa (08/10/2026): todos os lugares onde dá para ir, posições medidas na cena (Unity x/z); o manifesto guarda x do Three (= −x).
import io, json, sys
P = sys.argv[1]
raw = io.open(P, "rb").read(); bom = raw.startswith(b"\xef\xbb\xbf")
s = raw.decode("utf-8-sig")
# (id, nome, tipo, x Unity, y, z Unity)
L = [
    ("vila", "Vila", "bairro", 4, 0, 66),
    ("arena", "Arena Reelo (portão norte)", "bairro", 371, 2.2, 147),
    ("centro", "Centro Reelo", "bairro", 371, 0, 371),
    ("laje_nova", "Laje Nova", "bairro", -9, 0.4, 282),
    ("parque", "Parque Solto (portão)", "bairro", 812, 1.7, 256),
    ("praca_vento", "Praça do Vento (Campão)", "bairro", 775, 0.3, 36),
    ("loja_pipas", "Reelo Pipas", "loja", 25, 0, 56.5),
    ("loja_roupas", "Reelo Wear", "loja", 14, 0, 56.5),
    ("barbearia", "Barbearia da Quebrada", "loja", 38.7, 0, 56.5),
    ("oficina", "Oficina do Tião", "loja", -7, 0, 56.5),
    ("conserto_pipa", "Conserto de pipa", "loja", 907, 2.1, 22),
    ("praca", "Pracinha da Vila", "lazer", -26, 6, -26),
    ("campinho", "Campinho", "lazer", 37, 3, 8),
    ("mirante", "Mirante", "lazer", 0, 13, -88),
    ("lago", "Lago da cidade", "lazer", -95, 0, -236),
    ("festival", "Pátio do Festival", "lazer", 23.6, 6.3, 331),
    ("palco", "Palco do Parque", "lazer", 679, 0, 416),
    ("lago_parque", "Lago do Parque", "lazer", 876, 0, 276),
    ("skate", "Pista de skate", "lazer", 665, 0, 95),
    ("basquete", "Quadra de basquete", "lazer", 885, 2.3, 92),
    ("estatua", "Estátua do Digo", "ponto", 401, 3.2, -33),
    # 09/10: as escadas de escalar saíram; cada torre do Centro tem entrada + elevador até o topo (ícone na porta)
    ("torre_T1", "Torre T1 (elevador)", "ponto", 319.21, 0.15, 467.05),
    ("torre_T2", "Torre T2 (elevador)", "ponto", 262.31, 0.15, 456.78),
    ("torre_T3", "Torre T3 (a mais alta · elevador)", "ponto", 413.90, 0.15, 480.65),
    ("torre_T4", "Torre T4 (elevador)", "ponto", 464.81, 0.15, 451.84),
    ("torre_T5", "Torre T5 (elevador)", "ponto", 380.41, 0.15, 445.60),
    ("torre_T6", "Torre T6 (elevador)", "ponto", 284.16, 0.15, 362.80),
    ("torre_T7", "Torre T7 (elevador)", "ponto", 314.56, 0.15, 356.55),
    ("torre_T8", "Torre T8 (elevador)", "ponto", 449.26, 0.15, 361.18),
    ("torre_T9", "Torre T9 (elevador)", "ponto", 497.36, 0.15, 354.55),
    ("torre_T10", "Torre T10 (elevador)", "ponto", 449.26, 0.15, 272.45),
    ("torre_T11", "Torre T11 (elevador)", "ponto", 361.36, 0.15, 291.94),
    ("torre_T12", "Torre T12 (elevador)", "ponto", 397.26, 0.15, 332.55),
    ("hall_fama", "Hall da Fama", "ponto", 765, 5.4, 110),
    ("inscricao", "Inscrição do campeonato", "ponto", 791, 2, 94),
    ("beco", "Beco", "ponto", 16.5, 3, 34),
    ("escadaria", "Escadaria", "ponto", 4, 1.5, 45),
    ("lajes", "Atalho de lajes", "ponto", -62, 6, 0),
    ("digo", "Digo", "pessoa", 8, 3, 31),
]
pois = [{"id": i, "name": n, "tipo": t, "pos": [round(-x, 2), y, z]} for i, n, t, x, y, z in L]
k = s.index('"pois"'); a = s.index("[", k); prof = 0
for j in range(a, len(s)):
    if s[j] == "[": prof += 1
    elif s[j] == "]":
        prof -= 1
        if prof == 0: break
s = s[:a] + json.dumps(pois, ensure_ascii=False) + s[j + 1:]
json.loads(s)   # confere que continua válido
io.open(P, "wb").write((b"\xef\xbb\xbf" if bom else b"") + s.encode("utf-8"))
print(len(pois), "lugares; bom =", bom)
