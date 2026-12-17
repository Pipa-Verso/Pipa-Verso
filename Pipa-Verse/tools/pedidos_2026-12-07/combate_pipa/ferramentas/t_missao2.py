TROCAS = [
("""            combate.ParProgramado = ParDoCorte;   // 06/12/2026 (item 4): o corte agendado passa pelo limite de cruzamentos entre crianças
""","""            combate.ParProgramado = ParDoCorte;   // 06/12/2026 (item 4): o corte agendado passa pelo limite de cruzamentos entre crianças
            // 07/12/2026 (reformulação do combate): o par do corte agendado é calculado SÓ no combateCorte (antes as duas instâncias
            // gastavam a mesma linha no mesmo passo: desgaste em dobro)
            combate.IgnorarPar = ParDoCorte;
"""),
("""            if (!cortou && corte.t > 14f && combateCorte.MesmaAltura(pc, pv) && CombateLinha.AcimaDoMinimo(pc, pv))""","""            // 07/12/2026 (item 6): a linha só cede no roteiro se o nível do cortador alcança o da vítima (até 2 acima)
            if (!cortou && corte.t > 14f && combateCorte.MesmaAltura(pc, pv) && CombateLinha.AcimaDoMinimo(pc, pv)
                && CorteLinhaCalculo.PodeCortar(pc.nivelLinha, pv.nivelLinha, AjustesCorteLinha.Atual.combate ?? new CorteLinhaCalculo.Parametros()))"""),
("""                if (emc && !e.emCruz) e.serra = Random.value < AjustesCorteLinha.Atual.chanceCriancaSerrar;""","""                // 07/12/2026 (reformulação, item 5: nada sorteado): no contato a criança sempre puxa, no ritmo fixo dela (Pipa.frequenciaPuxoes)
                if (emc && !e.emCruz) e.serra = true;"""),
("""            return combatentes.ToArray();
        }
        readonly List<Pipa> combatentes = new List<Pipa>();""","""            // 07/12/2026 (item 18, desempenho): era ToArray() a cada passo (lixo 60×/s); agora o vetor só muda quando muda a quantidade
            if (combatentesArr.Length != combatentes.Count) combatentesArr = new Pipa[combatentes.Count];
            combatentes.CopyTo(combatentesArr);
            return combatentesArr;
        }
        readonly List<Pipa> combatentes = new List<Pipa>();
        Pipa[] combatentesArr = new Pipa[0];"""),
]
