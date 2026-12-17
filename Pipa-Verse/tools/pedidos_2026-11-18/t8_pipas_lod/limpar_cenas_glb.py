# T8: a exportação levou junto uma cena vazia ("T8_conferir.001", da conferência no Blender) e o glTFast quebra com cena sem nós.
# Tira do JSON do .glb as cenas além da 0 (a única com a pipa). Geometria, ossos e materiais ficam iguais (o BIN não muda).
import json, struct, glob, sys
for f in sorted(glob.glob(sys.argv[1] + "/*.glb")):
    b = open(f, 'rb').read(); l = struct.unpack('<I', b[12:16])[0]; j = json.loads(b[20:20 + l]); resto = b[20 + l:]
    if len(j.get('scenes', [])) <= 1: print(f, 'ok'); continue
    j['scenes'] = j['scenes'][:1]; j['scene'] = 0
    t = json.dumps(j, separators=(',', ':')).encode(); t += b' ' * ((4 - len(t) % 4) % 4)
    nb = b[:12] + struct.pack('<I', len(t)) + b'JSON' + t + resto
    nb = nb[:8] + struct.pack('<I', len(nb)) + nb[12:]
    open(f, 'wb').write(nb); print(f, 'cena extra tirada')
