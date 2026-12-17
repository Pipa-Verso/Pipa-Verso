# P11 (25/11/2026) — chamado por ABRIR_RECORTE.bat: com Avatar/APROVAR_moletom_recorte_2026-11-25.blend aberto (Blender AO VIVO, com janela),
# mostra a pose "parado" com o ORIGINAL à esquerda e o RECORTE (versão 3) à direita, de frente. Não salva nada.
import bpy, sys
AQ = r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-23\p11_manga_moletom"
if AQ not in sys.path: sys.path.insert(0, AQ)


def _arrumar():
    try:
        import p11_vista
        p11_vista.vista(None, (0, 0.05, 0.92), 1.55, (0, -1, 0.05), ["parado" + s for s in ("_ORIGINAL", "_PELE_o", "_RECORTE", "_PELE_r")])
        print("P11 ABRIR_RECORTE: pronto | original à esquerda, recorte v3 à direita | nada foi salvo")
    except Exception as e:
        print("P11 ABRIR_RECORTE: ERRO", repr(e))
    return None


bpy.app.timers.register(_arrumar, first_interval=2.0)
