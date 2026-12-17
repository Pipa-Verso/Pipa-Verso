"""P08 — aplica a névoa por pixel nos 4 shaders de chão (COM a trava do Unity, FORA do Play). Edição pontual: relê o arquivo do disco
agora e troca só a linha do MixFog (preserva a quebra de linha e qualquer mudança de outra sessão, ex. P02 no PisoPraca).
Uso: python aplicar_nevoa.py [seco|aplicar|desfazer]"""
import sys, os, re, shutil
R = r'D:/Pipa Verse/Pipa-Verse/'; A = R + 'PipaVerse-Unity63/Assets/PipaVerse/'; AN = R + 'tools/pedidos_2026-11-23/p08_grama/antes/'
ALVOS = ['Shaders/ChaoTerraGrama.shader', 'Shaders/ChaoNatural.shader', 'Shaders/PisoPraca.shader', 'Agua/Shaders/TerrenoMistura.shader']
NOTA = ['// 24/11/2026 (P08, chão lavado/azulado na máquina fraca): névoa POR PIXEL, como o URP/Lit (_FOG_FRAGMENT). Antes era por vértice',
        '// e saturada no vértice: em triângulo grande (LN 340 m, praça 212 m, campão 94 m) com a névoa curta da Baixa/Mínimo (43–108 m) o chão',
        '// perto do jogador ficava com a cor da névoa enquanto rua/calçada (Lit) não. Só a linha do MixFog mudou.']
modo = sys.argv[1] if len(sys.argv) > 1 else 'seco'
if modo != 'seco' and not os.path.isdir(R + 'tools/.trava_unity'): sys.exit('NÃO: sem a trava do Unity')
for rel in ALVOS:
    p = A + rel; nome = os.path.basename(rel)
    if modo == 'desfazer':
        shutil.copyfile(AN + nome, p); print(nome, 'devolvido de antes/'); continue
    raw = open(p, 'rb').read(); eol = '\r\n' if b'\r\n' in raw else '\n'; s = raw.decode('utf-8')
    if 'névoa por pixel (P08)' in s: print(nome, 'já aplicado'); continue
    m = re.findall(r'c\.rgb = MixFog\(c\.rgb, (\w+)\.fog\);', s)
    if len(m) != 1: print(nome, 'NÃO achei a linha única do MixFog — não mexi'); continue
    v = m[0]
    if (v + '.ws') not in s: print(nome, 'sem posição de mundo (' + v + '.ws) — não mexi'); continue
    igual = os.path.exists(AN + nome) and open(AN + nome, 'rb').read() == raw
    s2 = eol.join(NOTA) + eol + s.replace('c.rgb = MixFog(c.rgb, %s.fog);' % v,
        'c.rgb = MixFog(c.rgb, InitializeInputDataFog(float4(%s.ws, 1.0), %s.fog));   // névoa por pixel (P08)' % (v, v))
    if modo == 'aplicar':
        if not igual: shutil.copyfile(p, AN + nome + '.antes_aplicar')   # outra sessão mudou desde a cópia: guarda a versão atual também
        open(p, 'wb').write(s2.encode('utf-8'))
    print(nome, '%s; igual à cópia de antes: %s; %s' % ('APLICADO' if modo == 'aplicar' else 'pronto (seco)', igual, 'CRLF' if eol == '\r\n' else 'LF'))
