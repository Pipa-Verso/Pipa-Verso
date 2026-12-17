import sys
p = sys.argv[1]
s = open(p, encoding='utf-8').read()


def rep(a, b):
    global s
    assert s.count(a) == 1, a[:80]
    s = s.replace(a, b)


rep('''        /// <summary>Medição: plantas carregadas e desenhadas na última câmera.</summary>
        public int Carregadas { get; private set; }
        public static int UltDesenhadas;
''', '''        /// <summary>Medição: plantas carregadas e desenhadas na última câmera.</summary>
        public int Carregadas { get; private set; }
        public static int UltDesenhadas;

        /// <summary>
        /// 12/11/2026 (agente o12h, aprovado pelo Eduardo: "plantas mais leves, vale para todos os PCs"): nenhum nível com mais
        /// triângulos do que isto é desenhado; a planta usa o primeiro nível do próprio LODGroup que cabe (arbustos e vincas:
        /// LOD0 de 101–126 mil e LOD1 de 48–82 mil saem, fica o LOD2 de 9,5–13,6 mil, que ainda é a planta modelada de perto;
        /// o LOD3 é cartão de 8 tri e continua só de longe). A distância em que a planta some não muda. Tipos em que nenhum
        /// nível cabe ficam como estavam. No código (não nos dados) para valer em todos os PCs e nas cenas do streaming.
        /// </summary>
        public const int LimiteTriPorPlanta = 15000;
        /// <summary>Só para medir antes × depois no Play (tools/ue/rs/o12h_medir.cs): true = todos os níveis, como antes. No jogo fica false.</summary>
        public static bool ModoAntigo;
        /// <summary>Medição: triângulos das plantas mandados na última câmera do jogo (passe principal e sombra).</summary>
        public static long UltTriangulos, UltTriangulosSombra;
        int[] nivelMinimo;   // por tipo: primeiro nível com até LimiteTriPorPlanta triângulos
        long[][] triNivel;   // por tipo e nível: triângulos da planta inteira (todas as partes)
        long[][][] triParte; // por tipo, nível e parte: triângulos (medição)
''')
rep('''            celulas.AddRange(mapa.Values);
            alturas = alt.ToArray();
        }
''', '''            celulas.AddRange(mapa.Values);
            alturas = alt.ToArray();
            nivelMinimo = new int[T]; triNivel = new long[T][]; triParte = new long[T][][];
            for (int t = 0; t < T; t++)
            {
                int nN = Tipos[t].Niveis?.Length ?? 0; triNivel[t] = new long[nN];
                for (int l = 0; l < nN; l++)
                    foreach (var pt in Tipos[t].Niveis[l].Partes ?? new Parte[0])
                        if (pt?.Malha != null) for (int sm = 0; sm < pt.Malha.subMeshCount; sm++) triNivel[t][l] += (long)pt.Malha.GetIndexCount(sm) / 3;
                triParte[t] = new long[nN][];
                for (int l = 0; l < nN; l++)
                {
                    var ps = Tipos[t].Niveis[l].Partes ?? new Parte[0]; triParte[t][l] = new long[ps.Length];
                    for (int pp = 0; pp < ps.Length; pp++)
                        if (ps[pp]?.Malha != null) for (int sm = 0; sm < ps[pp].Malha.subMeshCount; sm++) triParte[t][l][pp] += (long)ps[pp].Malha.GetIndexCount(sm) / 3;
                }
                int min = 0; while (min < nN && triNivel[t][min] > LimiteTriPorPlanta) min++;
                nivelMinimo[t] = min < nN ? min : 0;
            }
        }
''')
rep('''            int T = Tipos.Length, desenhadas = 0;''', '''            int T = Tipos.Length, desenhadas = 0; long tri = 0, triS = 0;
            bool leve = !ModoAntigo && nivelMinimo != null && nivelMinimo.Length == T;''')
rep('''                        if (l >= niveis.Length) continue;   // menor que o último nível: some (como o LODGroup)
                        var ps = niveis[l].Partes; desenhadas++;''', '''                        if (l >= niveis.Length) continue;   // menor que o último nível: some (como o LODGroup)
                        if (leve && l < nivelMinimo[t]) l = nivelMinimo[t];   // o12h: nível pesado demais -> o primeiro que cabe
                        var ps = niveis[l].Partes; desenhadas++;''')
rep('''                            bool sombra = ps[p].Sombra && !(pequenasSemSombra && diagParte[t][l][p] * it.esc < 1.5f);''', '''                            bool sombra = ps[p].Sombra && !(pequenasSemSombra && diagParte[t][l][p] * it.esc < 1.5f);
                            long tp = triParte[t][l][p]; tri += tp; if (sombra) triS += tp;''')
rep('''            UltDesenhadas = desenhadas;''', '''            UltDesenhadas = desenhadas;
            if (cam.cameraType == CameraType.Game) { UltTriangulos = tri; UltTriangulosSombra = triS; }''')
open(p, 'w', encoding='utf-8').write(s)
print('ok')
