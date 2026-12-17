# 11/11/2026 (2A): JogoReu.cs (cópia em tools/reu/unity) — pinça/canal/mão esquerda pelos ossos dos dedos e clipes pela poseFixa
p = 'D:/Pipa Verse/Pipa-Verse/tools/reu/unity/Scripts/JogoReu.cs'
raw = open(p, 'rb').read().decode('utf-8'); crlf = '\r\n' in raw; s = raw.replace('\r\n', '\n')

def rep(a, b):
    global s
    assert s.count(a) == 1, (a[:70], s.count(a)); s = s.replace(a, b)

i = s.index("        /// <summary>O osso da mão de onde a linha sai"); j = s.index("        /// <summary>Encaixe da animação do 2B")
s = s[:i] + '''        /// <summary>
        /// De onde a linha sai na mão direita (animação aprovada do 2B): girando/arremessando = a PINÇA polegar–indicador (meio entre as
        /// pontas do polegar e do indicador); puxando/recolhendo = o CANAL da mão fechada (entre a mão e a base do dedo médio).
        /// Sem os ossos dos dedos: o ponto do 2B no espaço do osso (<see cref="ConfigReu.pincaDireitaLocal"/>…); sem nada, a mão.
        /// </summary>
        Vector3 MaoDoReu()
        {
            var f = reu != null ? reu.Fisica : null;
            bool canal = f != null && (f.Fase == FaseReu.Puxar || f.Fase == FaseReu.Recolher);
            return PontoMao(false, canal);
        }

        /// <summary>A meada na mão esquerda (canal da mão esquerda fechada).</summary>
        Vector3 MaoEsqDoReu() => PontoMao(true, true);

        Vector3 PontoMao(bool esquerda, bool canal)
        {
            var per = jogador != null ? jogador.personagem : null;
            var an = per != null ? per.Animator : null;
            if (an != null && an.isHuman)
            {
                var mao = an.GetBoneTransform(esquerda ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
                if (mao != null)
                {
                    if (!canal)
                    {
                        var pol = an.GetBoneTransform(esquerda ? HumanBodyBones.LeftThumbDistal : HumanBodyBones.RightThumbDistal);
                        var ind = an.GetBoneTransform(esquerda ? HumanBodyBones.LeftIndexDistal : HumanBodyBones.RightIndexDistal);
                        if (pol != null && ind != null) return (pol.position + ind.position) * 0.5f;
                    }
                    else
                    {
                        var med = an.GetBoneTransform(esquerda ? HumanBodyBones.LeftMiddleProximal : HumanBodyBones.RightMiddleProximal);
                        if (med != null) return Vector3.Lerp(mao.position, med.position, 0.85f);
                    }
                    var c = CfgReu;
                    return mao.TransformPoint(esquerda ? (canal ? c.meadaEsquerdaLocal : c.canalEsquerdaLocal) : (canal ? c.canalDireitaLocal : c.pincaDireitaLocal));
                }
            }
            if (per != null)
            {
                if (!esquerda && per.MaoDireita != null) return per.MaoDireita.position;
                var t = Tri.Achar(per.transform, esquerda ? "LeftHand" : CfgReu.ossoMao);
                if (t != null) return t.position;
            }
            var p = jogador.PosicaoMao();
            return esquerda ? p - Tri.Direita(jogador.facing) * 0.5f : p;
        }

        /// <summary>A poseFixa que o réu pôs no jogador (para devolver só a nossa).</summary>
        string reuPose;

''' + s[j:]
rep("""            var clipe = CfgReu.Clipe(f);
            var per = jogador != null ? jogador.personagem : null;
            if (!string.IsNullOrEmpty(clipe) && per != null && per.Tem(clipe)) per.Tocar(clipe);""",
    """            // o Jogador.Animar toca parado/andar todo quadro e passaria por cima de um Personagem.Tocar solto: o clipe vai pela poseFixa,
            // que o Animar respeita (como as cenas de loja). Fase sem clipe (Voo, Enroscou) = continua o anterior (o reu_arremessar).
            var clipe = CfgReu.Clipe(f);
            var per = jogador != null ? jogador.personagem : null;
            if (f == FaseReu.Nenhuma) { if (jogador != null && reuPose != null && jogador.poseFixa == reuPose) jogador.poseFixa = null; reuPose = null; }
            else if (!string.IsNullOrEmpty(clipe) && per != null && per.Tem(clipe)) { jogador.poseFixa = clipe; reuPose = clipe; }""")
rep("""                reu.pes = () => jogador.Posicao;""", """                reu.pes = () => jogador.Posicao;
                reu.maoEsq = MaoEsqDoReu;""")
rep("""            f.Comecar(MaoDoReu(), jogador.Posicao);""", """            f.MaoEsquerda = MaoEsqDoReu();
            f.Comecar(MaoDoReu(), jogador.Posicao);""")
open(p, 'wb').write((s.replace('\n', '\r\n') if crlf else s).encode('utf-8'))
print('ok')
