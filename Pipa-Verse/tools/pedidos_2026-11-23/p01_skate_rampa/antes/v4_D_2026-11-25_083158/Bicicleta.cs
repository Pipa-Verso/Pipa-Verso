using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// BMX do mapa (Objetos/BMX/BMX_&lt;cor&gt;.prefab, do Elementos Cenario/Bikes/bmx-bikes; aro 20, selim levantado 8 cm pelo
    /// tubo — bike_genies.blend, 06/10/2026). Gira as peças como no Blender (pedalar_bmx_APROVADA / pedalar_sentado_bmx_APROVADA):
    /// pedivela e coroa giram θ em volta do eixo do pedivela, os pedais vão junto e ficam nivelados, as rodas (e o cubo
    /// traseiro) dão 2 voltas por volta do pedivela. θ = 0: pedal esquerdo embaixo; θ crescendo = pedalando para a frente.
    /// </summary>
    public class Bicicleta : MonoBehaviour
    {
        /// <summary>20/10/2026 (60 fps): todos os Bicicleta ativos — as buscas de todo quadro usam esta lista em vez de FindObjectsByType.</summary>
        public static readonly System.Collections.Generic.List<Bicicleta> Todos = new System.Collections.Generic.List<Bicicleta>();
        void OnEnable() { if (!Todos.Contains(this)) Todos.Add(this); }
        void OnDisable() { Todos.Remove(this); }

        /// <summary>Raio da roda (m, aro 20) e relação roda/pedivela.</summary>
        public const float RAIO_RODA = 0.254f, RELACAO = 2f;
        /// <summary>Eixo do pedivela no espaço da bike (origem no chão sob ele, frente +Z).</summary>
        static readonly Vector3 EIXO_PEDIVELA = new Vector3(0f, 0.2955f, -0.001f);
        /// <summary>Estacionada: 2° para a esquerda, como no parado_bmx_APROVADA e no começo do montar_bmx_APROVADA.</summary>
        public const float INCLINACAO_PARADA = 2f;

        class Peca { public Transform t; public Vector3 pos; public Quaternion rot; public Vector3 centro; }
        readonly List<Peca> pedivela = new List<Peca>(), pedais = new List<Peca>(), rodas = new List<Peca>();
        /// <summary>18/10/2026: as peças pelo nome (manobras que giram guidão, garfo e roda da frente) e as mexidas agora.</summary>
        readonly Dictionary<string, Peca> porNome = new Dictionary<string, Peca>();
        readonly HashSet<Peca> mexidas = new HashSet<Peca>();
        Collider col;
        /// <summary>Ângulo do pedivela (rad).</summary>
        public float Theta { get; private set; }
        public bool Montada { get; private set; }

        void Awake()
        {
            foreach (Transform t in transform)
            {
                var p = new Peca { t = t, pos = t.localPosition, rot = t.localRotation };
                var r = t.GetComponent<Renderer>();
                p.centro = r != null ? transform.InverseTransformPoint(r.bounds.center) : t.localPosition;
                if (!porNome.ContainsKey(t.name)) porNome[t.name] = p;
                if (t.name.StartsWith("Crankset") || t.name.StartsWith("Dental")) pedivela.Add(p);
                else if (t.name.StartsWith("Pedal")) pedais.Add(p);
                else if (t.name.Contains("Wheel") || t.name.StartsWith("Hear hub")) rodas.Add(p);
            }
            ApelidosDaAzul();
            col = GetComponent<Collider>();
            foreach (var p in rodas) { if (!p.t.name.Contains("Wheel")) continue; zFrente = Mathf.Max(zFrente, p.centro.z); zTras = Mathf.Min(zTras, p.centro.z); }
            if (zFrente - zTras < 0.3f) { zFrente = 0.5f; zTras = -0.5f; }
        }

        float zFrente = -9f, zTras = 9f;
        /// <summary>Posição (z local, m) do eixo da roda de trás: o bunny hop gira a bike em volta do contato dela.</summary>
        public float ZTras => zTras;
        /// <summary>Posição (z local, m) do eixo da roda da frente.</summary>
        public float ZFrente => zFrente;
        /// <summary>Altura do chão (y) num ponto do mapa, ignorando bikes; false se não há chão.</summary>
        public static bool ChaoY(Vector3 q, out float y) => Chao(q, out y);

        /// <summary>
        /// Chão de verdade embaixo das DUAS rodas (07/10/2026: a bike afundava no caminho do parque — ficava na altura do pé
        /// do jogador, sem acompanhar rampa nem o piso do caminho). Devolve a posição (no chão, entre as rodas) e a rotação
        /// com o caimento da rampa. Sem chão à vista, devolve o que recebeu.
        /// </summary>
        public Vector3 NoChao(Vector3 p, Quaternion rot, out Quaternion comCaimento)
        {
            comCaimento = rot;
            var f = rot * Vector3.forward;
            bool okF = Chao(p + f * zFrente, out float yF, out float nyF), okT = Chao(p + f * zTras, out float yT, out float nyT);
            bool longeF = okF && yF < p.y - 0.35f, longeT = okT && yT < p.y - 0.35f;             // P01 V7: chão > 0,35 m abaixo do corpo não apoia (no ar sobre ele)
            if (longeF) okF = false; if (longeT) okT = false;
            if (!okF && !okT && !longeF && !longeT) return p;
            // P01 23/11: a roda toca a rampa pela tangente, não no ponto da vertical do eixo (lá ela entrava R·(1/cos − 1) na malha:
            // 13,5 mm numa rampa de 18,4°)
            // P01 24/11: a roda é um círculo — o centro fica na altura que deixa o círculo acima de todo o chão embaixo dele (9 amostras
            // de −R a +R ao longo da bike). Na quina do degrau, na borda do bowl e no lábio do quarter o círculo passava pela quina.
            if (okF) yF = ApoioRoda(p, f, zFrente, yF, nyF);
            if (okT) yT = ApoioRoda(p, f, zTras, yT, nyT);
            if (!okF && longeF) yF = ApoioRoda(p, f, zFrente, p.y, 1f);                         // P01 V8: sem chão de apoio, só as quinas perto apoiam (base no corpo)
            if (!okT && longeT) yT = ApoioRoda(p, f, zTras, p.y, 1f);
            if (!okF && !longeF) yF = yT; if (!okT && !longeT) yT = yF;
            float t = -zTras / (zFrente - zTras);
            p.y = Mathf.Lerp(yT, yF, t);
            float ang = Mathf.Atan2(yF - yT, zFrente - zTras) * Mathf.Rad2Deg;
            comCaimento = Quaternion.AngleAxis(-ang, rot * Vector3.right) * rot;
            return p;
        }

        static bool Chao(Vector3 q, out float y) => Chao(q, out y, out _);

        /// <summary>P01 24/11: altura do ponto de contato de uma roda (círculo de raio RAIO_RODA no plano da bike) que não entra em
        /// nada do chão embaixo dela: amostra o chão de −0,96R a +0,96R e põe o centro acima de todos (quina = apoio). Parede (mais de
        /// 35 cm acima do apoio) fica de fora: é batida, não chão.</summary>
        static float ApoioRoda(Vector3 p, Vector3 f, float z, float y0, float ny0)
        {
            float R = RAIO_RODA, c = y0 + R / Mathf.Max(0.3f, ny0);                                // no plano: tangente
            float topo = Mathf.Max(y0, p.y) + 0.9f * R, dxAnt = 0f, yAnt = float.NaN;
            for (int k = -16; k <= 16; k++)                                                     // P01 V8b: 33 amostras (1,5 cm) + a quina exata entre duas
            {
                float dx = k * R * 0.06f;
                if (!Chao(p + f * (z + dx), out float y)) { yAnt = float.NaN; continue; }
                if (k != 0) Apoiar(ref c, R, dx, y, topo);
                if (!float.IsNaN(yAnt) && Mathf.Abs(y - yAnt) > 0.02f)
                {   // degrau entre as duas amostras: acha a quina (bissecção) e apoia nela
                    float a = dxAnt, b = dx, ya = yAnt;
                    for (int it = 0; it < 5; it++) { float m = 0.5f * (a + b); if (Chao(p + f * (z + m), out float ym) && Mathf.Abs(ym - ya) < 0.01f) a = m; else b = m; }
                    float xe = y > yAnt ? b : a; Apoiar(ref c, R, xe, Mathf.Max(y, yAnt), topo);
                }
                dxAnt = dx; yAnt = y;
            }
            return c - R;
        }

        /// <summary>P01 V8b: um ponto do chão (dx ao longo da bike, altura y) apoia a roda se fica abaixo do topo aceito; ATRÁS da roda
        /// (a quina que ela acabou de descer) até 0,6 m a mais; à frente, acima do topo, é parede (ledge).</summary>
        static void Apoiar(ref float c, float R, float dx, float y, float topo)
        {
            if (Mathf.Abs(dx) >= R) return;
            float ci = y + Mathf.Sqrt(R * R - dx * dx);
            if (ci > c && y <= topo + (dx < 0f ? 0.6f : 0f)) c = ci;
        }

        /// <summary>P01 23/11: chão (o mais alto) na vertical de q e o normal.y dele.</summary>
        static bool Chao(Vector3 q, out float y, out float ny)
        {
            ny = 1f;
            y = q.y;
            var hs = Physics.RaycastAll(q + Vector3.up * 0.9f, Vector3.down, 2.2f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore);
            float melhor = float.MinValue; bool ok = false;
            foreach (var h in hs) { if (h.collider.GetComponentInParent<Bicicleta>() != null) continue; if (h.point.y > melhor) { melhor = h.point.y; ny = h.normal.y; ok = true; } }
            if (ok) y = melhor; return ok;
        }

        /// <summary>Põe o pedivela, os pedais e as rodas no ângulo θ (rad).</summary>
        public void Girar(float theta) => Girar(theta, theta * RELACAO);

        /// <summary>Pedivela em <paramref name="theta"/> e rodas em <paramref name="roda"/> (rad): no sprint o pedivela tem
        /// cadência limitada e as rodas seguem a velocidade de verdade (08/10/2026).</summary>
        public void Girar(float theta, float roda)
        {
            Theta = theta;
            var q = Quaternion.AngleAxis(theta * Mathf.Rad2Deg, Vector3.right);
            foreach (var p in pedivela) { p.t.localPosition = EIXO_PEDIVELA + q * (p.pos - EIXO_PEDIVELA); p.t.localRotation = q * p.rot; }
            foreach (var p in pedais) p.t.localPosition = p.pos + (q * (p.centro - EIXO_PEDIVELA) - (p.centro - EIXO_PEDIVELA));
            var qr = Quaternion.AngleAxis(roda * Mathf.Rad2Deg, Vector3.right);
            foreach (var p in rodas) p.t.localRotation = qr * p.rot;
        }

        /// <summary>12/11/2026 (t31, "joga as mãozinhas para lá"): nomes das peças da BMX_Azul (os do GuidaoBike e dos clipes de
        /// barspin) e a posição local de cada uma nela (Objetos/BMX/BMX_Azul.prefab). As outras BMX têm o mesmo modelo com sufixo
        /// (Grip.002, Peg.004…, Bars.001…): cada nome que faltar aponta para a peça de mesmo nome-base mais perto desta posição
        /// (esquerda/direita, frente/trás). Na Azul nada muda: todos estes nomes já existem nela.</summary>
        static readonly (string nome, Vector3 pos)[] PECAS_AZUL = {
            ("Bars", new Vector3(-0.002f, 0.755f, 0.627f)), ("Forks", new Vector3(0f, 0.646f, 0.594f)), ("Front Wheel", new Vector3(-0.004f, 0.255f, 0.703f)),
            ("Grip", new Vector3(-0.165f, 0.920f, 0.571f)), ("Grip.001", new Vector3(0.161f, 0.921f, 0.571f)),
            ("Peg", new Vector3(0.098f, 0.257f, -0.408f)), ("Peg.001", new Vector3(-0.105f, 0.257f, -0.408f)),
            ("Peg.002", new Vector3(0.106f, 0.257f, 0.699f)), ("Peg.003", new Vector3(-0.114f, 0.257f, 0.699f)),
            ("Silver iron", new Vector3(-0.001f, 0.723f, 0.578f)), ("Stem", new Vector3(-0.001f, 0.740f, 0.567f)) };

        static string NomeBase(string n)
        {
            int k = n.LastIndexOf('.');
            if (k <= 0 || k == n.Length - 1) return n;
            for (int i = k + 1; i < n.Length; i++) if (!char.IsDigit(n[i])) return n;
            return n.Substring(0, k);
        }

        void ApelidosDaAzul()
        {
            var usadas = new HashSet<Peca>(porNome.Values);
            foreach (var (nome, pos) in PECAS_AZUL)
            {
                if (porNome.ContainsKey(nome)) continue;
                string b = NomeBase(nome); Peca melhor = null; float dMin = 0.06f;   // pegs/manoplas vizinhos ficam a ≥ 0,2 m
                foreach (Transform t in transform)
                {
                    if (NomeBase(t.name) != b) continue;
                    var p = porNome.TryGetValue(t.name, out var q) ? q : null; if (p == null) continue;
                    float d = Vector3.Distance(p.pos, pos);
                    if (d < dMin) { dMin = d; melhor = p; }
                }
                if (melhor != null) porNome[nome] = melhor;
            }
        }

        /// <summary>Peça pelo nome exato ou pelo nome da BMX_Azul (<see cref="PECAS_AZUL"/>); null se não houver.</summary>
        public Transform PecaPorNome(string nome) => porNome.TryGetValue(nome, out var p) ? p.t : null;

        /// <summary>Peça pelo nome numa posição/rotação local (manobras BMX); volta ao repouso com <see cref="PecasNoRepouso"/>.</summary>
        public void PorPeca(string nome, Vector3 pos, Quaternion rot)
        {
            if (!porNome.TryGetValue(nome, out var p)) return;
            p.t.localPosition = pos; p.t.localRotation = rot; mexidas.Add(p);
        }

        /// <summary>Cópia (prévia da loja): o repouso de cada peça vem da bike original, não do quadro em que ela foi copiada.</summary>
        public void RepousoDe(Bicicleta orig)
        {
            if (orig == null) return;
            foreach (var kv in porNome)
            {
                if (!orig.porNome.TryGetValue(kv.Key, out var o)) continue;
                var p = kv.Value; p.pos = o.pos; p.rot = o.rot; p.centro = o.centro;
                p.t.localPosition = p.pos; p.t.localRotation = p.rot;
            }
            zFrente = orig.zFrente; zTras = orig.zTras;
        }

        /// <summary>Só a roda da frente num ângulo (rad) diferente da de trás.</summary>
        public void GirarRodaFrente(float roda)
        {
            var qr = Quaternion.AngleAxis(roda * Mathf.Rad2Deg, Vector3.right);
            foreach (var p in rodas) if (p.t.name.Contains("Front")) p.t.localRotation = qr * p.rot;
        }

        /// <summary>Peças mexidas pela manobra de volta ao repouso (pedivela, pedais e rodas o <see cref="Girar(float, float)"/> já repõe).</summary>
        public void PecasNoRepouso()
        {
            foreach (var p in mexidas) { p.t.localPosition = p.pos; p.t.localRotation = p.rot; }
            mexidas.Clear();
        }

        /// <summary>Montar: sem colisor (o jogador vai em cima). Ao descer o colisor só volta quando o jogador se afasta
        /// (ele termina o descer em pé encostado na bike; com o colisor ligado o CharacterController era empurrado ~1 m).</summary>
        public void Montar(bool m)
        {
            Montada = m;
            if (col) col.enabled = false;
            religar = !m;
        }

        bool religar;
        void Update()
        {
            if (!religar || col == null) return;
            var j = Jogador.Atual;
            var d = j != null ? j.transform.position - transform.position : Vector3.positiveInfinity;
            d.y = 0f;
            if (j == null || d.magnitude > 1.1f) { col.enabled = true; religar = false; }
        }

        /// <summary>Estaciona no lugar e na direção dados, levemente inclinada.</summary>
        public void Estacionar(Vector3 pos, float yaw)
        {
            // assenta no chão de verdade embaixo das duas rodas (08/10: o piso subiu e a bike ficava enterrada — "nada pode entrar no chão")
            var p = NoChao(pos, Tri.Rot(yaw), out var rc);
            transform.SetPositionAndRotation(p, rc * Quaternion.Euler(0f, 0f, INCLINACAO_PARADA));
        }
    }
}
