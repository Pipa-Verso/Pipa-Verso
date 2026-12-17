"""Segunda passada (06/11, ordem do Eduardo: células de 50 m, só o campo de visão até ~50 m + o anel 3x3 do jogador).
Aplicar DEPOIS de ed_streaming.py."""
import sys
p = sys.argv[1]
s = open(p, encoding='utf-8').read()


def rep(a, b):
    global s
    assert a in s, a[:100]
    s = s.replace(a, b, 1)


# troca de célula: a que tem cena de setor mostra o detalhe exatamente quando a cena dela chegou
rep('''                if (s.Perto) { perto++; if (d > sai) trocas.Add((s, d, false)); }
                else if (d < entra && s.DetalhePronto) trocas.Add((s, d, true));''',
    '''                // 06/11 (agente QQ): célula com cena de setor = detalhe exatamente enquanto a cena dela está carregada
                bool porCena = !string.IsNullOrEmpty(s.cenaSetor);
                if (s.Perto) { perto++; if (porCena ? !s.DetalhePronto : d > sai) trocas.Add((s, d, false)); }
                else if (porCena ? s.DetalhePronto : d < entra && s.DetalhePronto) trocas.Add((s, d, true));''')

# regra das cenas: frustum + anel
ini = s.index('        /// <summary>\n        /// Cenas de setor: a mais perto que falta dentro do alcance carrega;')
fim = s.index('            else if (carregar != null) CenasSetores.Carregar(carregar);\n        }', ini)
fim = fim + len('            else if (carregar != null) CenasSetores.Carregar(carregar);\n        }')
novo = '''        /// <summary>Distância de visão (m, da câmera à caixa da célula) em que a célula no campo de visão carrega, por nível (0 Baixa, 1 Média, 2 Alta).</summary>
        static readonly float[] VISAO = { 50f, 65f, 80f };
        /// <summary>Folga (graus) em volta do campo de visão da câmera: girar a câmera encontra a célula já carregada.</summary>
        public const float FOLGA_GRAUS = 20f;
        /// <summary>Anel do jogador: célula a menos disto (m, da posição à caixa) fica sempre carregada (a dele e as 8 vizinhas, chão e colisão).</summary>
        public static float Anel => SETOR_M;
        /// <summary>Lado das células/cenas de setor (m); lido da 1ª célula (o pipeline usa 50).</summary>
        static float SETOR_M = 50f;
        /// <summary>Segundos que uma célula fora da regra continua carregada (câmera girando de volta não recarrega).</summary>
        public const float SEGURA_S = 4f;
        public static float Visao => VISAO[Mathf.Clamp(Nivel, 0, 2)];
        float[] precisouEm = new float[0];
        readonly Plane[] planos = new Plane[6];
        float proxLimpeza; int descargasNaLimpeza;

        /// <summary>
        /// 06/11/2026 (agente QQ, ordem do Eduardo: "carregar 50 metros da cidade apenas no campo de visão do jogador"). Uma cena por
        /// célula de 50 m. Precisa estar carregada: (1) a célula do jogador e as vizinhas (caixa a menos de <see cref="Anel"/> m dele, e
        /// do ponto à frente pela velocidade), para ter chão e colisão ao virar; (2) as células no campo de visão da câmera aberto em
        /// <see cref="FOLGA_GRAUS"/>° até <see cref="Visao"/> m; (3) os pinos (pipa, GPS). O resto descarrega depois de
        /// <see cref="SEGURA_S"/> s fora da regra (o bundle sai) — de longe fica só a versão distante da célula. Carga pela mais perto.
        /// </summary>
        void Cenas(Vector3 p, Vector3 frente)
        {
            if (precisouEm.Length != idxEnd.Length) { precisouEm = new float[idxEnd.Length]; for (int i = 0; i < precisouEm.Length; i++) precisouEm[i] = -999f; }
            var cam = Camera.main; bool temCam = cam != null; Vector3 pc = temCam ? cam.transform.position : p;
            float visao = Visao;
            if (temCam)
            {
                float v = cam.fieldOfView * Mathf.Deg2Rad, h = Mathf.Atan(Mathf.Tan(v * 0.5f) * cam.aspect);
                float v2 = Mathf.Min(170f * Mathf.Deg2Rad, v + 2f * FOLGA_GRAUS * Mathf.Deg2Rad), h2 = Mathf.Min(85f * Mathf.Deg2Rad, h + FOLGA_GRAUS * Mathf.Deg2Rad);
                var proj = Matrix4x4.Perspective(v2 * Mathf.Rad2Deg, Mathf.Tan(h2) / Mathf.Tan(v2 * 0.5f), 0.1f, visao + 30f);
                GeometryUtility.CalculateFrustumPlanes(proj * cam.worldToCameraMatrix, planos);
            }
            float agora = Time.unscaledTime;
            string carregar = null, descarregar = null; float dc = float.MaxValue, dd = -1f;
            for (int i = 0; i < idxEnd.Length; i++)
            {
                var b = idxCaixa[i];
                float dp = Mathf.Min(DistCaixa(b, p), DistCaixa(b, frente));
                bool precisa = dp < Anel;
                float d = dp;
                if (!precisa && temCam)
                {
                    float dcam = Mathf.Sqrt(b.SqrDistance(pc));
                    if (dcam < visao && GeometryUtility.TestPlanesAABB(planos, b)) { precisa = true; d = Mathf.Min(d, dcam); }
                }
                if (!precisa) foreach (var pi in pinos) if (DistCaixa(b, pi.p) < pi.raio) { precisa = true; break; }
                if (precisa) precisouEm[i] = agora;
                var e = idxEnd[i];
                bool tem = CenasSetores.Carregada(e);
                if (!tem && precisa && d < dc && !CenasSetores.Ocupada(e) && !CenasSetores.Falhou(e)) { carregar = e; dc = d; }
                else if (tem && !precisa && agora - precisouEm[i] > SEGURA_S && dp > dd) { descarregar = e; dd = dp; }
            }
            // carga primeiro (até CenasSetores.MAX_CARGAS ao mesmo tempo); descarga em paralelo, uma por vez
            if (carregar != null) CenasSetores.Carregar(carregar);
            if (descarregar != null) CenasSetores.Descarregar(descarregar);
            // 4) memória de verdade: o bundle já sai na descarga; de tempos em tempos, sem carga em andamento, solta o que sobrou
            if (agora > proxLimpeza && CenasSetores.TotalDescargas - descargasNaLimpeza >= 12 && CenasSetores.EmAndamento == 0)
            {
                proxLimpeza = agora + 45f; descargasNaLimpeza = CenasSetores.TotalDescargas;
                Resources.UnloadUnusedAssets();
            }
        }'''
s = s[:ini] + novo + s[fim:]
# cenas a cada quadro (girar a câmera não espera a rodada de 0,2 s das células)
rep('''            UltimaRodada = rs;
            if (idxEnd.Length > 0) Cenas(p, frente);
        }''', '''            UltimaRodada = rs;
            frenteCenas = frente;
        }
        Vector3 frenteCenas;''')
rep('''        void LateUpdate() { if (idxEnd.Length > 0) SegurarJogador(); }''',
    '''        void LateUpdate()
        {
            if (idxEnd.Length == 0) return;
            SegurarJogador();
            var j = Jogador.Atual; var pj = j != null ? j.transform.position : alvo != null ? alvo.position : Vector3.zero;
            Cenas(pj, frenteCenas == Vector3.zero ? pj : frenteCenas);
        }''')
# lado das células
rep('''            atual.idxDist = new float[atual.idxEnd.Length];''', '''            atual.idxDist = new float[atual.idxEnd.Length];''') if 'atual.idxDist' in s else None
rep('''            pinos.Clear();
            foreach (var c in pendentes) if (c != null) atual.Aplicar(c, true);''', '''            SETOR_M = CelulaM(setores);
            pinos.Clear();
            foreach (var c in pendentes) if (c != null) atual.Aplicar(c, true);''')
rep('''        static float DistCaixa(Bounds b, Vector3 p)''', '''        /// <summary>Lado da grade das células: a menor diferença de chave × posição entre duas células.</summary>
        static float CelulaM(SetorCidade[] ss)
        {
            foreach (var a in ss) foreach (var b in ss)
                if (a != b && a.chave.y == b.chave.y && a.chave.x != b.chave.x)
                {
                    float m = Mathf.Abs(a.transform.position.x - b.transform.position.x) / Mathf.Abs(a.chave.x - b.chave.x);
                    if (m > 1f) return m;
                }
            return 50f;
        }

        static float DistCaixa(Bounds b, Vector3 p)''')
open(p, 'w', encoding='utf-8').write(s)
print('ok')
