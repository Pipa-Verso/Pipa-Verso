import sys
p = sys.argv[1]
s = open(p, encoding='utf-8').read()


def rep(a, b):
    global s
    assert s.count(a) == 1, a[:80]
    s = s.replace(a, b)


rep('''        long[][][] triParte; // por tipo, nível e parte: triângulos (medição)
''', '''        long[][][] triParte; // por tipo, nível e parte: triângulos (medição)
        // 13/11/2026 (o12h, low poly aprovado pelo Eduardo): por tipo, a planta low poly que troca todos os níveis menos o último
        Parte[] lowParte; long[] lowTri; float[] lowDiag; List<Matrix4x4>[][] lowBalde;
''')
rep('''                                if (pt?.Malha != null && pt.Malha.isReadable) pt.Malha.UploadMeshData(true);
#endif''', '''                                if (pt?.Malha != null && pt.Malha.isReadable) pt.Malha.UploadMeshData(true);
            if (lowParte != null)
                foreach (var lp in lowParte)
                    if (lp?.Malha != null && lp.Malha.isReadable) lp.Malha.UploadMeshData(true);
#endif''')
rep('''                int min = 0; while (min < nN && triNivel[t][min] > LimiteTriPorPlanta) min++;
                nivelMinimo[t] = min < nN ? min : 0;
            }
        }''', '''                int min = 0; while (min < nN && triNivel[t][min] > LimiteTriPorPlanta) min++;
                nivelMinimo[t] = min < nN ? min : 0;
            }
            PrepararLowPoly();
        }

        /// <summary>
        /// Para cada tipo com low poly em Resources/PlantasLowPoly (mesmo nome) e com 2 níveis ou mais: a parte low poly, na mesma
        /// posição local da 1ª parte do nível 0, com a mesma regra de sombra dela.
        /// </summary>
        void PrepararLowPoly()
        {
            int T = Tipos.Length;
            lowParte = new Parte[T]; lowTri = new long[T]; lowDiag = new float[T]; lowBalde = new List<Matrix4x4>[T][];
            var lista = PlantasLowPolyLista.Atual; if (lista == null) return;
            for (int t = 0; t < T; t++)
            {
                var tp = Tipos[t]; int nN = tp.Niveis?.Length ?? 0;
                if (nN < 2) continue;   // cópia do "médio" (só o cartão): fica como está
                var it = lista.Achar(tp.Nome); if (it == null) continue;
                var p0 = tp.Niveis[0].Partes != null && tp.Niveis[0].Partes.Length > 0 ? tp.Niveis[0].Partes[0] : null;
                var lp = new Parte { Malha = it.Malha, Materiais = it.Materiais, Sombra = p0 == null || p0.Sombra, Local = p0 != null ? p0.Local : Matrix4x4.identity };
                lowParte[t] = lp;
                for (int sm = 0; sm < it.Malha.subMeshCount; sm++) lowTri[t] += (long)it.Malha.GetIndexCount(sm) / 3;
                lowDiag[t] = Transformar(lp.Local, it.Malha.bounds).size.magnitude;
                lowBalde[t] = new[] { new List<Matrix4x4>(256), new List<Matrix4x4>(256) };
            }
        }''')
rep('''                        if (leve && l < nivelMinimo[t]) l = nivelMinimo[t];   // o12h: nível pesado demais -> o primeiro que cabe
                        var ps = niveis[l].Partes; desenhadas++;''', '''                        if (leve && lowParte != null && lowParte[t] != null && l < niveis.Length - 1)
                        {   // o12h 13/11: low poly no lugar de todos os níveis menos o cartão de longe
                            var lp = lowParte[t]; desenhadas++;
                            bool sb = lp.Sombra && !(pequenasSemSombra && lowDiag[t] * it.esc < 1.5f);
                            tri += lowTri[t]; if (sb) triS += lowTri[t];
                            lowBalde[t][sb ? 1 : 0].Add(lp.Local == Matrix4x4.identity ? it.m : it.m * lp.Local);
                            continue;
                        }
                        if (leve && l < nivelMinimo[t]) l = nivelMinimo[t];   // o12h: nível pesado demais -> o primeiro que cabe
                        var ps = niveis[l].Partes; desenhadas++;''')
rep('''                            Enviar(cam, Tipos[t].Niveis[l].Partes[p], b, s == 1, lim);
                            b.Clear();
                        }''', '''                            Enviar(cam, Tipos[t].Niveis[l].Partes[p], b, s == 1, lim);
                            b.Clear();
                        }
            if (lowBalde != null)
                for (int t = 0; t < T && t < lowBalde.Length; t++)
                    if (lowBalde[t] != null)
                        for (int s = 0; s < 2; s++)
                        {
                            var b = lowBalde[t][s]; if (b.Count == 0) continue;
                            Enviar(cam, lowParte[t], b, s == 1, lim);
                            b.Clear();
                        }''')
rep('''        /// <summary>Só para medir antes × depois no Play (tools/ue/rs/o12h_medir.cs): true = todos os níveis, como antes. No jogo fica false.</summary>''',
    '''        /// <summary>Só para medir antes × depois no Play (tools/ue/rs/o12h_medir.cs): true = todos os níveis originais, como antes (sem o
        /// limite de triângulos e sem o low poly de Resources/PlantasLowPoly). No jogo fica false.</summary>''')
open(p, 'w', encoding='utf-8').write(s)
print('ok')
