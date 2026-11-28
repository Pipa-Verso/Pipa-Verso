using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.GTA4
{
    // EXE-17: quando cada reação física é acionada. No IV o gatilho é o evento 130 CEventSwitch2NM; aqui é o barramento
    // EventosUrbanos: LevouGolpe → NMShot MELEE, LevouTiro → NMShot DEFAULT, Empurrado → NMBalance, QuaseAtropelado → NMBrace,
    // Atropelamento → impacto pelo vetor/velocidade do carro, Explosao → NMExplosion em todos dentro do raio. Força sorteada dentro
    // de uma faixa (rand × 3,05e−5 no IV) para nenhuma queda ficar igual a outra.
    // Quem chega aqui SEM virar físico (longe da câmera, teto de corpos cheio) fica com a reação animada antiga (ReacaoNpc).
    public static class GatilhosCorpo
    {
        public static bool Ligado = true;
        public static bool CriarCorpoSeFaltar = true;   // adiciona CorpoAtivo na hora em quem tiver esqueleto humanoide

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Iniciar()
        {
            EventosUrbanos.AoAnunciar -= AoEvento;
            EventosUrbanos.AoAnunciar += AoEvento;
            if (Ligado && Object.FindFirstObjectByType<MontagemCorpo>() == null) new GameObject("GTA4_CorpoAtivo").AddComponent<MontagemCorpo>();
        }

        static Vector3 DirecaoDe(EventoUrbano e, Vector3 vitima)
        {
            var origem = e.autor != null ? e.autor.transform.position : e.posicao;
            var d = vitima - origem; d.y = 0f;
            return d.sqrMagnitude > 1e-4f ? d.normalized : (e.vitima != null ? -e.vitima.transform.forward : Vector3.forward);
        }

        /// <summary>
        /// A pessoa de verdade: o AtropelamentoTrafego manda o transform.root do colisor (pode ser o contêiner dos moradores).
        /// Procura Jogador/Morador no objeto e nos pais; senão, o morador/jogador mais perto do ponto entre os filhos.
        /// </summary>
        public static GameObject ResolverPessoa(GameObject g, Vector3 ponto)
        {
            if (g == null) return null;
            var j = g.GetComponentInParent<PipaVerse.Jogador>(); if (j != null) return j.gameObject;
            var m = g.GetComponentInParent<Morador>(); if (m != null) return m.gameObject;
            GameObject melhor = null; float dm = 1.5f * 1.5f;
            foreach (var mm in g.GetComponentsInChildren<Morador>()) { float d = (mm.transform.position - ponto).sqrMagnitude; if (d < dm) { dm = d; melhor = mm.gameObject; } }
            foreach (var jj in g.GetComponentsInChildren<PipaVerse.Jogador>()) { float d = (jj.transform.position - ponto).sqrMagnitude; if (d < dm) { dm = d; melhor = jj.gameObject; } }
            return melhor != null ? melhor : g;
        }

        /// <summary>Velocidade do veículo (m/s, mundo): Rigidbody dinâmico, Motorista do trânsito (v · frente) ou CarroDirigivel.</summary>
        public static Vector3 VelocidadeVeiculo(GameObject carro)
        {
            if (carro == null) return Vector3.zero;
            var ext = carro.GetComponentInParent<IVelocidadeVeiculo>();
            if (ext != null) return ext.VelocidadeMundo;
            var rb = carro.GetComponentInParent<Rigidbody>();
            if (rb != null && !rb.isKinematic && rb.linearVelocity.sqrMagnitude > 0.25f) return rb.linearVelocity;
            var mot = carro.GetComponentInParent<PipaVerse.Motorista>();
            if (mot != null) return (mot.frenteV.sqrMagnitude > 0.5f ? mot.frenteV.normalized : mot.transform.forward) * mot.v;
            var cd = carro.GetComponentInParent<CarroDirigivel>();
            if (cd != null) return cd.transform.forward * cd.Velocidade;
            return Vector3.zero;
        }

        /// <summary>Tira a pessoa da BMX/skate (se estiver montada) antes do corpo voar. Devolve true se desceu.</summary>
        public static bool TirarDaBike(GameObject pessoa) => TirarDaBike(pessoa, null);

        /// <summary>Igual; 'carro' = quem bateu (a bike/skate largado é tirado de dentro da caixa e do caminho dele).</summary>
        public static bool TirarDaBike(GameObject pessoa, GameObject carro)
        {
            if (pessoa == null) return false;
            bool desceu = false; Transform largado = null;
            var pd = pessoa.GetComponent<Pedalar>(); if (pd != null && pd.Ativo) { var b = pd.Bike; pd.Desmontar(); desceu = true; if (b != null) largado = b.transform; }
            var sk = pessoa.GetComponent<Skate>(); if (!desceu && sk != null && sk.Ativo) { sk.Desmontar(); desceu = true; largado = SkateLargado(pessoa.transform.position); }
            // 20/10 (T2): o Desmontar solta o jogador (congelado=false); se o corpo físico já pausou o dono (apoio/queda em curso),
            // ele atualiza o estado guardado — senão, ao levantar, devolvia o "congelado de montado" e o jogador ficava preso.
            if (desceu) CorpoAtivo.De(pessoa, false)?.DonoDesceuDoVeiculo();
            if (largado != null) TirarDoCarro(largado, carro);
            return desceu;
        }

        static Transform SkateLargado(Vector3 perto)
        {
            Transform melhor = null; float dm = 2.5f * 2.5f;
            foreach (var b in Skateboard.Todos)
            {
                if (b == null || b.Montado) continue;
                float d = (b.transform.position - perto).sqrMagnitude;
                if (d < dm) { dm = d; melhor = b.transform; }
            }
            return melhor;
        }

        // ------------------------------------------------------------------ bike/skate largado fora do carro
        // 20/10 (T2, print: a BMX largada no atropelamento ficou com a roda dentro do para-choque e o carro parou em cima dela).
        // O Pedalar/Skate estacionam a bike onde estava o jogador — colado no para-choque, e o carro ainda anda alguns metros.
        // Aqui: a caixa do carro que bateu (e de qualquer carro que a bike esteja tocando) nos eixos do carro; se a bike entra nela ou
        // no caminho dele (até 4 m à frente se ele anda), vai de lado para fora (folga 25 cm), no lado mais perto, conferindo que
        // o lugar está livre (parede/poste/outro carro); senão o outro lado. Sempre assentada no chão pelo Estacionar.
        const float FolgaLargado = 0.25f, CaminhoCarro = 4f;
        static readonly Collider[] bufLargado = new Collider[24];

        static Bounds CaixaRenderers(Transform t)
        {
            var rs = t.GetComponentsInChildren<Renderer>();
            var b = new Bounds(t.position, Vector3.zero); bool tem = false;
            foreach (var r in rs) { if (!r.enabled) continue; if (!tem) { b = r.bounds; tem = true; } else b.Encapsulate(r.bounds); }
            return b;
        }

        static BoxCollider CaixaDoCarro(GameObject g)
        {
            if (g == null) return null;
            GameObject raiz = null;
            var mot = g.GetComponentInParent<PipaVerse.Motorista>(); if (mot != null) raiz = mot.gameObject;
            if (raiz == null) { var cd = g.GetComponentInParent<CarroDirigivel>(); if (cd != null) raiz = cd.gameObject; }
            return raiz != null ? raiz.GetComponent<BoxCollider>() : null;
        }

        /// <summary>Tira a bike/skate largado de dentro da caixa (e do caminho) do carro. Devolve true se mexeu.</summary>
        public static bool TirarDoCarro(Transform veic, GameObject carro)
        {
            if (veic == null) return false;
            var caixas = new List<BoxCollider>(2);
            var bc0 = CaixaDoCarro(carro); if (bc0 != null) caixas.Add(bc0);
            var b = CaixaRenderers(veic);
            int n = Physics.OverlapBoxNonAlloc(b.center, b.extents + Vector3.one * FolgaLargado, bufLargado, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var k = bufLargado[i]; if (k.transform.IsChildOf(veic) || k.attachedRigidbody == null) continue;
                var bc = CaixaDoCarro(k.attachedRigidbody.gameObject); if (bc != null && !caixas.Contains(bc)) caixas.Add(bc);
            }
            bool mexeu = false;
            foreach (var bc in caixas)
            {
                b = CaixaRenderers(veic);
                var t = bc.transform; var meia = Vector3.Scale(bc.size, t.lossyScale) * 0.5f; meia = new Vector3(Mathf.Abs(meia.x), Mathf.Abs(meia.y), Mathf.Abs(meia.z));
                var cen = t.TransformPoint(bc.center);
                var dx = Vector3.ProjectOnPlane(t.right, Vector3.up).normalized; var dz = Vector3.ProjectOnPlane(t.forward, Vector3.up).normalized;
                float minX = float.MaxValue, maxX = float.MinValue, minZ = float.MaxValue, maxZ = float.MinValue;
                for (int i = 0; i < 8; i++)
                {
                    var q = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z) - cen;
                    float x = Vector3.Dot(q, dx), z = Vector3.Dot(q, dz);
                    minX = Mathf.Min(minX, x); maxX = Mathf.Max(maxX, x); minZ = Mathf.Min(minZ, z); maxZ = Mathf.Max(maxZ, z);
                }
                var vCarro = VelocidadeVeiculo(bc.gameObject);
                float frente = vCarro.sqrMagnitude > 1f && Vector3.Dot(vCarro, dz) > 0f ? CaminhoCarro : 0f;   // de ré: só a caixa
                bool dentro = maxX > -meia.x - FolgaLargado && minX < meia.x + FolgaLargado && maxZ > -meia.z - FolgaLargado && minZ < meia.z + FolgaLargado + frente;
                if (!dentro) continue;
                float paraDireita = meia.x + FolgaLargado - minX, paraEsquerda = -meia.x - FolgaLargado - maxX;
                bool direitaPrimeiro = (minX + maxX) >= 0f;
                float yaw = Tri.YawDe(Vector3.ProjectOnPlane(veic.forward, Vector3.up));
                float d1 = direitaPrimeiro ? paraDireita : paraEsquerda, d2 = direitaPrimeiro ? paraEsquerda : paraDireita;
                var p0 = veic.position;
                var alvo = Livre(veic, b, dx * d1, bc) ? p0 + dx * d1 : Livre(veic, b, dx * d2, bc) ? p0 + dx * d2 : p0 + dx * d1;
                var bk = veic.GetComponent<Bicicleta>(); var sb = veic.GetComponent<Skateboard>();
                if (bk != null) bk.Estacionar(alvo, yaw); else if (sb != null) sb.Estacionar(alvo, yaw); else veic.position = alvo;
                mexeu = true;
            }
            return mexeu;
        }

        // o lugar ao lado está livre? (nada de parede/poste/outro carro; chão e meio-fio até 25 cm não contam)
        static bool Livre(Transform veic, Bounds b, Vector3 desloc, BoxCollider carro)
        {
            float baixo = b.min.y + 0.25f;
            var c = b.center + desloc; c.y = (baixo + b.max.y) * 0.5f;
            var e = new Vector3(b.extents.x, Mathf.Max(0.05f, (b.max.y - baixo) * 0.5f), b.extents.z);
            int n = Physics.OverlapBoxNonAlloc(c, e, bufLargado, Quaternion.identity, Tri.MascaraCenario, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var k = bufLargado[i];
                if (k.transform.IsChildOf(veic) || k.transform.IsChildOf(carro.transform) || k.gameObject.layer == 13) continue;
                return false;
            }
            return true;
        }

        /// <summary>
        /// Atropelamento pelo carro (trânsito ou do jogador). Devolve true se o corpo físico assumiu (o chamador NÃO toca a reação
        /// animada); false = longe/teto cheio → o chamador usa ReacaoNpc.Atingir como antes.
        /// </summary>
        public static bool Atropelar(GameObject pessoa, GameObject carro, Vector3 ponto) => Atropelar(pessoa, carro, ponto, VelocidadeVeiculo(carro));

        /// <summary>
        /// Igual, com a velocidade do carro já conhecida (o AtropelamentoTrafego chama isto do FixedUpdate, no passo do contato:
        /// o impulso entra no MESMO passo físico).
        /// </summary>
        public static bool Atropelar(GameObject pessoa, GameObject carro, Vector3 ponto, Vector3 velocidadeCarro)
        {
            if (!Ligado) return false;
            pessoa = ResolverPessoa(pessoa, ponto);
            var c = CorpoAtivo.De(pessoa, CriarCorpoSeFaltar); if (c == null) return false;
            if (c.Ocupado && Time.time - c.UltimoImpacto < 0.3f) return true;      // já tratado (evento + chamada direta)
            if (!c.Montar()) return false;                                          // captura a pose ANTES de tirar da bike
            var pd = c.GetComponent<PipaVerse.Pedalar>(); var bikeAtropelada = pd != null ? pd.Bike : null;
            TirarDaBike(c.gameObject, carro);
            var vel = velocidadeCarro;
            if (vel.sqrMagnitude < 1f) vel = (pessoa.transform.position - (carro != null ? carro.transform.position : ponto)).normalized * 8f;   // sem velocidade: ~30 km/h
            // 03/11/2026 (Eduardo: "quando eu bato de bike ela fica em pé — na vida real ela cai"): a bike do atropelado tomba
            if (bikeAtropelada != null) PipaVerse.BikeTombada.Derrubar(bikeAtropelada, vel, c.Colisores());
            return c.Atropelar(vel, ponto + Vector3.up * 0.5f, carro);
        }

        // Variante do golpe pela animação aprovada (pose_kb_*): jab/direto = MELEE (só flinch); gancho/uppercut = MELEE_KNOCK_DOWN;
        // circular/teep/joelhada = MELEE com empurrão (NMBalance MELEE).
        public static VarianteNM VariantePorGolpe(string clipe, out bool empurra)
        {
            empurra = false;
            if (string.IsNullOrEmpty(clipe)) return VarianteNM.MELEE;
            if (clipe.Contains("gancho") || clipe.Contains("uppercut")) return VarianteNM.MELEE_KNOCK_DOWN;
            if (clipe.Contains("circular") || clipe.Contains("teep") || clipe.Contains("joelhada")) { empurra = true; return VarianteNM.MELEE; }
            return VarianteNM.MELEE;
        }

        /// <summary>Atalho para a frente de luta: golpe com a animação que acertou. Devolve false se não virou físico.</summary>
        public static bool Golpe(GameObject vitima, string clipe, Vector3 ponto, Vector3 direcao, string parte)
        {
            var c = CorpoAtivo.De(vitima, CriarCorpoSeFaltar); if (c == null) return false;
            var g = c.P.gatilhos;
            var v = VariantePorGolpe(clipe, out bool empurra);
            float imp = v == VarianteNM.MELEE_KNOCK_DOWN ? Mathf.Max(g.limiarDerrubar, g.impulsoGolpe.max * 2.5f) : g.impulsoGolpe.Sortear();
            if (empurra) return c.Empurrar(direcao.normalized * g.impulsoEmpurrao.Sortear(), VarianteNM.MELEE);
            return c.ReceberImpacto(ponto, direcao.normalized * imp, parte, TarefaNM.Tiro, v);
        }

        static void AoEvento(EventoUrbano e)
        {
            if (!Ligado || e.vitima == null && e.tipo != TipoEvento.Explosao) return;
            switch (e.tipo)
            {
                case TipoEvento.LevouGolpe:
                case TipoEvento.LevouTiro:
                {
                    // 19/11/2026 (T21): golpe de briga em morador = reação animada aprovada (PonteLuta.ReacaoAnimada), sem corpo físico
                    if (e.tipo == TipoEvento.LevouGolpe && (PonteLuta.ReacaoAnimada(e.vitima) || e.vitima.GetComponent<PipaVerse.Golpes>() != null)) return;   // jogador também: Golpes.Apanhar
                    var c = CorpoAtivo.De(e.vitima, CriarCorpoSeFaltar); if (c == null || !c.Montar()) return;
                    if (Time.time - c.UltimoImpacto < 0.15f) return;     // a luta já chamou ReceberImpacto direto
                    var g = c.P.gatilhos;
                    var alvo = e.vitima.transform.position + Vector3.up * 1.3f;
                    var dir = DirecaoDe(e, alvo);
                    if (e.tipo == TipoEvento.LevouGolpe) c.ReceberImpacto(alvo, dir * g.impulsoGolpe.Sortear(), "peito", TarefaNM.Tiro, VarianteNM.MELEE);
                    else c.ReceberImpacto(alvo, dir * c.P.shot.impulsoReferencia, "peito", TarefaNM.Tiro, VarianteNM.DEFAULT);
                    break;
                }
                case TipoEvento.Empurrado:
                {
                    var c = CorpoAtivo.De(e.vitima, CriarCorpoSeFaltar); if (c == null || !c.Montar()) return;
                    if (Time.time - c.UltimoImpacto < 0.15f) return;     // o esbarrão/luta já empurrou direto
                    c.Empurrar(DirecaoDe(e, e.vitima.transform.position) * c.P.gatilhos.impulsoEmpurrao.Sortear(), VarianteNM.DEFAULT);
                    break;
                }
                case TipoEvento.QuaseAtropelado:
                {
                    var p = ResolverPessoa(e.vitima, e.posicao);
                    var c = CorpoAtivo.De(p, CriarCorpoSeFaltar); if (c == null) return;
                    if (Time.time - c.UltimoApoio < 1f) return;           // o detector do carro já pediu o apoio
                    c.Apoiar(e.autor != null ? e.autor.transform.position : e.posicao, AtropelamentoTrafego.PerfilFraco(p));
                    break;
                }
                case TipoEvento.Atropelamento:
                    Atropelar(e.vitima, e.autor, e.posicao);
                    break;
                case TipoEvento.Explosao:
                {
                    float raio = ParametrosQueda.Padrao.gatilhos.raioExplosao;
                    int mascara = (1 << Tri.CamadaMoradores) | (1 << Tri.CamadaJogador);
                    var vistos = new HashSet<CorpoAtivo>();
                    foreach (var col in Physics.OverlapSphere(e.posicao, raio, mascara, QueryTriggerInteraction.Collide))
                    {
                        var c = CorpoAtivo.De(col.gameObject, CriarCorpoSeFaltar);
                        if (c == null || !vistos.Add(c)) continue;
                        var g = c.P.gatilhos;
                        c.Explodir(e.posicao, g.impulsoExplosao.Sortear(), g.raioExplosao);
                    }
                    if (e.vitima != null) { var c = CorpoAtivo.De(e.vitima, CriarCorpoSeFaltar); if (c != null && !vistos.Contains(c)) c.Explodir(e.posicao, c.P.gatilhos.impulsoExplosao.Sortear(), raio); }
                    break;
                }
            }
        }
    }

    // Liga o corpo ativo sozinho: no Jogador (com o esbarrão e a queda da bike) e nos moradores perto da câmera.
    // 15/10 (conserto do atropelamento travando): o esqueleto físico é PRÉ-MONTADO (cinemático, dormindo) — o jogador logo ao
    // carregar e cada morador que entra a menos de distanciaFisica (30 m) — pela fila do CorpoAtivo, no máximo 1 montagem por
    // quadro. Assim nada é montado no quadro do impacto. Moradores procurados a cada 2 s com a lista guardada (sem alocar por quadro).
    public class MontagemCorpo : MonoBehaviour
    {
        float prox, proxLista;
        Morador[] moradores = System.Array.Empty<Morador>();
        PipaVerse.Jogador jogador;

        void Update()
        {
            if (!GatilhosCorpo.Ligado) return;
            CorpoAtivo.ProcessarFilaMontagem();            // no máximo 1 esqueleto por quadro
            if (Time.time < prox) return;
            prox = Time.time + 0.5f;
            if (jogador == null) jogador = PipaVerse.Jogador.Atual;
            var j = jogador;
            if (j != null && j.personagem != null && j.personagem.Animator != null && j.personagem.Animator.isHuman)
            {
                var cj = j.GetComponent<CorpoAtivo>();
                if (cj == null) cj = CorpoAtivo.De(j.gameObject, true);
                if (cj != null && !cj.Montado) cj.PedirMontagem(true);
                if (j.GetComponent<EsbarraoJogador>() == null) j.gameObject.AddComponent<EsbarraoJogador>();
                if (j.GetComponent<QuedaBicicleta>() == null) j.gameObject.AddComponent<QuedaBicicleta>();
            }
            if (Time.time >= proxLista) { proxLista = Time.time + 2f; moradores = FindObjectsByType<Morador>(FindObjectsSortMode.None); }
            var d = ParametrosQueda.Padrao.desempenho;
            var olho = Camera.main != null ? Camera.main.transform.position : PipaVerse.TrafegoCidade.Olho;
            float r = d.distanciaFisica;
            int vagas = d.maxPreMontados - CorpoAtivo.PreMontadosNpc;
            for (int i = 0; i < moradores.Length; i++)
            {
                var m = moradores[i];
                if (m == null || (m.transform.position - olho).sqrMagnitude > r * r) continue;
                if (m.model == null || m.model.Animator == null || !m.model.Animator.isHuman) continue;   // Genies ainda montando
                var c = m.GetComponent<CorpoAtivo>();
                if (c == null) c = CorpoAtivo.De(m.gameObject, true);
                if (c != null && !c.Montado && vagas > 0) { c.PedirMontagem(); vagas--; }
            }
        }
    }
}
