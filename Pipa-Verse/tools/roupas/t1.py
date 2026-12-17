import bpy, sys, importlib, time; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import texturas as tx; importlib.reload(tx)
t0 = time.time(); tx.fazer('Bone_gari', tx.GARI_BONE); print('s', round(time.time() - t0, 1))
