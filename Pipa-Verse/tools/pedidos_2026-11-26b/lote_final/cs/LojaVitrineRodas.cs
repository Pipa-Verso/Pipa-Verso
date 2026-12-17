using System.Collections;
using System.Collections.Generic;
using PipaVerse.Demo;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// Loja de vitrine no próprio mapa — Reelo Bikes / Reelo Skate (03/11/2026, vídeos "Lojas" e "Loja_bike" do Eduardo).
    /// Fica no marcador da porta (Pontos/loja_bikes_&lt;bairro&gt;, frente para a rua) e cuida de três coisas:
    ///  1. sabe se o jogador está DENTRO da loja (caixa do piso do interior no espaço da porta) — <see cref="JogadorDentro"/> esconde o
    ///     aviso "F soltar a pipa" lá dentro (11/11/2026: a porta fica sempre aberta e o jogador entra andando; não há mais "E entrar")
    ///     e, 26/11/2026, <see cref="ComJogador"/>/<see cref="CaixaCamera"/> prendem a câmera no cômodo (JogoInteriores);
    ///  2. põe o vendedor NO PISO atrás do balcão (raio para baixo, só aceita o chão do interior; cápsula livre de móveis; pés livres de
    ///     qualquer tampo/base em todo o giro; linha de visão até a frente do balcão), de frente para o cliente, e confere de tempos em
    ///     tempos se ele continua num lugar assim;
    ///  3. nada de regra de jogo aqui: as ações (comprar) vêm do Jogo (JogoLojasRodas).
    /// Os números de busca ficam em <see cref="Config"/> (ajustáveis sem mexer na lógica).
    /// 26/11/2026 (t08, Eduardo, vídeo "Vendedores dentro das lojas flutuando": Reelo Skate e Reelo Bikes, vendedor em pé no alto do
    /// caixa). Causa: o ponto do vendedor (x 3,2; z −3,42 da porta, tools/ue/rs/rodas_vendedores.cs) fica só 0,337 m atrás da face de trás
    /// do caixa (Colisores/Collider_Loja_Balcao_Caixa: z −3,083…−2,417, tampo a 0,917 m; base Object_6 de 0,16 m até z −3,058), e a ponta
    /// do calçado do avatar Genies (pé 0,26 m × escala 1,10 + o passo do clipe parado) chega a ~0,36–0,40 m da raiz: a sola fica sob a
    /// base/tampo do caixa. O PesNoChaoNpc leva ao chão o ponto MAIS enterrado dos pés (mín. das folgas): com a ponta sob a base (0,16) o
    /// corpo sobe 0,16, o raio do osso da ponta (que sai 0,6 m acima dele) passa a sair acima do tampo e acha 0,917 — o corpo inteiro vai
    /// para cima do caixa e fica (P04 já mediu "+810 mm" e "134–170 mm" no vendedor da Reelo Bikes Vila). Agora o lugar só vale com os pés
    /// livres num raio de <see cref="Config.alcancePe"/> (0,40 m) em volta da raiz — o espaço atrás do caixa tem 0,717 m (até a parede do
    /// fundo, z −3,80): a raiz tem de ficar entre z −3,58 (cápsula 0,22 da parede) e −3,48 (pés 0,40 do caixa) -> ponto nominal −3,50.
    /// A volta de noite (RecolherNoite guarda o ponto da cena, −3,42) é corrigida pela conferência periódica.
    /// </summary>
    public class LojaVitrineRodas : MonoBehaviour
    {
        /// <summary>Valores de ajuste da loja de vitrine (03/11/2026). Distâncias em metros, no espaço local da porta.</summary>
        [System.Serializable]
        public class Config
        {
            /// <summary>Onde o vendedor deveria ficar (atrás do balcão). 26/11/2026: z −3,42 -> −3,50 (meio da faixa livre −3,58…−3,48).</summary>
            public Vector3 vendedorLocal = new Vector3(3.2f, 0f, -3.50f);
            /// <summary>Passos da busca em volta do ponto nominal (x para os lados, z para o fundo da loja). 26/11: z mais fino (a faixa livre tem 0,10 m).</summary>
            public float[] passosX = { 0f, 0.35f, -0.35f, 0.7f, -0.7f, 1.05f, -1.05f };
            public float[] passosZ = { 0f, -0.04f, 0.04f, -0.08f, 0.08f, -0.25f, 0.25f, -0.5f };
            /// <summary>O vendedor fica pelo menos isto atrás da frente do balcão (lado do cliente).</summary>
            public float atrasDoBalcao = 0.7f;
            /// <summary>Cápsula do corpo do vendedor (raio e altura) para não ficar dentro de móvel nem de parede.</summary>
            public float raioCorpo = 0.22f, alturaCorpo = 1.65f;
            /// <summary>26/11/2026 (t08): raio (m) em volta da raiz que os pés alcançam em qualquer giro (pé Genies 0,26 × 1,10 = 0,29 + passo do
            /// clipe parado 0,08 + folga 0,03). Nada além do piso pode estar sob ele (base de balcão, tampo, prateleira).</summary>
            public float alcancePe = 0.40f;
            /// <summary>26/11/2026 (t08): m acima do piso a partir dos quais uma superfície sob os pés já não é o piso.</summary>
            public float sobraPiso = 0.03f;
            /// <summary>26/11/2026 (t08): de que altura acima do piso saem os raios dos pés (acima de tampo e prateleira baixa, abaixo do teto).</summary>
            public float alturaRaioPe = 1.9f;
            /// <summary>26/11/2026 (t08): s entre as conferências do lugar do vendedor (volta da noite, avatar remontado, colisores que chegaram depois).</summary>
            public float intervaloConferir = 2f;
            /// <summary>26/11/2026 (t08): só corrige quem está a menos disto (m) do lugar dele — longe, outro sistema o levou (e devolve).</summary>
            public float raioConferir = 4f;
            /// <summary>Diferença máxima entre o chão achado e o piso do interior (o tampo do balcão fica bem acima).</summary>
            public float folgaPiso = 0.25f;
            /// <summary>Altura da linha de visão balcão → vendedor (acima do tampo, abaixo do teto).</summary>
            public float alturaVisao = 1.45f;
            /// <summary>Jogador conta como dentro só depois desta distância para dentro da linha da porta.</summary>
            public float margemPorta = 0.35f;
            /// <summary>26/11/2026 (t07): quem já está dentro só sai depois de voltar até esta distância da linha da porta (sem piscar a câmera).</summary>
            public float margemSaida = 0.1f;
            /// <summary>Altura útil da loja acima do piso (o jogador no telhado não está "dentro").</summary>
            public float alturaLoja = 3.6f;
            /// <summary>26/11/2026 (t07): pé-direito (m) usado na caixa da câmera quando as paredes não dão a altura.</summary>
            public float peDireito = 3.0f;
            /// <summary>Caixa do interior quando o modelo não tem Colisores/Piso nem SM_Interior_Estrutura_* (min/max no espaço da porta).</summary>
            public Vector3 caixaMin = new Vector3(-1.2f, -0.5f, -6.5f), caixaMax = new Vector3(7.5f, 3.6f, 0.1f);
        }

        public Config config = new Config();
        /// <summary>Nome do vendedor na cena ("Vendedor da Reelo Bikes Vila").</summary>
        public string nomeVendedor;
        /// <summary>Frente do balcão (lado do cliente), em mundo.</summary>
        public Vector3 balcaoMundo;
        /// <summary>"E comprar na …" do balcão (referência; fica sempre ligado). 11/11/2026 (item 12): o "E entrar" da porta saiu.</summary>
        public Interativo comprar;
        /// <summary>Raiz do modelo da loja (Lojas_Rodas/PF_loja_*) para medir o interior; pode faltar.</summary>
        public Transform modelo;

        /// <summary>Lojas de vitrine ativas (para <see cref="JogadorDentro"/>).</summary>
        static readonly List<LojaVitrineRodas> Todas = new List<LojaVitrineRodas>();
        /// <summary>03/11/2026: o jogador está dentro de alguma Reelo Bikes/Reelo Skate (o Jogo esconde o "F soltar a pipa").</summary>
        public static bool JogadorDentro => ComJogador != null;
        /// <summary>26/11/2026 (t07): a loja de vitrine onde o jogador está agora (null = fora de todas).</summary>
        public static LojaVitrineRodas ComJogador
        {
            get { foreach (var l in Todas) if (l != null && l.dentro) return l; return null; }
        }

        bool dentro;
        Vector3 caixaMin, caixaMax;
        // 26/11/2026 (t07): caixa do cômodo para a câmera (espaço da porta): piso, face de dentro das paredes/vidro, pé-direito
        Vector3 camMin, camMax;
        float pisoY;
        bool medido;
        // 26/11/2026 (t08): o vendedor e o lugar escolhido para ele
        GameObject vendedorGo;
        Vector3? lugarVendedor;
        float proxConferir;

        void OnEnable() { if (!Todas.Contains(this)) Todas.Add(this); }
        void OnDisable() { Todas.Remove(this); dentro = false; }

        IEnumerator Start()
        {
            MedirInterior();
            // o vendedor é posto duas vezes: logo e depois do carregamento dos corpos Genies (que pode reassentar o morador)
            yield return new WaitForSeconds(0.5f);
            PosicionarVendedor();
            yield return new WaitForSeconds(4f);
            PosicionarVendedor();
            proxConferir = Time.time + config.intervaloConferir;
        }

        void Update()
        {
            var j = Jogador.Atual;
            dentro = j != null && Dentro(j.Posicao, dentro);   // o "E comprar" do balcão fica sempre ligado (alcance curto, já não passa o vidro)
            if (Time.time >= proxConferir && proxConferir > 0f) { proxConferir = Time.time + config.intervaloConferir; ConferirVendedor(); }
        }

        /// <summary>O ponto (pés) está dentro da loja: na caixa do interior e para dentro da linha da porta.</summary>
        public bool Dentro(Vector3 mundo) => Dentro(mundo, false);

        /// <summary>Como <see cref="Dentro(Vector3)"/>; quem já está dentro (<paramref name="jaDentro"/>) só sai mais perto da porta (histerese).</summary>
        public bool Dentro(Vector3 mundo, bool jaDentro)
        {
            if (!medido) MedirInterior();
            var l = transform.InverseTransformPoint(mundo);
            float porta = jaDentro ? -config.margemSaida : -config.margemPorta;
            return l.x > caixaMin.x && l.x < caixaMax.x && l.z > caixaMin.z && l.z < Mathf.Min(caixaMax.z, porta)
                && mundo.y > pisoY - 0.6f && mundo.y < pisoY + config.alturaLoja;
        }

        /// <summary>
        /// 26/11/2026 (t07): caixa do cômodo (mundo) para a câmera: do piso ao pé-direito, até a face de dentro das paredes e do vidro da
        /// frente. A CameraInterior encolhe 0,25 m de cada lado e não deixa a câmera sair dela com a cabeça do jogador dentro.
        /// </summary>
        public Bounds CaixaCamera()
        {
            if (!medido) MedirInterior();
            var b = new Bounds(transform.TransformPoint(camMin), Vector3.zero);
            for (int i = 1; i < 8; i++)
                b.Encapsulate(transform.TransformPoint(new Vector3((i & 1) == 0 ? camMin.x : camMax.x, (i & 2) == 0 ? camMin.y : camMax.y, (i & 4) == 0 ? camMin.z : camMax.z)));
            return b;
        }

        /// <summary>
        /// Caixa do piso do interior no espaço da porta. 26/11/2026 (t07): pelo colisor Colisores/Piso do modelo (o modelo da cena não tem
        /// mais SM_Interior_Estrutura_*: a caixa padrão, x −1,2…7,5, deixava a metade esquerda da loja "fora"); depois SM_Interior_Estrutura_*;
        /// sem nada, a caixa da Config.
        /// </summary>
        void MedirInterior()
        {
            medido = true;
            caixaMin = config.caixaMin; caixaMax = config.caixaMax;
            pisoY = PisoEm(balcaoMundo, transform.position.y) ?? transform.position.y;
            camMin = new Vector3(caixaMin.x, 0f, caixaMin.z); camMax = new Vector3(caixaMax.x, config.peDireito, Mathf.Min(caixaMax.z, 0f));
            if (modelo == null) return;
            var pisoC = modelo.Find("Colisores/Piso");
            var bc = pisoC != null ? pisoC.GetComponent<BoxCollider>() : null;
            if (bc != null)
            {
                CaixaLocal(bc, out var mn, out var mx);
                caixaMin = new Vector3(mn.x + 0.1f, mn.y, mn.z + 0.1f);
                caixaMax = new Vector3(mx.x - 0.1f, mx.y, mx.z - 0.1f);
                pisoY = transform.TransformPoint(new Vector3(0f, mx.y, 0f)).y;
                // câmera: face de dentro das paredes (Parede_*) e do vidro (Vidro_*) que fecham o piso; altura pelo topo das paredes
                float xMin = mn.x, xMax = mx.x, zMin = mn.z, zMax = mx.z, topo = mx.y + config.peDireito;
                bool temParede = false;
                foreach (var c in modelo.Find("Colisores").GetComponentsInChildren<BoxCollider>(true))
                {
                    if (c == bc || c.isTrigger) continue;
                    bool parede = c.name.StartsWith("Parede_"), vidro = c.name.StartsWith("Vidro_");
                    if (!parede && !vidro) continue;
                    CaixaLocal(c, out var a, out var z);
                    if (z.x - a.x < 0.3f && a.x > (mn.x + mx.x) * 0.5f) xMax = Mathf.Min(xMax, a.x);        // parede da direita
                    else if (z.x - a.x < 0.3f) xMin = Mathf.Max(xMin, z.x);                                 // parede da esquerda
                    else if (z.z - a.z < 0.3f && a.z < (mn.z + mx.z) * 0.5f) zMin = Mathf.Max(zMin, z.z);   // parede do fundo
                    else if (z.z - a.z < 0.3f) zMax = Mathf.Min(zMax, a.z);                                  // vidro da frente
                    if (parede) { topo = temParede ? Mathf.Max(topo, z.y) : z.y; temParede = true; }
                }
                camMin = new Vector3(xMin, mx.y, zMin); camMax = new Vector3(xMax, Mathf.Max(topo, mx.y + 2f), zMax);
                return;
            }
            bool algum = false;
            Vector3 mn2 = Vector3.positiveInfinity, mx2 = Vector3.negativeInfinity;
            foreach (var mf in modelo.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!mf.name.StartsWith("SM_Interior_Estrutura") || mf.sharedMesh == null) continue;
                var b = mf.sharedMesh.bounds;   // bounds não exigem malha legível
                for (int i = 0; i < 8; i++)
                {
                    var c = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var l = transform.InverseTransformPoint(mf.transform.TransformPoint(c));
                    mn2 = Vector3.Min(mn2, l); mx2 = Vector3.Max(mx2, l);
                    algum = true;
                }
            }
            if (!algum) return;
            caixaMin = mn2 + new Vector3(0.1f, 0f, 0.1f);
            caixaMax = mx2 - new Vector3(0.1f, 0f, 0.1f);
            camMin = new Vector3(caixaMin.x, 0f, caixaMin.z); camMax = new Vector3(caixaMax.x, config.peDireito, Mathf.Min(caixaMax.z, 0f));
        }

        /// <summary>Cantos (min/max) de um BoxCollider no espaço da porta (vale com o colisor desligado).</summary>
        void CaixaLocal(BoxCollider c, out Vector3 mn, out Vector3 mx)
        {
            mn = Vector3.positiveInfinity; mx = Vector3.negativeInfinity;
            for (int i = 0; i < 8; i++)
            {
                var k = c.center + Vector3.Scale(c.size * 0.5f, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                var l = transform.InverseTransformPoint(c.transform.TransformPoint(k));
                mn = Vector3.Min(mn, l); mx = Vector3.Max(mx, l);
            }
        }

        /// <summary>Altura do piso do interior em (x, z): o acerto virado para cima mais perto de "perto" (± folga), ignorando tampos.</summary>
        float? PisoEm(Vector3 p, float perto)
        {
            var hits = Physics.RaycastAll(new Vector3(p.x, perto + 2.5f, p.z), Vector3.down, 4f, ChaoMundo.Mascara, QueryTriggerInteraction.Ignore);
            float? melhor = null; float md = float.MaxValue;
            foreach (var h in hits)
            {
                if (h.normal.y < 0.7f) continue;
                float d = Mathf.Abs(h.point.y - perto);
                if (d < md) { md = d; melhor = h.point.y; }
            }
            return melhor;
        }

        /// <summary>
        /// 26/11/2026 (t08): os pés do vendedor, em qualquer giro, só pisam o piso: raios para baixo no centro e em 16 pontos em volta
        /// (raio <see cref="Config.alcancePe"/> e metade dele) não podem achar superfície acima do piso (base/tampo do balcão, prateleira).
        /// Mesma máscara do chão dos pés do PesNoChaoNpc (ChaoMundo.Mascara).
        /// </summary>
        bool PesLivres(Vector3 raiz)
        {
            float alto = pisoY + config.alturaRaioPe, limite = pisoY + config.sobraPiso;
            for (int k = 0; k <= 16; k++)
            {
                float r = k == 0 ? 0f : k <= 8 ? config.alcancePe : config.alcancePe * 0.5f;
                float a = (k % 8) * Mathf.PI * 0.25f + (k > 8 ? Mathf.PI * 0.125f : 0f);
                var de = new Vector3(raiz.x + Mathf.Cos(a) * r, alto, raiz.z + Mathf.Sin(a) * r);
                foreach (var h in Physics.RaycastAll(de, Vector3.down, config.alturaRaioPe + 0.3f, ChaoMundo.Mascara, QueryTriggerInteraction.Ignore))
                    if (h.normal.y > 0.3f && h.point.y > limite && h.distance > 0.001f) return false;
            }
            return true;
        }

        /// <summary>Um lugar (raiz no mundo) serve para o vendedor: no piso do interior, corpo livre, pés livres.</summary>
        bool LugarServe(Vector3 w)
        {
            var piso = PisoEm(w, pisoY);
            if (piso == null || Mathf.Abs(piso.Value - pisoY) > config.folgaPiso || Mathf.Abs(w.y - piso.Value) > 0.05f) return false;   // só o chão (nunca o tampo)
            float r = config.raioCorpo;
            if (Physics.CheckCapsule(w + Vector3.up * (r + 0.12f), w + Vector3.up * (config.alturaCorpo - r), r, ChaoMundo.Mascara, QueryTriggerInteraction.Ignore))
                return false;                                                     // móvel, prateleira ou parede no corpo
            return PesLivres(w);                                                  // 26/11 (t08): nada sob os pés além do piso
        }

        /// <summary>
        /// Põe o vendedor no piso atrás do balcão: candidatos em volta do ponto nominal, do mais perto ao mais longe; vale o
        /// primeiro com chão do interior, corpo livre de móveis/paredes, pés livres (t08) e linha de visão até a frente do balcão.
        /// </summary>
        public void PosicionarVendedor()
        {
            if (string.IsNullOrEmpty(nomeVendedor)) return;
            if (vendedorGo == null) vendedorGo = GameObject.Find(nomeVendedor);
            var go = vendedorGo;
            if (go == null) return;
            if (!medido) MedirInterior();
            Physics.SyncTransforms();
            var balcaoLocal = transform.InverseTransformPoint(balcaoMundo);
            var cands = new List<Vector3>();
            foreach (var dz in config.passosZ) foreach (var dx in config.passosX) cands.Add(config.vendedorLocal + new Vector3(dx, 0f, dz));
            cands.Sort((a, b) => (a - config.vendedorLocal).sqrMagnitude.CompareTo((b - config.vendedorLocal).sqrMagnitude));
            Vector3? achado = null;
            foreach (var c in cands)
            {
                if (c.z > balcaoLocal.z - config.atrasDoBalcao) continue;          // tem que ficar ATRÁS do balcão
                if (c.x <= caixaMin.x || c.x >= caixaMax.x || c.z <= caixaMin.z) continue;   // dentro do interior
                var w = transform.TransformPoint(c);
                var piso = PisoEm(w, pisoY);
                if (piso == null) continue;
                w.y = piso.Value;
                if (!LugarServe(w)) continue;
                var olho = balcaoMundo; olho.y = pisoY + config.alturaVisao;
                var alvo = w; alvo.y = pisoY + config.alturaVisao;
                if (Physics.Linecast(olho, alvo, ChaoMundo.Mascara, QueryTriggerInteraction.Ignore)) continue;   // outro cômodo
                achado = w;
                break;
            }
            if (achado == null) { Debug.LogWarning($"[LojaVitrineRodas] {nomeVendedor}: sem lugar livre no piso atrás do balcão; fica onde está (confere de novo em {config.intervaloConferir:F0} s)."); return; }
            lugarVendedor = achado;
            Levar(go, achado.Value);
        }

        void Levar(GameObject go, Vector3 lugar)
        {
            var para = balcaoMundo - lugar; para.y = 0f;
            float yaw = Tri.YawDe(para.sqrMagnitude > 1e-4f ? para.normalized : -transform.forward);
            var m = go.GetComponent<Morador>();
            if (m != null) m.Reposicionar(lugar, yaw);
            else go.transform.SetPositionAndRotation(lugar, Tri.Rot(yaw));
        }

        /// <summary>
        /// 26/11/2026 (t08): o vendedor continua num lugar que serve? A volta de noite (RecolherNoite devolve o ponto guardado da cena,
        /// z −3,42, com os pés ao alcance do caixa), um avatar remontado ou os colisores da loja que só chegaram depois deixavam o vendedor
        /// onde os pés acham o caixa. Quem outro sistema está movendo (rotaPropria) ou levou para longe fica com ele.
        /// </summary>
        void ConferirVendedor()
        {
            if (string.IsNullOrEmpty(nomeVendedor)) return;
            if (vendedorGo == null) vendedorGo = GameObject.Find(nomeVendedor);
            if (vendedorGo == null || !vendedorGo.activeInHierarchy) return;
            var m = vendedorGo.GetComponent<Morador>();
            if (m != null && m.rotaPropria) return;
            if (lugarVendedor == null) { PosicionarVendedor(); return; }
            var atual = m != null ? m.BasePos : vendedorGo.transform.position;
            var d = atual - lugarVendedor.Value; d.y = 0f;
            if (d.magnitude > config.raioConferir) return;
            if (d.magnitude < 0.02f && Mathf.Abs(atual.y - lugarVendedor.Value.y) < 0.02f) return;   // está no lugar escolhido
            if (LugarServe(atual)) return;                                                        // em outro lugar que também serve
            Levar(vendedorGo, lugarVendedor.Value);
        }
    }
}
