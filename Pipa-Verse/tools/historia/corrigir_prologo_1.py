"""Correções do 1º teste em Play do Prólogo (15/10/2026). Rodar com o Unity FORA do Play."""
import os
SCR = os.path.join(os.path.dirname(__file__), '..', '..', 'PipaVerse-Unity63', 'Assets', 'PipaVerse', 'Scripts')


def edit(rel, pares):
    p = os.path.join(SCR, rel)
    b = open(p, 'rb').read()
    bom = b.startswith(b'\xef\xbb\xbf')
    t = b.decode('utf-8-sig')
    crlf = '\r\n' in t
    t = t.replace('\r\n', '\n')
    for a, c in pares:
        assert a in t, (rel, a[:70])
        t = t.replace(a, c, 1)
    if crlf:
        t = t.replace('\n', '\r\n')
    open(p, 'w', encoding='utf-8-sig' if bom else 'utf-8', newline='').write(t)
    print('ok', rel)


edit('JogoPrologo.cs', [
    ("""            EntrarNoJogo();
            pipa.Guardar();
            gps.MostrarMini(false);""", """            EntrarNoJogo();
            pipa.Guardar();
            gps.MostrarMini(false);
            HudDoMundo(false);"""),
    ("""                rig.primeiraPessoa = true;
                rig.pitch = -0.25f;""", """                rig.primeiraPessoa = true;
                rig.pitch = -0.6f;   // olhando para baixo: a caixa no chão aparece logo de cara"""),
    ("""            rig.yaw = Mathf.Atan2(e.forward.x, -e.forward.z);
            rig.pitch = 0.05f;
            distanciaFora = 5.5f;
            rig.distancia = 2.2f;
            LuzDeDentro(true);""", """            rig.yaw = Mathf.Atan2(e.forward.x, -e.forward.z);
            rig.pitch = 0.25f;     // 3ª pessoa: câmera na altura do ombro, sem colar no teto
            distanciaFora = 5.5f;
            rig.distancia = 2.0f;
            LuzDeDentro(true);
            AbaixarBrilhoLampadas(salaPrologo);"""),
    ("""        void LuzDeDentro(bool dentro)""", """        /// <summary>O vidro da lâmpada vem do Blender com brilho forte; no Unity ele estoura a tela (bloom). Baixa para 12 %.</summary>
        static void AbaixarBrilhoLampadas(Transform sala)
        {
            foreach (var r in sala.GetComponentsInChildren<Renderer>(true))
                foreach (var m in r.materials)
                    if (m != null && (m.name.StartsWith("Lampada") || m.name.StartsWith("Tela_Notificacao")) && m.HasProperty("_EmissionColor"))
                        m.SetColor("_EmissionColor", m.GetColor("_EmissionColor") * 0.12f);
        }

        GameObject[] hudMundo;
        /// <summary>Moedas, vento e relógio somem no Prólogo (a cena é narrativa; o relógio do mundo não vale dentro dela).</summary>
        void HudDoMundo(bool v)
        {
            if (hudMundo == null)
            {
                var lista = new List<GameObject>();
                foreach (var t in hud.canvas.GetComponentsInChildren<Transform>(true))
                    if (t.name == "moedas" || t.name == "wind") lista.Add(t.gameObject);
                var rel = GameObject.Find("Relogio");
                if (rel != null) lista.Add(rel);
                hudMundo = lista.ToArray();
            }
            foreach (var g in hudMundo) if (g != null) g.SetActive(v);
        }

        void LuzDeDentro(bool dentro)"""),
    ("""            Bounds? casa = null; Vector3? porta = null;
            if (casas != null)
                foreach (Transform t in casas)
                {
                    if (!t.name.StartsWith("Casa_G129")) continue;
                    var r = t.GetComponentInChildren<Renderer>();
                    if (r == null) continue;
                    if (casa == null) casa = r.bounds; else { var b = casa.Value; b.Encapsulate(r.bounds); casa = b; }
                    if (t.name.Contains("Porta") && porta == null) porta = r.bounds.center;
                }
            var p = porta ?? (casa.HasValue ? casa.Value.center : spawn);
            if (casa.HasValue)
            {
                var f = p - casa.Value.center; f.y = 0f;
                if (f.sqrMagnitude > 0.01f) fora = Mathf.Abs(f.x) > Mathf.Abs(f.z) ? new Vector3(Mathf.Sign(f.x), 0, 0) : new Vector3(0, 0, Mathf.Sign(f.z));
            }
            p.y = AlturaChao(p.x, p.z);
            return p;""", """            Bounds? paredes = null, porta = null;
            if (casas != null)
                foreach (Transform t in casas)
                {
                    if (!t.name.StartsWith("Casa_G129")) continue;
                    var r = t.GetComponentInChildren<Renderer>();
                    if (r == null) continue;
                    if (t.name.Contains("Paredes")) paredes = r.bounds;
                    if (t.name.Contains("Porta") && porta == null) porta = r.bounds;
                }
            if (porta == null) { Debug.LogWarning("[Prologo] porta da casa G129 não encontrada"); return spawn; }
            var pb = porta.Value;
            // a porta é fina: o lado fino diz para onde ela abre; o sinal é o lado oposto ao miolo da casa
            var miolo = paredes.HasValue ? paredes.Value.center : pb.center;
            fora = pb.size.x < pb.size.z ? new Vector3(Mathf.Sign(pb.center.x - miolo.x), 0, 0) : new Vector3(0, 0, Mathf.Sign(pb.center.z - miolo.z));
            var p = new Vector3(pb.center.x, pb.min.y, pb.center.z);
            // chão logo na frente da porta (raio começando abaixo de toldos e marquises)
            var q = p + fora * 1.0f;
            if (Physics.Raycast(q + Vector3.up * 0.8f, Vector3.down, out var h, 3f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) p.y = h.point.y;
            return p;"""),
    ("""            LimparInterativos();
            Vector3 porta = PortaCasaJogador(out var fora);
            StartCoroutine(Transicao(() =>""", """            LimparInterativos();
            hud.Objetivo("");
            Vector3 porta = PortaCasaJogador(out var fora);
            StartCoroutine(Transicao(() =>"""),
    ("""            var logo = Resources.Load<Texture2D>("TelaInicial/logo");
            if (logo != null)
            {
                var img = new GameObject("logo", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
                img.transform.SetParent(go.transform, false); img.texture = logo;
                float h = 300f, w = h * logo.width / (float)logo.height;
                UIUtil.Ancorar(img.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 60), new Vector2(w, h));
            }
            var txt = Pv.Texto(go.transform, "titulo", "Pipa Verso", 64, Color.white, TextAnchor.MiddleCenter, true);
            UIUtil.Ancorar(txt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -130), new Vector2(900, 90));""",
     """            // o logo atual ainda diz Pipa Verse; a Bíblia fixa o nome Pipa Verso: só o texto até o logo novo chegar
            var txt = Pv.Texto(go.transform, "titulo", "Pipa Verso", 110, Color.white, TextAnchor.MiddleCenter, true);
            UIUtil.Ancorar(txt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(1100, 150));
            var ol = txt.gameObject.AddComponent<Outline>(); ol.effectColor = new Color(0.6f, 0.25f, 0.08f, 0.9f); ol.effectDistance = new Vector2(4, -4);"""),
    ("""            emPrologo = false;
            MotorHistoria.EmCena = false;""", """            emPrologo = false;
            MotorHistoria.EmCena = false;
            HudDoMundo(true);"""),
])
edit('JogoDemo.cs', [("""        bool PipaLiberada()
        {
            if (missao == null""", """        bool PipaLiberada()
        {
            if (emPrologo) return false;   // 15/10/2026: no Prólogo não tem pipa
            if (missao == null""")])
edit(os.path.join('Historia', 'CampoTextoUI.cs'), [
    ('new Vector2(0, 40), new Vector2(560, 210), null, 22f, 6f);', 'new Vector2(0, 40), new Vector2(560, 240), null, 22f, 6f);'),
    ('UIUtil.Ancorar(perguntaEl.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -44), new Vector2(520, 60));',
     'UIUtil.Ancorar(perguntaEl.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -38), new Vector2(520, 40));'),
    ('UIUtil.Ancorar(fundo.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 4), new Vector2(440, 44));',
     'UIUtil.Ancorar(fundo.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -5), new Vector2(440, 44));'),
])
edit(os.path.join('Demo', 'CriacaoGenies.cs'), [
    ("""            botoesAba[Aba.Roupas].gameObject.SetActive(roupas);
            MudarAba(roupas ? Aba.Roupas : Aba.Corpo);""", """            botoesAba[Aba.Roupas].gameObject.SetActive(roupas);
            // sozinha, a aba Roupas vai para a primeira posição (não fica solta no fim da fileira)
            var rtRoupas = (RectTransform)botoesAba[Aba.Roupas].transform;
            if (posRoupas == null) posRoupas = rtRoupas.anchoredPosition;
            rtRoupas.anchoredPosition = roupas ? new Vector2(20, posRoupas.Value.y) : posRoupas.Value;
            MudarAba(roupas ? Aba.Roupas : Aba.Corpo);"""),
    ("""        bool modoEtapa;
        Action aoEtapaPronta;""", """        bool modoEtapa;
        Action aoEtapaPronta;
        Vector2? posRoupas;"""),
    ("""                botoesAba[Aba.Cabelo].gameObject.SetActive(true);
                botoesAba[Aba.Rosto].gameObject.SetActive(true);
                Mostrar(false);""", """                botoesAba[Aba.Cabelo].gameObject.SetActive(true);
                botoesAba[Aba.Rosto].gameObject.SetActive(true);
                if (posRoupas != null) ((RectTransform)botoesAba[Aba.Roupas].transform).anchoredPosition = posRoupas.Value;
                Mostrar(false);"""),
])
edit(os.path.join('Demo', 'Missao.cs'), [("""            if (digo != null)
            {
                digo.gameObject.SetActive(true);
                digo.OlharPara(jogador.Posicao);
                digo.travaAnim = true;
            }""", """            if (digo != null)
            {
                digo.gameObject.SetActive(true);
                // o Digo pergunta de perto (se ficou para trás na corrida, chega junto do jogador)
                if (Vector3.Distance(digo.transform.position, jogador.Posicao) > 4f)
                {
                    var perto = jogador.Posicao + jogador.transform.forward * 1.8f;
                    if (digo.agente != null && digo.agente.isOnNavMesh) digo.agente.Warp(perto); else digo.transform.position = perto;
                }
                digo.OlharPara(jogador.Posicao);
                digo.travaAnim = true;
            }""")])
