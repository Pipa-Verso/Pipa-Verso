using System.Collections;
using System.Collections.Generic;
using PipaVerse.Demo;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// Loja de vitrine no próprio mapa — Reelo Bikes / Reelo Skate (03/11/2026, vídeos "Lojas" e "Loja_bike" do Eduardo).
    /// Fica no marcador da porta (Pontos/loja_bikes_&lt;bairro&gt;, frente para a rua) e cuida de três coisas:
    ///  1. sabe se o jogador está DENTRO da loja (caixa do piso do interior, SM_Interior_Estrutura_*, no espaço da porta) —
    ///     <see cref="JogadorDentro"/> esconde o aviso "F soltar a pipa" lá dentro e desliga o "E entrar" da porta quando o
    ///     jogador já está lá dentro;
    ///  2. põe o vendedor NO PISO atrás do balcão (raio para baixo, só aceita o chão do interior; cápsula livre de móveis; linha
    ///     de visão até a frente do balcão), de frente para o cliente — antes ele ficava em pé em cima do balcão;
    ///  3. nada de regra de jogo aqui: as ações (entrar, comprar) vêm do Jogo (JogoLojasRodas).
    /// Os números de busca ficam em <see cref="Config"/> (ajustáveis sem mexer na lógica).
    /// </summary>
    public class LojaVitrineRodas : MonoBehaviour
    {
        /// <summary>Valores de ajuste da loja de vitrine (03/11/2026). Distâncias em metros, no espaço local da porta.</summary>
        [System.Serializable]
        public class Config
        {
            /// <summary>Onde o vendedor deveria ficar (atrás do balcão; o mesmo do gerador tools/ue/rs/rodas_vendedores.cs).</summary>
            public Vector3 vendedorLocal = new Vector3(3.2f, 0f, -3.42f);
            /// <summary>Passos da busca em volta do ponto nominal (x para os lados, z para o fundo da loja).</summary>
            public float[] passosX = { 0f, 0.35f, -0.35f, 0.7f, -0.7f, 1.05f, -1.05f };
            public float[] passosZ = { 0f, -0.25f, -0.5f, -0.75f, -1.0f, 0.25f };
            /// <summary>O vendedor fica pelo menos isto atrás da frente do balcão (lado do cliente).</summary>
            public float atrasDoBalcao = 0.7f;
            /// <summary>Cápsula do corpo do vendedor (raio e altura) para não ficar dentro de móvel nem de parede.</summary>
            public float raioCorpo = 0.22f, alturaCorpo = 1.65f;
            /// <summary>Diferença máxima entre o chão achado e o piso do interior (o tampo do balcão fica bem acima).</summary>
            public float folgaPiso = 0.25f;
            /// <summary>Altura da linha de visão balcão → vendedor (acima do tampo, abaixo do teto).</summary>
            public float alturaVisao = 1.45f;
            /// <summary>Jogador conta como dentro só depois desta distância para dentro da linha da porta.</summary>
            public float margemPorta = 0.35f;
            /// <summary>Altura útil da loja acima do piso (o jogador no telhado não está "dentro").</summary>
            public float alturaLoja = 3.6f;
            /// <summary>Caixa do interior quando o modelo não tem SM_Interior_Estrutura_* (min/max no espaço da porta).</summary>
            public Vector3 caixaMin = new Vector3(-1.2f, -0.5f, -6.5f), caixaMax = new Vector3(7.5f, 3.6f, 0.1f);
        }

        public Config config = new Config();
        /// <summary>Nome do vendedor na cena ("Vendedor da Reelo Bikes Vila").</summary>
        public string nomeVendedor;
        /// <summary>Frente do balcão (lado do cliente), em mundo.</summary>
        public Vector3 balcaoMundo;
        /// <summary>"E entrar na …" da porta (só de fora) e "E comprar na …" do balcão (referência; fica sempre ligado).</summary>
        public Interativo entrar, comprar;
        /// <summary>Raiz do modelo da loja (Lojas_Rodas/PF_loja_*) para medir o interior; pode faltar.</summary>
        public Transform modelo;

        /// <summary>Lojas de vitrine ativas (para <see cref="JogadorDentro"/>).</summary>
        static readonly List<LojaVitrineRodas> Todas = new List<LojaVitrineRodas>();
        /// <summary>03/11/2026: o jogador está dentro de alguma Reelo Bikes/Reelo Skate (o Jogo esconde o "F soltar a pipa").</summary>
        public static bool JogadorDentro
        {
            get { foreach (var l in Todas) if (l != null && l.dentro) return true; return false; }
        }

        bool dentro;
        Vector3 caixaMin, caixaMax;
        float pisoY;
        bool medido;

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
        }

        void Update()
        {
            var j = Jogador.Atual;
            bool d = j != null && Dentro(j.Posicao);
            if (d != dentro || Time.frameCount % 30 == 0)
            {
                dentro = d;
                if (entrar != null) entrar.ativo = !d;   // o "E comprar" do balcão fica sempre ligado (alcance curto, já não passa o vidro)
            }
        }

        /// <summary>O ponto (pés) está dentro da loja: na caixa do interior e para dentro da linha da porta.</summary>
        public bool Dentro(Vector3 mundo)
        {
            if (!medido) MedirInterior();
            var l = transform.InverseTransformPoint(mundo);
            return l.x > caixaMin.x && l.x < caixaMax.x && l.z > caixaMin.z && l.z < Mathf.Min(caixaMax.z, -config.margemPorta)
                && mundo.y > pisoY - 0.6f && mundo.y < pisoY + config.alturaLoja;
        }

        /// <summary>Caixa do piso do interior (SM_Interior_Estrutura_*) no espaço da porta; sem modelo usa a caixa da Config.</summary>
        void MedirInterior()
        {
            medido = true;
            caixaMin = config.caixaMin; caixaMax = config.caixaMax;
            pisoY = PisoEm(balcaoMundo, transform.position.y) ?? transform.position.y;
            if (modelo == null) return;
            bool algum = false;
            Vector3 mn = Vector3.positiveInfinity, mx = Vector3.negativeInfinity;
            foreach (var mf in modelo.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!mf.name.StartsWith("SM_Interior_Estrutura") || mf.sharedMesh == null) continue;
                var b = mf.sharedMesh.bounds;   // bounds não exigem malha legível
                for (int i = 0; i < 8; i++)
                {
                    var c = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var l = transform.InverseTransformPoint(mf.transform.TransformPoint(c));
                    mn = Vector3.Min(mn, l); mx = Vector3.Max(mx, l);
                    algum = true;
                }
            }
            if (!algum) return;
            caixaMin = mn + new Vector3(0.1f, 0f, 0.1f);
            caixaMax = mx - new Vector3(0.1f, 0f, 0.1f);
        }

        /// <summary>Altura do piso do interior em (x, z): o acerto virado para cima mais perto de "perto" (± folga), ignorando tampos.</summary>
        float? PisoEm(Vector3 p, float perto)
        {
            var hits = Physics.RaycastAll(new Vector3(p.x, perto + 2.5f, p.z), Vector3.down, 4f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore);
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
        /// Põe o vendedor no piso atrás do balcão: candidatos em volta do ponto nominal, do mais perto ao mais longe; vale o
        /// primeiro com chão do interior, corpo livre de móveis/paredes e linha de visão até a frente do balcão.
        /// </summary>
        public void PosicionarVendedor()
        {
            if (string.IsNullOrEmpty(nomeVendedor)) return;
            var go = GameObject.Find(nomeVendedor);
            if (go == null) return;
            if (!medido) MedirInterior();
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
                if (piso == null || Mathf.Abs(piso.Value - pisoY) > config.folgaPiso) continue;   // só o chão (nunca o tampo)
                w.y = piso.Value;
                float r = config.raioCorpo;
                if (Physics.CheckCapsule(w + Vector3.up * (r + 0.12f), w + Vector3.up * (config.alturaCorpo - r), r, Tri.MascaraCenario, QueryTriggerInteraction.Ignore))
                    continue;                                                         // móvel, prateleira ou parede no corpo
                var olho = balcaoMundo; olho.y = pisoY + config.alturaVisao;
                var alvo = w; alvo.y = pisoY + config.alturaVisao;
                if (Physics.Linecast(olho, alvo, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) continue;   // outro cômodo
                achado = w;
                break;
            }
            if (achado == null) { Debug.LogWarning($"[LojaVitrineRodas] {nomeVendedor}: sem lugar livre no piso atrás do balcão; fica onde está."); return; }
            var para = balcaoMundo - achado.Value; para.y = 0f;
            float yaw = Tri.YawDe(para.sqrMagnitude > 1e-4f ? para.normalized : -transform.forward);
            var m = go.GetComponent<Morador>();
            if (m != null) m.Reposicionar(achado.Value, yaw);
            else go.transform.SetPositionAndRotation(achado.Value, Tri.Rot(yaw));
        }

        /// <summary>Ponto de chegada de quem entra pela porta com E: logo depois da porta, no piso, livre de móveis.</summary>
        public Vector3 PontoEntrada(Vector3 local)
        {
            if (!medido) MedirInterior();
            foreach (var dz in new[] { 0f, 0.3f, -0.3f, 0.5f })
            {
                var w = transform.TransformPoint(local + new Vector3(0f, 0f, dz));
                var piso = PisoEm(w, pisoY);
                if (piso == null || Mathf.Abs(piso.Value - pisoY) > config.folgaPiso) continue;
                w.y = piso.Value;
                if (Physics.CheckCapsule(w + Vector3.up * 0.4f, w + Vector3.up * 1.6f, 0.28f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) continue;
                return w + Vector3.up * 0.02f;
            }
            var p = transform.TransformPoint(local); p.y = pisoY + 0.02f;
            return p;
        }
    }
}
