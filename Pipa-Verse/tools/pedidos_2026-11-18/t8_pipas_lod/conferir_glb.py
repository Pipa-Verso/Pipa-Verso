# T8: compara os LOD1 novos (export_t8) com os antigos (export): triângulos, imagens embutidas e nós (peças e ossos)
import json, struct, glob, os
def J(f):
    b = open(f, 'rb').read(); l = struct.unpack('<I', b[12:16])[0]; return json.loads(b[20:20 + l])
def tris(j): return {m['name']: sum(j['accessors'][p['indices']]['count'] // 3 for p in m['primitives']) for m in j['meshes']}
B = "D:/Pipa Verse/Pipa-Verse/cenarios/pipa_realista/modelos_ref/"
for f in sorted(glob.glob(B + 'export_t8/*.glb')):
    n = os.path.basename(f); j = J(f); o = J(B + 'export/' + n); t = tris(j); to = tris(o)
    same = [x['name'] for x in j['nodes']] == [x['name'] for x in o['nodes']]
    print(n[:-4], 'img', len(j.get('images', [])), 'tris', sum(t.values()), 'antes', sum(to.values()), t, 'nos iguais' if same else 'NOS DIFERENTES')
