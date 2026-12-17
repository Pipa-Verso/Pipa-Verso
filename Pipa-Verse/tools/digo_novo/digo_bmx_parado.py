# PARADO NA BMX — Digo novo, BMX em tamanho real (11/10). Sentado, sem pé no chão (a perna dele não alcança o chão sentado
# nessa bike nem com ela deitada 38°): os dois pés nos pedais NIVELADOS (pedivela a 90°), mãos fechadas nas manoplas, a
# mesma postura do pedalar. No jogo dura 0,6 s antes de descer. Laço de 2 s, parado.
import bpy, sys, importlib, math
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo")
SO_DEFINIR = True; NOME = "digo_pedalar_sentado_bmx"
exec(open(r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo/digo_bmx_pedalar.py", encoding="utf-8").read())
Q_NIVEL = 9.0                                                     # θ = 90°: pedais na horizontal
TH_PARADO = 2 * math.pi * Q_NIVEL / 36


def pose_parado(q):
    pose(Q_NIVEL)


if __name__ == "__fila__":
    gravar("digo_parado_bmx", pose_parado, 60)
    lo, hi = lei_pe(60); print(f"tornozelo: {lo:.0f}° a {hi:.0f}°  [lei]")
    print("pegada fora da manopla (mm):", round(1000 * max(v[0] for k, v in INFO.items() if k[1].endswith("mao")), 1))
    for t in R.animation_data.nla_tracks: t.mute = False
