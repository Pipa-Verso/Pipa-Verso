# Item 6 v2 (29/10, "mais fina embaixo também"): linha do jogador com largura CONSTANTE na tela (LinhaPx) do começo ao fim.
# Troca só os trechos do item 6 (v1) no arquivo ATUAL. Idempotente.
import sys, io, re
pipa, jogo, saida = sys.argv[1], sys.argv[2], sys.argv[3]
BOM = {}
def ler(p):
    raw = open(p, 'rb').read(); BOM[p] = raw.startswith(bytes([0xef,0xbb,0xbf])); return raw.decode('utf-8-sig')
def gravar(p, s, ref): io.open(p, 'w', encoding='utf-8-sig' if BOM[ref] else 'utf-8', newline='').write(s)
P = ler(pipa); J = ler(jogo); nl = '\r\n' if '\r\n' in P else '\n'
if 'LinhaPx' not in P:
    a0 = P.index('        /// <summary>29/10/2026 (item 6): largura mínima da linha NA TELA')
    a1 = P.index('readonly AnimationCurve curvaLinha', a0); a1 = P.index(nl, a1) + len(nl)
    P = P[:a0] + nl.join([
        '        /// <summary>29/10/2026 (item 6): largura da linha NA TELA, em pixels (0 = desligado, largura física normal). Só a pipa do',
        '        /// jogador usa: a linha fica com a mesma espessura fina da mão até a pipa (não engrossa perto da câmera nem some longe).</summary>',
        '        public float LinhaPx;',
        '        static readonly int[] PONTOS_LARGURA = { 0, 1, 2, 3, 4, 6, 8, 12, 16, 24, 32 };   // mais denso perto da mão (onde a distância muda rápido)',
        '        readonly Keyframe[] chavesLinha = new Keyframe[11];',
        '        readonly AnimationCurve curvaLinha = new AnimationCurve();', '']) + P[a1:]
    P = P.replace('if (LinhaMinPx > 0f) LarguraMinimaNaTela();', 'if (LinhaPx > 0f) LarguraNaTela();')
    b0 = P.index('        /// <summary>29/10/2026 (item 6): multiplica a largura ao longo da linha')
    b1 = P.index('lineObj.widthCurve = curvaLinha;', b0); b1 = P.index('        }' + nl, b1) + len('        }' + nl)
    P = P[:b0] + nl.join([
        '        /// <summary>29/10/2026 (item 6): largura ao longo da linha = LinhaPx na tela em todo ponto: w = LinhaPx · 2·z·tan(fov/2)/altura,',
        '        /// z = profundidade do ponto na câmera. Curva linear em 11 pontos (mais densos perto da mão).</summary>',
        '        void LarguraNaTela()',
        '        {',
        '            var cam = Camera.main;',
        '            float b = lineObj.widthMultiplier;',
        '            if (cam == null || b <= 0f) return;',
        '            float k = 2f * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) / Mathf.Max(1, Screen.height) * LinhaPx / b;',
        '            var c = cam.transform.position; var f = cam.transform.forward;',
        '            int n = PONTOS_LARGURA.Length;',
        '            for (int i = 0; i < n; i++)',
        '            {',
        '                float z = Mathf.Max(0.05f, Vector3.Dot(linePts[PONTOS_LARGURA[i]] - c, f));',
        '                chavesLinha[i] = new Keyframe(PONTOS_LARGURA[i] / 32f, k * z);',
        '            }',
        '            for (int i = 0; i < n; i++)   // tangentes = corda de cada trecho (curva linear, sem ondular)',
        '            {',
        '                float si = i > 0 ? (chavesLinha[i].value - chavesLinha[i - 1].value) / (chavesLinha[i].time - chavesLinha[i - 1].time) : 0f;',
        '                float so = i < n - 1 ? (chavesLinha[i + 1].value - chavesLinha[i].value) / (chavesLinha[i + 1].time - chavesLinha[i].time) : si;',
        '                if (i == 0) si = so;',
        '                chavesLinha[i].inTangent = si; chavesLinha[i].outTangent = so;',
        '            }',
        '            curvaLinha.keys = chavesLinha;',
        '            lineObj.widthCurve = curvaLinha;',
        '        }', '']) + P[b1:]
J = re.sub(r'pipa\.LinhaMinPx = [0-9.]+f;', 'pipa.LinhaPx = 1.2f;', J)
J = J.replace('e mínimo de 1 px na tela para ver de longe.', 'e 1,2 px na tela do começo ao fim (fina embaixo, visível longe).')
assert 'LinhaMinPx' not in P and 'LinhaMinPx' not in J and 'LinhaPx = 1.2f' in J
gravar(saida + '/Pipa.cs', P, pipa); gravar(saida + '/Jogo.cs', J, jogo); print('ok')
