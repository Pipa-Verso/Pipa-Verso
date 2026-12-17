# Padrão viário ÚNICO de Reelo City (07/10/2026, Eduardo: "padronizadas com o padrão da avenida ... seguindo o padrão de
# trânsito nacional brasileiro"). Todas as ruas da cidade — avenidas, ligações, ruas locais e as ruas de DENTRO dos bairros —
# saem destas medidas. Referência: CONTRAN, Manual Brasileiro de Sinalização de Trânsito (Vol. IV horizontal, Vol. I vertical)
# e ABNT NBR 9050 (calçada acessível). Via urbana, velocidade ≤ 60 km/h.

# ---- seção transversal (m)
FAIXA = 3.50                 # largura de cada faixa de rolamento (igual à avenida)
CLASSES = {                  # faixas por sentido, mão dupla?, canteiro central, calçada de cada lado
    "avenida":  dict(faixas=2, dupla=True,  canteiro=4.0, calcada=5.0),   # arterial: 2+2 faixas, canteiro com árvores
    "coletora": dict(faixas=1, dupla=True,  canteiro=0.0, calcada=3.0),   # 1+1 faixas (7,0 m)
    "coletora2": dict(faixas=2, dupla=True, canteiro=0.0, calcada=3.0),   # 2+2 sem canteiro (14 m): avenida da Vila
    "local":    dict(faixas=1, dupla=True,  canteiro=0.0, calcada=3.0),   # 1+1 faixas (7,0 m)
    "mao_unica": dict(faixas=1, dupla=False, canteiro=0.0, calcada=2.5),  # 1 faixa (3,5 m) — só onde não cabe 7 m
}
GUIA_ALTURA = 0.15           # meio-fio
GUIA_RAIO = 6.0              # raio da guia nas esquinas
FAIXA_LIVRE_CALCADA = 1.20   # NBR 9050: faixa livre mínima

# ---- sinalização horizontal (Vol. IV)
BRANCO, AMARELO = (0.92, 0.92, 0.90), (0.95, 0.75, 0.10)
LINHA_LARG = 0.12            # LFO / LMS / bordo: 0,10–0,15 m
TRACO, ESPACO = 2.0, 4.0     # tracejado em via ≤ 60 km/h (relação 1:2)
LFO = "amarela"              # divide sentidos opostos: tracejada (LFO-2) no trecho, dupla contínua (LFO-3) 15 m antes do cruzamento
LMS = "branca"               # divide faixas do mesmo sentido: tracejada (LMS-2); contínua (LMS-1) 15 m antes do cruzamento
BORDO = "branca contínua"    # linha de bordo junto à guia
RETENCAO_LARG = 0.40         # linha de retenção (0,30–0,60 m), branca contínua, só na largura do sentido que chega
RETENCAO_RECUO = 1.60        # distância da linha de retenção até a faixa de pedestre
FTP_LARG = 4.00              # faixa de pedestre zebrada (FTP-1): 4 m no sentido da via
FTP_LISTRA, FTP_VAO = 0.40, 0.60
ZEBRADO_CANTEIRO = "amarelo" # marca de canalização no nariz do canteiro entre sentidos opostos

# ---- sinalização vertical (Vol. I)
# semáforo nos cruzamentos de avenida com via principal; R-1 "Parada obrigatória" na via secundária sem semáforo;
# R-2 "Dê a preferência" em toda entrada de rotatória (+ linha de "dê a preferência" tracejada no chão);
# R-19 "Velocidade máxima permitida" depois de cada cruzamento.
VEL = {"avenida": 60, "coletora2": 50, "coletora": 40, "local": 30, "mao_unica": 30}   # CTB art. 61: arterial 60, coletora 40, local 30 km/h

# ---- regras de traçado
SEM_PREDIO_NA_FAIXA = True   # nada construído sobre pista + calçada (prédio que invadir sai ou é recuado)
VIELA_MAX = 5.0              # passagem com menos de 5 m que não comporta carro = VIELA de pedestre (calçadão), não rua
ALINHAR_CRUZAMENTO = 25.0    # ruas frente a frente até 25 m de desencontro são alinhadas (nada de cruzamento em degrau)
ANGULO_MIN = 70.0            # cruzamento entre 70° e 110°; fora disso a rua é curvada antes de chegar
