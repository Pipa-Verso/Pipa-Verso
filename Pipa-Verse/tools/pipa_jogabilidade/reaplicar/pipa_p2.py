import sys, os
os.chdir(sys.argv[1])
def patch(arq, pares):
    s = open(arq, encoding='utf-8').read()
    for old, new in pares:
        n = s.count(old)
        if n != 1: sys.exit(f"ERRO {arq} {n}x: {old[:90]!r}")
        s = s.replace(old, new)
    open(arq, 'w', encoding='utf-8').write(s)
    print("ok", arq)

# ---------------- Entrada: F segurado
patch('Entrada.cs', [
('''            /// <summary>Z: pegar / largar o skate e pegar / soltar a bike para empurrar (16/10)</summary>
            public bool pegarSkate;''',
'''            /// <summary>Z: pegar / largar o skate e pegar / soltar a bike para empurrar (16/10)</summary>
            public bool pegarSkate;
            /// <summary>30/10/2026: F (X do controle, botão da pipa no toque) SEGURADO — a linha só é recolhida enquanto ele está apertado.</summary>
            public bool kiteHeld;'''),
('''            bool run = false, jump = false, kiteToggle = false, cameraToggle = false, mapToggle = false, pull = false, release = false, reel = false, interact = false, inventory = false, pegarSkate = false;''',
'''            bool run = false, jump = false, kiteToggle = false, cameraToggle = false, mapToggle = false, pull = false, release = false, reel = false, interact = false, inventory = false, pegarSkate = false, kiteHeld = false;'''),
('''                kiteToggle = kb.fKey.wasPressedThisFrame;''',
'''                kiteToggle = kb.fKey.wasPressedThisFrame;
                kiteHeld = kb.fKey.isPressed;'''),
('''                kiteToggle |= padPressionado.Contains(2);''',
'''                kiteToggle |= padPressionado.Contains(2);
                kiteHeld |= pad.buttonWest.isPressed;'''),
('''                kiteToggle |= toquePressionado.Contains("pipa");''',
'''                kiteToggle |= toquePressionado.Contains("pipa");
                kiteHeld |= toqueSegurando.Contains("pipa");'''),
('''            a.pegarSkate = pegarSkate;''',
'''            a.pegarSkate = pegarSkate;
            a.kiteHeld = kiteHeld;'''),
])

# ---------------- Jogo: recolhe só com o F segurado; pipa enroscada
patch('Jogo.cs', [
('''                else if (pipa.Active) pipa.Recolher();
            }''',
'''                else if (pipa.Active) { pipa.Recolher(); recolhendoPeloF = true; }
            }
            // 30/10/2026 (Eduardo: "quando apertarmos F a linha só deve ser recolhida se ficar apertado F, se soltar a linha para até
            // onde ela foi recolhida"): soltou o F, a pipa para de vir e volta a voar com a linha do tamanho em que parou
            if (recolhendoPeloF && pipa.state == EstadoPipa.Recolhendo && !a.kiteHeld && !(RecolherSegurandoTeste ?? false)) pipa.PararRecolher();
            if (pipa.state != EstadoPipa.Recolhendo) recolhendoPeloF = false;'''),
('''        bool PertoDaPipa() =>''',
'''        bool recolhendoPeloF;
        /// <summary>Gancho de teste: true = o F está "segurado" (o teste não aperta tecla); nulo = vale o teclado.</summary>
        public static bool? RecolherSegurandoTeste;
        /// <summary>Última vez (Time.time) em que a pipa do jogador enroscada já foi tratada.</summary>
        float enroscouVisto = -999f;

        bool PertoDaPipa() =>'''),
('''            pipa.Update(dt, jogador.PosicaoMao(), controles);
            PM_PipaJogador.End();''',
'''            pipa.Update(dt, jogador.PosicaoMao(), controles);
            PM_PipaJogador.End();
            if (pipa.EnroscouEm > enroscouVisto) { enroscouVisto = pipa.EnroscouEm; AoEnroscarMinhaPipa(); }   // 30/10/2026: prendeu no poste/fio'''),
])

# ---------------- JogoEquipamento: perdeu a pipa no fio
patch('JogoEquipamento.cs', [
('''        void AtualizarPipaCaida()
        {''',
'''        /// <summary>
        /// 30/10/2026 (Eduardo: "se pegar a pipa ou a linha no poste elas devem ficar grudadas no poste e nos fios e o jogador perde a
        /// pipa"): a pipa ficou pendurada no poste/fio (Pipa.AoEnroscar) e não dá para buscar. Como a cortada que ninguém buscou, ela
        /// sai da bag e vai para a loja (onde pode ser recuperada).
        /// </summary>
        void AoEnroscarMinhaPipa()
        {
            pipaCaida = false;
            Equip.MandarParaLoja(estado.equip, Equip.PipaEquipada(estado.equip));
            estado.Salvar();
            AplicarPipaEquipada();
            hud.Toast("Sua pipa enroscou no fio e ficou lá! Você perdeu a pipa (ela foi para a loja).", "ruim", 4f);
            jogador.personagem?.Tocar("frustrado");
        }

        void AtualizarPipaCaida()
        {'''),
])

# ---------------- Rival: NPC que perdeu a pipa no fio fica frustrado antes de soltar outra
patch('Rival.cs', [
('''            if (!k.InWorld)
            {
                if (timer >= relaunchAt)''',
'''            // 30/10/2026: a pipa enroscou no poste/fio e ficou lá — ele lamenta um tempo antes de soltar outra
            if (!k.InWorld && Time.time - k.EnroscouEm < ESPERA_ENROSCOU)
            {
                if (model.Animacao != "frustrado") model.Tocar("frustrado");
                relaunchAt = timer + 1f;
                return;
            }
            if (!k.InWorld)
            {
                if (timer >= relaunchAt)'''),
('''        float timer, relaunchAt, pullUntil;''',
'''        float timer, relaunchAt, pullUntil;
        /// <summary>Segundos que o empinador fica sem pipa depois de perder a dele no poste/fio.</summary>
        const float ESPERA_ENROSCOU = 15f;'''),
])

# ---------------- Pedalar: subir na bike em menos de 1 s
patch('Pedalar.cs', [
('''        /// <summary>Montar: 46 quadros a 30 q/s; no quadro 0 o quadril está 0,22 m à esquerda e 0,33 m à frente da bike.</summary>
        const float Q_MONTAR = 45f;''',
'''        /// <summary>Montar: 46 quadros; no quadro 0 o quadril está 0,22 m à esquerda e 0,33 m à frente da bike.</summary>
        const float Q_MONTAR = 45f;
        /// <summary>30/10/2026 (Eduardo: "a subida na bike ta muito lenta ... o jogador precisa subir na bike em menos de 1 segundo"):
        /// o montar roda a 56 q/s (45 quadros em 0,80 s; era 30 q/s = 1,5 s). O descer continua a 30 q/s.</summary>
        const float Q_POR_S_MONTAR = 56f;'''),
('''                theta = Mathf.MoveTowards(theta, AlvoTheta(), Mathf.PI * 1.5f * dt);
                qMontar += 30f * dt;''',
'''                theta = Mathf.MoveTowards(theta, AlvoTheta(), Mathf.PI * 3f * dt);   // pedais na posição antes do fim do montar (0,8 s)
                qMontar += Q_POR_S_MONTAR * dt;'''),
])

# ---------------- textos do F
patch('HudUI.cs', [
('''W A S D (ou setas) giram a câmera · F recolhe\\n''', '''W A S D (ou setas) giram a câmera · segure F para recolher (soltou, para)\\n'''),
('''"A pipa caiu! Clique esq. ou Z puxa para relançar · F guarda"''', '''"A pipa caiu! Clique esq. ou Z puxa para relançar · segure F para recolher"'''),
])
patch('JogoCapitulo1.cs', [
('''"F  recolher a pipa — empinando não dá pra andar, e a missão continua a pé"''', '''"Segure F  recolher a pipa — empinando não dá pra andar, e a missão continua a pé"'''),
])
