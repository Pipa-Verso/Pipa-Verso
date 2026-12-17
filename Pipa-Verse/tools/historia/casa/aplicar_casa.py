# 16/10/2026 — instala a casa da G129 (aprovada no Blender) no Unity: copia o .glb, o JogoEquipamento novo e liga a sala
# "casa" no sistema de interiores. Só rodar com o Unity FORA do Play. Backups em Backups/*.antes-casa-2026-10-16.
import os, shutil, sys

AQUI = os.path.dirname(os.path.abspath(__file__))
PROJ = os.path.normpath(os.path.join(AQUI, '..', '..', '..', 'PipaVerse-Unity63', 'Assets', 'PipaVerse'))
BK = os.path.normpath(os.path.join(AQUI, '..', '..', '..', 'Backups'))
SUF = '.antes-casa-2026-10-16'

TROCAS = {
    'Scripts/JogoInteriores.cs': [
        ('            if (!estado.introConcluida)\n            {\n                hud.Toast("Primeiro termina as missões do Digo!", "neutro", 2f);\n                return;\n            }\n            if (!interioresProntos) PrepararInteriores();',
         '            if (!estado.introConcluida && loja != "casa")   // a própria casa abre sempre (16/10/2026)\n            {\n                hud.Toast("Primeiro termina as missões do Digo!", "neutro", 2f);\n                return;\n            }\n            if (!interioresProntos) PrepararInteriores();'),
        ('        Vector3 PosicaoPortaFora(string loja) => loja == "pipas" ? lojaPipas : loja == "roupas" ? lojaRoupas : barbearia;',
         '        // casa (16/10/2026): calçada em frente à porta da G129 (Casa_G129_Porta_01); a volta soma 1,4 m em z\n'
         '        Vector3 PosicaoPortaFora(string loja) => loja == "casa" ? new Vector3(-11.9f, 0.16f, 56.2f) : loja == "pipas" ? lojaPipas : loja == "roupas" ? lojaRoupas : barbearia;'),
        ('        static string NomeDaLoja(string loja) => loja == "pipas" ? "Reelo Pipas"',
         '        static string NomeDaLoja(string loja) => loja == "casa" ? "Sua casa" : loja == "pipas" ? "Reelo Pipas"'),
        ('                if (id.StartsWith("prologo_")) continue;',
         '                if (id.StartsWith("prologo_")) continue;\n                if (id == "casa") { PrepararCasa(sala); continue; }   // casa do jogador (16/10/2026): baú, porta e portão'),
    ],
}


def main():
    res = {}
    for rel, trocas in TROCAS.items():
        p = os.path.join(PROJ, rel)
        raw = open(p, 'rb').read()
        crlf = b'\r\n' in raw
        bom = raw.startswith(b'\xef\xbb\xbf')
        s = raw.decode('utf-8-sig').replace('\r\n', '\n')
        for velho, novo in trocas:
            if novo in s:
                continue
            n = s.count(velho)
            if n != 1:
                sys.exit(f'ERRO {rel}: trecho aparece {n}x — nada gravado.\n{velho[:100]}')
            s = s.replace(velho, novo)
        if crlf:
            s = s.replace('\n', '\r\n')
        res[rel] = (s, bom)
    if '--testar' in sys.argv:
        print('teste: todas as trocas encontradas, nada gravado')
        return
    os.makedirs(BK, exist_ok=True)
    for rel, (s, bom) in res.items():
        p = os.path.join(PROJ, rel)
        bk = os.path.join(BK, os.path.basename(rel) + SUF)
        if not os.path.exists(bk):
            shutil.copy2(p, bk)
        open(p, 'w', encoding='utf-8-sig' if bom else 'utf-8', newline='').write(s)
        print('ok', rel)
    je = os.path.join(PROJ, 'Scripts', 'JogoEquipamento.cs')
    bk = os.path.join(BK, 'JogoEquipamento.cs' + SUF)
    if not os.path.exists(bk):
        shutil.copy2(je, bk)
    shutil.copy2(os.path.join(AQUI, 'novo', 'JogoEquipamento.cs'), je)
    print('ok Scripts/JogoEquipamento.cs')
    dst = os.path.join(PROJ, 'Cenario', 'Casa')
    os.makedirs(dst, exist_ok=True)
    shutil.copy2(os.path.join(AQUI, 'export', 'Casa_G129.glb'), os.path.join(dst, 'Casa_G129.glb'))
    print('ok Cenario/Casa/Casa_G129.glb')
    # quarto do Prólogo com o furo da janela corrigido (mesmo .meta, só troca o conteúdo)
    qc = os.path.join(PROJ, 'Cenario', 'Prologo', 'Quarto_Crianca.glb')
    bk = os.path.join(BK, 'Quarto_Crianca.glb' + SUF)
    if not os.path.exists(bk):
        shutil.copy2(qc, bk)
    shutil.copy2(os.path.join(AQUI, 'export', 'Quarto_Crianca.glb'), qc)
    print('ok Cenario/Prologo/Quarto_Crianca.glb (janela)')


if __name__ == '__main__':
    main()
