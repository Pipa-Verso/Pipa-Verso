# Item 6 (29/10): linha da pipa do jogador mais fina. Aplica SÓ os trechos do item 6 sobre o arquivo ATUAL (idempotente).
import sys, io
pipa, jogo, saida = sys.argv[1], sys.argv[2], sys.argv[3]
BOM = {}
def ler(p):
    raw = open(p, 'rb').read(); BOM[p.split('/')[-1]] = raw.startswith(bytes([0xef,0xbb,0xbf]))
    return raw.decode('utf-8-sig')
def gravar(p, s): io.open(p, 'w', encoding='utf-8-sig' if BOM[p.split('/')[-1]] else 'utf-8', newline='').write(s)
P = ler(pipa); J = ler(jogo)
nl = '\r\n' if '\r\n' in P else '\n'
if 'LinhaMinPx' not in P:
    a = '        public LineRenderer Linha => lineObj;'
    assert P.count(a) == 1
    P = P.replace(a, a + nl +
        '        /// <summary>29/10/2026 (item 6): largura mínima da linha NA TELA, em pixels (0 = desligado). Só a pipa do jogador usa:' + nl +
        '        /// a linha é fina perto da mão e, longe, nunca fica com menos de LinhaMinPx (não some nem pisca).</summary>' + nl +
        '        public float LinhaMinPx;' + nl +
        '        readonly AnimationCurve curvaLinha = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.5f, 1f), new Keyframe(1f, 1f));')
    b = '            lineObj.SetPositions(linePts);'
    assert P.count(b) == 1
    P = P.replace(b, b + nl + '            if (LinhaMinPx > 0f) LarguraMinimaNaTela();')
    c = '        void SetVisible(bool v)'
    assert P.count(c) == 1
    P = P.replace(c,
        '        /// <summary>29/10/2026 (item 6): multiplica a largura ao longo da linha para nunca ficar abaixo de LinhaMinPx na tela.' + nl +
        '        /// Largura necessária = LinhaMinPx · 2·d·tan(fov/2)/altura da tela; d = distância da câmera (≥ profundidade, então' + nl +
        '        /// nunca fica menor). Curva linear em 3 pontos (mão, meio, pipa) — a distância é convexa, o linear fica sempre por cima.</summary>' + nl +
        '        void LarguraMinimaNaTela()' + nl +
        '        {' + nl +
        '            var cam = Camera.main;' + nl +
        '            float b = lineObj.widthMultiplier;' + nl +
        '            if (cam == null || b <= 0f) return;' + nl +
        '            float k = 2f * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) / Mathf.Max(1, Screen.height) * LinhaMinPx / b;' + nl +
        '            var c = cam.transform.position;' + nl +
        '            float a0 = Mathf.Max(1f, k * Vector3.Distance(c, linePts[0]));' + nl +
        '            float am = Mathf.Max(1f, k * Vector3.Distance(c, linePts[16]));' + nl +
        '            float a1 = Mathf.Max(1f, k * Vector3.Distance(c, linePts[32]));' + nl +
        '            float s0 = (am - a0) * 2f, s1 = (a1 - am) * 2f;' + nl +
        '            curvaLinha.MoveKey(0, new Keyframe(0f, a0, s0, s0));' + nl +
        '            curvaLinha.MoveKey(1, new Keyframe(0.5f, am, s0, s1));' + nl +
        '            curvaLinha.MoveKey(2, new Keyframe(1f, a1, s1, s1));' + nl +
        '            lineObj.widthCurve = curvaLinha;' + nl +
        '        }' + nl + nl + c)
v = '            pipa.SetCorLinha(new Color(0.12f, 0.95f, 1f, 1f), 0.045f);'
if v in J:
    J = J.replace(v,
        '            // 29/10/2026 (item 6): era 4,5 cm e brilho 1,0 (entrava no joelho do bloom e engrossava). Agora 1,2 cm (a das crianças' + nl +
        '            // é 2 cm, escura), ciano um pouco menos claro (sem halo do bloom) e mínimo de 1 px na tela para ver de longe.' + nl +
        '            pipa.SetCorLinha(new Color(0.10f, 0.80f, 0.85f, 1f), 0.012f);' + nl +
        '            pipa.LinhaMinPx = 1.0f;')
else:
    assert 'LinhaMinPx = 1.0f' in J, 'linha do Jogo.cs mudou'
gravar(saida + '/Pipa.cs', P); gravar(saida + '/Jogo.cs', J)
print('ok')
