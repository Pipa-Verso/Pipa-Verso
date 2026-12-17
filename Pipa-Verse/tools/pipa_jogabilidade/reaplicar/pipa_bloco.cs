        // ------------------------------------------------------------ 30/10/2026: postes e fios (enroscar) e linha engarranchada
        // Eduardo: "As pipas também devem colidir com os postes e não atravessar eles e se pegar a pipa ou a linha no poste elas devem
        // ficar grudadas no poste e nos fios e o jogador perde a pipa, a mesma coisa deve ser para as pipas dos NPCs."
        // A pipa (ou a linha) que encosta num poste/cabo (ObstaculosPipa) vira uma pipa enroscada: uma cópia desta (mesmo corpo,
        // rabiola, linha) pendurada no ponto em que prendeu, como a embolada (item 9), só que num ponto fixo; fica lá
        // (PipasEnroscadas). Esta volta para a mão (Guardada) e o dono fica sabendo por AoEnroscar.
        // Eduardo: "quando a linha passar por baixo de outra elas devem ficar engarranchadas uma na outra": a linha de baixo dobra no
        // nó, na linha de cima (EngateEm/engateFracao), e daí até a pipa sai do nó (Passo); o CombateLinha decide quem fica por cima.

        /// <summary>Raio da pipa (m) para encostar em poste/cabo (1,3 m de altura, ~1 m de largura).</summary>
        const float RAIO_PIPA = 0.45f;
        /// <summary>Raio da linha (m) para encostar em poste/cabo.</summary>
        const float RAIO_LINHA = 0.02f;
        /// <summary>Maior pedaço (m) da linha arrebentada pendurado do ponto preso.</summary>
        const float SOBRA_MAX = 5f;

        /// <summary>Esta pipa bate nos postes e cabos da cidade (a enroscada, já presa, não).</summary>
        public bool colideObstaculos = true;
        /// <summary>A pipa de quem empinava (já de volta à mão, perdida) e a enroscada que ficou no poste/fio.</summary>
        public static event System.Action<Pipa, Pipa> AoEnroscar;
        /// <summary>Time.time da última vez que esta pipa enroscou (o dono perdeu a pipa).</summary>
        public float EnroscouEm { get; private set; } = -999f;

        Vector3? noFixo;
        Vector3 eixoFixo = Vector3.right, sobraDir = Vector3.forward;
        bool enroscadaPelaLinha;
        float cordaAlvo, chaoSob;
        /// <summary>Enroscada num poste/cabo: pendurada no ponto fixo, para sempre.</summary>
        public bool Enroscada => noFixo.HasValue && state == EstadoPipa.Cortada;

        readonly Vector3[] amostra = new Vector3[9], amostraAnt = new Vector3[9];
        bool amostraPronta;

        /// <summary>A linha (9 pontos da desenhada) varreu um poste ou cabo desde o passo anterior? Prende ali.</summary>
        void LinhaNosObstaculos()
        {
            if (!colideObstaculos) return;
            bool salto = false;
            for (int k = 0; k < 9; k++)
            {
                amostra[k] = linePts[k * 4];
                if (amostraPronta && (amostra[k] - amostraAnt[k]).sqrMagnitude > 15f * 15f) salto = true;   // teleporte: só recomeça
            }
            if (amostraPronta && !salto && ObstaculosPipa.VarreLinha(amostraAnt, amostra, 9, RAIO_LINHA, out var gancho, out var eixo, out _))
            {
                Enroscar(gancho, eixo, true);
                return;
            }
            System.Array.Copy(amostra, amostraAnt, 9);
            amostraPronta = true;
        }

        /// <summary>
        /// Prendeu em <paramref name="gancho"/> (no poste/cabo de direção <paramref name="eixo"/>): pela linha (a pipa fica pendurada
        /// pela própria linha e a sobra da linha arrebentada pende do nó) ou pela própria pipa (presa pela rabiola/cauda, a linha
        /// arrebentada pende dela). Fica lá uma cópia; esta volta para a mão e o dono perde a pipa.
        /// </summary>
        void Enroscar(Vector3 gancho, Vector3 eixo, bool pelaLinha)
        {
            if (!Active) return;
            var presa = new Pipa(windField, CorVela, false) { owner = owner, leve = true, colideObstaculos = false, canCutLines = false, canBeCut = false };
            presa.CopiarVisualDe(this);
            presa.position = position; presa.prev = position; presa.velocity = velocity * 0.4f; presa.heading = heading; presa.anchor = anchor;
            presa.state = EstadoPipa.Cortada;
            presa.Pendurar(gancho, eixo, pelaLinha, anchor);
            presa.SetVisible(true);
            PipasEnroscadas.Adicionar(presa);
            SoltarEngate();
            lineWear = 0f; giroSoltar = 0f; amostraPronta = false;
            state = EstadoPipa.Guardada;
            SetVisible(false);
            EnroscouEm = Time.time;
            AoEnroscar?.Invoke(this, presa);
        }

        /// <summary>Mesmo corpo (cópia exata, com as imperfeições e a cauda do modelo), rabiola, linha e acabamento de <paramref name="de"/>.</summary>
        void CopiarVisualDe(Pipa de)
        {
            Object.Destroy(kiteMesh.gameObject);
            kiteMesh = Object.Instantiate(de.kiteMesh.gameObject, raiz.transform).transform;
            kiteMesh.SetPositionAndRotation(de.kiteMesh.position, de.kiteMesh.rotation);
            kiteMesh.gameObject.SetActive(true);
            var fis = PipasModelos.Fisica(kiteMesh.gameObject);
            if (fis != null) fis.vento = windField;
            ModeloAtual = de.ModeloAtual; MaterialAtual = de.MaterialAtual; CorVela = de.CorVela; CorBaixo = de.CorBaixo; tail = de.tail;
            CorRabiolaA = de.CorRabiolaA; CorRabiolaB = de.CorRabiolaB;
            rabiola.CopiarDe(de.rabiola);
            lineObj.sharedMaterial = de.lineObj.sharedMaterial;
            lineObj.widthMultiplier = de.lineObj.widthMultiplier;
            lineObj.startColor = de.lineObj.startColor; lineObj.endColor = de.lineObj.endColor;
            nivelArmacao = de.nivelArmacao; nivelCabresto = de.nivelCabresto;
            AplicarAcabamentoPecas();   // os blocos de material não vêm na cópia
        }

        void Pendurar(Vector3 gancho, Vector3 eixo, bool pelaLinha, Vector3 mao)
        {
            noFixo = gancho;
            eixoFixo = eixo.sqrMagnitude > 1e-6f ? eixo.normalized : Vector3.right;
            enroscadaPelaLinha = pelaLinha;
            var lado = mao - gancho; lado.y = 0f;
            sobraDir = lado.sqrMagnitude > 1e-4f ? lado.normalized : Vector3.forward;
            chaoSob = Physics.Raycast(gancho + Vector3.up * 0.2f, Vector3.down, out var h, 80f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore) ? h.point.y : gancho.y - 8f;
            if (pelaLinha)
            {
                // pendurada pela própria linha: cai até ficar a até 6 m do nó (sem chegar no chão), a linha escorrega pelo cabo
                cordaAlvo = Mathf.Clamp(gancho.y - chaoSob - 1.2f, 0.8f, 6f);
                emboladaCorda = Mathf.Max(cordaAlvo, Vector3.Distance(gancho, position));
            }
            else cordaAlvo = emboladaCorda = PrepararCordaEmbolada();   // a rabiola/cauda enrolou no cabo
        }

        /// <summary>Pendurada no ponto preso: pela linha, o cabresto (no bico) aponta para o nó; pela rabiola, a ponta de baixo.</summary>
        void VisualEnroscada(float dt)
        {
            var P = noFixo.Value; var tang = eixoFixo;
            var paraNo = P - position;
            if (paraNo.sqrMagnitude < 1e-6f) paraNo = Vector3.up;
            paraNo.Normalize();
            nose = enroscadaPelaLinha ? paraNo : -paraNo;
            var w = windField.Amostra(position);
            var face = w - nose * Vector3.Dot(w, nose);
            if (face.sqrMagnitude < 1e-4f) face = Tri.Cruz(nose, tang);
            if (face.sqrMagnitude < 1e-6f) face = Tri.Cruz(nose, Vector3.right);
            face.Normalize();
            kiteMesh.SetPositionAndRotation(position, Quaternion.AngleAxis(Mathf.Sin(tumble * 1.7f) * 30f, nose) * Quaternion.LookRotation(face, nose));
            var cauda = position + nose * (-0.45f * ESCALA);
            int n = linePts.Length;
            if (enroscadaPelaLinha)
            {
                if (tail) { rabiola.SetVisible(true); rabiola.Update(dt, cauda); }
                // a sobra da linha arrebentada pende do nó (para o lado de quem empinava); do nó até o cabresto a linha segura a pipa
                int m = n / 2;
                for (int i = 0; i <= m; i++) linePts[i] = Sobra(P, 1f - i / (float)m);
                float corda = Vector3.Distance(P, position);
                for (int i = m + 1; i < n; i++)
                {
                    float t = (i - m) / (float)(n - 1 - m);
                    var p = Vector3.Lerp(P, position, t);
                    p.y -= Mathf.Max(0f, emboladaCorda - corda) * 0.5f * 4f * t * (1f - t);
                    linePts[i] = p;
                }
                lineObj.enabled = true;
                lineObj.SetPositions(linePts);
                return;
            }
            var fis = tail ? null : PipasModelos.Fisica(kiteMesh.gameObject);
            if (tail) { rabiola.SetVisible(true); rabiola.Update(dt, cauda, P, tang); }
            else if (fis != null && fis.Presa) { fis.pontaPresa = P; fis.eixoPreso = tang; }
            else
            {
                // sem cauda: o pedaço da própria linha da ponta de baixo até o nó, enrolado no cabo (como a embolada)
                int ate = 20;
                float c2 = Vector3.Distance(cauda, P);
                for (int i = 0; i <= ate; i++)
                {
                    float t = i / (float)ate;
                    var p = Vector3.Lerp(cauda, P, t);
                    p.y -= Mathf.Max(0f, 1.25f - c2) * 0.5f * 4f * t * (1f - t);
                    lineObj.SetPosition(i, p);
                }
                for (int i = ate + 1; i < n; i++) lineObj.SetPosition(i, Enrolada(P, tang, i - ate));
                lineObj.enabled = true;
                return;
            }
            // a linha arrebentada pende do cabresto
            for (int i = 0; i < n; i++) linePts[i] = Sobra(position, i / (float)(n - 1));
            lineObj.enabled = true;
            lineObj.SetPositions(linePts);
        }

        /// <summary>Ponto da linha arrebentada pendurada de <paramref name="de"/> (s = 0 no ponto preso, 1 na ponta solta), balançando no vento.</summary>
        Vector3 Sobra(Vector3 de, float s)
        {
            float comp = Mathf.Clamp(de.y - chaoSob - 0.4f, 0.2f, SOBRA_MAX);
            var w = windField.Amostra(de); w.y = 0f;
            float bal = Mathf.Sin(tumble * 0.8f + s * 2f) * 0.25f;
            return de + sobraDir * (0.35f * s) + Vector3.down * (comp * s) + w * (0.03f * comp * s * s) + Tri.Cruz(Vector3.up, sobraDir) * (bal * s * s);
        }

        /// <summary>Apaga a pipa do mundo (a enroscada mais velha, quando passam do limite).</summary>
        public void Destruir()
        {
            if (raiz != null) Object.Destroy(raiz);
        }

        /// <summary>Linha de cima em que esta está engarranchada por baixo (nulo = solta).</summary>
        public Pipa EngateEm { get; private set; }
        /// <summary>Onde está o nó, na linha de cima (0 = mão de quem está em cima, 1 = pipa dela).</summary>
        public float engateFracao;
        /// <summary>Há quanto tempo (s) está engarranchada.</summary>
        public float engateT;
        /// <summary>O nó: o ponto da linha de cima em que esta linha está presa.</summary>
        public Vector3 NoDoEngate => EngateEm != null ? EngateEm.PontoNaLinha(engateFracao, out _) : anchor;

        /// <summary>
        /// Esta linha passou por baixo da de <paramref name="cima"/> e engarranchou em <paramref name="fracaoCima"/> da linha de cima:
        /// da mão até o nó ela fica presa e do nó até a pipa ela sai dele (a linha dobra ali e não atravessa a outra).
        /// </summary>
        public void Engatar(Pipa cima, float fracaoCima)
        {
            if (cima == null || cima == this || !Active || cima.EngateEm == this) return;
            EngateEm = cima;
            engateFracao = Mathf.Clamp(fracaoCima, 0.03f, 0.97f);
            engateT = 0f;
            var no = NoDoEngate;
            float ateNo = Vector3.Distance(anchor, no), dobrada = ateNo + Vector3.Distance(no, position);
            if (dobrada - ateNo < 2f) { EngateEm = null; return; }   // a pipa já está no nó: passa
            lineLength = Mathf.Clamp(Mathf.Max(lineLength, dobrada), 1.5f, Mathf.Max(maxLine, dobrada));   // a dobra gasta linha: sem pulo da pipa
        }

        /// <summary>Desengata (a de cima cortou, saiu do ar, ou esta chegou no nó).</summary>
        public void SoltarEngate() => EngateEm = null;

