import sys
p = sys.argv[1]
s = open(p, encoding='utf-8').read()


def rep(a, b):
    global s
    assert s.count(a) == 1, a[:80]
    s = s.replace(a, b)


rep('''        public bool Colisores = true;
        public float RaioTronco = 0.35f;
        public float AlturaTronco = 3.5f;
''', '''        public bool Colisores = true;
        public float RaioTronco = 0.35f;
        public float AlturaTronco = 3.5f;

        /// <summary>
        /// 12/11/2026 (agente o12h, aprovado pelo Eduardo: "árvores mais leves, vale para todos os PCs"): a árvore CHEIA (~3,5 mil tri)
        /// só aparece até esta distância, medida árvore a árvore (não pela caixa da célula de 120 m). Daí até
        /// <see cref="DistanciaImpostor"/> vai a versão decimada <see cref="Modelo.Longe"/> (567–717 tri) e, depois, o cartão.
        /// Antes, na cena, DistanciaPerto = DistanciaImpostor = 160 m e a decimada nunca aparecia. Fica no código (não na cena)
        /// para valer em todos os PCs; o efetivo é o menor entre isto e <see cref="DistanciaPerto"/>.
        /// </summary>
        public const float DistanciaCheia = 55f;
        /// <summary>
        /// Só para medir antes × depois no Play (tools/ue/rs/o12h_medir.cs): true = desenha como antes do o12h (cheia até
        /// DistanciaPerto pela célula, sub-bosque com a árvore cheia). No jogo fica sempre false.
        /// </summary>
        public static bool ModoAntigo;
        /// <summary>Medição (última câmera do jogo): triângulos mandados pela floresta no passe principal e no da sombra, e quantas árvores de cada jeito.</summary>
        public static long UltTriangulos, UltTriangulosSombra;
        /// <summary>Medição: árvores desenhadas cheias, decimadas e em cartão na última câmera do jogo.</summary>
        public static int UltCheias, UltDecimadas, UltCartoes;
''')
rep('''        List<Celula> celulas;
        readonly Plane[] planos = new Plane[6];''', '''        List<Celula> celulas;
        // Decimada e cartão efetivos por modelo: o sub-bosque (modelos 9–11, SoPerto) não tem Longe na cena, mas usa a MESMA malha
        // cheia e os MESMOS materiais de um modelo de árvore (9 = 4, 10 = 2, 11 = 5); pega a decimada/cartão dele (o12h, 12/11/2026).
        Mesh[] longeEf, cartaoEf; Material[] cartaoMatEf;
        readonly Dictionary<Mesh, long> triMalha = new Dictionary<Mesh, long>();
        readonly Plane[] planos = new Plane[6];''')
rep('''            celulas.AddRange(mapa.Values);
        }
''', '''            celulas.AddRange(mapa.Values);
            PrepararEfetivos();
        }

        static bool MesmosMateriais(Material[] a, Material[] b)
        {
            if (a == null || b == null || a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
            return true;
        }

        /// <summary>Decimada/cartão de cada modelo; quem não tem pega de outro modelo com a mesma malha cheia e os mesmos materiais.</summary>
        void PrepararEfetivos()
        {
            int n = Modelos != null ? Modelos.Length : 0;
            longeEf = new Mesh[n]; cartaoEf = new Mesh[n]; cartaoMatEf = new Material[n];
            for (int q = 0; q < n; q++)
            {
                var md = Modelos[q]; if (md == null) continue;
                longeEf[q] = md.Longe;
                if (md.Impostor != null && md.ImpostorMaterial != null) { cartaoEf[q] = md.Impostor; cartaoMatEf[q] = md.ImpostorMaterial; }
                for (int r = 0; r < n && (longeEf[q] == null || cartaoEf[q] == null); r++)
                {
                    var o = Modelos[r];
                    if (r == q || o == null || md.Perto == null || o.Perto != md.Perto || !MesmosMateriais(o.Materiais, md.Materiais)) continue;
                    if (longeEf[q] == null && o.Longe != null) longeEf[q] = o.Longe;
                    if (cartaoEf[q] == null && o.Impostor != null && o.ImpostorMaterial != null) { cartaoEf[q] = o.Impostor; cartaoMatEf[q] = o.ImpostorMaterial; }
                }
            }
        }

        long Tri(Mesh m)
        {
            if (m == null) return 0;
            if (triMalha.TryGetValue(m, out var t)) return t;
            t = 0; for (int s = 0; s < m.subMeshCount; s++) t += (long)m.GetIndexCount(s) / 3;
            triMalha[m] = t; return t;
        }
''')
rep('''            GeometryUtility.CalculateFrustumPlanes(cam, planos);
            var olho = cam.transform.position;
            float max2 = DistanciaMaxima * DistanciaMaxima;
            foreach (var c in celulas)''', '''            GeometryUtility.CalculateFrustumPlanes(cam, planos);
            var olho = cam.transform.position;
            float max2 = DistanciaMaxima * DistanciaMaxima;
            if (longeEf == null || longeEf.Length != Modelos.Length) PrepararEfetivos();
            if (!ModoAntigo) { DesenharLeve(cam, olho, max2); return; }
            foreach (var c in celulas)''')
rep('''                    juntas[q, e].AddRange(lista);
                    if (usadas[q, e]) limJuntas[q, e].Encapsulate(c.Limites); else { limJuntas[q, e] = c.Limites; usadas[q, e] = true; }
                }
            }
            for (int q = 0; q < Modelos.Length; q++)''', '''                    juntas[q, e].AddRange(lista);
                    if (usadas[q, e]) limJuntas[q, e].Encapsulate(c.Limites); else { limJuntas[q, e] = c.Limites; usadas[q, e] = true; }
                }
            }
            Enviar(cam);
        }

        void Marcar(int q, int e, Bounds lim)
        {
            if (usadas[q, e]) limJuntas[q, e].Encapsulate(lim); else { limJuntas[q, e] = lim; usadas[q, e] = true; }
        }

        /// <summary>
        /// Regra leve (o12h, 12/11/2026), para todos os PCs. Árvore: cheia só até <see cref="DistanciaCheia"/> (distância de cada
        /// árvore), decimada daí até <see cref="DistanciaImpostor"/> (pela célula, como antes), cartão depois. Sub-bosque (SoPerto):
        /// nunca a cheia — decimada até DistanciaCheia, cartão até DistanciaPerto e some depois (como antes). Sombra: mesma regra de
        /// antes (célula até <see cref="DistanciaSombra"/>, cartão sem sombra), agora na malha que é desenhada.
        /// </summary>
        void DesenharLeve(Camera cam, Vector3 olho, float max2)
        {
            float cheia = Mathf.Min(DistanciaCheia, DistanciaPerto), cheia2 = cheia * cheia;
            float perto2 = DistanciaPerto * DistanciaPerto, imp2 = DistanciaImpostor * DistanciaImpostor, somb2 = DistanciaSombra * DistanciaSombra;
            foreach (var c in celulas)
            {
                if (!GeometryUtility.TestPlanesAABB(planos, c.Limites)) continue;
                float d2 = c.Limites.SqrDistance(olho);
                if (d2 > max2) continue;
                bool impostor = d2 > imp2, sombra = d2 < somb2 && !impostor, temCheia = d2 < cheia2;
                for (int q = 0; q < Modelos.Length; q++)
                {
                    var lista = c.PorModelo[q]; if (lista.Count == 0) continue;
                    var md = Modelos[q];
                    bool temCartao = cartaoEf[q] != null;
                    int eLonge = longeEf[q] != null ? (sombra ? EST_LONGE_SOMBRA : EST_LONGE) : -1;
                    int ePerto = md.Perto != null ? (sombra ? EST_PERTO_SOMBRA : EST_PERTO) : -1;
                    int eDentro, eFora;
                    if (md.SoPerto)
                    {
                        if (d2 >= perto2) continue;   // sub-bosque some além de DistanciaPerto (como antes)
                        // decimada até DistanciaCheia; daí em diante cartão (sem ele, a decimada; sem as duas, a cheia de antes)
                        eDentro = eLonge >= 0 ? eLonge : (temCartao ? EST_CARTAO : ePerto);
                        eFora = temCartao ? EST_CARTAO : eDentro;
                    }
                    else
                    {
                        eDentro = ePerto >= 0 ? ePerto : eLonge;
                        eFora = impostor && temCartao ? EST_CARTAO : (eLonge >= 0 ? eLonge : ePerto);
                    }
                    if (eFora < 0 && eDentro < 0) continue;
                    if (!temCheia || eDentro == eFora || eDentro < 0) { if (eFora < 0) continue; juntas[q, eFora].AddRange(lista); Marcar(q, eFora, c.Limites); continue; }
                    bool usouD = false, usouF = false;
                    for (int i = 0; i < lista.Count; i++)
                    {
                        var m = lista[i];
                        float dx = m.m03 - olho.x, dy = m.m13 - olho.y, dz = m.m23 - olho.z;
                        if (dx * dx + dy * dy + dz * dz < cheia2 || eFora < 0) { juntas[q, eDentro].Add(m); usouD = true; }
                        else { juntas[q, eFora].Add(m); usouF = true; }
                    }
                    if (usouD) Marcar(q, eDentro, c.Limites);
                    if (usouF) Marcar(q, eFora, c.Limites);
                }
            }
            Enviar(cam);
        }

        void Enviar(Camera cam)
        {
            long tri = 0, triS = 0; int nCheia = 0, nDec = 0, nCart = 0;
            for (int q = 0; q < Modelos.Length; q++)''')
rep('''                    if (e == EST_CARTAO) { malha = md.Impostor; matCartao[0] = md.ImpostorMaterial; mats = matCartao; }
                    else { malha = (e == EST_PERTO_SOMBRA || e == EST_PERTO) ? md.Perto : md.Longe; mats = md.Materiais; }
                    if (malha == null || mats == null) continue;
                    bool somb = e == EST_PERTO_SOMBRA || e == EST_LONGE_SOMBRA;''', '''                    if (e == EST_CARTAO)
                    {
                        if (ModoAntigo) { malha = md.Impostor; matCartao[0] = md.ImpostorMaterial; }
                        else { malha = cartaoEf[q]; matCartao[0] = cartaoMatEf[q]; }
                        mats = matCartao;
                    }
                    else { malha = (e == EST_PERTO_SOMBRA || e == EST_PERTO) ? md.Perto : (ModoAntigo ? md.Longe : longeEf[q]); mats = md.Materiais; }
                    if (malha == null || mats == null) continue;
                    bool somb = e == EST_PERTO_SOMBRA || e == EST_LONGE_SOMBRA;
                    long tt = Tri(malha) * lista.Count; tri += tt; if (somb) triS += tt;
                    if (e == EST_CARTAO) nCart += lista.Count; else if (e == EST_PERTO_SOMBRA || e == EST_PERTO) nCheia += lista.Count; else nDec += lista.Count;''')
rep('''                            Graphics.RenderMeshInstanced(rp, malha, s, lista, n, ini);
                        }
                    }
                }
        }''', '''                            Graphics.RenderMeshInstanced(rp, malha, s, lista, n, ini);
                        }
                    }
                }
            if (cam.cameraType == CameraType.Game) { UltTriangulos = tri; UltTriangulosSombra = triS; UltCheias = nCheia; UltDecimadas = nDec; UltCartoes = nCart; }
        }''')
rep('''    /// Graphics.RenderMeshInstanced por célula de 120 m: perto vai o modelo completo (com sombra até
    /// <see cref="DistanciaSombra"/>), longe vai a versão decimada.''', '''    /// Graphics.RenderMeshInstanced por célula de 120 m: perto vai o modelo completo (com sombra até
    /// <see cref="DistanciaSombra"/>), longe vai a versão decimada. 12/11/2026 (o12h): o completo só até
    /// <see cref="DistanciaCheia"/> (55 m, por árvore) e o sub-bosque nunca usa o completo.''')
open(p, 'w', encoding='utf-8').write(s)
print('ok')
