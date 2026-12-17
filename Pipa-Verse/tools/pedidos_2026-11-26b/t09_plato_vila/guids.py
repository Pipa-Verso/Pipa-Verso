# t09: mapa guid -> caminho do asset (lendo os .meta de Assets/)
import os, pickle, sys
RAIZ = r'D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets'
def montar(saida):
    m = {}
    for dp, dn, fn in os.walk(RAIZ):
        for f in fn:
            if not f.endswith('.meta'): continue
            try:
                with open(os.path.join(dp, f), encoding='utf-8', errors='replace') as h:
                    for _ in range(3):
                        l = h.readline()
                        if l.startswith('guid:'):
                            m[l.split()[1]] = os.path.join(dp, f[:-5]).replace(os.sep, '/'); break
            except OSError: pass
    pickle.dump(m, open(saida, 'wb')); print(len(m))
if __name__ == '__main__': montar(sys.argv[1])
