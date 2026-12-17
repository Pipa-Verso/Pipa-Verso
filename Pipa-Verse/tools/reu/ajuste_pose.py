# 11/11/2026 (2A): a animação aprovada é pose calculada (PoseCalculadaGenies, pose_reu_*.json) e os pontos da mão vêm no eixo do Unity
base = 'D:/Pipa Verse/Pipa-Verse/tools/reu/unity/Scripts/'

def abrir(n):
    raw = open(base + n, 'rb').read().decode('utf-8'); return raw.replace('\r\n', '\n'), '\r\n' in raw

def salvar(n, s, crlf):
    open(base + n, 'wb').write((s.replace('\n', '\r\n') if crlf else s).encode('utf-8'))

# ---------------- ReuFisica: config (poses e pontos no eixo do Unity) + tempo dentro do reu_arremessar
s, c = abrir('ReuFisica.cs')
def rep(a, b):
    global s
    assert s.count(a) == 1, (a[:70], s.count(a)); s = s.replace(a, b)
i = s.index("        /// <summary>Pontos da linha no ESPAÇO DO OSSO (Blender, m), do 2B.")
j = s.index("        public Vector3 meadaEsquerdaLocal")
j = s.index("\n", j) + 1
s = s[:i] + '''        /// <summary>
        /// Pontos da linha do 2B (animação aprovada), no EIXO DO UNITY, como vetor no REPOUSO do personagem, a partir do osso da mão:
        /// ponto = mao.position + (mao.rotation · repouso⁻¹) · v (repouso = rotação de ligação do osso no espaço da raiz do Genies,
        /// a mesma do PoseCalculadaGenies). Pinça (girar/arremessar), canal da mão fechada (puxar) e meada na mão esquerda.
        /// </summary>
        public Vector3 pincaDireita = new Vector3(0.06699f, -0.09786f, 0.05030f);
        public Vector3 canalDireita = new Vector3(0.06083f, -0.05774f, 0.01971f);
        public Vector3 canalEsquerda = new Vector3(-0.06081f, -0.05780f, 0.01972f);
        public Vector3 meadaEsquerda = new Vector3(-0.06390f, -0.05959f, 0.02014f);
        /// <summary>Eixo do canal da mão esquerda (repouso, eixo do Unity): a meada fica com o X nele.</summary>
        public Vector3 eixoCanalEsquerda = new Vector3(-0.0554f, -0.1369f, -0.9890f);
''' + s[j:]
rep('''        public string clipePegar = "", clipeGirar = "", clipeArremessar = "", clipeVoo = "", clipeEnroscou = "", clipePuxar = "", clipeRecolher = "";''',
    '''        /// <summary>Poses calculadas aprovadas (Resources/pose_reu_*.json, PoseCalculadaGenies). Voo/Enroscou = continua o reu_arremessar;
        /// Recolher = o laço do puxar. Vazio = fica na pose atual.</summary>
        public string clipePegar = "pose_reu_pegar", clipeGirar = "pose_reu_girar", clipeArremessar = "pose_reu_arremessar", clipeVoo = "", clipeEnroscou = "", clipePuxar = "pose_reu_puxar", clipeRecolher = "pose_reu_puxar";
        /// <summary>Quadros por segundo das poses (30).</summary>
        public float fpsPose = 30f;''')
rep('''        /// <summary>A linha já aparece''', '''        /// <summary>Tempo (s) dentro do reu_arremessar: o clipe continua tocando no voo e no enrosco depois da pedra sair no q7.</summary>
        public float TempoNoArremesso => Fase == FaseReu.Arremessar ? TempoNaFase : cfg.soltarNoTempo + tempoDesdeArremesso;
        /// <summary>A linha já aparece''')
salvar('ReuFisica.cs', s, c)

# ---------------- JogoReu: pontos pela fórmula do 2B, pose calculada por quadro
s, c = abrir('JogoReu.cs')
i = s.index("        Vector3 PontoMao(bool esquerda, bool canal)"); j = s.index("        /// <summary>A poseFixa que o réu pôs")
s = s[:i] + '''        Vector3 PontoMao(bool esquerda, bool canal)
        {
            var c = CfgReu;
            var v = esquerda ? (canal ? c.meadaEsquerda : c.canalEsquerda) : (canal ? c.canalDireita : c.pincaDireita);
            if (OssoMaoReu(esquerda, out var mao, out var rep)) return mao.position + (mao.rotation * Quaternion.Inverse(rep)) * v;
            var p = jogador.PosicaoMao();
            return esquerda ? p - Tri.Direita(jogador.facing) * 0.5f : p;
        }

        /// <summary>A rotação do osso da mão agora relativa ao repouso (para pôr a meada no canal da mão esquerda).</summary>
        public Quaternion GiroMaoEsq()
        {
            return OssoMaoReu(true, out var mao, out var rep) ? mao.rotation * Quaternion.Inverse(rep) : Tri.Rot(jogador.facing);
        }

        // osso da mão e a rotação de repouso dele no espaço da raiz do Genies (a mesma conta do PoseCalculadaGenies.MedirRepouso)
        Transform ossoReuD, ossoReuE; Quaternion repReuD = Quaternion.identity, repReuE = Quaternion.identity;
        bool OssoMaoReu(bool esquerda, out Transform mao, out Quaternion rep)
        {
            mao = esquerda ? ossoReuE : ossoReuD; rep = esquerda ? repReuE : repReuD;
            var per = jogador != null ? jogador.personagem : null;
            if (mao != null && per != null && mao.IsChildOf(jogador.transform)) return true;
            mao = null;
            if (per == null) return false;
            string nome = esquerda ? "LeftHand" : CfgReu.ossoMao;
            var pc = jogador.GetComponentInChildren<PoseCalculadaGenies>(true);
            Transform raiz = null;
            if (pc != null)
            {
                raiz = typeof(PoseCalculadaGenies).GetField("raiz", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)?.GetValue(pc) as Transform;
                if (raiz != null) mao = pc.Osso(nome);
            }
            if (raiz == null) raiz = per.Animator != null ? per.Animator.transform : per.transform;
            if (mao == null) mao = Tri.Achar(raiz, nome);
            if (mao == null) return false;
            rep = Quaternion.Inverse(raiz.rotation) * mao.rotation;   // sem pele com este osso: a pose atual faz de repouso
            foreach (var smr in raiz.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (smr.sharedMesh == null) continue;
                int k = System.Array.IndexOf(smr.bones, mao);
                if (k < 0 || k >= smr.sharedMesh.bindposes.Length) continue;
                rep = Quaternion.Inverse(raiz.rotation) * smr.transform.rotation * smr.sharedMesh.bindposes[k].inverse.rotation;
                break;
            }
            if (esquerda) { ossoReuE = mao; repReuE = rep; } else { ossoReuD = mao; repReuD = rep; }
            return true;
        }

        /// <summary>
        /// A animação aprovada do 2B no corpo: pose calculada (PoseCalculadaGenies, como os golpes) quadro a quadro, no lugar e na
        /// direção de onde o jogador jogou. Pegar uma vez; Girar e Puxar/Recolher em laço; Arremessar uma vez, e continua no voo e
        /// no enrosco (a pedra sai no q7, a física manda depois).
        /// </summary>
        void PoseDoReu(ReuFisica f)
        {
            if (jogador == null) return;
            string clipe = CfgReu.Clipe(f.Fase); float t = f.TempoNaFase;
            if (f.Fase == FaseReu.Voo || f.Fase == FaseReu.Enroscou) { clipe = CfgReu.clipeArremessar; t = f.TempoNoArremesso; }
            int n = string.IsNullOrEmpty(clipe) ? 0 : PoseCalculadaGenies.Quadros(clipe);
            if (n == 0) return;
            bool laco = f.Fase == FaseReu.Girar || f.Fase == FaseReu.Puxar || f.Fase == FaseReu.Recolher;
            float q = t * CfgReu.fpsPose;
            q = laco ? Mathf.Repeat(q, n) : Mathf.Min(q, n - 1);
            jogador.PesoCena = 1f; jogador.PesoPernas = 1f;
            jogador.PoseCena(clipe, q, reuOrigem, reuRot);
            reuPoseAtiva = true;
        }
        Vector3 reuOrigem; Quaternion reuRot = Quaternion.identity; bool reuPoseAtiva;

        void FimPoseDoReu()
        {
            if (!reuPoseAtiva || jogador == null) return;
            reuPoseAtiva = false;
            jogador.FimPoseCena(); jogador.PesoCena = 1f; jogador.PesoPernas = 1f;
        }

''' + s[j:]
# a poseFixa (Personagem.Tocar) sai: as poses são PoseCalculadaGenies
def rep2(a, b):
    global s
    assert s.count(a) == 1, (a[:70], s.count(a)); s = s.replace(a, b)
rep2('''            // o Jogador.Animar toca parado/andar todo quadro e passaria por cima de um Personagem.Tocar solto: o clipe vai pela poseFixa,
            // que o Animar respeita (como as cenas de loja). Fase sem clipe (Voo, Enroscou) = continua o anterior (o reu_arremessar).
            var clipe = CfgReu.Clipe(f);
            var per = jogador != null ? jogador.personagem : null;
            if (f == FaseReu.Nenhuma) { if (jogador != null && reuPose != null && jogador.poseFixa == reuPose) jogador.poseFixa = null; reuPose = null; }
            else if (!string.IsNullOrEmpty(clipe) && per != null && per.Tem(clipe)) { jogador.poseFixa = clipe; reuPose = clipe; }''',
     '''            // a animação aprovada é pose calculada (PoseDoReu, todo quadro): o Jogador.Animar não passa por cima dela (PoseCenaAtiva)
            if (f == FaseReu.Nenhuma) FimPoseDoReu();
            else if (reu != null && reu.Fisica != null) PoseDoReu(reu.Fisica);''')
rep2('''        /// <summary>A poseFixa que o réu pôs no jogador (para devolver só a nossa).</summary>
        string reuPose;

''', '')
rep2('''            if (reuAlvo.Enroscada) f.PontaPipa = reuAlvo.position;''', '''            if (reuAlvo.Enroscada) f.PontaPipa = reuAlvo.position;
            PoseDoReu(f);''')
rep2('''            jogador.congelado = true;''', '''            jogador.congelado = true;
            reuOrigem = jogador.transform.position; reuRot = Tri.Rot(jogador.facing);''')
rep2('''                reu.maoEsq = MaoEsqDoReu;''', '''                reu.maoEsq = MaoEsqDoReu;
                reu.giroMaoEsq = GiroMaoEsq;
                reu.eixoMeada = () => CfgReu.eixoCanalEsquerda;''')
salvar('JogoReu.cs', s, c)

# ---------------- ReuPipa: modelos aprovados do 2B (Resources/Reu/reu_pedra, reu_meada) quando instalados; meada no canal da mão esquerda
s, c = abrir('ReuPipa.cs')
rep3 = None
def r(a, b):
    global s
    assert s.count(a) == 1, (a[:70], s.count(a)); s = s.replace(a, b)
r('''        public Func<Vector3> maoEsq;''', '''        public Func<Vector3> maoEsq;
        /// <summary>Giro da mão esquerda relativo ao repouso, e o eixo do canal dela no repouso (a meada fica com o X nele).</summary>
        public Func<Quaternion> giroMaoEsq;
        public Func<Vector3> eixoMeada;''')
r('''            po.GetComponent<MeshFilter>().sharedMesh = PedraReu.Malha();
            rPedra = po.GetComponent<MeshRenderer>();
            rPedra.sharedMaterial = PedraReu.MaterialPedra();''', '''            rPedra = po.GetComponent<MeshRenderer>();
            // a pedra aprovada do 2B (seixo de ~3 cm, textura assada), se o prefab estiver instalado; senão a procedural
            if (!ModeloAprovado("Reu/reu_pedra", po, rPedra, out bool usouPedra) || !usouPedra)
            {
                po.GetComponent<MeshFilter>().sharedMesh = PedraReu.Malha();
                rPedra.sharedMaterial = PedraReu.MaterialPedra();
            }''')
r('''            pedra = po.transform;
            pedra.localScale = Vector3.one * cfg.raioPedra;''', '''            pedra = po.transform;
            pedra.localScale = pedraAprovada ? Vector3.one : Vector3.one * cfg.raioPedra;''')
r('''            mo.GetComponent<MeshFilter>().sharedMesh = MalhaMeada(cfg.raioMeada);
            rMeada = mo.GetComponent<MeshRenderer>();
            rMeada.sharedMaterial = MateriaisBase.Lit(new Color(cfg.corLinha.r, cfg.corLinha.g, cfg.corLinha.b), 0.12f);''', '''            rMeada = mo.GetComponent<MeshRenderer>();
            if (!ModeloAprovado("Reu/reu_meada", mo, rMeada, out meadaAprovada) || !meadaAprovada)
            {
                mo.GetComponent<MeshFilter>().sharedMesh = MalhaMeada(cfg.raioMeada);
                rMeada.sharedMaterial = MateriaisBase.Lit(new Color(cfg.corLinha.r, cfg.corLinha.g, cfg.corLinha.b), 0.12f);
            }''')
r('''        static Mesh malhaMeada;
''', '''        static Mesh malhaMeada;
        bool pedraAprovada, meadaAprovada;

        /// <summary>Copia malha e materiais do prefab aprovado (Resources) para o objeto; falso/sem malha = usa o procedural.</summary>
        bool ModeloAprovado(string caminho, GameObject destino, MeshRenderer mr, out bool usou)
        {
            usou = false;
            var pf = Resources.Load<GameObject>(caminho);
            if (pf == null) return false;
            var mf = pf.GetComponentInChildren<MeshFilter>(true); var r0 = pf.GetComponentInChildren<MeshRenderer>(true);
            if (mf == null || mf.sharedMesh == null || r0 == null) return false;
            destino.GetComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
            mr.sharedMaterials = r0.sharedMaterials;
            usou = true;
            if (caminho.EndsWith("pedra")) pedraAprovada = true;
            return true;
        }
''')
r('''            if (f.MeadaNaMao && !meadaSolta)
            {
                var m = f.MaoEsquerda != Vector3.zero ? f.MaoEsquerda : f.Bolso();
                meada.SetPositionAndRotation(m, Quaternion.LookRotation(f.Direita, Vector3.up) * Quaternion.Euler(90f, 0f, 0f));
                return;
            }''', '''            if (f.MeadaNaMao && !meadaSolta)
            {
                var m = f.MaoEsquerda != Vector3.zero ? f.MaoEsquerda : f.Bolso();
                Quaternion rot;
                if (giroMaoEsq != null && eixoMeada != null)
                {
                    // modelo do 2B: X = eixo do canal da mão esquerda (repouso), girando com a mão
                    var x = eixoMeada().normalized; var y = Vector3.ProjectOnPlane(Vector3.up, x).normalized;
                    rot = giroMaoEsq() * Quaternion.LookRotation(Vector3.Cross(x, y), y);
                }
                else rot = Quaternion.LookRotation(f.Direita, Vector3.up) * Quaternion.Euler(90f, 0f, 0f);
                meada.SetPositionAndRotation(m, meadaAprovada ? rot : rot * Quaternion.Euler(0f, 0f, 90f));
                return;
            }''')
salvar('ReuPipa.cs', s, c)
print('ok')
