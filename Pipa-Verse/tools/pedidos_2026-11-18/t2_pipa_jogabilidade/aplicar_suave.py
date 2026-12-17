# 18/11/2026 (T2, Eduardo: "jogabilidade ... tá todo travado"): a pipa do jogador (e a câmera que a segue) andava só nos passos
# fixos de 1/60 s; com o jogo a 35–45 fps cada quadro tinha 1 ou 2 passos alternados → a pipa e a câmera davam trancos.
# Agora a pipa do jogador é MOSTRADA entre os dois últimos passos (interpolação), a física continua igual.
# Edições pontuais (trecho exato) em Pipa.cs e Jogo.cs; falha sem gravar nada se algum trecho não bater.
import sys, io
S = 'D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts/'
def trocar(arq, pares):
    p = S + arq
    t = io.open(p, encoding='utf-8', newline='').read()
    crlf = '\r\n' in t
    for a, b in pares:
        if crlf: a, b = a.replace('\n', '\r\n'), b.replace('\n', '\r\n')
        n = t.count(a)
        if n != 1: print('FALHOU', arq, n, repr(a[:90])); sys.exit(1)
        t = t.replace(a, b)
    return p, t

pipa = [
# Lancar: a suavização recomeça
("""            state = EstadoPipa.Voando;
            alvoAuto = float.NaN; integAuto = 0f;   // item 5: o piloto começa segurando o lado em que a pipa sobe""",
"""            state = EstadoPipa.Voando;
            vistaPassos = 0;   // 18/11/2026 (T2): a suavização recomeça na mão
            alvoAuto = float.NaN; integAuto = 0f;   // item 5: o piloto começa segurando o lado em que a pipa sobe"""),
# começo do AtualizarVisual
("""        void AtualizarVisual(float dt)
        {
            if (Enroscada) { VisualEnroscada(dt); return; }   // 30/10/2026""",
"""        void AtualizarVisual(float dt)
        {
            vistaOk = false;   // 18/11/2026 (T2): só o caminho normal (voando) é suavizado, abaixo
            if (Enroscada) { VisualEnroscada(dt); return; }   // 30/10/2026"""),
# fim do caminho normal do AtualizarVisual
("""            lineObj.SetPositions(linePts);
            if (LinhaPx > 0f) LarguraNaTela();
            if (tail) rabiola.Update(dt, position + nose * (-0.45f * ESCALA));
        }

        /// <summary>29/10/2026 (item 6): largura ao longo da linha""",
"""            lineObj.SetPositions(linePts);
            if (LinhaPx > 0f) LarguraNaTela();
            if (tail) rabiola.Update(dt, position + nose * (-0.45f * ESCALA));
            GuardarVista();   // 18/11/2026 (T2)
        }

        // ------------------------------------------------------------ 18/11/2026 (T2): pipa suave entre os passos fixos
        // Eduardo (vídeo 18/11): "jogabilidade ... tá todo travado". A física da pipa roda em passos fixos de 1/60 s (Jogo.PassoFixo);
        // com o jogo a 35–45 fps o quadro tinha 1 ou 2 passos, alternando, e a pipa (e a câmera, que a segue) andava aos trancos.
        // A pipa do jogador passa a ser MOSTRADA entre os dois últimos passos (Jogo chama Apresentar com a fração do passo seguinte);
        // a física, o combate e a linha usada no corte continuam nos passos fixos, iguais.
        bool vistaOk; int vistaPassos;
        Vector3 vistaPosAnt, vistaPosAtu; Quaternion vistaRotAnt, vistaRotAtu;
        readonly Vector3[] vistaPtsAnt = new Vector3[33], vistaPtsAtu = new Vector3[33], vistaPts = new Vector3[33];
        /// <summary>Onde a pipa aparece neste quadro (interpolada entre os passos fixos); sem suavização = <see cref="position"/>.</summary>
        public Vector3 PosicaoVista { get; private set; }

        void GuardarVista()
        {
            if (vistaPassos == 0) { vistaPosAnt = position; vistaRotAnt = kiteMesh.rotation; System.Array.Copy(linePts, vistaPtsAnt, 33); }
            else { vistaPosAnt = vistaPosAtu; vistaRotAnt = vistaRotAtu; System.Array.Copy(vistaPtsAtu, vistaPtsAnt, 33); }
            vistaPosAtu = position; vistaRotAtu = kiteMesh.rotation; System.Array.Copy(linePts, vistaPtsAtu, 33);
            vistaPassos++; vistaOk = true;
        }

        /// <summary>
        /// 18/11/2026 (T2): mostra a pipa (corpo, linha e rabiola) na fração <paramref name="alfa"/> (0..1) entre o passo fixo anterior e
        /// o último. Chamado pelo Jogo uma vez por quadro, depois dos passos fixos, só para a pipa do jogador.
        /// </summary>
        public void Apresentar(float alfa)
        {
            PosicaoVista = position;
            if (!vistaOk || !Active || kiteMesh == null) { if (!Active) vistaPassos = 0; return; }
            alfa = Mathf.Clamp01(alfa);
            PosicaoVista = Vector3.LerpUnclamped(vistaPosAnt, vistaPosAtu, alfa);
            kiteMesh.SetPositionAndRotation(PosicaoVista, Quaternion.Slerp(vistaRotAnt, vistaRotAtu, alfa));
            for (int i = 0; i < 33; i++) vistaPts[i] = Vector3.LerpUnclamped(vistaPtsAnt[i], vistaPtsAtu[i], alfa);
            lineObj.SetPositions(vistaPts);
            if (tail) rabiola.Deslocar(PosicaoVista - position);
        }

        /// <summary>29/10/2026 (item 6): largura ao longo da linha"""),
# Rabiola: deslocar o desenho junto com a pipa suavizada
("""        /// <summary>A rabiola volta a ficar solta.</summary>
        public void Soltar() => presoIdx = -1;""",
"""        /// <summary>A rabiola volta a ficar solta.</summary>
        public void Soltar() => presoIdx = -1;
        /// <summary>18/11/2026 (T2): desenha a rabiola deslocada (a pipa do jogador é mostrada entre dois passos fixos; a física não muda).</summary>
        public void Deslocar(Vector3 delta)
        {
            if (longe || !visivel) return;
            for (int i = 0; i < n; i++) obj.SetPosition(i, points[i] + delta);
            for (int i = 1; i < n; i++) bows[i - 1].position = points[i] + delta;
        }"""),
]
jogo = [
("""            if (steps == MAX_STEPS) accumulator = 0f;

            var ks = pipa.state;
            Vector3? focus = ks == EstadoPipa.Voando || ks == EstadoPipa.Caida || ks == EstadoPipa.Cortada ? pipa.position : (Vector3?)null;""",
"""            if (steps == MAX_STEPS) accumulator = 0f;
            pipa.Apresentar(accumulator / FIXED_DT);   // 18/11/2026 (T2, "tá todo travado"): pipa suave entre os passos fixos

            var ks = pipa.state;
            Vector3? focus = ks == EstadoPipa.Voando || ks == EstadoPipa.Caida || ks == EstadoPipa.Cortada ? pipa.PosicaoVista : (Vector3?)null;   // 18/11 (T2): a câmera segue a pipa que se vê"""),
]
saidas = [trocar('Pipa.cs', pipa), trocar('Jogo.cs', jogo)]
if '--seco' in sys.argv: print('ok (seco)'); sys.exit(0)
for p, t in saidas: io.open(p, 'w', encoding='utf-8', newline='').write(t)
print('aplicado')
