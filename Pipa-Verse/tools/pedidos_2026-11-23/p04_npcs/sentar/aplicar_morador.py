# 25/11/2026 (P04 SENTAR): aplica na CÓPIA do Morador.cs (argv[1]) a fonte única do sentar na cadeira. Trocas exatas; falha se o texto não bater.
import io, re, sys

f = sys.argv[1]
s = io.open(f, encoding="utf-8", newline="").read()
crlf = "\r\n" in s
s = s.replace("\r\n", "\n")


def cut(a, b, novo):
    global s
    i = s.index(a)
    j = s.index(b, i)
    s = s[:i] + novo + s[j:]


def rep(a, b):
    global s
    assert s.count(a) == 1, (a, s.count(a))
    s = s.replace(a, b)


rep("float pause, yielding, stuck, avoid, avoidSign = 1f, vy, speedNow, yaw, seatOffset, farAccum;",
    "float pause, yielding, stuck, avoid, avoidSign = 1f, vy, speedNow, yaw, farAccum;")

cut("        float sentadoHa;   // 03/11/2026", "        Avatares.PesNoChaoNpc pes;", '''        float sentadoHa;   // s na pose sentada, já na fase "sentado"
        // 25/11/2026 (P04 SENTAR, fonte única): a cadeira é fixada UMA vez (CadeiraConferida.Fixar) e o corpo sentado recebe UM
        // deslocamento do quadril (mundo: XZ + altura), medido na malha contra o tampo e congelado até o avatar ser remontado
        float pesoSentado;                 // 0 em pé … 1 sentado (segue o clipe sentar/levantar)
        Vector3 sentarAlvo, sentarAplicado; bool sentarResolvido, cadeiraFixada; int sentarPassos; float sentarProx, sentarAviso;
        readonly float[] maoFunda = new float[2], maoAlvo = new float[2];
        /// <summary>P04 SENTAR: s sentado antes da medida na malha (mistura do clipe terminada), s entre as conferências, passos no máximo.</summary>
        public static float SENTAR_ESPERA = 1.0f, SENTAR_INTERVALO = 0.3f; public static int SENTAR_PASSOS_MAX = 6;
        /// <summary>P04 SENTAR: m que a mão pode subir pelo braço para sair do tampo; m/s com que o deslocamento medido entra.</summary>
        public static float SENTAR_MAO_MAX = 0.10f, SENTAR_VEL = 0.5f;
        /// <summary>P04 SENTAR (para a prova): congelado, deslocamento aplicado (m) e a última pelve → tampo medida (mm).</summary>
        public bool SentarResolvido => sentarResolvido;
        public Vector3 SentarAplicado => sentarAplicado;
        public float SentarPelveMm { get; private set; } = float.NaN;
''')

cut("        /// <summary>Recuo (m) do corpo em pé, à frente da cadeira (ciclo sentar/levantar).</summary>", "        Vector3 basePos;", "")

rep("                var p = basePos + Tri.Frente(yaw) * (seatOffset + frenteConferida);   // 25/11/2026 (P04 patch 13b): para o assento\n                transform.position = p;",
    "                transform.position = basePos;   // 25/11/2026 (P04 SENTAR): a raiz não anda no sentar/levantar; quem vai ao assento é o quadril (ElevarNaCadeira)")

cut("        float recuoEmPe = -1f;", "        // variação da espera: de tempos em tempos", '''        void AtualizarCadeira(float dt)
        {
            var m = model;
            if (seatPhase == null) { seatPhase = "sentado"; seatT = 0f; seatNext = 14f + Random.value * 10f; }
            seatT += dt;
            if (seatPhase == "sentado")
            {
                pesoSentado = 1f;
                // no meio do tempo sentado, conversa um pouco (se tiver a animação)
                bool conversa = m.Tem("sentado_conversando") && seatT > seatNext * 0.3f && seatT < seatNext * 0.75f;
                m.Tocar(conversa ? "sentado_conversando" : "sentado", 0.5f);
                if (seatT > seatNext) { seatPhase = "levantar"; seatT = 0f; }
            }
            else if (seatPhase == "levantar")
            {
                // 25/11/2026 (P04 SENTAR): a raiz fica onde os pés estão; o quadril volta do assento para cima dos pés junto com o clipe
                float d = m.Duracao("levantar");
                m.Tocar("levantar", 0.2f);
                pesoSentado = 1f - Tri.Smooth(Mathf.Min(1f, seatT / Mathf.Max(0.1f, d * 0.8f)));
                if (seatT >= d) { seatPhase = "de_pe"; seatT = 0f; seatNext = 6f + Random.value * 6f; }
            }
            else if (seatPhase == "de_pe")
            {
                pesoSentado = 0f;
                m.Tocar("idle_peso", 0.3f);
                if (seatT > seatNext) { seatPhase = "sentar"; seatT = 0f; }
            }
            else
            {
                float d = m.Duracao("sentar");
                m.Tocar("sentar", 0.2f);
                pesoSentado = Tri.Smooth(Mathf.Min(1f, seatT / Mathf.Max(0.1f, d * 0.8f)));
                if (seatT >= d) { seatPhase = "sentado"; seatT = 0f; seatNext = 18f + Random.value * 12f; }
            }
            SincronizarVisual();
        }

''')

rep("                MedirCadeiraSentado(dt, camDist > MEDIR_CADEIRA_DIST);\n                ElevarNaCadeira(dt);",
    "                ElevarNaCadeira(dt, camDist > MEDIR_CADEIRA_DIST);")

cut("        /// <summary>\n        /// 03/11/2026 (cadeira afundando): sentado e assentado há", "        /// <summary>Lata e celular passam para a mão do avatar visível", '''        /// <summary>
        /// 25/11/2026 (P04 SENTAR, fonte única). Sentado na cadeira, quem decide onde o corpo fica é só isto:
        ///  1) a cadeira é fixada uma vez (tamanho real, embaixo do corpo já sentado) — CadeiraConferida.FixarNoCorpo;
        ///  2) na fase "sentado", com a pose sentada há SENTAR_ESPERA s, o deslocamento do quadril é medido na malha (osso do quadril
        ///     no meio do tampo, pelve/coxas a +2 mm do tampo) e CONGELADO; mão/antebraço abaixo do tampo sobem pelo braço o que foi medido;
        ///  3) o PesNoChaoNpc só soma esse deslocamento ao quadril do clipe (alturaPelaMalha: sem ajuste dos pés, sem LimitarSentado).
        /// No sentar/levantar o deslocamento entra e sai com pesoSentado (o quadril vai ao assento e volta para cima dos pés; a raiz não anda).
        /// Antes da 1ª medida vale a estimativa pelos ossos. Avatar remontado (UsarVisual/VoltarAoMotor): mede de novo.
        /// </summary>
        void ElevarNaCadeira(float dt, bool longe)
        {
            Objetos.ObjetoPreso cadeira = null;
            foreach (var p in props) if (p.prop == "banquinho") { cadeira = p; break; }
            if (cadeira == null) return;
            if (pes == null) { pes = GetComponent<Avatares.PesNoChaoNpc>(); if (pes == null) return; }
            bool poseSentada = model.Animacao != null && model.Animacao.StartsWith("sentado");
            bool sentado = (seatPhase == null || seatPhase == "sentado") && poseSentada;
            if (seatPhase == null) pesoSentado = poseSentada ? 1f : 0f;
            sentadoHa = sentado ? sentadoHa + dt : 0f;
            // a cadeira vai UMA vez para baixo do corpo sentado (pose do clipe, mistura terminada); a raiz e o quadril não viajam no plano
            if (!cadeiraFixada && sentado && sentadoHa >= SENTAR_ESPERA && !longe && pes.Assentado)
                cadeiraFixada = CadeiraConferida.FixarNoCorpo(cadeira, yaw, basePos.y, pes.FrenteAplicada);
            if (cadeiraFixada && sentado && !sentarResolvido && cadeira.raizVisual != null && Time.time >= sentarProx)
            {
                // o que já está nos ossos (quadro anterior) + o que falta = alvo: a medida não depende de quanto já foi aplicado
                var ja = pes.FrenteAplicada + Vector3.up * pes.ElevacaoAplicada;
                bool naMalha = sentadoHa >= SENTAR_ESPERA && !longe && pes.Assentado;
                if (CadeiraConferida.Resolver(cadeira, naMalha, out var falta, maoFunda, out float pelve, out float coxa))
                {
                    if (coxa < 60f)
                    {
                        // fase e clipe dizem sentado e o corpo está de pé: não mede em cima disso (registro para achar quem põe a pose)
                        if (Time.time >= sentarAviso) { sentarAviso = Time.time + 2f; Debug.Log($"[Sentar] {name}: fase {seatPhase ?? "nula"} clipe {model.Animacao} t {model.Tempo:F2} há {sentadoHa:F1} s e a coxa está a {coxa:F0}° da vertical (de pé) | Personagem ligado {model.enabled}, Animator {(model.Animator != null ? model.Animator.name + " ligado " + model.Animator.enabled + " grafo " + model.Animator.hasBoundPlayables + " ativo " + model.Animator.gameObject.activeInHierarchy : "nulo")}, pes suspenso {pes.suspenso} elev {pes.ElevacaoAplicada:F3} | {Componentes()}"); }
                    }
                    else if (!naMalha) sentarAlvo = ja + falta;
                    else if ((sentarAplicado - sentarAlvo).sqrMagnitude < 1e-8f)   // só mede com o alvo anterior já todo aplicado
                    {
                        sentarAlvo = ja + falta; sentarPassos++; sentarProx = Time.time + SENTAR_INTERVALO; SentarPelveMm = pelve;
                        for (int k = 0; k < 2; k++) maoAlvo[k] = Mathf.Min(SENTAR_MAO_MAX, maoAlvo[k] + maoFunda[k]);
                        // congela só quando DUAS medidas seguidas concordam (a 1ª pode cair na mistura do clipe, com o quadril ainda descendo)
                        bool pronto = sentarPassos >= 2 && falta.magnitude < 0.001f && maoFunda[0] <= 0f && maoFunda[1] <= 0f;
                        if (pronto || sentarPassos >= SENTAR_PASSOS_MAX) sentarResolvido = true;
                        Debug.Log($"[Sentar] {name}: passo {sentarPassos}{(sentarResolvido ? " CONGELADO" : "")}: pelve {pelve:F1} mm do tampo, falta {falta.x * 1000f:F0}/{falta.y * 1000f:F0}/{falta.z * 1000f:F0} mm, mãos sobem {maoAlvo[0] * 1000f:F0}/{maoAlvo[1] * 1000f:F0} mm -> quadril {sentarAlvo.x:F3}/{sentarAlvo.y:F3}/{sentarAlvo.z:F3} m");
                    }
                }
            }
            sentarAplicado = Vector3.MoveTowards(sentarAplicado, sentarAlvo, SENTAR_VEL * dt);
            var a = sentarAplicado * pesoSentado;
            pes.elevacao = a.y; pes.frente = new Vector3(a.x, 0f, a.z);
            // pés soltos e altura só pela medida enquanto sentado de vez; no sentar/levantar os pés seguem o chão
            pes.suspenso = sentado; pes.alturaPelaMalha = sentado; pes.coxaAlto = 0f;
            pes.maoSobe[0] = sentado ? maoAlvo[0] : 0f; pes.maoSobe[1] = sentado ? maoAlvo[1] : 0f;
        }

        string Componentes()
        {
            var sb = new System.Text.StringBuilder();
            foreach (var c in GetComponents<MonoBehaviour>()) if (c != null && c.enabled) sb.Append(c.GetType().Name).Append(' ');
            return sb.ToString();
        }

        /// <summary>P04 SENTAR: corpo novo (avatar montado/desmontado) — o deslocamento do sentado é medido de novo; a cadeira fica.</summary>
        void EsquecerSentar()
        {
            sentarResolvido = false; sentarPassos = 0; sentarProx = 0f; maoAlvo[0] = maoAlvo[1] = 0f;
            sentadoHa = 0f;   // o corpo novo começa em pé e mistura até o clipe sentado: espera SENTAR_ESPERA de novo antes de medir
        }

''')

rep("            foreach (var p in props) Objetos.CadeiraNoVisual(p, raizVisual);   // 03/11/2026: cadeira medida de novo no Genies",
    "            foreach (var p in props) if (p != null && p.prop == \"banquinho\") p.raizVisual = raizVisual;   // 25/11/2026 (P04 SENTAR): a cadeira não é mais medida/movida no Genies\n            EsquecerSentar();")
rep("                if (p.prop == \"banquinho\") { p.raizVisual = null; p.medidaNoVisual = false; p.amostra = null; }\n            }",
    "                if (p.prop == \"banquinho\") p.raizVisual = null;\n            }\n            EsquecerSentar();")

for k in ["seatOffset", "frenteConferida", "subidaConferida", "elevSuave", "RecuoEmPe", "STAND", "MedirCadeiraSentado", "ElevacaoProvisoria", "proxConferir", "medidaAntes", "conferencias"]:
    for i, l in enumerate(s.split("\n")):
        if re.search(r"\b" + k + r"\b", l):
            print("RESTO", k, i + 1, l.strip()[:170])
if crlf:
    s = s.replace("\n", "\r\n")
io.open(f, "w", encoding="utf-8", newline="").write(s)
print("ok crlf", crlf, "linhas", s.count("\n"))
