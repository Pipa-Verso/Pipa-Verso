ETAPAS_RODAR = ["canteiros", "vegetacao", "hall", "pavilhao", "skate", "quadra", "barracas", "sudoeste", "mobiliario", "cidade", "marcadores"]
import sys, importlib, bpy, time
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\praca_vento")
import praca_lib, gerar_praca
importlib.reload(praca_lib); importlib.reload(gerar_praca)
G = gerar_praca
for e in ETAPAS_RODAR:
    t = time.time(); G.etapa(e); print(f"  etapa {e}: {time.time() - t:.1f} s")
print(len(bpy.data.objects), "objetos")
