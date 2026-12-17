TROCAS = [
# Contato novo
("""            bool topPode = top.canCutLines && baixo.canBeCut, baixoPode = baixo.canCutLines && top.canBeCut;
            if (!MesmaAltura(top, baixo)) topPode = baixoPode = false;   // 22/11/2026 (T25): alturas diferentes = só se roçam
            if (!AcimaDoMinimo(top, baixo, Aj)) topPode = baixoPode = false;   // 06/12/2026 (item 4): abaixo de 30 m de linha não corta
            if (!topPode && !baixoPode) { eventos.Add(new Evento { corte = false }); return; }
            float sTop = Forca(top, true), sBaixo = Forca(baixo, false);
            bool topGanha = topPode && (!baixoPode || sTop >= sBaixo);
            var w = topGanha ? top : baixo; var l = topGanha ? baixo : top;
            float fW = topGanha ? fTop : fBaixo, fL = topGanha ? fBaixo : fTop;
            if (!PodeSerrar(w)) { eventos.Add(new Evento { corte = false }); return; }
            // velocidade da linha de uma passando na outra: cada linha corre na sua direção (puxar/dar linha) e o nó escorrega
            float vRel = (top.lineRate * tTop - baixo.lineRate * tBaixo).magnitude + Mathf.Abs(deslize)
                + velAtritoBase * 0.5f * (Mathf.Clamp01(top.taut) + Mathf.Clamp01(baixo.taut));
            float dif = difMinima + Mathf.Max(0f, (topGanha ? sTop - sBaixo : sBaixo - sTop));
            l.lineWear += dt * taxaDesgaste * vRel * dif / Mathf.Max(0.1f, l.lineStrength);
            if (l.lineWear >= 1f) Arrebentar(top, baixo, topGanha, fTop, fBaixo, ponto, false);
            else eventos.Add(new Evento { corte = false });
        }""","""            bool topPode = Corta(top, baixo), baixoPode = Corta(baixo, top);
            if (!MesmaAltura(top, baixo)) topPode = baixoPode = false;   // 22/11/2026 (T25): alturas diferentes = só se roçam
            if (!AcimaDoMinimo(top, baixo, Aj)) topPode = baixoPode = false;   // 06/12/2026 (item 4): abaixo de 30 m de linha não corta
            if (!topPode && !baixoPode) { eventos.Add(new Evento { corte = false }); return; }
            // 07/12/2026 (reformulação do combate, itens 5 e 6): desgaste SIMÉTRICO e sem sorteio — cada linha gasta a outra pelos
            // puxões de quem a puxa (CorteLinhaCalculo: nível de cada uma, tensão, ângulo do cruzamento, velocidade) e um atrito pequeno
            // enquanto se tocam. Ninguém ganha por estar por cima; quem chega a 1 primeiro arrebenta no ponto do contato.
            float sen = Vector3.Cross(tTop, tBaixo).magnitude;
            if (topPode) Desgastar(dt, top, baixo, sen, deslize);
            if (baixoPode) Desgastar(dt, baixo, top, sen, deslize);
            bool cortaBaixo = topPode && baixo.lineWear >= 1f, cortaTop = baixoPode && top.lineWear >= 1f;
            if (cortaBaixo || cortaTop)
            {
                bool topGanha = cortaBaixo && (!cortaTop || baixo.lineWear >= top.lineWear);
                Arrebentar(top, baixo, topGanha, fTop, fBaixo, ponto, false);
            }
            else eventos.Add(new Evento { corte = false });
        }

        // ------------------------------------------------ 07/12/2026: corte por nível, puxões e habilidade (sem sorteio)
        CorteLinhaCalculo.Parametros PC => Aj.combate ?? (Aj.combate = new CorteLinhaCalculo.Parametros());
        /// <summary>07/12/2026: <paramref name="a"/> pode cortar <paramref name="d"/>: as permissões de sempre (quem tem canCutLines corta
        /// quem tem canBeCut; molecada entre si, as duas cortáveis) e o nível — corta no máximo 2 níveis acima do seu.</summary>
        bool Corta(Pipa a, Pipa d)
        {
            if (!d.canBeCut) return false;
            bool permite = a.canCutLines || (a.canBeCut && !d.canCutLines);
            return permite && CorteLinhaCalculo.PodeCortar(a.nivelLinha, d.nivelLinha, PC);
        }
        readonly Dictionary<Pipa, int> puxoesVistos = new Dictionary<Pipa, int>();
        readonly Dictionary<Pipa, int> puxoesNovos = new Dictionary<Pipa, int>();
        readonly Dictionary<Pipa, float> ritmoNpc = new Dictionary<Pipa, float>();
        /// <summary>07/12/2026: puxões feitos desde o passo anterior por cada pipa (contador da própria pipa; os de fora do contato não
        /// guardam crédito: só valem os do passo em que as linhas se tocam).</summary>
        void ContarPuxoes(Pipa[] kites)
        {
            puxoesNovos.Clear();
            foreach (var k in kites)
            {
                if (k == null) continue;
                int t = k.puxoesCombate;
                int antes = puxoesVistos.TryGetValue(k, out var v) ? v : t;
                puxoesVistos[k] = t;
                if (t > antes) puxoesNovos[k] = t - antes;
            }
        }
        /// <summary>Puxões de <paramref name="a"/> que contam agora (uma vez por passo). Criança: o ritmo fixo dela na disputa
        /// (<see cref="Pipa.frequenciaPuxoes"/>), acumulado só enquanto as linhas se tocam. Recolhendo: a linha correndo no
        /// carretel conta como <see cref="AjustesCorteLinha.recolherPuxoesPorSeg"/> puxões por segundo.</summary>
        int PuxoesAgora(float dt, Pipa a)
        {
            int n = puxoesNovos.TryGetValue(a, out var x) ? x : 0;
            puxoesNovos.Remove(a);
            float por = 0f;
            if (a.leve && a.frequenciaPuxoes > 0f && a.state == EstadoPipa.Voando) por += a.frequenciaPuxoes;
            if (a.state == EstadoPipa.Recolhendo) por += Mathf.Max(0f, Aj.recolherPuxoesPorSeg);
            if (por > 0f)
            {
                float acc = (ritmoNpc.TryGetValue(a, out var r) ? r : 0f) + por * dt;
                int m = Mathf.FloorToInt(acc);
                ritmoNpc[a] = acc - m; n += m;
            }
            return n;
        }
        /// <summary>07/12/2026: <paramref name="a"/> gasta a linha de <paramref name="d"/>: puxões × desgaste por puxão + atrito passivo.</summary>
        void Desgastar(float dt, Pipa a, Pipa d, float sen, float deslize)
        {
            var pc = PC; var ajc = Aj;
            float tens = 0.5f * (Mathf.Clamp01(a.taut) + Mathf.Clamp01(d.taut));
            float vPux = ajc.puxaoMetros / Mathf.Max(0.02f, ajc.puxaoDuracao) + Mathf.Abs(deslize);
            int n = PuxoesAgora(dt, a);
            float w = 0f;
            if (n > 0) w += n * CorteLinhaCalculo.DesgastePuxao(a.nivelLinha, d.nivelLinha, tens, sen, vPux, pc);
            if (PodeSerrar(a)) w += CorteLinhaCalculo.DesgastePassivo(dt, a.nivelLinha, d.nivelLinha, tens, sen, pc);
            if (w > 0f) { d.lineWear += w; d.desgasteRecebidoDe = a; }
        }"""),
# Contar puxões no início do Update
("""            PM_Pares.Begin();
            PassoCruzados(dt);""","""            ContarPuxoes(kites);   // 07/12/2026: puxões do passo (o desgaste só usa os do contato)
            PM_Pares.Begin();
            PassoCruzados(dt);"""),
# recuperação pela conta nova
("""                if (kite != null && kite.Active && !contatos.Contains(kite)) kite.lineWear = Mathf.Max(0f, kite.lineWear - dt * recuperaDesgaste);""","""                if (kite != null && kite.Active && !contatos.Contains(kite)) kite.lineWear = CorteLinhaCalculo.Recuperar(kite.lineWear, dt, PC);"""),
# sem sorteio de enganche
("""            bool engancha = l == top && chanceEnganche > 0f && Random.value < chanceEnganche;
            if (engancha) l.PermitirEnganche(Random.Range(tempoEngancheMin, Mathf.Max(tempoEngancheMin, tempoEngancheMax)));""","""            // 07/12/2026 (reformulação, item 5: nada sorteado): a cortada sempre avoa; pegá-la no ar é enroscar a linha nela (item 9)
            bool engancha = false;"""),
# Forcar por desgaste
("""            bool topPode = top.canCutLines && baixo.canBeCut, baixoPode = baixo.canCutLines && top.canBeCut;
            float sTop = Forca(top, true), sBaixo = Forca(baixo, false);
            bool topGanha;
            if (topPode || baixoPode) topGanha = topPode && (!baixoPode || sTop >= sBaixo);
            else topGanha = sTop >= sBaixo;   // as duas podem ser cortadas e nenhuma corta: a mais forte (por cima no empate) fica
            Arrebentar(top, baixo, topGanha, c.fTop, c.fBaixo, c.ponto, true);""","""            // 07/12/2026 (item 5): sem vantagem de cima nem sorteio — perde a linha mais gasta (desempate: a de nível menor; depois a
            // que puxou menos nesta disputa). Quem não pode ser cortada por nível não perde.
            bool topPode = Corta(top, baixo), baixoPode = Corta(baixo, top);
            if (!topPode && !baixoPode) { if (baixo.EngateEm == top) baixo.SoltarEngate(); TirarCruz(c); SaidasSemCorte++; return; }
            bool topGanha;
            if (topPode != baixoPode) topGanha = topPode;
            else if (!Mathf.Approximately(top.lineWear, baixo.lineWear)) topGanha = baixo.lineWear > top.lineWear;
            else if (top.nivelLinha != baixo.nivelLinha) topGanha = top.nivelLinha > baixo.nivelLinha;
            else topGanha = top.puxoesCombate >= baixo.puxoesCombate;
            Arrebentar(top, baixo, topGanha, c.fTop, c.fBaixo, c.ponto, true);"""),
# sem corte por tempo curto/recolher: o recolher já desgasta
("""                bool recolhendo = top.state == EstadoPipa.Recolhendo || baixo.state == EstadoPipa.Recolhendo;
                if ((aj.cortarAoRecolher && recolhendo) || c.t >= TempoMax) { Forcar(c); continue; }""","""                // 07/12/2026 (item 5): o cruzamento NÃO corta mais sozinho em 4 s nem na hora de recolher — recolher desgasta (PuxoesAgora)
                // e os puxões decidem. O tempo máximo fica só como trava de segurança (≥ tempoMaxSeguranca), decidida pelo desgaste.
                if (c.t >= Mathf.Max(TempoMax, aj.tempoMaxSeguranca)) { Forcar(c); continue; }"""),
]
