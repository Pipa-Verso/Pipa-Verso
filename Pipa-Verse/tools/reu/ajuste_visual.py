p='D:/Pipa Verse/Pipa-Verse/tools/reu/unity/Scripts/ReuPipa.cs'
raw=open(p,'rb').read().decode('utf-8'); crlf='\r\n' in raw; s=raw.replace('\r\n','\n')
def rep(a,b):
    global s
    assert s.count(a)==1,(a[:60],s.count(a)); s=s.replace(a,b)
rep("""        public Func<Vector3> mao, pes;""","""        public Func<Vector3> mao, pes;
        /// <summary>Mão esquerda (onde fica a meada, animação aprovada: ela tira a meada do bolso esquerdo e segura até o q45 do arremesso).</summary>
        public Func<Vector3> maoEsq;""")
rep("""        float giroPedra;
""","""        float giroPedra;
        // meada (as voltas de linha, Ø 6,8 cm) na mão esquerda; no q45 do arremesso cai no chão e a linha corre dela
        Transform meada; MeshRenderer rMeada; LineRenderer linhaMeada;
        Vector3 meadaVel; bool meadaSolta, meadaNoChao;
        static Mesh malhaMeada;
""")
rep("""            giroPedra = UnityEngine.Random.Range(0f, 360f);
            Mostrar(false);""","""            giroPedra = UnityEngine.Random.Range(0f, 360f);
            var mo = new GameObject("MeadaReu", typeof(MeshFilter), typeof(MeshRenderer));
            mo.transform.SetParent(transform, false);
            mo.layer = Tri.CamadaPipa;
            mo.GetComponent<MeshFilter>().sharedMesh = MalhaMeada(cfg.raioMeada);
            rMeada = mo.GetComponent<MeshRenderer>();
            rMeada.sharedMaterial = MateriaisBase.Lit(new Color(cfg.corLinha.r, cfg.corLinha.g, cfg.corLinha.b), 0.12f);
            meada = mo.transform;
            var lm = new GameObject("LinhaMeada");
            lm.transform.SetParent(transform, false);
            lm.layer = Tri.CamadaPipa;
            linhaMeada = lm.AddComponent<LineRenderer>();
            linhaMeada.useWorldSpace = true; linhaMeada.positionCount = 2; linhaMeada.numCapVertices = 0; linhaMeada.alignment = LineAlignment.View;
            linhaMeada.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; linhaMeada.receiveShadows = false;
            linhaMeada.sharedMaterial = linha.sharedMaterial; linhaMeada.startColor = linhaMeada.endColor = cfg.corLinha;
            Mostrar(false);""")
rep("""            linha.positionCount = Fisica.N;
            return Fisica;""","""            linha.positionCount = Fisica.N;
            meadaSolta = meadaNoChao = false; meadaVel = Vector3.zero;
            return Fisica;""")
rep("""            if (linha != null && linha.enabled != v) linha.enabled = v;
            if (rPedra != null && rPedra.enabled != v) rPedra.enabled = v;""","""            if (linha != null && linha.enabled != v) linha.enabled = v;
            if (rPedra != null && rPedra.enabled != v) rPedra.enabled = v;
            if (rMeada != null && rMeada.enabled != v) rMeada.enabled = v;
            if (linhaMeada != null && linhaMeada.enabled != v) linhaMeada.enabled = v;""")
rep("""            Fisica.Passo(Time.deltaTime, mao(), pes());
            aoPasso?.Invoke(this);
            Desenhar();""","""            if (maoEsq != null) Fisica.MaoEsquerda = maoEsq();
            Fisica.Passo(Time.deltaTime, mao(), pes());
            aoPasso?.Invoke(this);
            Meada(Time.deltaTime);
            Desenhar();""")
rep("""            Array.Copy(n, pts, N);
            pts[N - 1] = p + dir * (cfg.raioPedra * 0.78f);   // a linha amarra no alto da pedra
            linha.SetPositions(pts);
            Largura(pts, N);
        }""","""            Array.Copy(n, pts, N);
            pts[N - 1] = p + dir * (cfg.raioPedra * 0.78f);   // a linha amarra no alto da pedra
            linha.SetPositions(pts);
            Largura(pts, N);
            bool lv = Fisica.LinhaVisivel;
            if (linha.enabled != lv) linha.enabled = lv;
            // da meada até a pinça/mão direita passa a linha que ainda vai sair (antes do q20 está toda enrolada)
            if (linhaMeada.enabled != lv) linhaMeada.enabled = lv;
            if (lv) { linhaMeada.SetPosition(0, meada.position); linhaMeada.SetPosition(1, n[0]); linhaMeada.widthCurve = AnimationCurve.Constant(0f, 1f, linha.widthCurve.Evaluate(0f)); }
        }

        /// <summary>A meada: na mão esquerda (deitada no eixo da mão) até cair; caindo, gravidade e chão de verdade; no chão, deitada.</summary>
        public void Meada(float dt)
        {
            if (Fisica == null) return;
            var f = Fisica;
            if (f.MeadaNaMao && !meadaSolta)
            {
                var m = f.MaoEsquerda != Vector3.zero ? f.MaoEsquerda : f.Bolso();
                meada.SetPositionAndRotation(m, Quaternion.LookRotation(f.Direita, Vector3.up) * Quaternion.Euler(90f, 0f, 0f));
                return;
            }
            if (!meadaSolta) { meadaSolta = true; meadaVel = Vector3.zero; }
            if (meadaNoChao) return;
            meadaVel += Vector3.down * 9.81f * dt;
            var de = meada.position; var mov = meadaVel * dt; float L = mov.magnitude;
            float r = cfg.raioMeada;
            if (L > 1e-6f && Physics.SphereCast(de, r * 0.5f, mov / L, out var h, L, Tri.MascaraCenario, QueryTriggerInteraction.Ignore))
            {
                // deita no chão: o centro fica a meia grossura da volta acima da superfície
                meada.SetPositionAndRotation(h.point + h.normal * 0.007f, Quaternion.FromToRotation(Vector3.up, h.normal));
                meadaNoChao = true;
                return;
            }
            meada.position = de + mov;
        }

        /// <summary>Meada = toro (voltas de linha): 72 × 16 faixas (5° na volta grande), grossura 1,4 cm.</summary>
        static Mesh MalhaMeada(float raio)
        {
            if (malhaMeada != null) return malhaMeada;
            const int A = 72, B = 16; float R = raio - 0.007f, rr = 0.007f;
            var v = new Vector3[(A + 1) * (B + 1)]; var nn = new Vector3[v.Length]; var uv = new Vector2[v.Length];
            for (int i = 0; i <= A; i++)
                for (int j = 0; j <= B; j++)
                {
                    float a = 2f * Mathf.PI * i / A, b = 2f * Mathf.PI * j / B;
                    var c = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    var nrm = c * Mathf.Cos(b) + Vector3.up * Mathf.Sin(b);
                    // voltas de linha: leve ondulação a cada volta (não é anel liso)
                    float onda = 1f + 0.06f * Mathf.Sin(a * 37f + b * 2f);
                    v[i * (B + 1) + j] = c * R + nrm * (rr * onda);
                    nn[i * (B + 1) + j] = nrm; uv[i * (B + 1) + j] = new Vector2(i / (float)A, j / (float)B);
                }
            var t = new int[A * B * 6]; int k = 0;
            for (int i = 0; i < A; i++)
                for (int j = 0; j < B; j++)
                {
                    int i0 = i * (B + 1) + j, i1 = i0 + 1, i2 = i0 + B + 1, i3 = i2 + 1;
                    t[k++] = i0; t[k++] = i1; t[k++] = i2; t[k++] = i1; t[k++] = i3; t[k++] = i2;
                }
            malhaMeada = new Mesh { name = "MeadaReu", vertices = v, normals = nn, uv = uv, triangles = t };
            malhaMeada.RecalculateBounds();
            return malhaMeada;
        }""")
open(p,'wb').write((s.replace('\n','\r\n') if crlf else s).encode('utf-8'))
print('ok')
