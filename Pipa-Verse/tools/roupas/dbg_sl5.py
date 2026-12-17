import bpy, sys, importlib, numpy as np; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import slide; importlib.reload(slide)
o = bpy.data.objects['Slide_base']; me = o.data; lay = me.attributes['peca']
V = np.array([tuple(v.co) for v in me.vertices]); tv = set(); sv = set()
for p in me.polygons: (tv if lay.data[p.index].value == 0 else sv).update(p.vertices)
T = V[sorted(tv)]; S = V[sorted(sv)]; T = T[T[:, 0] > 0]; S = S[S[:, 0] > 0]
print('S z', S[:, 2].min().round(4), S[:, 2].max().round(4), 'T zmin', T[:, 2].min().round(4))
for y in np.linspace(-0.12, -0.04, 5):
    s = S[np.abs(S[:, 1] - y) < 0.004]; t = T[np.abs(T[:, 1] - y) < 0.004]
    top = s[s[:, 2] > s[:, 2].max() - 0.004]
    print('Y %.3f sola x %.3f..%.3f (topo x %.3f..%.3f) | tira x %.3f..%.3f zmin %.3f' % (y, s[:, 0].min(), s[:, 0].max(), top[:, 0].min(), top[:, 0].max(), t[:, 0].min(), t[:, 0].max(), t[:, 2].min()))
    mid = s[(np.abs(s[:, 0] - (s[:, 0].min() + s[:, 0].max()) / 2) < 0.01)]; print('   miolo z', mid[:, 2].max().round(4))
