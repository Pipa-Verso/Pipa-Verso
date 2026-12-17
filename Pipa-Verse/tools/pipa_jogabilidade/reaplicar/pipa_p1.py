import sys
p = sys.argv[1]
s = open(p, encoding='utf-8').read()
def rep(old, new, cnt=1):
    global s
    n = s.count(old)
    if n != cnt: sys.exit(f"ERRO {n}x: {old[:90]!r}")
    s = s.replace(old, new)

# 1) construtor sem malha (cópia da pipa que enroscou)
rep('''        public Pipa(Vento windField, Color sailColor)
        {
            CorVela = sailColor;
            this.windField = windField;
            raiz = new GameObject("Pipa");
            raiz.layer = Tri.CamadaPipa;
            kiteMesh = ConstruirMalha(sailColor).transform;''', '''        public Pipa(Vento windField, Color sailColor) : this(windField, sailColor, true) { }

        /// <summary><paramref name="comMalha"/> = false: sem o corpo da pipa (a pipa enroscada recebe a cópia do corpo de quem enroscou).</summary>
        Pipa(Vento windField, Color sailColor, bool comMalha)
        {
            CorVela = sailColor;
            this.windField = windField;
            raiz = new GameObject("Pipa");
            raiz.layer = Tri.CamadaPipa;
            kiteMesh = comMalha ? ConstruirMalha(sailColor).transform : new GameObject("PipaVazia").transform;''')

# 2) Cortar/Sumir/Guardar/Lancar soltam o engate
rep('''            if (!Active) return;
            state = EstadoPipa.Cortada;
            lineObj.enabled = false;''', '''            if (!Active) return;
            SoltarEngate();
            state = EstadoPipa.Cortada;
            lineObj.enabled = false;''')
rep('''            Desembolar();   // 29/10/2026 (item 9): sumiu = não fica pendurada (nem é aparada depois)
            state = EstadoPipa.Guardada;''', '''            Desembolar();   // 29/10/2026 (item 9): sumiu = não fica pendurada (nem é aparada depois)
            SoltarEngate();
            state = EstadoPipa.Guardada;''')
rep('''            ApararEmboladas();   // 29/10/2026 (item 9): a embolada vem junto com a linha
            state = EstadoPipa.Guardada;
            SetVisible(false);
        }''', '''            ApararEmboladas();   // 29/10/2026 (item 9): a embolada vem junto com a linha
            SoltarEngate();
            state = EstadoPipa.Guardada;
            SetVisible(false);
        }''')
rep('''            if (EmboladaEm != null) Desembolar();   // 29/10/2026 (item 9)
            var w = windField.DirecaoBase();''', '''            if (EmboladaEm != null) Desembolar();   // 29/10/2026 (item 9)
            SoltarEngate();
            amostraPronta = false;
            var w = windField.DirecaoBase();''')

# 3) Recolher / PararRecolher
rep('''        public void Recolher()
        {
            if (!Active) return;
            state = EstadoPipa.Recolhendo;
        }''', '''        public void Recolher()
        {
            if (!Active) return;
            state = EstadoPipa.Recolhendo;
        }

        /// <summary>
        /// 30/10/2026 (Eduardo: "quando apertarmos F a linha só deve ser recolhida se ficar apertado F, se soltar a linha para até onde
        /// ela foi recolhida"): soltou o F, a pipa volta a voar com a linha do tamanho em que parou.
        /// </summary>
        public void PararRecolher()
        {
            if (state != EstadoPipa.Recolhendo) return;
            state = EstadoPipa.Voando;
            lineLength = Mathf.Clamp(Mathf.Min(lineLength, Vector3.Distance(position, anchor) + 0.2f), 1.5f, maxLine);
        }''')

# 4) Update: enroscada (cortada presa num ponto fixo) e teste da linha nos postes/fios
rep('''                for (int i = 0; i < SUBPASSOS && state == EstadoPipa.Cortada; i++) { if (EmboladaEm != null) PassoEmbolada(hc); else PassoCortada(hc); }''',
    '''                for (int i = 0; i < SUBPASSOS && state == EstadoPipa.Cortada; i++) { if (EmboladaEm != null || noFixo.HasValue) PassoEmbolada(hc); else PassoCortada(hc); }''')
rep('''            for (int i = 0; i < SUBPASSOS && Active; i++) { subUltimo = i == SUBPASSOS - 1; Passo(h, controls); }
            if (Active) AtualizarVisual(dt);
        }''', '''            for (int i = 0; i < SUBPASSOS && Active; i++) { subUltimo = i == SUBPASSOS - 1; Passo(h, controls); }
            if (Active) AtualizarVisual(dt);
            if (Active) LinhaNosObstaculos();
        }''')

# 5) Passo: linha que vai até o nó do engate
rep('''        void Passo(float dt, ControlesPipa controls)
        {
            float before = lineLength;''', '''        void Passo(float dt, ControlesPipa controls)
        {
            float before = lineLength;
            engateT += dt;''')
rep('''            var wind = windField.Amostra(position);
            var apparent = wind - velocity;
            float speed = apparent.magnitude;
            float q = 0.5f * DENSIDADE_AR * speed * speed;

            d = position - anchor;
            float dist = Mathf.Max(d.magnitude, 1e-4f);''', '''            // 30/10/2026: engarranchada por baixo na linha de outra pipa: daqui até a pipa a linha sai do nó (a parte da mão até o nó
            // fica presa); se a pipa chegou no nó (recolheu até lá) ou a de cima saiu do ar, desengata
            var ancora = anchor; float linha = lineLength;
            if (EngateEm != null)
            {
                if (!EngateEm.Active || EngateEm.EngateEm == this) SoltarEngate();
                else
                {
                    var no = NoDoEngate;
                    float ateNo = Vector3.Distance(anchor, no);
                    if (lineLength - ateNo < 2f) SoltarEngate();
                    else { ancora = no; linha = lineLength - ateNo; }
                }
            }

            var wind = windField.Amostra(position);
            var apparent = wind - velocity;
            float speed = apparent.magnitude;
            float q = 0.5f * DENSIDADE_AR * speed * speed;

            d = position - ancora;
            float dist = Mathf.Max(d.magnitude, 1e-4f);''')
rep('''            float tensionNow = 0f;
            d = position - anchor;
            float newDist = d.magnitude;
            if (newDist > lineLength)
            {
                d /= newDist;
                position = anchor + d * lineLength;''', '''            float tensionNow = 0f;
            d = position - ancora;
            float newDist = d.magnitude;
            if (newDist > linha)
            {
                d /= newDist;
                position = ancora + d * linha;''')
rep('''            float slackLen = lineLength - Vector3.Distance(position, anchor);
            float targetTaut = 1f - Tri.SmoothStep(slackLen, 0.1f, slackLength);''', '''            float slackLen = linha - Vector3.Distance(position, ancora);
            float targetTaut = 1f - Tri.SmoothStep(slackLen, 0.1f, slackLength);''')
rep('''                if (leve) prev = inicioPasso;   // leve: um raio cobrindo os 4 subpassos
                if (Colidir()) return;
            }''', '''                if (leve) prev = inicioPasso;   // leve: um raio cobrindo os 4 subpassos
                if (Colidir()) return;
                // 30/10/2026: a pipa bateu num poste ou cabo: fica grudada lá e o dono perde a pipa
                if (colideObstaculos && ObstaculosPipa.Toca(prev, position, RAIO_PIPA, out var gancho, out var eixoFio)) { Enroscar(gancho, eixoFio, false); return; }
            }''')

# 6) Visual: enroscada e linha com o nó do engate
rep('''            if (Embolada) { VisualEmbolada(dt); return; }   // 29/10/2026 (item 9)''', '''            if (Enroscada) { VisualEnroscada(dt); return; }   // 30/10/2026
            if (Embolada) { VisualEmbolada(dt); return; }   // 29/10/2026 (item 9)''')
rep('''            else
            {
                d = (position - anchor).normalized;
            }
            CalcularBico();''', '''            else
            {
                d = (position - (EngateEm != null ? NoDoEngate : anchor)).normalized;
            }
            CalcularBico();''')
rep('''            float dist = Vector3.Distance(position, anchor);
            float slackLen = Mathf.Max(0f, lineLength - dist);
            float sag = Mathf.Min(dist * 0.35f, Mathf.Sqrt(slackLen * dist) * 0.5f) + dist * 0.01f;
            for (int i = 0; i <= 32; i++)
            {
                float t = i / 32f;
                var p = Vector3.Lerp(anchor, position, t);
                p.y -= sag * 4f * t * (1f - t);
                linePts[i] = p;
            }''', '''            if (EngateEm != null)
            {
                // engarranchada: da mão até o nó (esticada, presa na linha de cima) e do nó até a pipa
                var no = NoDoEngate;
                float a1 = Vector3.Distance(anchor, no), a2 = Vector3.Distance(no, position);
                int m = Mathf.Clamp(Mathf.RoundToInt(32f * a1 / Mathf.Max(0.01f, a1 + a2)), 1, 31);
                float folga = Mathf.Max(0f, lineLength - a1 - a2);
                float sag2 = Mathf.Min(a2 * 0.35f, Mathf.Sqrt(folga * a2) * 0.5f) + a2 * 0.01f;
                for (int i = 0; i <= m; i++) { float t = i / (float)m; var p = Vector3.Lerp(anchor, no, t); p.y -= a1 * 0.01f * 4f * t * (1f - t); linePts[i] = p; }
                for (int i = m + 1; i <= 32; i++) { float t = (i - m) / (float)(32 - m); var p = Vector3.Lerp(no, position, t); p.y -= sag2 * 4f * t * (1f - t); linePts[i] = p; }
            }
            else
            {
                float dist = Vector3.Distance(position, anchor);
                float slackLen = Mathf.Max(0f, lineLength - dist);
                float sag = Mathf.Min(dist * 0.35f, Mathf.Sqrt(slackLen * dist) * 0.5f) + dist * 0.01f;
                for (int i = 0; i <= 32; i++)
                {
                    float t = i / 32f;
                    var p = Vector3.Lerp(anchor, position, t);
                    p.y -= sag * 4f * t * (1f - t);
                    linePts[i] = p;
                }
            }''')

# 7) PassoEmbolada: nó fixo (enroscada)
rep('''            var v = EmboladaEm;
            if (v == null || !v.Active) { Desembolar(); PassoCortada(dt); return; }
            emboladaT += dt;
            if (emboladaSolta > 0f && emboladaT >= emboladaSolta) { Desembolar(); velocity.y += 1f; PassoCortada(dt); return; }
            var P = v.PontoNaLinha(emboladaFracao, out _);
            if (emboladaSolta <= 0f && emboladaT > 1f && (P - v.anchor).magnitude < DIST_APARAR) { v.Aparar(this); return; }
''', '''            Vector3 P;
            if (noFixo.HasValue) { P = noFixo.Value; emboladaCorda = Mathf.MoveTowards(emboladaCorda, cordaAlvo, 4f * dt); }   // 30/10/2026: enroscada no poste/fio (a linha escorrega até pendurar)
            else
            {
                var v = EmboladaEm;
                if (v == null || !v.Active) { Desembolar(); PassoCortada(dt); return; }
                emboladaT += dt;
                if (emboladaSolta > 0f && emboladaT >= emboladaSolta) { Desembolar(); velocity.y += 1f; PassoCortada(dt); return; }
                P = v.PontoNaLinha(emboladaFracao, out _);
                if (emboladaSolta <= 0f && emboladaT > 1f && (P - v.anchor).magnitude < DIST_APARAR) { v.Aparar(this); return; }
            }
''')

# 8) Rabiola: comprimento e cópia do estado
rep('''        public void Reset(Vector3 at)
        {''', '''        /// <summary>Laços em uso.</summary>
        public int Lacos => n - 1;

        /// <summary>30/10/2026: mesma forma, comprimento e cores de <paramref name="o"/> (a pipa enroscada continua de onde a rabiola estava).</summary>
        public void CopiarDe(Rabiola o)
        {
            Comprimento(o.Lacos);
            for (int i = 0; i < n; i++) { points[i] = o.points[i]; prev[i] = o.prev[i]; }
            matA.CopyPropertiesFromMaterial(o.matA); matB.CopyPropertiesFromMaterial(o.matB);
            obj.sharedMaterial = o.obj.sharedMaterial; obj.widthMultiplier = o.obj.widthMultiplier;
        }

        public void Reset(Vector3 at)
        {''')

# 9) Bloco novo antes de "// ---- chuva (etapa 5)"
NOVO = open(sys.argv[2], encoding='utf-8').read()
rep('''        // ------------------------------------------------------------ chuva (etapa 5): brilho molhado da vela impermeável''',
    NOVO + '''        // ------------------------------------------------------------ chuva (etapa 5): brilho molhado da vela impermeável''')

open(p, 'w', encoding='utf-8').write(s)
print("ok")
