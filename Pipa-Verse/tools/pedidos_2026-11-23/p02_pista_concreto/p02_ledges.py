# P02 (23/11 17:50): os caixotes (Skate_ledge_1/2) usavam Concreto_claro (tinta bege 0,85/0,82/0,77, material de toda a cidade) e saíam
# marrons ao sol laranja. Troca SÓ o slot 0 do MeshRenderer deles para Concreto_skate (o concreto cinza compensado da pista), na fonte e
# nos derivados (Perto_13_1 e Medio_6_0). Com a trava; cenas fechadas no editor. Cópia de antes em antes/2026-11-23_1750.
import re, sys
OLD = 'guid: 824923ad77c39514687d9ef0fbe0e96a'; NEW = 'guid: 1a30d3c318859b24d9b60a94f5cb8ff1'
B = 'D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/'
for cena, nomes in [('Cenas/ReeloCity.unity', ('Skate_ledge_1', 'Skate_ledge_2')), ('Gerado/Cidade/Setores/Perto_13_1.unity', ('Skate_ledge_1', 'Skate_ledge_2')),
                    ('Gerado/Cidade/Setores/Medio_6_0.unity', ('Skate_ledge_1_medio', 'Skate_ledge_2_medio'))]:
    t = open(B + cena, 'rb').read().decode('utf-8'); n = 0
    for nm in nomes:
        i = t.find('m_Name: ' + nm + '\n'); assert i > 0, (cena, nm)
        g = t.rfind('\n--- !u!1 &', 0, i); comps = re.findall(r'component: \{fileID: (-?\d+)\}', t[g:i])
        for c in comps:
            j = t.find('--- !u!23 &' + c + '\n')
            if j < 0: continue
            k = t.find('\n--- ', j + 5); doc = t[j:k]
            m0 = doc.find('m_Materials:'); first = doc.find('- {fileID: 2100000', m0); end = doc.find('\n', first)
            linha = doc[first:end]
            if OLD in linha:
                doc2 = doc[:first] + linha.replace(OLD, NEW) + doc[end:]; t = t[:j] + doc2 + t[k:]; n += 1
    open(B + cena, 'wb').write(t.encode('utf-8')); print(cena, 'slots trocados:', n)
