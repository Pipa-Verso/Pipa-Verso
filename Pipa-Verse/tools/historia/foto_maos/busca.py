# busca da pega (quadro 0): dedos encostados atrás, polegar na frente, sem atravessar o papel, pulso ≤ 70°
import itertools, json
exec(open("D:/Pipa Verse/Pipa-Verse/tools/historia/foto_maos/segurar_foto.py", encoding="utf-8").read().split("foto = criar_foto()")[0])
foto = criar_foto()
melhor = {}
for l in ("Left", "Right"):
    best = None
    for fora, atras, mz, mi, cv in itertools.product((0.03, 0.045, 0.06), (-0.01, 0.0, 0.01), (0.0, 0.3, 0.6), (0.6, 1.0),
                                                    ((18, 22, 12), (35, 40, 25), (50, 55, 35))):
        prm = dict(PRM[l]); prm.update(fora=fora, atras=atras, mz=mz, min=mi, curva=cv, t=0.0)
        PRM[l] = prm; Mp = pose(0)
        cz, at, fr_ = contato(l, Mp); tw, dob = pulso(l)
        nota = -1000 * cz + min(at, 40) + 2 * min(fr_, 15) - max(0, dob - 70) * 5
        if best is None or nota > best[0]: best = (nota, prm, cz, at, fr_, dob)
    PRM[l] = best[1]; melhor[l] = best[1]
    print(l, "nota", best[0], "atravessa", best[2], "dedos_atras", best[3], "polegar_frente", best[4], "dobra", round(best[5]), best[1])
json.dump(melhor, open(AQUI + "/pega_foto.json", "w"))
