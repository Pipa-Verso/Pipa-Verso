from pathlib import Path
import shutil
root=Path('PipaVerse-Unity63/Assets/PipaVerse')
backup=Path('Backups/Revisao-2026-09-27-Codex')
def edit(rel, fn):
 p=root/rel;s=p.read_text(encoding='utf-8-sig');n=fn(s)
 if s==n:raise RuntimeError('No change '+rel)
 b=backup/rel;b.parent.mkdir(parents=True,exist_ok=True)
 if not b.exists():shutil.copy2(p,b)
 p.write_text(n,encoding='utf-8');print('EDIT',rel)
def replace(s,a,b):
 if a not in s:raise RuntimeError('Missing '+a[:90])
 return s.replace(a,b)
def pose(s):
 s=replace(s,'cache.Clear(); repousoRaiz = null; temSnapshot = false;','cache.Clear(); repousoRaiz = null; localRepouso = null; temSnapshot = false;')
 s=replace(s,'        void LateUpdate()','        void Update() => RestaurarPoseAnimada();\n\n        void LateUpdate()')
 s=replace(s,'                if (poseEscada && !EhBraco(c.alvo[i].name)) continue;','                // Apply the complete Blender pose, including hips, spine and legs.')
 s=replace(s,'snapshotPosicoes[i] = alvo.position;','snapshotPosicoes[i] = alvo.localPosition;')
 s=replace(s,'snapshotRotacoes[i] = alvo.rotation;','snapshotRotacoes[i] = alvo.localRotation;')
 s=replace(s,'alvo.position = snapshotPosicoes[i];','alvo.localPosition = snapshotPosicoes[i];')
 s=replace(s,'alvo.rotation = snapshotRotacoes[i];','alvo.localRotation = snapshotRotacoes[i];')
 return s
edit('Scripts/PoseCalculadaGenies.cs',pose)
edit('Scripts/Jogador.cs',lambda s:replace(s,'else if (escada != null && m.Tem(sentidoEscada > 0 ? CLIPE_SUBIR : CLIPE_DESCER))','else if (escada != null && poseGenies && kite == AcaoPipa.Nenhuma)'))
edit('Scripts/Jogo.cs',lambda s:s.replace('avatarJogador.Visivel(!rig.primeiraPessoa);','avatarJogador.Visivel(cenaLoja != null || !rig.primeiraPessoa);'))
edit('Scripts/JogoDemo.cs',lambda s:replace(s,'if (tela == TelaDemo.Menu || tela == TelaDemo.Criacao)\n','if (tela == TelaDemo.Menu || (tela == TelaDemo.Criacao && cenaLoja == null))\n'))
def preview(s):
 s=replace(s,'camPreview.enabled = v;','camPreview.enabled = v;\n            camPreview.cullingMask = barbearia ? ~(1 << Tri.CamadaPipa) : 1 << Tri.CamadaJogador;\n            camPreview.clearFlags = barbearia ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;')
 s=replace(s,'            zoom = Mathf.Lerp(zoom, zoomAlvo, Time.unscaledDeltaTime * 6f);','''            if (modoBarbearia && avatar != null && avatar.AnimatorVisivel != null)
            {
                var hips = avatar.AnimatorVisivel.GetBoneTransform(HumanBodyBones.Hips);
                var head = avatar.AnimatorVisivel.GetBoneTransform(HumanBodyBones.Head);
                if (hips != null && head != null)
                {
                    var center = Vector3.Lerp(hips.position, head.position, 0.5f);
                    var forward = alvo.forward;
                    camPreview.transform.position = center + Quaternion.AngleAxis(giro + 15f, Vector3.up) * forward * 2.7f + Vector3.up * 0.25f;
                    camPreview.transform.LookAt(center);
                    return;
                }
            }
            zoom = Mathf.Lerp(zoom, zoomAlvo, Time.unscaledDeltaTime * 6f);''')
 return s
edit('Scripts/Demo/CriacaoGenies.cs',preview)
def cape(s):
 s=replace(s,'            jogador.poseFixa = "idle";\n            for (float t = 0f;', '            jogador.poseFixa = "idle";\n            if (bagObj != null) bagObj.SetActive(false);\n            for (float t = 0f;')
 s=replace(s,'            capaBarbeiro = Instantiate(modelo, quadril, false);','            capaBarbeiro = Instantiate(modelo);')
 s=replace(s,'            capaBarbeiro.transform.localScale = Vector3.one;','            capaBarbeiro.transform.localScale = Vector3.one;\n            capaBarbeiro.AddComponent<PipaVerse.Demo.CapaSentada>().Configurar(quadril, jogador.transform);')
 return s
edit('Scripts/JogoCenasLoja.cs',cape)
def grip(s):
 s=s.replace('[DefaultExecutionOrder(10010)]','[DefaultExecutionOrder(21000)]')
 s=replace(s,'            var pegada = rot * new Vector3(0f, 0.16f * transform.localScale.y, 0f);\n            transform.SetPositionAndRotation(m.position + pegada, rot);','''            // Hand transforms are at the wrist. Grip at the palm/finger base instead.
            Transform finger = null;
            foreach (var child in m.GetComponentsInChildren<Transform>())
                if (child.name.Contains("Middle") && child != m) { finger = child; break; }
            var palm = finger != null ? Vector3.Lerp(m.position, finger.position, 0.8f)
                                      : m.position + (m.position - m.parent.position).normalized * 0.065f;
            var gripLocal = new Vector3(0f, -0.40f, -0.035f);
            transform.SetPositionAndRotation(palm - rot * Vector3.Scale(gripLocal, transform.localScale), rot);''')
 return s
edit('Scripts/Demo/CenaLoja.cs',grip)
def plants(s):
 s=replace(s,'return Salvar(Object.Instantiate(mesh), cache);','''var source = model.GetComponentInChildren<MeshFilter>(true);
            var baked = Object.Instantiate(mesh);
            var matrix = model.transform.worldToLocalMatrix * source.transform.localToWorldMatrix;
            var vertices = baked.vertices;
            for (int i = 0; i < vertices.Length; i++) vertices[i] = matrix.MultiplyPoint3x4(vertices[i]);
            baked.vertices = vertices;
            baked.RecalculateBounds();
            var lift = 0.43f - baked.bounds.min.y;
            for (int i = 0; i < vertices.Length; i++) vertices[i].y += lift;
            baked.vertices = vertices;
            baked.RecalculateNormals();
            return Salvar(baked, cache);''')
 s=replace(s,'if (tex != null) mat.SetTexture("_BaseMap", tex);','''mat.SetTexture("_BaseMap", tex);
            if (!recorte)
            {
                mat.SetFloat("_AlphaClip", 0f);
                mat.DisableKeyword("_ALPHATEST_ON");
                mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Geometry;
            }''')
 return s
edit('Editor/ImportadorVasos.cs',plants)
def mission(s):
 s=s.replace('pipaJogador.canBeCut = false;','pipaJogador.canBeCut = true;')
 s=replace(s,'foreach (var ev in combate.Update(dt, new[] { pipaJogador, digoKite }))','foreach (var ev in combate.Update(dt, PipasEmCombate()))')
 s=replace(s,'                else\n                {\n                    hud.Toast("Você cortou a pipa do Digo!", "bom", 2.6f);','                else if (ev.loser == digoKite)\n                {\n                    hud.Toast("Você cortou a pipa do Digo!", "bom", 2.6f);')
 s=replace(s,'            if (fase == Fase.Disputa && !pipaJogador.InWorld)','            RecolherPipasCortadas();\n            if (fase == Fase.Disputa && !pipaJogador.InWorld)')
 start=s.index('        void PassoLivre(float dt)')
 end=s.index('        void PassoRecuperar()',start)
 s=s[:start]+'''        Pipa[] PipasEmCombate()
        {
            var pipas = new List<Pipa> { pipaJogador, digoKite };
            foreach (var e in praca_) pipas.Add(e.kite);
            return pipas.ToArray();
        }

        string Dono(Pipa kite)
        {
            if (kite == pipaJogador) return "você";
            if (kite == digoKite) return "Digo";
            foreach (var e in praca_) if (e.kite == kite) return e.nome;
            return "morador";
        }

        void RecolherPipasCortadas()
        {
            foreach (var e in praca_)
                if (!e.correndo && (e.kite.state == EstadoPipa.Cortada || e.kite.state == EstadoPipa.Perdida)) CorrerAtras(e);
        }

        void PassoLivre(float dt)
        {
            foreach (var ev in combate.Update(dt, PipasEmCombate()))
            {
                if (!ev.corte || ev.loser == null) continue;
                if (ev.loser == pipaJogador) hud.Toast($"{Dono(ev.winner)} cortou sua pipa! Vá buscar.", "ruim", 2.4f);
                else if (ev.winner == pipaJogador)
                {
                    hud.Toast($"Você cortou a pipa de {Dono(ev.loser)}!", "bom", 2.4f);
                    jogador.personagem?.Tocar("comemorar");
                }
                if (ev.loser == digoKite) digoRival.AoCortar(true);
                if (ev.winner == digoKite) digoRival.AoCortar(false);
            }
            RecolherPipasCortadas();
        }

        public bool EmContato(Pipa k) => combate.EmContato(k);

'''+s[end:]
 s=replace(s,'else if (fase == Fase.Livre || fase == Fase.Evento) PassoLivre(dt);','else if (fase != Fase.TutorialPipa) PassoLivre(dt);')
 return s
edit('Scripts/Demo/Missao.cs',mission)
def combat(s):
 s=replace(s,'public bool EmContato(Pipa k) => contatoA == k || contatoB == k;','readonly HashSet<Pipa> contatos = new HashSet<Pipa>();\n        public bool EmContato(Pipa k) => k != null && contatos.Contains(k);')
 s=replace(s,'            eventos.Clear();','            eventos.Clear();\n            contatos.Clear();')
 s=replace(s,'if (!ka.Active || !kb.Active) continue;','if (ka == null || kb == null || !ka.Active || !kb.Active) continue;')
 s=replace(s,'                        ka.lineWear = Mathf.Max(0f, ka.lineWear - dt * 0.15f);\n                        kb.lineWear = Mathf.Max(0f, kb.lineWear - dt * 0.15f);\n','')
 s=replace(s,'                    contatoA = ka;','                    contatos.Add(ka); contatos.Add(kb);\n                    contatoA = ka;')
 s=replace(s,'                    float sa = Mathf.Abs(ka.lineRate) + (ka.slack ? 0f : 1.5f);\n                    float sb = Mathf.Abs(kb.lineRate) + (kb.slack ? 0f : 1.5f);','''                    float sa = PodeSerrar(ka) ? Mathf.Abs(ka.lineRate) + (ka.slack ? 0f : 1.5f) : 0f;
                    float sb = PodeSerrar(kb) ? Mathf.Abs(kb.lineRate) + (kb.slack ? 0f : 1.5f) : 0f;
                    if (sa == 0f && sb == 0f) continue;''')
 s=replace(s,'            return eventos;','            foreach (var kite in kites)\n                if (kite != null && kite.Active && !contatos.Contains(kite)) kite.lineWear = Mathf.Max(0f, kite.lineWear - dt * 0.15f);\n            return eventos;')
 return s
edit('Scripts/CombateLinha.cs',combat)
