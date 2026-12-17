using UnityEngine;
using UnityEngine.AI;

namespace PipaVerse
{
    /// <summary>
    /// 11/11/2026 (Eduardo: "quero os cachorros correndo atrás das pipas caídas igual acontece em uma das etapas das primeiras missões"
    /// e "toda vez que ele tiver de bike ou de skate e passar perto de um cachorro os cachorros vão correr atrás dele por uns 50 metros
    /// e aí desistirem"): um cão de rua (<see cref="CaoDeRua"/>, kit Bublisher) que largou o passeio para
    /// <list type="bullet">
    /// <item>correr até uma pipa caída, abocanhar (osso jaw) e fugir com ela — o jeito do <see cref="PipaVerse.Demo.Cachorro"/> do mandado
    /// (Cap. 1, JogoCapitulo1.Mandado): galope com fôlego, cansa, para e volta a fugir com o jogador perto. Com a pipa do jogador,
    /// solta a pipa na frente quando o jogador chega/encosta (sem briga com o animal); com a pipa de uma criança, brinca uns segundos
    /// em volta e solta perto de onde estava, para a criança pegar;</item>
    /// <item>correr atrás do jogador latindo, ao lado e atrás dele (nunca encosta, nunca prende, não morde), até
    /// <see cref="AjustesPerseguicao.CaoJogador.distanciaMax"/> m do ponto onde começou, e voltar ao lugar.</item>
    /// </list>
    /// Enquanto age, o <see cref="CaoDeRua"/> fica desligado (este componente move o NavMeshAgent, toca os estados do Animator do kit —
    /// Correr/Trote/Andar/Parado/Rabo — e assenta o visual no chão como ele); no fim ele é religado e escolhe o que fazer.
    /// O NavMesh não deixa atravessar parede; outro cão/pessoa é desviado pelo próprio agente. Um MonoBehaviour só neste arquivo.
    /// </summary>
    public class CaoAtras : MonoBehaviour
    {
        public enum Modo { Nada, IrAtePipa, Abocanhando, FugirComPipa, BrincarComPipa, PerseguirJogador, Voltando }

        CaoDeRua cao; NavMeshAgent agente; Animator anim; Transform visual; Transform boca; AudioSource voz;
        float vCorrer = 0.6f, vTrote = 0.45f, vAndar = 0.15f, esc = 1f;
        string estadoAnim;
        Modo modo;
        Vector3 casa, inicio;
        float t, latirEm, folego, folegoMax, pausa, trocaMin, tempoRota; int ciclos; bool cansado; Vector3 dirAnterior;
        System.Func<Vector3> alvoPos; System.Func<Vector3> perseguidor; System.Func<float> velJogador;
        Vector3 centroBrincar; float tBrincar;
        System.Action aoAbocanhar;
        NavMeshPath caminhoTmp;
        // assentar no chão (como o CaoDeRua.LateUpdate)
        float ySuave; Quaternion inclinacao = Quaternion.identity; Vector3 raioDe, chaoNormal = Vector3.up; float chaoY; bool temChao; int raioQuadro = -999;
        static System.Reflection.FieldInfo fEstado, fRaca, fEsc;
        // 12/11/2026: galope de 8 m/s APROVADO (estado "Galope8" do Cao_<raca>.controller) e, no cur, correr com a pipa na boca latindo
        // ("GalopePipa"): tocados na velocidade real (anim.speed = v / (V do clipe × escala) → a almofada fica parada no chão)
        string racaNome = ""; bool galOk, pipaOk, galMontado; AjustesPerseguicao.Galope gal; AjustesPerseguicao.BocaPipa bocaPipa;
        Transform jaw; Transform[] bocaOssos;

        public Modo ModoAtual => modo;
        public bool Livre => modo == Modo.Nada;
        /// <summary>Distância (m, no chão) do ponto onde começou a perseguir o jogador.</summary>
        public float DistDoInicio { get { var a = transform.position - inicio; a.y = 0f; return a.magnitude; } }
        /// <summary>Boca do cão (osso jaw do kit; sem ele, a cabeça; sem nenhuma, a raiz).</summary>
        public Transform Boca => boca != null ? boca : transform;
        public NavMeshAgent Agente => agente;
        public float Tempo => t;
        /// <summary>Pegou a pipa (abocanhada, na boca).</summary>
        public bool ComPipa => modo == Modo.FugirComPipa || modo == Modo.BrincarComPipa;
        /// <summary>Parado na fuga (cansado): a hora de alcançar.</summary>
        public bool Cansado => modo == Modo.FugirComPipa && cansado;

        AjustesPerseguicao.CaoPipa AP => AjustesPerseguicao.Atual.caoPipa;
        AjustesPerseguicao.CaoJogador AJ => AjustesPerseguicao.Atual.caoJogador;

        void Awake()
        {
            cao = GetComponent<CaoDeRua>(); agente = GetComponent<NavMeshAgent>();
            anim = GetComponentInChildren<Animator>(true); visual = anim != null ? anim.transform : null;
            caminhoTmp = new NavMeshPath();
            if (fEstado == null)
            {
                var tipo = typeof(CaoDeRua); var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
                fEstado = tipo.GetField("estadoAtual", bf); fRaca = tipo.GetField("raca", bf); fEsc = tipo.GetField("esc", bf);
            }
            // velocidade do pé dos clipes do kit (medida em AnimaisCidade, escala 1) — a mesma conta do CaoDeRua
            if (cao != null && fRaca != null && fRaca.GetValue(cao) is AnimaisCidade.Raca r) { racaNome = r.nome ?? ""; if (r.vCorrer > 0f) { vCorrer = r.vCorrer; vTrote = r.vTrote; vAndar = r.vAndar; } }
            if (cao != null && fEsc != null && fEsc.GetValue(cao) is float e && e > 0f) esc = e;
            boca = AcharOsso(transform, "jaw") ?? AcharOsso(transform, "head") ?? AcharOsso(transform, "forehead");
        }

        /// <summary>Galope novo desta raça (e a pipa na boca) — procurado na 1ª vez que anima (o Animator já tem o controlador).</summary>
        void MontarGalope()
        {
            galMontado = true;
            if (anim == null || anim.runtimeAnimatorController == null) return;
            if (string.IsNullOrEmpty(racaNome)) { var cn = anim.runtimeAnimatorController.name; racaNome = cn.StartsWith("Cao_") ? cn.Substring(4) : cn; }   // Cao_<raca>.controller
            foreach (var g in AP.galopes) if (g != null && g.v > 0.1f && racaNome.StartsWith(g.raca) && anim.HasState(0, Animator.StringToHash(g.estado))) { gal = g; galOk = true; }
            foreach (var b in AP.bocaPipa)
                if (b != null && b.v > 0.1f && racaNome.StartsWith(b.raca) && anim.HasState(0, Animator.StringToHash(b.estado)))
                {
                    jaw = AcharOsso(transform, "DEF-jaw");
                    var os = new Transform[b.boca.Length]; bool todos = jaw != null;
                    for (int i = 0; i < os.Length && todos; i++) { os[i] = AcharOsso(transform, b.boca[i].osso); todos = os[i] != null; }
                    if (todos) { bocaPipa = b; bocaOssos = os; pipaOk = true; }
                }
        }

        /// <summary>
        /// 12/11/2026: a pipa presa nos dentes como no clipe APROVADO "cão correndo com a pipa na boca latindo" (só raças com esse clipe:
        /// o cur). Fora desse clipe (parado cansado, trotando, abanando o rabo) segura a mandíbula entreaberta na vareta, como no clipe.
        /// Devolve a ponta de baixo da pipa (frente da vela) e o giro dela no mundo. Chamar no LateUpdate, depois do Animator.
        /// </summary>
        public bool PipaPresaNaBoca(out Vector3 ancora, out Quaternion giro)
        {
            ancora = default; giro = Quaternion.identity;
            if (!galMontado) MontarGalope();
            if (!pipaOk || jaw == null) return false;
            bool noClipe = anim != null && !anim.IsInTransition(0) && anim.GetCurrentAnimatorStateInfo(0).IsName(bocaPipa.estado);
            if (!noClipe)
                for (int i = 0; i < bocaOssos.Length; i++) { var o = bocaPipa.boca[i]; bocaOssos[i].localPosition = o.pos; bocaOssos[i].localRotation = o.rot; }
            ancora = jaw.TransformPoint(bocaPipa.pos); giro = jaw.rotation * bocaPipa.rot;
            return true;
        }

        static Transform AcharOsso(Transform t, string nome)
        {
            if (t.name.Equals(nome, System.StringComparison.OrdinalIgnoreCase) || t.name.EndsWith("-" + nome, System.StringComparison.OrdinalIgnoreCase)
                || t.name.EndsWith("_" + nome, System.StringComparison.OrdinalIgnoreCase) || t.name.EndsWith("." + nome, System.StringComparison.OrdinalIgnoreCase)) return t;
            for (int i = 0; i < t.childCount; i++) { var r = AcharOsso(t.GetChild(i), nome); if (r != null) return r; }
            return null;
        }

        /// <summary>Pode largar o passeio agora (no NavMesh, ligado, não está em outra coisa).</summary>
        public static bool Pode(CaoDeRua c)
        {
            if (c == null || !c.isActiveAndEnabled) return false;
            var ag = c.GetComponent<NavMeshAgent>(); if (ag == null || !ag.isOnNavMesh) return false;
            var a = c.GetComponent<CaoAtras>(); return a == null || a.Livre;
        }

        public static CaoAtras De(CaoDeRua c) { var a = c.GetComponent<CaoAtras>(); return a != null ? a : c.gameObject.AddComponent<CaoAtras>(); }

        void Assumir()
        {
            if (cao != null && cao.enabled) { cao.enabled = false; casa = transform.position; ySuave = transform.position.y; }
            agente.isStopped = false; agente.autoBraking = true; agente.updateRotation = true;
            t = 0f; cansado = false;
        }

        // ------------------------------------------------------------ ordens
        /// <summary>Corre até a pipa (posição a cada quadro: ela pode estar caindo); chegando, abocanha e chama <paramref name="aoPegar"/>.</summary>
        public void IrAtePipa(System.Func<Vector3> pipa, System.Action aoPegar)
        {
            Assumir(); modo = Modo.IrAtePipa; alvoPos = pipa; aoAbocanhar = aoPegar;
            agente.speed = AP.velAtePipa; agente.stoppingDistance = 0.2f; agente.acceleration = 20f;
        }

        /// <summary>Foge do jogador com a pipa na boca (pipa do jogador).</summary>
        public void FugirComPipa(System.Func<Vector3> quemPersegue)
        {
            modo = Modo.FugirComPipa; perseguidor = quemPersegue; folego = folegoMax = 1f; ciclos = 0; trocaMin = 0f; cansado = false;
            agente.autoBraking = false; agente.stoppingDistance = 0.5f; agente.isStopped = false; t = 0f;
            EscolherFuga();
        }

        /// <summary>Brinca com a pipa de uma criança em volta de onde ela caiu (e o gerente solta perto dali).</summary>
        public void BrincarComPipa(Vector3 centro)
        {
            modo = Modo.BrincarComPipa; centroBrincar = centro; tBrincar = 0f; trocaMin = 0f; t = 0f;
            agente.autoBraking = true; agente.stoppingDistance = 0.4f; agente.isStopped = false; agente.speed = vTrote * esc * 3f + 1.5f;
        }

        /// <summary>Corre atrás do jogador latindo (posição e velocidade do jogador a cada quadro).</summary>
        public void PerseguirJogador(System.Func<Vector3> jogador, System.Func<float> velocidade)
        {
            Assumir(); modo = Modo.PerseguirJogador; perseguidor = jogador; velJogador = velocidade; inicio = transform.position;
            agente.stoppingDistance = 0.3f; agente.acceleration = 24f; agente.autoBraking = false; latirEm = 0.1f;
        }

        /// <summary>Solta o que fazia e volta, trotando, para o lugar de onde saiu (lá o CaoDeRua volta a mandar).</summary>
        public void Voltar()
        {
            if (modo == Modo.Nada) return;
            modo = Modo.Voltando; alvoPos = null; perseguidor = null; t = 0f;
            agente.autoBraking = true; agente.stoppingDistance = 0.5f; agente.speed = AJ.velVolta; agente.isStopped = false;
            if (NavMesh.SamplePosition(casa, out var h, 3f, NavMesh.AllAreas)) agente.SetDestination(h.position); else Liberar();
        }

        /// <summary>Para e abana o rabo um instante, depois volta (soltou a pipa para o jogador).</summary>
        public void AbanarEVoltar() { if (modo != Modo.Nada) { modo = Modo.Voltando; agente.ResetPath(); t = -2.5f; Tocar("Rabo", 0.2f); } }

        /// <summary>Devolve o cão ao CaoDeRua (ele escolhe o próximo passeio).</summary>
        public void Liberar()
        {
            modo = Modo.Nada; alvoPos = null; perseguidor = null; aoAbocanhar = null;
            if (agente != null && agente.isOnNavMesh) { agente.ResetPath(); agente.isStopped = false; agente.autoBraking = true; agente.stoppingDistance = 0.4f; agente.acceleration = 6f; }
            if (anim != null) anim.speed = 1f;
            if (cao != null)
            {
                if (fEstado != null) fEstado.SetValue(cao, null);   // o CaoDeRua não sabe que o Animator mudou: o próximo Tocar dele vale
                cao.enabled = true;
            }
        }

        // ------------------------------------------------------------ passo
        void Update()
        {
            if (modo == Modo.Nada || agente == null) return;
            if (!agente.isOnNavMesh) { Liberar(); return; }
            float dt = Time.deltaTime; t += dt;
            switch (modo)
            {
                case Modo.IrAtePipa:
                {
                    var p = alvoPos != null ? alvoPos() : transform.position;
                    // a raiz para AP.boca antes da pipa (a boca fica em cima dela), do lado de onde ele vem
                    var de = transform.position - p; de.y = 0f;
                    var parada = de.sqrMagnitude > 0.01f ? p + de.normalized * AP.boca : p;
                    if ((agente.destination - parada).sqrMagnitude > 0.25f && NavMesh.SamplePosition(parada, out var h, 3f, NavMesh.AllAreas)) agente.SetDestination(h.position);
                    agente.speed = AP.velAtePipa;
                    if (de.magnitude <= AP.distPegar && Mathf.Abs(transform.position.y - p.y) < 1.2f)
                    {
                        modo = Modo.Abocanhando; t = 0f; agente.ResetPath();
                        var o = p - transform.position; o.y = 0f; if (o.sqrMagnitude > 1e-3f) transform.rotation = Quaternion.LookRotation(o.normalized);
                    }
                    break;
                }
                case Modo.Abocanhando:
                    // para olhando a pipa um instante (como no mandado: 0,3 s) e abocanha
                    if (t >= 0.3f) { var cb = aoAbocanhar; aoAbocanhar = null; cb?.Invoke(); }
                    break;
                case Modo.FugirComPipa: PassoFuga(dt); break;
                case Modo.BrincarComPipa:
                    tBrincar += dt; trocaMin -= dt;
                    if ((trocaMin <= 0f || (!agente.pathPending && agente.remainingDistance < 0.8f)))
                    {
                        trocaMin = 1.5f;
                        var cand = centroBrincar + Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward * Random.Range(1.5f, AP.brincarRaio);
                        if (NavMesh.SamplePosition(cand, out var hb, 2f, NavMesh.AllAreas)) agente.SetDestination(hb.position);
                    }
                    break;
                case Modo.PerseguirJogador: PassoPerseguir(dt); break;
                case Modo.Voltando:
                    if (t < 0f) { agente.velocity = Vector3.zero; break; }   // abanando o rabo
                    if (!agente.isStopped && agente.speed < 0.2f) agente.speed = AJ.velVolta;
                    if (!agente.hasPath && !agente.pathPending && t > 0.1f) { if (NavMesh.SamplePosition(casa, out var hc, 3f, NavMesh.AllAreas)) agente.SetDestination(hc.position); }
                    if ((!agente.pathPending && agente.hasPath && agente.remainingDistance <= agente.stoppingDistance + 0.1f) || t > 60f) Liberar();
                    break;
            }
            Animar();
            Latir(dt);
        }

        void PassoPerseguir(float dt)
        {
            var pj = perseguidor != null ? perseguidor() : transform.position;
            float vj = velJogador != null ? velJogador() : 0f;
            var dj = pj - transform.position; dj.y = 0f; float dist = dj.magnitude;
            // lugar: atrás e ao lado do jogador, do lado em que o cão já está (nunca em cima dele/da bike)
            var fr = perseguidor != null && Jogador.Atual != null ? Tri.Frente(Jogador.Atual.facing) : (dist > 0.01f ? -dj / dist : transform.forward);
            var dirLado = Vector3.Cross(Vector3.up, fr); if (Vector3.Dot(-dj, dirLado) < 0f) dirLado = -dirLado;
            var lugar = pj - fr * AJ.atras + dirLado * AJ.lado;
            if (NavMesh.SamplePosition(lugar, out var h, 2f, NavMesh.AllAreas) && (agente.destination - h.position).sqrMagnitude > 0.09f) agente.SetDestination(h.position);
            agente.speed = Mathf.Min(AJ.velMax, Mathf.Max(vj + AJ.velAcimaDoJogador, 2.5f));
            // nunca encosta: perto demais, empurra o próprio cão para fora (o jogador nunca é empurrado nem preso)
            if (dist < AJ.distMin && dist > 0.01f) agente.Move(-dj / dist * (AJ.distMin - dist));
        }

        void PassoFuga(float dt)
        {
            var pj = perseguidor != null ? perseguidor() : transform.position;
            var dj = pj - transform.position; dj.y = 0f; float d = dj.magnitude;
            trocaMin -= dt;
            if (!cansado)
            {
                folego -= dt / Mathf.Max(0.5f, AP.folegoSegundos);
                agente.speed = folego > 0.25f ? AP.velFuga : Mathf.Lerp(AP.velCansado, AP.velFuga, Mathf.Clamp01(folego / 0.25f));
                tempoRota -= dt;
                bool chegou = !agente.pathPending && agente.remainingDistance < 3f;
                if ((chegou || tempoRota <= 0f) && trocaMin <= 0f) EscolherFuga();
                if (folego <= 0f) { folego = 0f; cansado = true; pausa = Random.Range(1.8f, 3.2f); ciclos++; folegoMax = Mathf.Max(0.45f, 1f - 0.12f * ciclos); agente.ResetPath(); }
            }
            else
            {
                folego = Mathf.Min(folegoMax, folego + dt / Mathf.Max(0.5f, AP.recuperaSegundos));
                pausa -= dt;
                if (d > 0.01f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(dj / d), 240f * dt);
                if (d < AP.distAssusta || pausa <= 0f) { folego = Mathf.Max(folego, 0.4f); cansado = false; EscolherFuga(); }
            }
        }

        /// <summary>Destino da fuga: NavMesh a fugaMin–fugaMax m, chão alcançável a pé, caminho completo, longe do jogador.</summary>
        void EscolherFuga()
        {
            trocaMin = 1.2f; tempoRota = Random.Range(6f, 11f);
            var pj = perseguidor != null ? perseguidor() : transform.position;
            var pos = transform.position; var fora = pos - pj; fora.y = 0f; if (fora.sqrMagnitude < 0.01f) fora = transform.forward; fora.Normalize();
            Vector3 melhor = pos; float nota0 = float.MinValue; bool achou = false;
            for (int k = 0; k < 10; k++)
            {
                var cand = pos + Quaternion.Euler(0f, Random.Range(-110f, 110f), 0f) * fora * Random.Range(AP.fugaMin, AP.fugaMax);
                if (!NavMesh.SamplePosition(cand, out var hit, 10f, agente.areaMask)) continue;
                if (!ChaoAlcancavel.EhChao(hit.position)) continue;
                if (!agente.CalculatePath(hit.position, caminhoTmp) || caminhoTmp.status != NavMeshPathStatus.PathComplete) continue;
                var c = caminhoTmp.corners; var primeiro = (c.Length > 1 ? c[1] : hit.position) - pos; primeiro.y = 0f;
                float contra = primeiro.sqrMagnitude > 0.01f ? Vector3.Dot(primeiro.normalized, -fora) : 0f;
                var rumo = hit.position - pos; rumo.y = 0f; rumo.Normalize();
                var a = hit.position - pj; a.y = 0f;
                float nota = a.magnitude - Mathf.Max(0f, contra) * 60f - Mathf.Max(0f, Vector3.Dot(rumo, dirAnterior)) * 25f;
                if (nota > nota0) { nota0 = nota; melhor = hit.position; achou = true; }
            }
            if (!achou) return;
            var r = melhor - pos; r.y = 0f; dirAnterior = r.sqrMagnitude > 0.01f ? r.normalized : Vector3.zero;
            agente.SetDestination(melhor);
        }

        // ------------------------------------------------------------ animação e voz
        void Tocar(string estado, float transicao = 0.25f)
        {
            if (anim == null || estadoAnim == estado) return;
            estadoAnim = estado; anim.CrossFadeInFixedTime(estado, transicao, 0);
        }

        /// <summary>O estado do kit pela velocidade real; a velocidade do clipe acompanha o corpo (a conta do CaoDeRua), até animVelMax.</summary>
        void Animar()
        {
            if (anim == null) return;
            if (modo == Modo.Voltando && t < 0f) { anim.speed = 1f; return; }   // abanando o rabo
            float v = agente.velocity.magnitude;
            if (!galMontado) MontarGalope();
            if (v > 0.05f)
            {
                bool corre = v > vTrote * esc * 2.2f;
                // galope novo na velocidade real: a passada do clipe acompanha o NavMeshAgent (sem limite de aceleração do clipe)
                bool comPipaClipe = ComPipa && pipaOk;
                if (corre && (galOk || comPipaClipe) && v >= AP.galopeVelMin)
                {
                    string est = comPipaClipe ? bocaPipa.estado : gal.estado; float vClip = (comPipaClipe ? bocaPipa.v : gal.v) * Mathf.Max(0.01f, anim.transform.lossyScale.y);
                    Tocar(est, 0.15f);
                    anim.speed = v / vClip;
                    return;
                }
                float vc = (corre ? vCorrer : v > vAndar * esc * 1.6f ? vTrote : vAndar) * esc;
                Tocar(corre ? "Correr" : v > vAndar * esc * 1.6f ? "Trote" : "Andar", 0.2f);
                anim.speed = Mathf.Clamp(v / Mathf.Max(0.01f, vc), 0.5f, Mathf.Max(1f, AP.animVelMax));
            }
            else { anim.speed = 1f; Tocar(modo == Modo.Abocanhando ? "Parado" : modo == Modo.FugirComPipa && cansado ? "Parado" : "Parado", 0.25f); }
        }

        /// <summary>Latido (banco de sons da cidade: BancoSons.cao, pacote DogBarks) enquanto persegue o jogador.</summary>
        void Latir(float dt)
        {
            if (modo != Modo.PerseguirJogador) return;
            latirEm -= dt;
            if (latirEm > 0f) return;
            latirEm = Random.Range(AJ.latidoMin, AJ.latidoMax);
            var b = PipaVerse.Audio.BancoSons.Atual; var clip = b != null ? PipaVerse.Audio.BancoSons.Um(b.cao) : null;
            if (clip == null) return;
            if (voz == null)
            {
                voz = gameObject.AddComponent<AudioSource>();
                voz.playOnAwake = false; voz.spatialBlend = 1f; voz.rolloffMode = AudioRolloffMode.Logarithmic;
                voz.minDistance = AJ.latidoDistMin; voz.maxDistance = AJ.latidoDistMax; voz.dopplerLevel = 0f;
            }
            voz.pitch = Random.Range(0.94f, 1.08f);
            voz.PlayOneShot(clip, AJ.latidoVol);
        }

        void LateUpdate()
        {
            if (modo == Modo.Nada || visual == null) return;
            // assenta o visual no chão de verdade e inclina com a rampa (≤ 20°) — o mesmo do CaoDeRua, que está desligado agora
            var pos = transform.position;
            if (Time.frameCount - raioQuadro > 10 || (pos - raioDe).sqrMagnitude > 0.0001f)
            {
                raioDe = pos; raioQuadro = Time.frameCount;
                temChao = Physics.Raycast(pos + Vector3.up * 0.6f, Vector3.down, out var h, 1.4f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore);
                if (temChao) { chaoY = h.point.y; chaoNormal = h.normal; }
            }
            float alvoY = temChao ? chaoY : pos.y; Vector3 normal = temChao ? chaoNormal : Vector3.up;
            ySuave = Mathf.Lerp(ySuave, alvoY, 1f - Mathf.Exp(-14f * Time.deltaTime));
            if (Vector3.Angle(normal, Vector3.up) > 20f) normal = Vector3.RotateTowards(Vector3.up, normal, 20f * Mathf.Deg2Rad, 0f);
            var alvoInc = Quaternion.FromToRotation(Vector3.up, transform.InverseTransformDirection(normal));
            inclinacao = Quaternion.Slerp(inclinacao, alvoInc, 1f - Mathf.Exp(-8f * Time.deltaTime));
            visual.localRotation = inclinacao;
            visual.localPosition = new Vector3(0, (ySuave - transform.position.y) / Mathf.Max(0.01f, transform.localScale.y), 0);
        }

        /// <summary>Desligado no meio (a chuva esconde os bichos, a cidade descarrega): o CaoDeRua volta a mandar quando o cão reaparecer.</summary>
        void OnDisable()
        {
            if (modo == Modo.Nada) return;
            modo = Modo.Nada; alvoPos = null; perseguidor = null; aoAbocanhar = null;
            if (anim != null) anim.speed = 1f;
            if (cao != null) { if (fEstado != null) fEstado.SetValue(cao, null); cao.enabled = true; }
        }
    }
}
