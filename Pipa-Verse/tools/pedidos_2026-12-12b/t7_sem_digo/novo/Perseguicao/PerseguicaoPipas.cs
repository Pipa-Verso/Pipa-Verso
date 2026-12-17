using System.Collections.Generic;
using PipaVerse.Demo;
using UnityEngine;
using UnityEngine.AI;

namespace PipaVerse
{
    /// <summary>
    /// 11/11/2026 (Eduardo, pedido da perseguição — agente 3-perseguicao). Gerente das pipas caídas no mundo livre:
    /// <list type="number">
    /// <item><b>Pipa do jogador cortada</b>: 1–3 moradores perto de onde ela vai cair (<see cref="AjustesPerseguicao.Ladrao"/>) e às
    /// vezes um cão de rua correm atrás, seguindo o ponto de queda previsto. O primeiro que chega pega (o morador abaixa com o
    /// pegar_chao aprovado e a pipa vai para a mão; o cão abocanha como no mandado do Cap. 1) e foge; os outros voltam ao que
    /// faziam. O jogador chega antes: F pega do chão, como sempre.</item>
    /// <item><b>Recuperar do morador</b>: é briga (o sistema de luta que já existe: Golpes → ReacaoNpc/RevideNpc/GTA IV). No primeiro
    /// golpe/revide ele larga a pipa no chão ao lado para brigar (nada de pipa atravessando corpo); quando ele CAI aparece
    /// "E  resgatar a pipa" (e o F também pega). Se ele não cai e a briga acaba, pega de novo e volta a fugir. Jogador longe
    /// demais por tempo demais: o ladrão some com a pipa e vale a regra da pipa perdida (vai para a loja).</item>
    /// <item><b>Recuperar do cão</b>: sem briga com o animal — o jogador alcança (encosta) e o cão solta a pipa na frente e abana o
    /// rabo: "E  resgatar a pipa".</item>
    /// <item><b>Rota no mapa</b> (acréscimo do Eduardo, 11/11): quem está com a pipa (morador ou cão) é o alvo que anda do GPS
    /// (<see cref="PipaVerse.UI.GpsMapa.Seguir"/>: ícone no minimapa/mapa, rota pelas ruas e feixe), atualizado enquanto foge; some
    /// no resgate ou quando a pipa é perdida.</item>
    /// <item><b>Pipas de criança caídas</b>: um cão perto às vezes vai, abocanha, brinca em volta e devolve no ponto antes de a
    /// criança chegar (a criança da Missao pega como sempre).</item>
    /// </list>
    /// Nasce sozinho (RuntimeInitializeOnLoadMethod) e acha o <see cref="Jogo"/>; nenhum arquivo existente é alterado.
    /// Um MonoBehaviour só neste arquivo.
    /// </summary>
    [DefaultExecutionOrder(20040)]   // LateUpdate depois da pose calculada (20000) e da pegada (20020): a pipa vai na mão/boca já posada
    public class PerseguicaoPipas : MonoBehaviour
    {
        public enum Fase { Nenhuma, Caindo, Pegando, NaMao, LargadaBriga, NaBoca, Liberada }

        public static PerseguicaoPipas Instancia { get; private set; }
        // ---- números para o teste em Play (tools/ue/rs/teste_perseguicao_play.cs)
        public static int Recrutados, CaesRecrutados, PegouMorador, PegouCao, Largadas, Caidas, Resgates, Sumiu, CaesPipaNpc;
        public static string UltimoEvento = "";
        public Fase FaseAtual => fase;
        public CorredorPipa Ladrao => ladrao;
        public CaoAtras CaoComPipa => caoComPipa;
        public IReadOnlyList<CorredorPipa> Corredores => corredores;
        public Interativo Resgate => resgate;

        Jogo jogo; float procurarJogo;
        Fase fase = Fase.Nenhuma;
        bool recrutou; float tFase, longeT, comPipaT, tAtePipa;
        readonly List<CorredorPipa> corredores = new List<CorredorPipa>();
        readonly Dictionary<CorredorPipa, Vector3> inicioCorredor = new Dictionary<CorredorPipa, Vector3>();
        CorredorPipa ladrao; CaoAtras caoDaPipa, caoComPipa;
        Interativo resgate; bool seguindoGps; float tRendido;
        Vector3 alvoQueda, pipaNoChao;
        float tNpc;

        AjustesPerseguicao.Ladrao AL => AjustesPerseguicao.Atual.ladrao;
        AjustesPerseguicao.CaoPipa AC => AjustesPerseguicao.Atual.caoPipa;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Zerar() { Instancia = null; Recrutados = CaesRecrutados = PegouMorador = PegouCao = Largadas = Caidas = Resgates = Sumiu = CaesPipaNpc = 0; UltimoEvento = ""; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Criar()
        {
            if (Instancia != null) return;
            var go = new GameObject("PerseguicaoPipas");
            DontDestroyOnLoad(go);
            go.AddComponent<PerseguicaoPipas>();
            go.AddComponent<CaesAtrasDoJogador>();
        }

        void Awake() { if (Instancia != null && Instancia != this) { Destroy(gameObject); return; } Instancia = this; }

        /// <summary>O Jogo da cena (procurado de 2 em 2 s enquanto não existe).</summary>
        public static Jogo AcharJogo(ref Jogo j, ref float espera)
        {
            if (j != null) return j;
            espera -= Time.unscaledDeltaTime;
            if (espera > 0f) return null;
            espera = 2f;
            j = FindFirstObjectByType<Jogo>();
            return j;
        }

        static void Evento(string s) { UltimoEvento = $"{Time.time:F1}s {s}"; Debug.Log("[Perseguicao] " + s); }

        // ------------------------------------------------------------ malha da pipa (o Transform privado da Pipa, sem mexer no Pipa.cs)
        static System.Reflection.FieldInfo fMalha;
        public static Transform Malha(Pipa k)
        {
            if (k == null) return null;
            if (fMalha == null) fMalha = typeof(Pipa).GetField("kiteMesh", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            return fMalha != null ? fMalha.GetValue(k) as Transform : null;
        }

        // 12/11/2026: na boca a pipa fica do tamanho da aprovada no Blender; em qualquer outro lugar, o tamanho de sempre
        static readonly System.Collections.Generic.Dictionary<Transform, Vector3> escalaAntes = new System.Collections.Generic.Dictionary<Transform, Vector3>();
        static void TamanhoBoca(Transform m, Bounds caixa, float altura)
        {
            if (!escalaAntes.TryGetValue(m, out var orig)) { orig = m.localScale; escalaAntes[m] = orig; }
            float pai = m.parent != null ? m.parent.lossyScale.y : 1f;
            float h = caixa.size.y * orig.y * pai;
            if (h > 1e-4f) m.localScale = orig * (altura / h);
        }
        /// <summary>Devolve a pipa ao tamanho normal (saiu da boca do cão).</summary>
        public static void TamanhoNormal(Transform m)
        {
            if (m != null && escalaAntes.TryGetValue(m, out var o)) { m.localScale = o; escalaAntes.Remove(m); }
        }

        /// <summary>12/11/2026: caixa só da vela e das varetas (sem rabiola/linha/cauda, que ficam 0,46 m atrás e empurravam a vela
        /// para dentro da cabeça do cão quando a ponta era tirada da caixa inteira). Sem essas peças, a caixa inteira.</summary>
        static Bounds CaixaArmacao(Transform m)
        {
            bool tem = false; var b = new Bounds(); var inv = m.worldToLocalMatrix;
            foreach (var mf in m.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.sharedMesh == null) continue;
                var n = mf.name.ToLowerInvariant();
                if (!(n.StartsWith("vela") || n.StartsWith("vareta"))) continue;
                var mb = mf.sharedMesh.bounds; var mat = inv * mf.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    var c = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var p = mat.MultiplyPoint3x4(c); if (!tem) { b = new Bounds(p, Vector3.zero); tem = true; } else b.Encapsulate(p);
                }
            }
            return tem ? b : CaixaLocal(m);
        }

        /// <summary>Caixa da malha da pipa no espaço dela (x lado, y bico, z costas).</summary>
        static Bounds CaixaLocal(Transform m)
        {
            bool tem = false; var b = new Bounds();
            var inv = m.worldToLocalMatrix;
            foreach (var mf in m.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.sharedMesh == null) continue;
                var mb = mf.sharedMesh.bounds; var mat = inv * mf.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    var c = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var p = mat.MultiplyPoint3x4(c);
                    if (!tem) { b = new Bounds(p, Vector3.zero); tem = true; } else b.Encapsulate(p);
                }
            }
            return tem ? b : new Bounds(Vector3.zero, new Vector3(0.7f, 0.9f, 0.05f));
        }

        /// <summary>Menor y da malha da pipa no mundo.</summary>
        static float BaseMundo(Transform m)
        {
            float y = float.MaxValue;
            foreach (var r in m.GetComponentsInChildren<Renderer>()) if (r.enabled) y = Mathf.Min(y, r.bounds.min.y);
            return y == float.MaxValue ? m.position.y : y;
        }

        static float ChaoEm(Vector3 p, float acima = 1.5f)
        {
            return Physics.Raycast(p + Vector3.up * acima, Vector3.down, out var h, acima + 6f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore) ? h.point.y : p.y;
        }

        /// <summary>Pipa na mão direita do morador: a ponta de baixo na mão, a vela em pé ao lado de fora do corpo (nunca no tronco).</summary>
        static void PorNaMao(Pipa k, Transform mao, Transform corpo, float fora)
        {
            var m = Malha(k); if (m == null || mao == null) return; TamanhoNormal(m);
            if (!m.gameObject.activeSelf) m.gameObject.SetActive(true);
            var caixa = CaixaLocal(m);
            var lado = corpo.right;   // mão direita: lado de fora = direita do corpo
            var cima = Vector3.ProjectOnPlane(Vector3.up + corpo.forward * 0.18f, lado).normalized;
            var rot = Quaternion.LookRotation(lado, cima);
            var pega = new Vector3(caixa.center.x, caixa.min.y + caixa.size.y * 0.08f, caixa.center.z);
            var pos = mao.position + lado * (fora + caixa.extents.z) - rot * Vector3.Scale(pega, m.lossyScale);
            m.SetPositionAndRotation(pos, rot);
            float chao = ChaoEm(mao.position, 0.6f), baixo = BaseMundo(m);
            if (baixo < chao + 0.01f) m.position += Vector3.up * (chao + 0.01f - baixo);   // abaixado: a ponta nunca entra no chão
        }

        /// <summary>
        /// 12/11/2026: pipa na mão direita do ladrão na corrida APROVADA com a pipa no alto (morador_correr_pipa): a pose da pipa do
        /// Blender num referencial da mão feito de pontos que todo avatar Genies tem (mão, nós do médio, do indicador e do mindinho);
        /// a âncora escala com o tamanho da mão. Falta algum osso: false (fica o jeito de antes).
        /// </summary>
        static bool PorNaMaoClipe(Pipa k, Animator av)
        {
            var m = Malha(k); if (m == null || av == null || !av.isHuman) return false; TamanhoNormal(m);
            var mao = av.GetBoneTransform(HumanBodyBones.RightHand); var med = av.GetBoneTransform(HumanBodyBones.RightMiddleProximal);
            var ind = av.GetBoneTransform(HumanBodyBones.RightIndexProximal); var mind = av.GetBoneTransform(HumanBodyBones.RightLittleProximal);
            if (mao == null || med == null || ind == null || mind == null) return false;
            if (!m.gameObject.activeSelf) m.gameObject.SetActive(true);
            var o = mao.position; var e1 = med.position - o; float comp = e1.magnitude; if (comp < 1e-4f) return false; e1 /= comp;
            var e2 = ind.position - mind.position; e2 = (e2 - e1 * Vector3.Dot(e2, e1)).normalized; var e3 = -Vector3.Cross(e1, e2);   // o e1×e2 do Blender (o Unity é canhoto)
            var L = AjustesPerseguicao.Atual.ladrao;
            var a = L.maoPipaAncora; var c = L.maoPipaCima; var t = L.maoPipaCostas;
            float esc = comp / Mathf.Max(1e-4f, L.maoPipaComp);
            var ancora = o + esc * (a.x * e1 + a.y * e2 + a.z * e3);
            var giro = Quaternion.LookRotation((t.x * e1 + t.y * e2 + t.z * e3).normalized, (c.x * e1 + c.y * e2 + c.z * e3).normalized);
            var caixa = CaixaLocal(m); var ponta = new Vector3(caixa.center.x, caixa.min.y, caixa.min.z);
            m.SetPositionAndRotation(ancora - giro * Vector3.Scale(ponta, m.lossyScale), giro);
            return true;
        }

        /// <summary>Pipa na boca do cão: a ponta de baixo presa na boca, a vela de pé na frente do focinho, inclinada para o lado e para
        /// cima (o primeiro ângulo em que nada encosta no chão). Na frente da boca: nunca dentro da cabeça.</summary>
        static void PorNaBoca(Pipa k, CaoAtras c, float fora)
        {
            var m = Malha(k); if (m == null || c == null) return;
            if (!m.gameObject.activeSelf) m.gameObject.SetActive(true);
            var caixa = CaixaLocal(m);
            // 12/11/2026: raça com o clipe APROVADO da pipa na boca (cur): a vareta presa nos dentes, como no Blender (a mandíbula
            // segura a vareta também fora do clipe). Ponta de baixo da pipa = frente da vela no fundo da caixa (x lado, y bico, z costas).
            if (c.PipaPresaNaBoca(out var anc, out var giro))
            {
                var arm = CaixaArmacao(m);
                TamanhoBoca(m, arm, Instancia != null ? Instancia.AC.alturaPipaBoca : 0.62f);
                var ponta = new Vector3(arm.center.x, arm.min.y, arm.center.z);   // ponta de baixo da vareta (na vela)
                m.SetPositionAndRotation(anc - giro * Vector3.Scale(ponta, m.lossyScale), giro);
                return;
            }
            TamanhoNormal(m); caixa = CaixaLocal(m);
            var raiz = c.transform; var boca = c.Boca;
            var frente = raiz.forward; frente.y = 0f; frente = frente.sqrMagnitude > 1e-4f ? frente.normalized : Vector3.forward;
            var lado = Vector3.Cross(Vector3.up, frente);
            var pega = new Vector3(caixa.center.x, caixa.min.y + caixa.size.y * 0.05f, caixa.center.z);
            float chao = ChaoEm(raiz.position, 0.6f);
            foreach (float ang in new[] { 35f, 50f, 65f, 80f })
            {
                var cima = (lado * Mathf.Cos(ang * Mathf.Deg2Rad) + Vector3.up * Mathf.Sin(ang * Mathf.Deg2Rad)).normalized;
                var rot = Quaternion.LookRotation(frente, cima);
                var pos = boca.position + frente * (fora + caixa.extents.z) - rot * Vector3.Scale(pega, m.lossyScale);
                m.SetPositionAndRotation(pos, rot);
                if (BaseMundo(m) >= chao + 0.01f) return;
            }
        }

        /// <summary>Pipa deitada no chão de verdade em <paramref name="p"/> (vela para cima, encostada, sem entrar).</summary>
        static void PorNoChao(Pipa k, Vector3 p, Vector3 rumo)
        {
            var m = Malha(k); if (m == null) return; TamanhoNormal(m);
            if (!m.gameObject.activeSelf) m.gameObject.SetActive(true);
            p.y = ChaoEm(p);
            rumo.y = 0f; if (rumo.sqrMagnitude < 1e-4f) rumo = Vector3.forward;
            var rot = Quaternion.LookRotation(Vector3.up, rumo.normalized);
            var caixa = CaixaLocal(m);
            m.SetPositionAndRotation(p - rot * Vector3.Scale(caixa.center, m.lossyScale), rot);
            float baixo = BaseMundo(m);
            m.position += Vector3.up * (p.y + 0.005f - baixo);
        }

        /// <summary>Ponto livre no chão ao lado de <paramref name="de"/> (sem parede/carro/gente no lugar), do lado oposto a <paramref name="longeDe"/>.</summary>
        static Vector3 PontoAoLado(Vector3 de, Vector3 longeDe, float dist)
        {
            var fora = de - longeDe; fora.y = 0f; fora = fora.sqrMagnitude > 1e-4f ? fora.normalized : Vector3.forward;
            var lado = Vector3.Cross(Vector3.up, fora);
            foreach (var d in new[] { lado, -lado, (lado + fora).normalized, (-lado + fora).normalized, fora, -fora })
            {
                var p = de + d * dist; p.y = ChaoEm(p);
                if (Physics.CheckSphere(p + Vector3.up * 0.25f, 0.2f, ~0, QueryTriggerInteraction.Ignore)) continue;   // ocupado
                if (NavMesh.SamplePosition(p, out var h, 0.8f, NavMesh.AllAreas) && Mathf.Abs(h.position.y - p.y) < 0.5f) return p;
            }
            var q = de; q.y = ChaoEm(de); return q;
        }

        // ------------------------------------------------------------ previsão da queda
        /// <summary>Onde a pipa avoada vai pousar: posição + vento × tempo de queda (limitado), no NavMesh.</summary>
        Vector3 Previsao(Pipa k)
        {
            float chao = ChaoEm(k.position, 0.2f);
            if (Mathf.Abs(chao - k.position.y) < 0.01f) chao = k.position.y - 15f;
            float h = Mathf.Max(0f, k.position.y - chao);
            float vy = Mathf.Max(0.5f, -k.velocity.y);
            float tq = Mathf.Min(AL.previsaoMaxS, h / vy);
            var p = k.position + new Vector3(k.velocity.x, 0f, k.velocity.z) * tq; p.y = chao;
            return NavMesh.SamplePosition(p, out var hit, 10f, NavMesh.AllAreas) ? hit.position : p;
        }

        static float XZ(Vector3 a, Vector3 b) { a.y = 0f; b.y = 0f; return Vector3.Distance(a, b); }

        // ------------------------------------------------------------ passo
        void Update()
        {
            var j = AcharJogo(ref jogo, ref procurarJogo);
            if (j == null) return;
            if (!AjustesPerseguicao.Atual.ligado) return;
            var pipa = j.PipaDoJogador; var jog = j.JogadorAtual;
            if (pipa == null || jog == null) return;
            float dt = Time.deltaTime;
            PipaDoJogador(pipa, jog, dt);
            tNpc -= dt;
            if (tNpc <= 0f) { tNpc = 0.5f; if (j.MundoLivrePerseguicao) CaesPipasNpc(jog.Posicao, 0.5f); }
            AtualizarCaesNpc(jog.Posicao);
        }

        void PipaDoJogador(Pipa pipa, Jogador jog, float dt)
        {
            var st = pipa.state;
            if (fase == Fase.Nenhuma)
            {
                if (st != EstadoPipa.Cortada && st != EstadoPipa.Perdida) { recrutou = false; return; }
                if (!recrutou && st == EstadoPipa.Cortada && pipa.Avoada && jogo.MundoLivrePerseguicao) { recrutou = true; Recrutar(pipa, jog); }
                return;
            }
            tFase += dt;
            // o jogador pegou do chão (F), a pipa foi para a loja (5 min) ou voltou a voar: acabou
            if (st != EstadoPipa.Cortada && st != EstadoPipa.Perdida) { Encerrar(st == EstadoPipa.Guardada && fase == Fase.Liberada); return; }
            var pj = jog.Posicao;
            switch (fase)
            {
                case Fase.Caindo: PassoCaindo(pipa, st, pj, dt); break;
                case Fase.Pegando:
                    if (ladrao == null || !ladrao.Ativo) { fase = Fase.Caindo; tFase = 0f; break; }
                    if (ladrao.EmBriga && !ladrao.PegarTerminou) { Evento($"{ladrao.Nome} apanhou antes de pegar: a pipa ficou no chão"); fase = Fase.LargadaBriga; tFase = 0f; break; }
                    break;
                case Fase.NaMao:
                    if (ladrao == null || !ladrao.Ativo && !ladrao.EmBriga) { Liberar(pipa, ladrao != null ? ladrao.transform.position : pipa.position, pj); break; }
                    if (ladrao.EmBriga) { LargarParaBrigar(pipa, pj); break; }
                    // 11/11/2026 (pipa-verse-db): o golpe só acerta parado/perto — quem foge nunca entrava na briga. Encostou: ele para e revida.
                    if (XZ(pj, ladrao.transform.position) <= AL.distEncurralar && Mathf.Abs(pj.y - ladrao.transform.position.y) < 1.2f)
                    {
                        encostadoT += dt;
                        if (encostadoT >= AL.encurralarS && Encurralar()) { LargarParaBrigar(pipa, pj); break; }
                    }
                    else encostadoT = 0f;
                    pipa.position = ladrao.transform.position + Vector3.up * (ladrao.AlturaCabeca + AL.marcadorAltura);   // F não alcança; o rótulo/mapa seguem
                    if (ladrao.FaseAtual == CorredorPipa.Fase.Parado && ladrao.PegarTerminou) ladrao.Fugir(() => Jogador.Atual != null ? Jogador.Atual.Posicao : pj);
                    Seguir(ladrao.Nome + " (sua pipa)", "pessoa_pipa", ladrao.transform.position);
                    if (Desistiu(pj, ladrao.transform.position, dt)) { Sumir(pipa); }
                    break;
                case Fase.LargadaBriga:
                    pipa.position = pipaNoChao + Vector3.up * AL.marcadorAltura;   // guardada pelo ladrão: só depois que ele cair
                    if (ladrao == null) { Liberar(pipa, pipaNoChao, pj); break; }
                    Seguir(ladrao.Nome + " (sua pipa)", "pessoa_pipa", ladrao.transform.position);
                    if (ladrao.Caido) { Caidas++; Evento($"{ladrao.Nome} caiu: resgatar a pipa"); Liberar(pipa, pipaNoChao, pj); ladrao.FicarParado(); jogo.HudAtual?.Toast($"{ladrao.Nome} caiu! Aperte E para resgatar a sua pipa.", "bom", 3f); tRendido = 0f; break; }
                    if (!ladrao.EmBriga)
                    {
                        // a briga acabou com ele de pé: pega a pipa de novo e volta a fugir
                        if (!ladrao.Ativo && !ladrao.Comecar(pipaNoChao)) { Liberar(pipa, pipaNoChao, pj); break; }
                        if (XZ(ladrao.transform.position, pipaNoChao) > AL.distReivindicar) ladrao.IrAte(pipaNoChao, AL.velAtePipa);
                        else { var l = ladrao; l.Pegar(pipaNoChao, () => NaMaoDoLadrao(pipa)); fase = Fase.Pegando; tFase = 0f; }
                    }
                    break;
                case Fase.NaBoca:
                    if (caoComPipa == null || !caoComPipa.ComPipa) { Liberar(pipa, caoComPipa != null ? caoComPipa.transform.position : pipa.position, pj); break; }
                    pipa.position = caoComPipa.transform.position + Vector3.up * AC.marcadorAltura;
                    Seguir("Cachorro (sua pipa)", "cachorro", caoComPipa.transform.position);
                    if (XZ(pj, caoComPipa.transform.position) <= AC.distSolta && Mathf.Abs(pj.y - caoComPipa.transform.position.y) < 1.5f)
                    {
                        // alcançou: o cão solta a pipa na frente dele e abana o rabo (sem briga com o animal)
                        var c = caoComPipa; var na = c.Boca.position + c.transform.forward * 0.25f;
                        Evento("o jogador alcançou o cão: soltou a pipa");
                        Liberar(pipa, na, pj, c.transform.forward);
                        c.AbanarEVoltar();
                        jogo.HudAtual?.Toast("O cachorro soltou a sua pipa! Aperte E para resgatar.", "bom", 3f);
                    }
                    else if (caoComPipa.Tempo > AC.maxFugaSegundos)
                    {
                        var c = caoComPipa; Evento("o cão cansou da pipa: largou onde está");
                        Liberar(pipa, c.Boca.position + c.transform.forward * 0.25f, pj, c.transform.forward); c.Voltar();
                    }
                    break;
                case Fase.Liberada:
                    tRendido += dt;
                    if (ladrao != null && ladrao.Ativo && !ladrao.EmBriga && tRendido > AL.rendidoSegundos) { ladrao.Parar(); }
                    if (resgate != null) resgate.ativo = true;
                    break;
            }
        }

        /// <summary>Quem corre atrás da pipa do jogador que acabou de ser cortada.</summary>
        void Recrutar(Pipa pipa, Jogador jog)
        {
            alvoQueda = Previsao(pipa);
            corredores.Clear(); inicioCorredor.Clear(); ladrao = null; caoDaPipa = null; caoComPipa = null;
            var cand = new List<(CorredorPipa c, float d)>();
            var lista = new List<Morador>();
            foreach (var m in FindObjectsByType<Morador>(FindObjectsSortMode.None))
            {
                if (!CorredorPipa.PodeCorrer(m)) continue;
                float d = XZ(m.transform.position, alvoQueda);
                if (d > AL.raioCandidatos || Mathf.Abs(m.transform.position.y - alvoQueda.y) > 4f) continue;
                lista.Add(m);
            }
            lista.Sort((a, b) => XZ(a.transform.position, alvoQueda).CompareTo(XZ(b.transform.position, alvoQueda)));
            int n = Random.Range(AL.corredoresMin, AL.corredoresMax + 1);
            foreach (var m in lista)
            {
                if (corredores.Count >= n) break;
                var v = m.GetComponent<VidaNpc>(); float bonus = v != null && v.ficha != null ? 0.15f * Mathf.Clamp01(v.ficha.ene) + 0.15f * Mathf.Clamp01(v.ficha.cur) : 0f;
                if (Random.value > AL.chanceCorrer + bonus) continue;
                var c = m.GetComponent<CorredorPipa>(); if (c == null) c = m.gameObject.AddComponent<CorredorPipa>();
                if (!c.Comecar(alvoQueda)) continue;
                corredores.Add(c); inicioCorredor[c] = m.transform.position;
                v?.Falar("Olha a pipa! É minha!", false, 2f);   // (proposta de fala)
            }
            Recrutados += corredores.Count;
            // um cão de rua perto também vai
            if (Random.value < AC.chanceJogador)
            {
                CaoDeRua melhor = null; float md = AC.raio;
                foreach (var cd in FindObjectsByType<CaoDeRua>(FindObjectsSortMode.None))
                {
                    if (!CaoAtras.Pode(cd)) continue;
                    float d = XZ(cd.transform.position, alvoQueda);
                    if (d < md) { md = d; melhor = cd; }
                }
                if (melhor != null)
                {
                    caoDaPipa = CaoAtras.De(melhor);
                    var cc = caoDaPipa;
                    cc.IrAtePipa(() => pipa.state == EstadoPipa.Perdida ? pipa.position : alvoQueda, () => CaoChegou(cc, pipa));
                    CaesRecrutados++;
                }
            }
            if (corredores.Count == 0 && caoDaPipa == null) return;
            fase = Fase.Caindo; tFase = 0f; tAtePipa = 0f; comPipaT = 0f; longeT = 0f;
            Evento($"pipa do jogador cortada: {corredores.Count} morador(es) e {(caoDaPipa != null ? 1 : 0)} cão correndo (queda prevista {alvoQueda})");
        }

        void PassoCaindo(Pipa pipa, EstadoPipa st, Vector3 pj, float dt)
        {
            bool noChao = st == EstadoPipa.Perdida;
            if (!noChao) alvoQueda = Previsao(pipa);
            else { alvoQueda = pipa.position; tAtePipa += dt; }
            for (int i = corredores.Count - 1; i >= 0; i--)
            {
                var c = corredores[i];
                if (c == null || !c.Ativo) { corredores.RemoveAt(i); continue; }
                if (c.EmBriga) continue;
                if (inicioCorredor.TryGetValue(c, out var ini) && XZ(ini, alvoQueda) > AL.desisteAtePipaDist) { c.Parar(); corredores.RemoveAt(i); continue; }
                if (c.FaseAtual == CorredorPipa.Fase.Indo) c.IrAte(alvoQueda, AL.velAtePipa);
                if (noChao && ladrao == null && XZ(c.transform.position, pipa.position) <= AL.distReivindicar && Mathf.Abs(c.transform.position.y - pipa.position.y) < 1.2f)
                {
                    // chegou primeiro: é dele
                    ladrao = c; pipaNoChao = pipa.position;
                    c.Pegar(pipa.position, () => NaMaoDoLadrao(pipa));
                    fase = Fase.Pegando; tFase = 0f;
                    foreach (var o in corredores) if (o != c && o != null) o.Parar();
                    corredores.Clear(); corredores.Add(c);
                    if (caoDaPipa != null) { caoDaPipa.Voltar(); caoDaPipa = null; }
                    Evento($"{c.Nome} chegou primeiro e vai pegar a pipa");
                    return;
                }
            }
            if ((corredores.Count == 0 && (caoDaPipa == null || caoDaPipa.Livre)) || tAtePipa > AL.maxCorrendoSegundos)
            {
                Evento("ninguém alcançou a pipa: desistiram");
                Encerrar(false);
            }
        }

        /// <summary>A mão do ladrão chegou na pipa (instante da pega do pegar_chao).</summary>
        void NaMaoDoLadrao(Pipa pipa)
        {
            if (ladrao == null || pipa.state != EstadoPipa.Perdida) return;
            if (XZ(ladrao.transform.position, pipa.position) > 2.5f) return;   // a pipa já não está ali (o jogador pegou)
            fase = Fase.NaMao; tFase = 0f; comPipaT = 0f; longeT = 0f;
            PegouMorador++;
            Evento($"{ladrao.Nome} pegou a pipa do jogador");
            jogo.HudAtual?.Toast($"{ladrao.Nome} pegou a sua pipa! Corra atrás e pegue de volta na briga!", "ruim", 3.5f);
        }

        /// <summary>O cão chegou na pipa: abocanha (só no chão; caindo ainda, espera ela pousar).</summary>
        void CaoChegou(CaoAtras c, Pipa pipa)
        {
            if (c == null) return;
            if (fase != Fase.Caindo || ladrao != null || pipa.state != EstadoPipa.Perdida || XZ(c.transform.position, pipa.position) > AC.distPegar + 0.4f)
            {
                if (fase == Fase.Caindo && ladrao == null && pipa.state == EstadoPipa.Cortada) c.IrAtePipa(() => pipa.state == EstadoPipa.Perdida ? pipa.position : alvoQueda, () => CaoChegou(c, pipa));
                else if (fase == Fase.Caindo && ladrao == null && pipa.state == EstadoPipa.Perdida) c.IrAtePipa(() => pipa.position, () => CaoChegou(c, pipa));
                else { c.Voltar(); if (caoDaPipa == c) caoDaPipa = null; }
                return;
            }
            caoComPipa = c; caoDaPipa = null;
            foreach (var o in corredores) if (o != null) o.Parar();
            corredores.Clear();
            c.FugirComPipa(() => Jogador.Atual != null ? Jogador.Atual.Posicao : c.transform.position);
            fase = Fase.NaBoca; tFase = 0f;
            PegouCao++;
            Evento("um cão abocanhou a pipa do jogador");
            jogo.HudAtual?.Toast("Um cachorro pegou a sua pipa! Vá atrás dele!", "ruim", 3.5f);
        }

        /// <summary>Primeiro golpe/revide: o ladrão larga a pipa no chão ao lado para brigar (fica guardada por ele até cair).</summary>
        float encostadoT;

        /// <summary>O jogador alcançou o ladrão: ele para de fugir e parte para a briga (o mesmo revide dos moradores).</summary>
        bool Encurralar()
        {
            encostadoT = 0f;
            var jog = Jogador.Atual; if (jog == null || ladrao == null) return false;
            var rv = ladrao.GetComponent<RevideNpc>() ?? ladrao.gameObject.AddComponent<RevideNpc>();
            ladrao.Parar();
            rv.Comecar(jog);
            if (!rv.Ativo) { ladrao.Comecar(ladrao.transform.position); ladrao.Fugir(() => Jogador.Atual != null ? Jogador.Atual.Posicao : jog.Posicao); return false; }
            Evento($"{ladrao.Nome} foi alcançado e partiu para a briga");
            jogo.HudAtual?.Toast($"{ladrao.Nome} largou a pipa para brigar! Derrube e pegue de volta.", "ruim", 3f);
            return true;
        }

        void LargarParaBrigar(Pipa pipa, Vector3 pj)
        {
            pipaNoChao = PontoAoLado(ladrao.transform.position, pj, AL.pipaAoLado);
            PorNoChao(pipa, pipaNoChao, ladrao.transform.forward);
            pipa.position = pipaNoChao + Vector3.up * AL.marcadorAltura;
            fase = Fase.LargadaBriga; tFase = 0f; Largadas++;
            Evento($"{ladrao.Nome} largou a pipa para brigar");
        }

        /// <summary>A pipa fica no chão para o jogador: "E  resgatar a pipa" (e o F de sempre também pega).</summary>
        void Liberar(Pipa pipa, Vector3 onde, Vector3 pj, Vector3? rumo = null)
        {
            var p = onde; p.y = ChaoEm(onde);
            if (!NavMesh.SamplePosition(p, out var h, 0.8f, NavMesh.AllAreas)) p = PontoAoLado(onde, pj, 0.6f);
            PorNoChao(pipa, p, rumo ?? (pj - p));
            pipa.position = p + Vector3.up * 0.05f;   // F (3 m) e o rótulo "Sua pipa" na pipa de verdade
            pipaNoChao = p;
            PararGps();
            if (resgate != null) Destroy(resgate.gameObject);
            resgate = Interativos.Criar("resgatar_pipa_perseguicao", p + Vector3.up * 0.05f, "resgatar a pipa", AL.alcanceResgate, () => Resgatar(pipa));
            fase = Fase.Liberada; tFase = 0f; tRendido = 0f;
            if (caoComPipa != null && caoComPipa.ComPipa) caoComPipa.AbanarEVoltar();
            caoComPipa = null;
        }

        void Resgatar(Pipa pipa)
        {
            if (pipa.state != EstadoPipa.Perdida) { Encerrar(false); return; }
            pipa.Pegar();   // volta para a mão do jogador como estava (o desgaste do corte já foi aplicado no corte)
            Resgates++;
            Evento("pipa resgatada (E)");
            jogo.HudAtual?.Toast("Pipa resgatada!", "bom", 2.5f);
            Encerrar(true);
        }

        /// <summary>O jogador ficou longe demais por tempo demais (ou o ladrão ficou tempo demais com a pipa).</summary>
        bool Desistiu(Vector3 pj, Vector3 quem, float dt)
        {
            comPipaT += dt;
            longeT = XZ(pj, quem) > AL.desisteDist ? longeT + dt : 0f;
            return longeT > AL.desisteSegundos || comPipaT > AL.maxComPipaSegundos;
        }

        void Sumir(Pipa pipa)
        {
            var nome = ladrao != null ? ladrao.Nome : "O ladrão";
            Sumiu++; TamanhoNormal(Malha(pipa));
            Evento($"{nome} sumiu com a pipa (regra da pipa perdida: loja)");
            jogo.PipaLevadaPeloLadrao(nome);
            Encerrar(false);
        }

        /// <summary>02/12/2026 (lote 02/12, item 07): a pipa do jogador está na mão/boca de alguém (ou largada para a briga) agora.</summary>
        public bool ComAlguem => fase == Fase.Pegando || fase == Fase.NaMao || fase == Fase.LargadaBriga || fase == Fase.NaBoca;

        /// <summary>02/12/2026 (item 07): o jogador ignorou a pipa (soltou/equipou outra) com ela nas mãos de alguém: quem pegou some com ela
        /// (a regra de sempre do ladrão, <see cref="Jogo.PipaLevadaPeloLadrao"/>).</summary>
        public void SumirComPipa()
        {
            if (!ComAlguem || jogo == null || jogo.PipaDoJogador == null) return;
            if (caoComPipa != null && ladrao == null) { var c = caoComPipa; caoComPipa = null; Sumiu++; TamanhoNormal(Malha(jogo.PipaDoJogador)); jogo.PipaLevadaPeloLadrao("O cachorro"); Encerrar(false); c.Voltar(); return; }
            Sumir(jogo.PipaDoJogador);
        }

        void Encerrar(bool resgatada)
        {
            PararGps();
            if (resgate != null) { Destroy(resgate.gameObject); resgate = null; }
            foreach (var c in corredores) if (c != null && c.Ativo) c.Parar();
            corredores.Clear(); inicioCorredor.Clear();
            if (ladrao != null && ladrao.Ativo) ladrao.Parar();
            ladrao = null;
            if (caoDaPipa != null && !caoDaPipa.Livre) caoDaPipa.Voltar();
            if (caoComPipa != null && !caoComPipa.Livre) caoComPipa.Voltar();
            caoDaPipa = caoComPipa = null;
            fase = Fase.Nenhuma; tFase = 0f;
            _ = resgatada;
        }

        void Seguir(string nome, string icone, Vector3 pos)
        {
            var g = jogo != null ? jogo.GpsAtual : null; if (g == null) return;
            g.Seguir(nome, icone, pos); seguindoGps = true;
        }

        void PararGps()
        {
            if (!seguindoGps) return;
            seguindoGps = false;
            var g = jogo != null ? jogo.GpsAtual : null; if (g != null) g.PararDeSeguir();
        }

        // ------------------------------------------------------------ cães e pipas de criança
        static System.Reflection.FieldInfo fPraca, fKite, fGo;
        readonly List<(Pipa k, GameObject dono)> pipasNpc = new List<(Pipa, GameObject)>();

        /// <summary>As pipas da molecada da Missao (lista privada dela, lida sem mexer no Missao.cs).</summary>
        List<(Pipa k, GameObject dono)> PipasDaMolecada()
        {
            pipasNpc.Clear();
            var mi = jogo != null ? jogo.MissaoMundo : null; if (mi == null) return pipasNpc;
            var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance;
            if (fPraca == null) fPraca = typeof(Missao).GetField("praca_", bf);
            if (!(fPraca?.GetValue(mi) is System.Collections.IList l)) return pipasNpc;
            foreach (var e in l)
            {
                if (e == null) continue;
                if (fKite == null) { fKite = e.GetType().GetField("kite", bf); fGo = e.GetType().GetField("go", bf); }
                if (fKite?.GetValue(e) is Pipa k) pipasNpc.Add((k, fGo?.GetValue(e) as GameObject));
            }
            return pipasNpc;
        }

        class CaoNpc { public CaoAtras cao; public Pipa k; public GameObject dono; public Vector3 origem; public int etapa; public float t; }
        readonly List<CaoNpc> caesNpc = new List<CaoNpc>();
        readonly HashSet<Pipa> sorteadas = new HashSet<Pipa>();

        void CaesPipasNpc(Vector3 pj, float dt)
        {
            var lista = PipasDaMolecada();
            float r2 = AC.raioDoJogadorNpc * AC.raioDoJogadorNpc;
            foreach (var (k, dono) in lista)
            {
                if (k.state != EstadoPipa.Perdida) { sorteadas.Remove(k); continue; }
                if (sorteadas.Contains(k)) continue;
                if ((k.position - pj).sqrMagnitude > r2) continue;
                sorteadas.Add(k);
                if (Random.value > AC.chanceNpc) continue;
                if (dono != null && XZ(dono.transform.position, k.position) < AC.donoLonge) continue;   // a criança já está chegando
                CaoDeRua melhor = null; float md = AC.raio;
                foreach (var cd in AnimaisCidade.caes)
                {
                    if (!CaoAtras.Pode(cd)) continue;
                    float d = XZ(cd.transform.position, k.position);
                    if (d < md) { md = d; melhor = cd; }
                }
                if (melhor == null) continue;
                var c = CaoAtras.De(melhor);
                var reg = new CaoNpc { cao = c, k = k, dono = dono, origem = k.position, etapa = 0 };
                caesNpc.Add(reg);
                var kk = k;
                c.IrAtePipa(() => kk.position, () =>
                {
                    if (kk.state != EstadoPipa.Perdida) { c.Voltar(); return; }
                    reg.etapa = 1; reg.t = 0f; c.BrincarComPipa(reg.origem);
                    CaesPipaNpc++; Evento("um cão abocanhou a pipa de uma criança");
                });
            }
        }

        void AtualizarCaesNpc(Vector3 pj)
        {
            for (int i = caesNpc.Count - 1; i >= 0; i--)
            {
                var r = caesNpc[i];
                if (r.cao == null) { caesNpc.RemoveAt(i); continue; }
                r.t += Time.deltaTime;
                float dDono = r.dono != null ? XZ(r.dono.transform.position, r.etapa == 0 ? r.k.position : r.cao.transform.position) : 999f;
                // a criança pegou (Missao: Pegar), a pipa voltou a voar ou o cão foi interrompido: acabou
                if (r.k.state != EstadoPipa.Perdida || r.cao.Livre) { if (!r.cao.Livre) r.cao.Voltar(); caesNpc.RemoveAt(i); continue; }
                if (r.etapa == 0)
                {
                    if (dDono < AC.donoSolta + 2f) { r.cao.Voltar(); caesNpc.RemoveAt(i); }   // a criança chegou antes: nem disputa
                    continue;
                }
                float dOrigem = r.dono != null ? XZ(r.dono.transform.position, r.origem) : 999f;
                if (r.etapa == 1 && (r.t > AC.brincarSegundos || dOrigem < AC.donoVoltar))
                {
                    r.etapa = 2; r.cao.IrAtePipa(() => r.origem, () => SoltarNpc(r));   // leva de volta ao ponto
                }
                if (dDono < AC.donoSolta || r.t > AC.brincarSegundos + 15f) { SoltarNpc(r); }
            }
        }

        void SoltarNpc(CaoNpc r)
        {
            if (!caesNpc.Contains(r)) return;
            var c = r.cao; var p = c.Boca.position + c.transform.forward * 0.25f;
            p.y = ChaoEm(p);
            PorNoChao(r.k, p, c.transform.forward);
            r.k.position = p + Vector3.up * 0.05f;   // a criança mira na pipa real
            c.AbanarEVoltar();
            caesNpc.Remove(r);
        }

        void LateUpdate()
        {
            if (jogo == null) return;
            var pipa = jogo.PipaDoJogador;
            if (pipa != null)
            {
                if (fase == Fase.NaMao && ladrao != null && !ladrao.EmBriga)
                {
                    if (!(ladrao.CorrendoComPipa && PorNaMaoClipe(pipa, ladrao.AnimatorVisivel))) PorNaMao(pipa, ladrao.MaoDireita, ladrao.transform, AL.pipaForaDaMao);
                }
                else if (fase == Fase.Pegando && ladrao != null && ladrao.PegarTerminou) PorNaMao(pipa, ladrao.MaoDireita, ladrao.transform, AL.pipaForaDaMao);
                else if (fase == Fase.NaBoca && caoComPipa != null) PorNaBoca(pipa, caoComPipa, AC.pipaForaDaBoca);
            }
            foreach (var r in caesNpc) if (r.etapa >= 1 && r.cao != null && r.cao.ComPipa || (r.etapa == 2 && r.cao != null)) PorNaBoca(r.k, r.cao, AC.pipaForaDaBoca);
        }

        void OnDestroy() { if (Instancia == this) Instancia = null; }
    }
}
