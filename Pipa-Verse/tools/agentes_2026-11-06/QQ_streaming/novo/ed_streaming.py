import sys
p = sys.argv[1]
s = open(p, encoding='utf-8').read()


def rep(a, b):
    global s
    assert a in s, a[:100]
    s = s.replace(a, b)


rep('''    /// Sem células na cena (projeto do editor, que não passa pelo pipeline da build) não faz nada.
    /// </summary>''', '''    /// Sem células na cena (projeto do editor, que não passa pelo pipeline da build) não faz nada.
    /// <para>06/11/2026 (agente QQ, streaming de verdade): as cenas de setor agora levam TODO o cenário parado (prédios pesados,
    /// casas, muros) junto com os colisores dele; o índice <see cref="IndiceCenasSetores"/> diz a caixa de cada cena. A cena carrega
    /// quando a caixa dela fica dentro do alcance da câmera (<see cref="Alcance"/>: o corte distante do Horizonte, que a névoa já
    /// esconde) e descarrega além do alcance + <see cref="FOLGA_DESCARREGA"/> m — o bundle sai e a memória volta. Se o jogador
    /// estiver dentro da caixa de uma cena com colisores que ainda não chegou (teleporte, saída de interior, início do jogo), ele
    /// fica SEGURO no lugar (SegurarJogador) até ela chegar.</para>
    /// </summary>''')
rep('''        public const float INTERVALO = 0.2f, ANTECIPA = 2.5f, MARGEM_CARREGA = 80f, MARGEM_DESCARREGA = 160f;''',
'''        public const float INTERVALO = 0.2f, ANTECIPA = 2.5f, MARGEM_CARREGA = 80f, MARGEM_DESCARREGA = 160f;
        /// <summary>Descarrega a cena de setor além do alcance + esta folga (m).</summary>
        public const float FOLGA_DESCARREGA = 60f;
        /// <summary>Folga (m) em volta da caixa de uma cena com colisores dentro da qual o jogador espera a cena chegar.</summary>
        public const float FOLGA_CHAO = 12f;
        /// <summary>
        /// Alcance (m) das cenas de setor: o maior entre o raio do detalhe + margem e o corte distante da câmera (Horizonte: 300 /
        /// 420 / 550 m na rua, até x1,4-1,6 no alto) vezes a fração onde a névoa termina. Além dele nada aparece.
        /// </summary>
        public static float Alcance
        {
            get
            {
                float c = Horizonte.Corte;
                var cam = Camera.main;
                if (cam != null) c = Mathf.Clamp(cam.farClipPlane, Horizonte.Corte * 0.5f, Horizonte.Corte * Horizonte.MultAltura);
                return Mathf.Max(RaioEntra + MARGEM_CARREGA, c * Horizonte.FRACAO_FIM);
            }
        }''')
rep('''        public static bool ProntoEm(Vector3 p, float raio = 60f)
        {
            if (atual == null) return true;
            foreach (var s in atual.setores) if (s != null && s.Distancia(p) < raio && !s.Perto) return false;
            return true;
        }''', '''        public static bool ProntoEm(Vector3 p, float raio = 60f)
        {
            if (atual == null) return true;
            foreach (var s in atual.setores) if (s != null && s.Distancia(p) < raio && !s.Perto) return false;
            return atual.ChaoPronto(p);
        }

        /// <summary>O jogador está esperando o chão (cena de setor com colisores) chegar.</summary>
        public static bool Segurando { get; private set; }
        /// <summary>Quantas vezes o jogador foi segurado esperando o chão (relatório do percurso).</summary>
        public static int VezesSegurado { get; private set; }''')
rep('''        public static string Estado => atual == null ? "sem setores" : $"{atual.perto}/{atual.setores.Length} células com detalhe, {CenasSetores.Carregadas} cenas de setor";''',
'''        public static string Estado => atual == null ? "sem setores" : $"{atual.perto}/{atual.setores.Length} células com detalhe, {CenasSetores.Carregadas}/{atual.idxEnd.Length} cenas de setor (cargas {CenasSetores.TotalCargas}, descargas {CenasSetores.TotalDescargas}, segurado {VezesSegurado}x)";''')
rep('''            var setores = FindObjectsByType<SetorCidade>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            if (setores.Length == 0) return;
            CenasSetores.Zerar();
            atual = new GameObject("StreamingSetores").AddComponent<StreamingSetores>();
            atual.setores = setores;
            foreach (var x in setores)
            {
                atual.porChave[x.chave] = x;
                if (string.IsNullOrEmpty(x.cenaSetor)) continue;
                if (!atual.cenas.TryGetValue(x.cenaSetor, out var l)) atual.cenas[x.cenaSetor] = l = new List<SetorCidade>();
                l.Add(x);
            }
            pinos.Clear();
            foreach (var c in pendentes) if (c != null) atual.Aplicar(c, true);
            pendentes.Clear();
            Debug.Log($"[Setores] {setores.Length} células da cidade com versão distante, {atual.cenas.Count} cenas de setor");''',
'''            var setores = FindObjectsByType<SetorCidade>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            if (setores.Length == 0) return;
            CenasSetores.Zerar();
            atual = new GameObject("StreamingSetores").AddComponent<StreamingSetores>();
            atual.setores = setores;
            foreach (var x in setores) atual.porChave[x.chave] = x;
            var idx = FindFirstObjectByType<IndiceCenasSetores>();
            if (idx != null && idx.enderecos != null && idx.caixas != null && idx.caixas.Length == idx.enderecos.Length)
            {
                atual.idxEnd = idx.enderecos; atual.idxCaixa = idx.caixas;
                atual.idxCol = idx.colisores != null && idx.colisores.Length == idx.enderecos.Length ? idx.colisores : new int[idx.enderecos.Length];
            }
            else
            {
                // índice antigo (04/11): caixa = união das células da cena, sem colisores
                var cx = new Dictionary<string, Bounds>();
                foreach (var x in setores)
                    if (!string.IsNullOrEmpty(x.cenaSetor)) { if (cx.TryGetValue(x.cenaSetor, out var b)) { b.Encapsulate(x.caixa); cx[x.cenaSetor] = b; } else cx[x.cenaSetor] = x.caixa; }
                atual.idxEnd = new string[cx.Count]; atual.idxCaixa = new Bounds[cx.Count]; atual.idxCol = new int[cx.Count];
                int i = 0; foreach (var kv in cx) { atual.idxEnd[i] = kv.Key; atual.idxCaixa[i] = kv.Value; i++; }
            }
            pinos.Clear();
            foreach (var c in pendentes) if (c != null) atual.Aplicar(c, true);
            pendentes.Clear();
            Debug.Log($"[Setores] {setores.Length} células da cidade com versão distante, {atual.idxEnd.Length} cenas de setor (índice {(idx != null ? "novo" : "antigo")})");''')
rep('''        readonly Dictionary<string, List<SetorCidade>> cenas = new Dictionary<string, List<SetorCidade>>();''',
'''        string[] idxEnd = new string[0]; Bounds[] idxCaixa = new Bounds[0]; int[] idxCol = new int[0];
        Vector3 segura; bool temSegura;''')
rep('''                if (entrou) s.AdicionarDetalhe(c.renderers, c.inicio[i], c.inicio[i + 1]);
                else { if (s.Perto) perto--; s.RemoverDetalhe(); }''', '''                if (entrou) s.AdicionarDetalhe(c, c.renderers, c.inicio[i], c.inicio[i + 1]);
                else { if (s.Perto) perto--; s.RemoverDetalhe(c); }''')
rep('''            UltimaRodada = rs;
            if (cenas.Count > 0) Cenas();
        }''', '''            UltimaRodada = rs;
            if (idxEnd.Length > 0) Cenas(p, frente);
        }

        static float DistCaixa(Bounds b, Vector3 p)
        {
            float dx = Mathf.Max(0f, Mathf.Abs(p.x - b.center.x) - b.extents.x), dz = Mathf.Max(0f, Mathf.Abs(p.z - b.center.z) - b.extents.z);
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        /// <summary>Todas as cenas com colisores cuja caixa (com folga) contém <paramref name="p"/> já chegaram (ou falharam).</summary>
        bool ChaoPronto(Vector3 p)
        {
            for (int i = 0; i < idxEnd.Length; i++)
            {
                if (idxCol[i] == 0 || DistCaixa(idxCaixa[i], p) > FOLGA_CHAO) continue;
                if (!CenasSetores.Carregada(idxEnd[i]) && !CenasSetores.Falhou(idxEnd[i])) return false;
            }
            return true;
        }

        /// <summary>
        /// Chão ainda não chegou embaixo do jogador: ele fica parado onde está (o ponto em que entrou na espera; um salto maior que
        /// 5 m num quadro é teleporte, e o novo ponto vale) até a cena chegar - a gravidade do Jogador não o derruba no vazio.
        /// Roda todo quadro, depois do movimento do Jogador.
        /// </summary>
        void SegurarJogador()
        {
            var j = Jogador.Atual; if (j == null) { Segurando = false; return; }
            var t = j.transform; var p = t.position;
            if (ChaoPronto(p)) { if (Segurando) Debug.Log($"[Setores] chão pronto em {p}: jogador solto"); Segurando = false; temSegura = false; return; }
            if (!temSegura || (p - segura).sqrMagnitude > 25f) { segura = p; temSegura = true; }
            if (!Segurando) { VezesSegurado++; Debug.Log($"[Setores] esperando o chão em {segura} (cena de setor ainda não chegou)"); }
            Segurando = true;
            if ((p - segura).sqrMagnitude > 1e-6f) { t.position = segura; Physics.SyncTransforms(); }
        }

        void LateUpdate() { if (idxEnd.Length > 0) SegurarJogador(); }''')
rep('''        /// <summary>Cenas de setor: carrega a mais perto que falta (dentro da margem), descarrega a mais longe que sobra.</summary>
        void Cenas()
        {
            string carregar = null, descarregar = null; float dc = float.MaxValue, dd = 0f;
            float lim = RaioEntra + MARGEM_CARREGA, solta = RaioSai + MARGEM_DESCARREGA;
            foreach (var kv in cenas)
            {
                float d = float.MaxValue;
                foreach (var s in kv.Value) if (s != null && dist.TryGetValue(s, out var x)) d = Mathf.Min(d, x);
                bool tem = CenasSetores.Carregada(kv.Key);
                if (!tem && d < lim && d < dc && !CenasSetores.Ocupada(kv.Key)) { carregar = kv.Key; dc = d; }
                else if (tem && d > solta && d > dd) { descarregar = kv.Key; dd = d; }
            }
            if (carregar != null) CenasSetores.Carregar(carregar);
            else if (descarregar != null) CenasSetores.Descarregar(descarregar);
        }''', '''        /// <summary>
        /// Cenas de setor: a mais perto que falta dentro do alcance carrega; a mais longe além do alcance + folga descarrega. Ordem:
        /// primeiro a que está perto de verdade (raio do detalhe + margem: o jogador vai chegar nela), depois a descarga (a memória
        /// volta antes de crescer de novo), depois o resto do alcance.
        /// </summary>
        void Cenas(Vector3 p, Vector3 frente)
        {
            float lim = Alcance, solta = Mathf.Max(lim + FOLGA_DESCARREGA, RaioSai + MARGEM_DESCARREGA), urgente = RaioEntra + MARGEM_CARREGA;
            string carregar = null, descarregar = null; float dc = float.MaxValue, dd = 0f;
            for (int i = 0; i < idxEnd.Length; i++)
            {
                var b = idxCaixa[i];
                float d = Mathf.Min(DistCaixa(b, p), DistCaixa(b, frente));
                foreach (var pi in pinos) d = Mathf.Min(d, Mathf.Max(0f, DistCaixa(b, pi.p) - pi.raio));
                var e = idxEnd[i];
                bool tem = CenasSetores.Carregada(e);
                if (!tem && d < lim && d < dc && !CenasSetores.Ocupada(e) && !CenasSetores.Falhou(e)) { carregar = e; dc = d; }
                else if (tem && d > solta && d > dd) { descarregar = e; dd = d; }
            }
            if (carregar != null && dc < urgente) CenasSetores.Carregar(carregar);
            else if (descarregar != null) CenasSetores.Descarregar(descarregar);
            else if (carregar != null) CenasSetores.Carregar(carregar);
        }''')

rep('''                SombrasPequenas(c, nivel <= 1);
                PipaVerse.GTA4.ChuvaChao.Registrar(c.renderers, true);''', '''                SombrasPequenas(c, nivel <= 1);
                PipaVerse.GTA4.ChuvaChao.Registrar(c.renderers, true);
                Camera04(c, true);''')
rep('''                PipaVerse.GTA4.ChuvaChao.Registrar(c.renderers, false);
                c.semSombra.Clear();''', '''                PipaVerse.GTA4.ChuvaChao.Registrar(c.renderers, false);
                Camera04(c, false);
                c.semSombra.Clear();''')
rep('''        /// <summary>JogoDemo.SombrasPequenas para uma cena de setor''', '''        /// <summary>
        /// 06/11/2026 (agente QQ): colisores que chegam com a cena de setor (o CAM-04 da partida não os viu): a câmera atravessa os que a
        /// marca do pipeline (ColisorSetor.camera, decidida com o pai e o material originais) manda; saem do registro com a cena.
        /// </summary>
        static void Camera04(SetorConteudo c, bool entrou)
        {
            foreach (var col in c.GetComponentsInChildren<Collider>(true))
            {
                if (col.isTrigger) continue;
                if (!entrou) { PipaVerse.GTA4.ColisaoCamera.Remover(col); continue; }
                var m = ColisorSetor.De(col);
                bool deve = m != null && m.camera >= 0 ? m.camera == 1 : PipaVerse.GTA4.MarcadorCameraAtravessa.DevePadrao(col);
                if (deve) PipaVerse.GTA4.ColisaoCamera.Registrar(col);
            }
        }

        /// <summary>JogoDemo.SombrasPequenas para uma cena de setor''')

open(p, 'w', encoding='utf-8').write(s)
print('ok')
