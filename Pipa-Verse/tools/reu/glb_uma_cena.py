# 11/11/2026 (pipa-verse-db): o glTFast não importava reu_pedra/reu_meada (3 cenas vazias Scene.001..003 no export) → deixa só a cena 0
import json, struct, sys
for n in sys.argv[1:]:
    b = open(n, 'rb').read()
    magic, ver, total = struct.unpack('<III', b[:12])
    l, t = struct.unpack('<II', b[12:20]); j = json.loads(b[20:20 + l]); resto = b[20 + l:]
    j['scenes'] = j['scenes'][:1]; j['scene'] = 0
    js = json.dumps(j, separators=(',', ':')).encode(); js += b' ' * ((4 - len(js) % 4) % 4)
    out = struct.pack('<III', magic, ver, 12 + 8 + len(js) + len(resto)) + struct.pack('<II', len(js), t) + js + resto
    open(n, 'wb').write(out); print(n, 'cenas=1', len(b), '->', len(out))
