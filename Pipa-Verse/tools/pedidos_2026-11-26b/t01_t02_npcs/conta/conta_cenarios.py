# -*- coding: utf-8 -*-
"""t01 (26/11/2026): bytes das tingidas por perfil, antes e depois. So leitura; usa chaves_por_ficha.json (conta_tingidas.py).

Quem fica montado ao mesmo tempo (NpcsGenies.Raio = 180 m; minimo 45 m, OrcamentoVideo.RAIO_MORADORES_MINIMO):
 - extras: PovoarCidade.Moradores, rodadas 6/bairro (36), "novos" 4+5+7+32+6+6 (60), +40 no miolo do Centro (NUCLEO_R 95 m);
   indice -> nome "Morador da cidade NN" (NN = i+1); so existem fichas 01..36: o resto usa NpcsGenies.FichaReserva (hash do nome).
 - empinadores: 6 fichas (NpcsGenies.Empinadores).
 - fixos/vendedores/historia: todos (lado de cima).
Pior lugar: o Centro (raio 180 m cobre o bairro e a borda norte da Arena; Laje/Vila/Parque/Praca ficam a mais de 320 m).
"""
import json, os

AQUI = os.path.dirname(os.path.abspath(__file__))
ch = json.load(open(os.path.join(AQUI, "chaves_por_ficha.json")))

def h32(nome):
    h = 0
    for c in nome:
        h = (h * 31 + ord(c)) & 0xFFFFFFFF
    return h

reservas = [f"morador_da_cidade_{i:02d}" for i in range(1, 41) if f"morador_da_cidade_{i:02d}" in ch]

def ficha_extra(i):
    slug = f"morador_da_cidade_{i + 1:02d}"
    if slug in ch: return slug
    nome = f"Morador da cidade {i + 1:02d}"
    return reservas[(h32(nome) & 0x7fffffff) % len(reservas)]

BAIRROS = ["Vila", "LajeNova", "Arena", "Centro", "Parque", "Praca"]
NOVOS = [4, 5, 7, 32, 6, 6]
idx = {b: [] for b in BAIRROS}; e = 0
for b in BAIRROS: idx[b] += list(range(e, e + 6)); e += 6
for b, n in zip(BAIRROS, NOVOS): idx[b] += list(range(e, e + n)); e += n
idx["Centro"] += list(range(e, e + 40)); e += 40
assert e == 136

EMP = ["crianca_na_amarelinha_1", "adolescente_do_campinho", "adolescente_no_topo_da_escadaria", "crianca_na_amarelinha_2",
       "empinadora_menina_2", "moca_no_mirante"]
FIXOS = [s for s in ch if not s.startswith("morador_da_cidade_")]

def blocos(lado, nmin=1):
    t = 0; s = lado
    while s >= nmin:
        t += max(1, (s + 3) // 4) ** 2
        if s == 1: break
        s //= 2
    return t

def bytes_dxt1(lado, ate4=False):
    if ate4:
        t = 0; s = lado
        while s >= 4: t += (s // 4) ** 2; s //= 2
        return t * 8
    return blocos(lado) * 8

def conta(fichas):
    A, N = set(), set()
    for f in fichas:
        A |= {tuple(x) for x in ch[f][0]}; N |= {tuple(x) for x in ch[f][1]}
    return A, N

MiB = 1048576.0
G1024, G512 = bytes_dxt1(1024), bytes_dxt1(512)
P128, P64 = bytes_dxt1(128, True), bytes_dxt1(64, True)
print(f"tingida grande: 1024 = {G1024} B ({G1024/MiB:.3f} MiB), 512 = {G512} B; pequena (1/8, ate 4 px): 128 = {P128} B, 64 = {P64} B")

centro_extras = [ficha_extra(i) for i in idx["Centro"]] + [ficha_extra(i) for i in idx["Arena"]]
cen_alta = sorted(set(centro_extras + EMP + FIXOS))
A, N = conta(cen_alta)
print(f"\nALTA / MAQUINA FRACA (raio 180 m, lado 1024) - pior lugar Centro (+Arena inteira, por cima):")
print(f"  moradores montados: extras {len(idx['Centro']) + len(idx['Arena'])} + empinadores ate 115 (6 fichas) + fixos/vendedores {len(FIXOS)}")
print(f"  fichas distintas {len(cen_alta)} -> tingidas distintas {len(A)}, relevos distintos {len(N)}")
tot_g = (len(A) + len(N)) * G1024; tot_p = len(A) * 2 * P128
print(f"  se TODAS em uso na textura cheia (1a versao desta correcao): {tot_g/MiB:.1f} MiB")
print(f"  depois: pequenas de todos os montados = {tot_p/MiB:.2f} MiB (+ grandes so de quem esta a ate 35 m na tela, como antes)")

ALL = sorted(ch)
A2, N2 = conta(ALL)
print(f"\nLIMITE ABSOLUTO (todas as {len(ALL)} fichas do jogo): tingidas {len(A2)}, relevos {len(N2)} -> "
      f"cheias {(len(A2)+len(N2))*G1024/MiB:.1f} MiB (1024) / {(len(A2)+len(N2))*G512/MiB:.1f} MiB (512); "
      f"pequenas {len(A2)*2*P128/MiB:.2f} MiB (128) / {len(A2)*2*P64/MiB:.2f} MiB (64)")

# minimo: 30 extras (0..29), raio 45 m, lado 512
mini = sorted(set([ficha_extra(i) for i in range(30)] + EMP + FIXOS))
A3, N3 = conta(mini)
print(f"\nPERFIL MINIMO (30 extras, raio 45 m, lado 512): fichas {len(mini)} -> tingidas {len(A3)}, relevos {len(N3)}: "
      f"cheias {(len(A3)+len(N3))*G512/MiB:.1f} MiB; pequenas {len(A3)*2*P64/MiB:.2f} MiB")

# perto (nivel 0: ate 35 m e na tela) - o que fica em uso na textura cheia, igual antes e depois
miolo = sorted(set([ficha_extra(i) for i in idx["Centro"][-40:]]))
A4, N4 = conta(miolo)
print(f"\nPERTO (ate 35 m na tela; miolo do Centro, 40 extras em 95 m de raio, todos por cima): fichas {len(miolo)} -> "
      f"tingidas {len(A4)}, relevos {len(N4)} = {(len(A4)+len(N4))*G1024/MiB:.1f} MiB (1024) / {(len(A4)+len(N4))*G512/MiB:.1f} MiB (512)")
