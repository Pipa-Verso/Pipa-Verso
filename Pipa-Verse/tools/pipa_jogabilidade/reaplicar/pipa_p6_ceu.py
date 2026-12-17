import sys, os
os.chdir(sys.argv[1])
def patch(arq, pares):
    s = open(arq, encoding='utf-8').read()
    for old, new in pares:
        if s.count(old) != 1: sys.exit(f"ERRO {arq} {s.count(old)}x: {old[:80]!r}")
        s = s.replace(old, new)
    open(arq, 'w', encoding='utf-8').write(s); print("ok", arq)
patch('Rival.cs', [
('''        public Vector3 hand;
        public bool contact;''',
'''        public Vector3 hand;
        public bool contact;
        /// <summary>30/10/2026: sem lugar no céu ainda (o Missao está calculando) ou sem nenhum lugar livre de prédio, árvore, poste e
        /// fio: não solta a pipa (fica olhando). Soltava num lugar sorteado e enroscava na fiação logo na subida.</summary>
        public bool esperarCeu;'''),
('''            if (!k.InWorld)
            {
                if (timer >= relaunchAt)''',
'''            if (esperarCeu)
            {
                if (k.Active) k.Guardar();
                if (!model.Ocupado) model.Tocar("idle");
                relaunchAt = timer + 0.5f;
                return;
            }
            if (!k.InWorld)
            {
                if (timer >= relaunchAt)'''),
])
patch('Missao.cs', [
('''                if (!p.PosicaoMaoDireita(out var mao)) mao = pos + Vector3.up * 1.3f;
                kite.Lancar(mao);''',
'''                bot.esperarCeu = true;   // 30/10/2026: só solta a pipa quando o PlanejarCeu der o lugar dela (livre de poste e fio)'''),
('''                var b = praca_[k].bot; b.alcance = al[k]; b.altura = at[k]; b.desvio = de[k];
                b.fase = EspacoPipas.FaseOnda(EspacoPipas.Alvo(pipasNoCeu[k].mao, aFavor, al[k], at[k], de[k]), aFavor);''',
'''                var b = praca_[k].bot; b.alcance = al[k]; b.altura = at[k]; b.desvio = de[k];
                var lugar = EspacoPipas.Alvo(pipasNoCeu[k].mao, aFavor, al[k], at[k], de[k]);
                b.fase = EspacoPipas.FaseOnda(lugar, aFavor);
                // 30/10/2026: lugar com prédio, árvore, poste ou fio no caminho da linha: essa criança não empina (enroscaria na subida)
                b.esperarCeu = !EspacoPipas.CeuLivre(pipasNoCeu[k].mao, lugar);
                if (b.esperarCeu) semCeu++;'''),
('''            var planos = new List<EspacoPipas.Plano>();''', '''            var planos = new List<EspacoPipas.Plano>(); int semCeu = 0;'''),
('''            Debug.Log($"[Missao] céu de {n} pipas pronto em {Time.realtimeSinceStartup - t0:0.0} s");''',
'''            Debug.Log($"[Missao] céu de {n} pipas pronto em {Time.realtimeSinceStartup - t0:0.0} s; {semCeu} sem céu livre (não empinam)");'''),
])
