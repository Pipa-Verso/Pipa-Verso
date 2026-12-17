# P02 (23/11 18:05): troca Metal_cinza -> Metal_cinza_pista SÓ nos MeshRenderers da pista (objetos Skate_*), na fonte, no Perto_13_1 e no
# Medio_6_0 (cenas fechadas no editor; com a trava). Cópia de antes em antes/2026-11-23_1805.
import re
OLD = 'guid: d2d35754ccdc8d340be31a57afc754d0'; NEW = 'guid: 05c1be6cc1d6d3c4d85b6097eed776ed'
B = 'D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/'
for cena in ('Cenas/ReeloCity.unity', 'Gerado/Cidade/Setores/Perto_13_1.unity', 'Gerado/Cidade/Setores/Medio_6_0.unity'):
    t = open(B + cena, 'rb').read().decode('utf-8'); n = 0; nomes = []
    for m in re.finditer(r'\n--- !u!1 &(-?\d+)\nGameObject:(.*?)(?=\n--- )', t, re.S):
        nm = re.search(r'm_Name: (.*)', m.group(2)).group(1)
        if not nm.startswith('Skate_'): continue
        for c in re.findall(r'component: \{fileID: (-?\d+)\}', m.group(2)):
            j = t.find('--- !u!23 &' + c + '\n')
            if j < 0: continue
            k = t.find('\n--- ', j + 5); doc = t[j:k]
            if OLD in doc:
                doc2 = doc.replace(OLD, NEW); t = t[:j] + doc2 + t[k:]; n += doc.count(OLD); nomes.append(nm)
    open(B + cena, 'wb').write(t.encode('utf-8')); print(cena, 'slots trocados:', n, nomes)
