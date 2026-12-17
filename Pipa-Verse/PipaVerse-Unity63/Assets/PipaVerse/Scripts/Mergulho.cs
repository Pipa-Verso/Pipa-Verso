using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// Mergulho (06/10/2026), com as animações aprovadas no Blender (natacao_genies.blend):
    /// - mergulho de cabeça da borda ("mergulho_cabeca_APROVADA" → pose_mergulho_cabeca): clique esquerdo em pé na quina,
    ///   de frente para água funda; a diferença de altura entre a borda do jogo e a do Blender entra no voo;
    /// - mergulho de cabeça em pé dentro do lago ("mergulho_na_agua_APROVADA" → pose_mergulho_na_agua): clique esquerdo
    ///   andando na água (acima dos joelhos, antes de nadar); empurra o fundo e entra de cabeça à frente;
    /// - nado submerso ("nadar_submerso_APROVADA", laço de 1,2 s): W nada para onde a CÂMERA olha (olhar para baixo desce até
    ///   o fundo, para cima sobe); o corpo inclina junto (a pose gira em volta do quadril);
    /// - pairar ("parado_submerso_APROVADA", laço de 1,6 s): sem teclas, fica parado onde está (até rente ao fundo);
    /// - subir à tona ("subir_APROVADA"): Espaço ou fôlego acabou (30 s, barrinha na tela); do fundo, nada para cima até
    ///   ~0,7 m e então a subida aprovada, que termina no boiar e devolve o jogador ao nado (Jogador.PassoAgua).
    /// O afundar (Afundar.cs) entrega o jogador aqui. O ponto mais baixo da malha ("baixo" no JSON, medido no Blender) nunca
    /// atravessa o fundo; a cápsula fica sempre acima do fundo.
    /// </summary>
    public class Mergulho : MonoBehaviour
    {
        const string CABECA = "pose_mergulho_cabeca", NA_AGUA = "pose_mergulho_na_agua", SUB = "pose_nadar_submerso",
                     PARADO = "pose_parado_submerso", SUBIR = "pose_subir";
        public const float FOLEGO = 30f;
        static float FolegoMax => PipaVerse.GTA4.Atributos.SegundosFolego;   // GTA4 JOG-08 (30 s -> 60 s)
        const float EMPURRA_MEDIO = 0.897f, ENTRA = 0.3f, SAI = 0.4f, FADE = 0.35f, HQ = 0.745f;   // HQ: quadril acima dos pés em pé (Blender)
        const float INCLINA_MAX = 70f, PROF_SUBIR = 0.70f;
        [System.Serializable] class Extra { public float[] baixo; public float agua = 0.845f; public float quina = 0.172f; public int saida = 22, entrada = 31; }
        static readonly Dictionary<string, Extra> extras = new Dictionary<string, Extra>();
        static Extra Ex(string nome)
        {
            if (extras.TryGetValue(nome, out var e)) return e;
            var ta = Resources.Load<TextAsset>(nome);
            e = ta != null ? JsonUtility.FromJson<Extra>(ta.text) : new Extra();
            extras[nome] = e; return e;
        }

        enum Estado { Nada, Borda, Submerso, Subindo, Saindo }
        Estado est;
        Jogador j; CharacterController cc;
        float t, q, agua, origemY, folego, inclina;
        bool subirPedido;
        string clipeBorda, clipe, clipeAnt; float qAnt, fadeT = 99f;
        Vector3 origem0, capsula0, deslFim, H;                                // H: quadril no mundo (embaixo d'água)
        Quaternion rot;
        public bool Ativo => est != Estado.Nada;
        /// <summary>Embaixo d'água (nado submerso, parado ou subindo).</summary>
        public bool Submerso => est == Estado.Submerso || est == Estado.Subindo;
        /// <summary>Fôlego restante (s).</summary>
        public float Folego => folego;

        void Awake() { j = GetComponent<Jogador>(); cc = GetComponent<CharacterController>(); folego = FolegoMax; useGUILayout = false; /* 06/11/2026 (agente KK): OnGUI só com GUI.*, sem GUILayout — pula a passada de Layout do IMGUI a cada quadro */ }

        float Esc => j.PoseEscala;
        float Baixo(string c, float qq)
        {
            var b = Ex(c).baixo;
            return b != null && b.Length > 0 ? b[Mathf.Clamp(Mathf.RoundToInt(qq), 0, b.Length - 1)] * Esc : 0.9f;
        }
        static float Fundo(Vector3 p, float agua) =>
            Physics.Raycast(new Vector3(p.x, agua + 0.3f, p.z), Vector3.down, out var h, 40f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore) ? h.point.y : agua - 40f;
        float OrigemMinima(string c, float qq, Vector3 quadrilMundo, float quadrilY) => Fundo(quadrilMundo, agua) + 0.05f + Baixo(c, qq) - quadrilY;

        void MoverCapsula(Vector3 alvoXZ, float quadrilMundoY, bool comColisao)
        {
            var p = transform.position;
            float y = Mathf.Max(quadrilMundoY - HQ * Esc, Fundo(p, agua) + 0.02f);
            var alvo = new Vector3(alvoXZ.x, y, alvoXZ.z);
            if (comColisao && cc != null && cc.enabled) cc.Move(alvo - p);
            else transform.position = alvo;
        }

        /// <summary>Pose com o quadril exatamente em 'quadril' (a origem do clipe é calculada), com troca suave do clipe anterior.</summary>
        void Aplicar(string c, float qq, Vector3 quadril, Quaternion r)
        {
            var o = quadril - r * (PoseCalculadaGenies.QuadrilEm(c, qq) * Esc);
            fadeT += Time.deltaTime;
            if (clipeAnt != null && fadeT < FADE) j.PoseCenaTransicao(c, qq, o, r, clipeAnt, qAnt, 1f - Mathf.SmoothStep(0f, 1f, fadeT / FADE));
            else j.PoseCena(c, qq, o, r);
        }
        void TrocarClipe(string novo, float qNovo)
        {
            if (novo == clipe) return;
            clipeAnt = clipe; qAnt = q; fadeT = 0f; clipe = novo; q = qNovo;
        }

        // ------------------------------------------------------------------ mergulhos de cabeça (borda e dentro do lago)
        /// <summary>Em pé, de frente para a água: há quina a até ~0,3 m da posição do clipe, água até 0,8 m abaixo dos pés e 0,9 m de fundo?</summary>
        public bool PodeDaBorda(out Vector3 origem, out float aguaY)
        {
            origem = Vector3.zero; aguaY = 0f;
            if (j == null || j.Nadando || j.congelado || Ativo || PoseCalculadaGenies.Quadros(CABECA) == 0) return false;
            var p = transform.position; var fr = Tri.Frente(j.facing); float pe = p.y;
            if (AguaMundo.Nivel(p) is float aqui && aqui > pe + 0.05f) return false;   // já dentro d'água: é o outro mergulho
            float quina = Ex(CABECA).quina * Esc, d = -1f;
            for (float s = 0f; s <= 0.6f; s += 0.03f)
            {
                var c = p + fr * s;
                bool chao = Physics.Raycast(c + Vector3.up * 0.5f, Vector3.down, out var h, 1.0f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore) && h.point.y > pe - 0.08f;
                if (!chao) { d = s; break; }
            }
            if (d < 0f || Mathf.Abs(d - quina) > 0.30f) return false;
            float? n = AguaMundo.Nivel(p + fr * (d + 0.4f));
            if (n == null) return false;
            float alt = pe - n.Value;
            if (alt < -0.02f || alt > 0.8f) return false;
            var longe = p + fr * (d + 1.6f);
            if (AguaMundo.Nivel(longe) == null || n.Value - Fundo(longe, n.Value) < 0.9f * Esc) return false;
            origem = new Vector3(p.x, pe, p.z) + fr * (d - quina); aguaY = n.Value;
            return true;
        }

        /// <summary>Em pé dentro do lago (água acima dos joelhos, ainda sem nadar) com água à frente: mergulho de cabeça na água.</summary>
        public bool PodeNaAgua(out float aguaY)
        {
            aguaY = 0f;
            if (j == null || j.Nadando || j.congelado || Ativo || PoseCalculadaGenies.Quadros(NA_AGUA) == 0) return false;
            var p = transform.position; float? n = AguaMundo.Nivel(p);
            if (n == null) return false;
            float alt = n.Value - p.y;                                         // água acima dos pés
            if (alt < 0.35f * Esc || alt > 1.10f * Esc) return false;
            var frente = p + Tri.Frente(j.facing) * 1.4f;
            float? nf = AguaMundo.Nivel(frente);
            if (nf == null || nf.Value - Fundo(frente, nf.Value) < 0.5f * Esc) return false;
            aguaY = n.Value; return true;
        }
        /// <summary>Em pé, algum dos mergulhos de cabeça é possível aqui (borda ou dentro do lago).</summary>
        public bool PodeMergulharEmPe() => PodeDaBorda(out _, out _) || PodeNaAgua(out _);

        public bool ComecarEmPe()
        {
            if (Ativo) return false;
            if (PodeDaBorda(out var o, out var ag)) { clipeBorda = CABECA; origem0 = o; agua = ag; }
            else if (PodeNaAgua(out var ag2)) { clipeBorda = NA_AGUA; origem0 = transform.position; agua = ag2; }
            else return false;
            capsula0 = transform.position;
            rot = Quaternion.LookRotation(Tri.Frente(j.facing), Vector3.up);
            est = Estado.Borda; t = 0f; folego = FolegoMax; clipe = null; clipeAnt = null;
            j.congelado = true; j.PesoCena = 0f;
            if (cc != null) cc.enabled = false;                                // no voo a cápsula segue o corpo sem enroscar
            j.PoseCena(clipeBorda, 0f, origem0, rot);
            return true;
        }

        void PassoBorda(float dt)
        {
            var e = Ex(clipeBorda); int nq = PoseCalculadaGenies.Quadros(clipeBorda);
            float qq = Mathf.Min(t * 30f, nq - 1);
            var q0 = PoseCalculadaGenies.QuadrilInicial(clipeBorda) * Esc; var qa = PoseCalculadaGenies.QuadrilEm(clipeBorda, qq) * Esc;
            var desl = rot * (qa - q0);
            // altura: pés no lugar até a saída; entre a saída e a entrada na água a diferença de nível entra no voo
            float oyAgua = agua - e.agua * Esc;
            float w = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(e.saida, e.entrada, qq));
            float oy = Mathf.Lerp(origem0.y, oyAgua, w);
            var quadrilMundo = origem0 + rot * new Vector3(qa.x, 0f, qa.z);
            if (qq >= e.entrada) oy = Mathf.Max(oy, OrigemMinima(clipeBorda, qq, quadrilMundo, qa.y));
            origemY = oy;
            j.PoseCena(clipeBorda, qq, new Vector3(origem0.x, oy, origem0.z), rot);
            j.PesoCena = Mathf.SmoothStep(0f, 1f, t / ENTRA);
            var xz = Vector3.Lerp(capsula0, origem0 + rot * new Vector3(q0.x, 0f, q0.z), Mathf.SmoothStep(0f, 1f, t / ENTRA)) + new Vector3(desl.x, 0f, desl.z);
            MoverCapsula(xz, oy + qa.y, false);
            if (qq >= e.entrada + 6 && cc != null && !cc.enabled) cc.enabled = true;
            if (qq >= nq - 1)
            {
                if (cc != null) cc.enabled = true; j.EntrarNaAgua();
                clipe = clipeBorda; q = qq;                                    // a troca para o nado submerso é suave
                IrSubmerso(new Vector3(origem0.x, oy, origem0.z) + rot * qa);
            }
        }

        // ------------------------------------------------------------------ embaixo d'água: nado 3D, pairar, subir
        /// <summary>Entra embaixo d'água vindo do afundar ou de um mergulho de cabeça (quadril atual no mundo, para não pular).</summary>
        public void IrSubmerso(Vector3 quadrilMundo)
        {
            var n = AguaMundo.Nivel(transform.position); if (n != null) agua = n.Value;
            est = Estado.Submerso; t = 0f; subirPedido = false; inclina = 0f;
            if (folego <= 0f || folego > FolegoMax) folego = FolegoMax;
            H = quadrilMundo;
            j.congelado = true; j.PesoCena = 1f;
            rot = Quaternion.LookRotation(Tri.Frente(j.facing), Vector3.up);
            if (clipe == null) { clipe = j.PoseClipe; q = j.PoseQuadro; }
            TrocarClipe(SUB, 0f);
        }
        /// <summary>Afundar começou: o fôlego conta desde a superfície.</summary>
        public void ComecouAfundar() { folego = FolegoMax; }

        /// <summary>Direção 3D do nado: a das teclas no plano, inclinada pela câmera (olhar para baixo desce).</summary>
        static Vector3 Direcao3D(Vector3 dirPlano)
        {
            var cam = Camera.main;
            if (cam == null) return dirPlano.normalized;
            var f = cam.transform.forward; var fp = new Vector3(f.x, 0f, f.z);
            float lenP = Mathf.Max(0.25f, fp.magnitude); fp = fp.sqrMagnitude > 1e-6f ? fp.normalized : Vector3.forward;
            var h = dirPlano.normalized; float frente = Vector3.Dot(h, fp);    // só a parte "para a frente da câmera" inclina
            var d = h + Vector3.up * (f.y / lenP) * frente;
            return d.normalized;
        }

        void PassoSubmerso(float dt)
        {
            var it = j.UltimaIntencao;
            var dir = new Vector3(it.dir.x, 0f, it.dir.z);
            folego -= dt;
            if (it.jump || folego <= 0f) subirPedido = true;
            bool nada = dir.sqrMagnitude >= 0.01f || subirPedido;
            Vector3 d3 = Vector3.zero;
            if (subirPedido) d3 = (Vector3.up * 0.85f + Tri.Frente(j.facing) * 0.5f).normalized;
            else if (nada) d3 = Direcao3D(dir);
            float profundidade = agua - H.y;
            // perto da superfície subindo: vira a subida aprovada (sai com a cabeça e termina no boiar)
            if (subirPedido && profundidade <= PROF_SUBIR) { IrSubir(); return; }
            if (!subirPedido && d3.y > 0.35f && profundidade <= PROF_SUBIR - 0.1f) { subirPedido = true; IrSubir(); return; }   // nadou para cima até a tona
            // clipe: nadando = braçada; parado = pairar
            TrocarClipe(nada ? SUB : PARADO, 0f);
            int nq = PoseCalculadaGenies.Quadros(clipe);
            // 12/11/2026 (Eduardo: nado "muito lento"): velocidade pelo AjustesNado e a braçada roda no ritmo dela (sem deslizar)
            var aNado = AjustesNado.Atual;
            float velSub = it.run ? aNado.submersoSprint : aNado.submerso;
            float ritmo = nada && clipe == SUB ? Mathf.Max(0.5f, velSub * (nq / 30f) / (aNado.passadaSubmerso * Esc)) : 1f;
            q = Mathf.Repeat(q + dt * 30f * ritmo, nq);
            // direção do corpo: guinada para a direção no plano; inclinação pela parte vertical (nadando); pairando volta a 0
            if (nada)
            {
                var hp = new Vector3(d3.x, 0f, d3.z);
                if (hp.sqrMagnitude > 0.01f) j.facing = Tri.DampAngle(j.facing, Tri.YawDe(hp), 2.5f, dt);
            }
            float alvoInc = nada ? Mathf.Clamp(-Mathf.Asin(Mathf.Clamp(d3.y, -1f, 1f)) * Mathf.Rad2Deg, -INCLINA_MAX, INCLINA_MAX) : 0f;
            inclina = Mathf.MoveTowards(inclina, alvoInc, 90f * dt);
            var yaw = Quaternion.LookRotation(Tri.Frente(j.facing), Vector3.up);
            rot = yaw * Quaternion.AngleAxis(inclina, Vector3.right);       // + = cabeça para baixo
            // anda: a braçada empurra (puxada no 1º terço, pernada no fim), desliza no resto
            if (nada)
            {
                float u = q / nq;
                float empurra = 0.75f + 0.45f * Mathf.Max(0f, Mathf.Sin(Mathf.PI * Mathf.InverseLerp(0.14f, 0.56f, u))) + 0.3f * Mathf.Max(0f, Mathf.Sin(Mathf.PI * Mathf.InverseLerp(0.86f, 1f, u)));
                H += (rot * Vector3.forward) * (velSub * empurra / EMPURRA_MEDIO * dt);    // ao longo do corpo (média = velSub)
            }
            // limites: não atravessa o fundo (ponto mais baixo da malha, mais o que a inclinação abaixa) e não fura a superfície
            float baixo = Mathf.Max(Baixo(clipe, q), inclina > 0f ? Mathf.Sin(inclina * Mathf.Deg2Rad) * 0.95f * Esc : 0f);
            float minimo = Fundo(H, agua) + 0.05f + baixo;
            if (!subirPedido && H.y > agua - 0.40f) H.y = agua - 0.40f;
            if (H.y < minimo) H.y = minimo;                                  // o fundo manda: nunca atravessa
            if (!subirPedido && minimo > agua - 0.40f) subirPedido = true;   // raso demais para ficar embaixo d'água: sobe
            // cápsula acompanha (paredes param a cápsula e o corpo junto)
            MoverCapsula(new Vector3(H.x, 0f, H.z), H.y, true);
            var p = transform.position; H.x = p.x; H.z = p.z;
            j.transform.rotation = Tri.Rot(j.facing);
            Aplicar(clipe, q, H, rot);
        }

        void IrSubir()
        {
            est = Estado.Subindo; t = 0f;
            TrocarClipe(SUBIR, 0f); q = 0f;
            capsula0 = transform.position; origem0 = new Vector3(capsula0.x, 0f, capsula0.z);
            rot = Quaternion.LookRotation(Tri.Frente(j.facing), Vector3.up);
            origemY = H.y - PoseCalculadaGenies.QuadrilInicial(SUBIR).y * Esc;
        }

        void PassoSubir(float dt)
        {
            int nq = PoseCalculadaGenies.Quadros(SUBIR);
            q = Mathf.Min(t * 30f, nq - 1);
            var q0 = PoseCalculadaGenies.QuadrilInicial(SUBIR) * Esc; var qa = PoseCalculadaGenies.QuadrilEm(SUBIR, q) * Esc;
            var desl = rot * (qa - q0);
            var alvoXZ = origem0 + new Vector3(desl.x, 0f, desl.z);
            float oy = agua - Ex(SUBIR).agua * Esc;
            oy = Mathf.Max(oy, OrigemMinima(SUBIR, q, alvoXZ, qa.y));
            origemY = Mathf.MoveTowards(origemY, oy, 0.6f * dt);
            if (origemY < oy - 0.05f) origemY = oy - 0.05f;
            MoverCapsula(alvoXZ, origemY + qa.y, true);
            var p = transform.position;
            var o = new Vector3(p.x - desl.x, origemY, p.z - desl.z);
            fadeT += dt;
            if (clipeAnt != null && fadeT < FADE) j.PoseCenaTransicao(SUBIR, q, o, rot, clipeAnt, qAnt, 1f - Mathf.SmoothStep(0f, 1f, fadeT / FADE));
            else j.PoseCena(SUBIR, q, o, rot);
            if (q >= nq - 1)
            {
                deslFim = new Vector3(p.x, 0f, p.z) - new Vector3(o.x, 0f, o.z);
                est = Estado.Saindo; t = 0f; folego = FolegoMax;
                j.EntrarNaAgua(); j.congelado = false;
                j.ContinuarNado(Tri.Frente(j.facing) * 0.4f);
            }
        }

        void PassoSaindo(float dt)
        {
            var p = transform.position; int nf = PoseCalculadaGenies.Quadros(SUBIR);
            j.PoseCena(SUBIR, nf - 1, new Vector3(p.x - deslFim.x, origemY, p.z - deslFim.z), rot);
            j.PesoCena = 1f - Mathf.SmoothStep(0f, 1f, t / SAI);
            if (t >= SAI) { est = Estado.Nada; clipe = null; clipeAnt = null; j.FimPoseCena(); j.PesoCena = 1f; }
        }

        /// <summary>Cancela o mergulho (o jogador foi tirado da água: teleporte, menu…): volta ao controle normal na hora.</summary>
        public void Cancelar()
        {
            if (est == Estado.Nada) return;
            est = Estado.Nada; clipe = null; clipeAnt = null; folego = FolegoMax;
            j.FimPoseCena(); j.PesoCena = 1f; j.congelado = false;
            if (cc != null) cc.enabled = true;
        }

        void Update()
        {
            if (est == Estado.Nada) return;
            float dt = Time.deltaTime; t += dt;
            if ((est == Estado.Submerso || est == Estado.Subindo) && AguaMundo.Nivel(transform.position) == null) { Cancelar(); return; }
            switch (est)
            {
                case Estado.Borda: PassoBorda(dt); break;
                case Estado.Submerso: PassoSubmerso(dt); break;
                case Estado.Subindo: PassoSubir(dt); break;
                case Estado.Saindo: PassoSaindo(dt); break;
            }
        }

        // ------------------------------------------------------------------ barrinha de fôlego (só embaixo d'água)
        static Texture2D branco;
        void OnGUI()
        {
            if (!Submerso) return;
            if (branco == null) { branco = new Texture2D(1, 1); branco.SetPixel(0, 0, Color.white); branco.Apply(); }
            // 08/12/2026 (pente fino de design): medidas em unidades da tela de referência 1280×720, na mesma escala do Canvas
            // (EscalaResponsiva: largura abaixo de 16:9, altura acima) — em pixels fixos a barra ficava um fio em 1440p/4K
            float s = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            float w = 220f * s, h = 10f * s, b = 2f * s, x = (Screen.width - w) * 0.5f, y = Screen.height * 0.12f;
            float f = Mathf.Clamp01(folego / FolegoMax);
            var c0 = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.45f); GUI.DrawTexture(new Rect(x - b, y - b, w + 2f * b, h + 2f * b), branco);
            GUI.color = Color.Lerp(new Color(0.95f, 0.3f, 0.25f), new Color(0.45f, 0.85f, 1f), Mathf.InverseLerp(0.15f, 0.5f, f));
            GUI.DrawTexture(new Rect(x, y, w * f, h), branco);
            GUI.color = c0;
        }
    }
}
