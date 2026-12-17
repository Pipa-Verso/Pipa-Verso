using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// Skate do mapa (Objetos/Skate/Skate_XX.prefab, do pacote "Skateboard Animated" da SR Studios Kerala, importado pelo
    /// Eduardo em 14/10/2026). O modelo vem em miniatura (shape de 0,37 m); o prefab é feito em 2,2x: shape de 0,81 m, rodas de
    /// 44 mm, entre-eixos de 0,44 m (medidas de um skate street de 8 polegadas). Sem o Animator do pacote (as animações "cartoon"
    /// deformam a prancha) e sem o WheelCollider solto: a física é toda do <see cref="Skate"/>.
    /// Chão pelo Skater XL (extracao_re_skaterxl_bmxstreets.md, 13/10/2026): 4 raycasts para baixo, um em cada roda, com 5 cm
    /// de curso; a média dos pontos dá a posição e a média das normais o plano do chão.
    /// </summary>
    public class Skateboard : MonoBehaviour
    {
        /// <summary>Curso de "suspensão" dos raycasts das rodas (Skater XL: rayDistance 0,05).</summary>
        public const float CURSO = 0.05f;
        /// <summary>03/11/2026: o plano do shape sobe até a roda mais alta só se ela estiver até isto acima da média (m); acima
        /// disso é parede/borda alta, que o <see cref="Skate"/> trata como batida antes do nariz chegar.</summary>
        public const float APOIO_SOBE_MAX = 0.2f;
        /// <summary>01/12/2026 (bug do meio-fio, vídeo do Eduardo: o corpo "deita" 1–3 quadros ao encostar no meio-fio): rolagem máxima
        /// (graus) do shape em chão de DEGRAU (normais das rodas quase verticais) além da que a própria superfície tem. Antes uma roda
        /// no meio-fio de 10–20 cm dava 36–56° de rolagem (diferença de altura sobre a bitola de só 13,6 cm).</summary>
        public const float ROLAGEM_MAX = 15f;
        class Roda { public Transform t; public Quaternion rot; public Vector3 centro, eixo; public float raio; }
        class Junta { public Transform t; public Vector3 pos; public Quaternion rot; }
        readonly List<Roda> rodas = new List<Roda>();
        /// <summary>Ossos do shape (Skate_Jnt_1..13, filhos diretos do SkateBoard_V1) e os pais das rodas de cada truck, que
        /// ficam no chão quando o shape inclina (<see cref="Inclinar"/>).</summary>
        readonly List<Junta> juntas = new List<Junta>(); readonly List<Transform> trucks = new List<Transform>(); readonly List<Quaternion> truckRot = new List<Quaternion>();
        Vector3 pivoInclina; Transform paiOssos; Quaternion rInclina = Quaternion.identity;
        Collider col;
        /// <summary>Posições (locais, no plano do chão) das 4 rodas, raio delas e altura da origem do prefab acima do chão.</summary>
        public Vector3[] PosRodas { get; private set; } = new Vector3[0];
        public float RaioRoda { get; private set; } = 0.022f;
        public float AlturaOrigem { get; private set; } = 0.084f;
        /// <summary>Topo do shape acima do chão (onde os pés do jogador ficam).</summary>
        public float AlturaShape { get; private set; } = 0.119f;
        /// <summary>Entre-eixos (m) e meia-bitola (m).</summary>
        public float EntreEixos { get; private set; } = 0.44f;
        public float MeiaBitola { get; private set; } = 0.068f;
        /// <summary>Centro das 4 rodas no espaço do skate (x, 0, z): onde as manobras assadas do Blender põem o "centro do shape
        /// embaixo das rodas" (19/10).</summary>
        public Vector3 CentroRodas { get; private set; }
        public bool Montado { get; private set; }
        /// <summary>20/10/2026 (60 fps): todos os Skateboard ativos — as buscas de todo quadro usam esta lista em vez de FindObjectsByType.</summary>
        public static readonly System.Collections.Generic.List<Skateboard> Todos = new System.Collections.Generic.List<Skateboard>();
        void OnEnable() { if (!Todos.Contains(this)) Todos.Add(this); }
        void OnDisable() { Todos.Remove(this); }

        void Awake()
        {
            float topo = float.MinValue, minY = float.MaxValue, zMin = 9f, zMax = -9f, xMax = 0f;
            foreach (var r in GetComponentsInChildren<Renderer>())
            {
                var c = transform.InverseTransformPoint(r.bounds.center);
                float ey = r.bounds.extents.y / Mathf.Max(0.0001f, transform.lossyScale.y);
                if (r is MeshRenderer && r.name.StartsWith("Wheels"))
                {
                    rodas.Add(new Roda { t = r.transform, rot = r.transform.localRotation, centro = c, raio = ey,
                                         eixo = r.transform.parent != null ? Quaternion.Inverse(r.transform.parent.rotation) * transform.right : Vector3.right });
                    minY = Mathf.Min(minY, c.y - ey); zMin = Mathf.Min(zMin, c.z); zMax = Mathf.Max(zMax, c.z); xMax = Mathf.Max(xMax, Mathf.Abs(c.x));
                }
                else topo = Mathf.Max(topo, c.y + ey);
            }
            if (rodas.Count >= 4)
            {
                var ps = new List<Vector3>(); foreach (var r in rodas) ps.Add(new Vector3(r.centro.x, 0f, r.centro.z));
                PosRodas = ps.ToArray(); RaioRoda = rodas[0].raio; AlturaOrigem = -minY;
                var cr = Vector3.zero; foreach (var q in ps) cr += q; CentroRodas = cr / ps.Count;
                EntreEixos = zMax - zMin; MeiaBitola = xMax;
            }
            if (topo > float.MinValue) AlturaShape = AlturaOrigem + topo;
            col = GetComponent<Collider>();
            // ossos do shape e pais das rodas (Wheel_Back1 / Wheel_Front1), no espaço do pai dos ossos (modelo sem escala)
            paiOssos = null;
            foreach (var t in GetComponentsInChildren<Transform>()) if (t.name.StartsWith("Skate_Jnt")) { paiOssos = t.parent; break; }
            if (paiOssos != null)
            {
                foreach (Transform t in paiOssos) if (t.name.StartsWith("Skate_Jnt")) juntas.Add(new Junta { t = t, pos = t.localPosition, rot = t.localRotation });
                int n = 0; pivoInclina = Vector3.zero;
                foreach (var t in GetComponentsInChildren<Transform>()) if (t.name == "Wheel_Back1" || t.name == "Wheel_Front1") { trucks.Add(t); truckRot.Add(Quaternion.Inverse(transform.rotation) * t.rotation); pivoInclina += paiOssos.InverseTransformPoint(t.position); n++; }
                if (n > 0) { pivoInclina /= n; pivoInclina.z = 0f; }
            }
        }

        /// <summary>Inclina o shape (graus, + = esquerda) em volta da linha dos eixos, como os trucks fazem: os ossos do shape
        /// giram, os pais das rodas voltam a ficar alinhados com o skate (rodas no chão).</summary>
        public void Inclinar(float graus)
        {
            if (juntas.Count == 0) return;
            var r = Quaternion.AngleAxis(graus, Vector3.forward); rInclina = r;
            foreach (var jt in juntas) { jt.t.localPosition = pivoInclina + r * (jt.pos - pivoInclina); jt.t.localRotation = r * jt.rot; }
            // 19/10: volta cada truck à rotação de REPOUSO dele em relação ao skate (no modelo os pais das rodas já vêm girados;
            // igualar à rotação do skate deixava as 4 rodas em fila no meio do shape)
            for (int i = 0; i < trucks.Count; i++) trucks[i].rotation = transform.rotation * truckRot[i];
        }

        /// <summary>19/10: ponto do mundo levado para o shape SEM a inclinação dos trucks (a lixa inclina junto com os ossos na
        /// curva): medir contra o topo plano do shape em repouso.</summary>
        public Vector3 SemInclinar(Vector3 mundo)
        {
            if (paiOssos == null) return mundo;
            var p = paiOssos.InverseTransformPoint(mundo); p = pivoInclina + Quaternion.Inverse(rInclina) * (p - pivoInclina);
            return paiOssos.TransformPoint(p);
        }

        /// <summary>
        /// Chão embaixo das 4 rodas (Skater XL, DoGroundRaycasts4). Devolve quantas rodas tocam (dentro do curso de 5 cm),
        /// a posição da origem do prefab assentada no chão e a rotação com o caimento (normal média). Sem chão à vista,
        /// devolve o que recebeu e 0 rodas.
        /// </summary>
        Vector3[] pts = new Vector3[4];
        /// <summary>01/12/2026: normal do chão embaixo de cada roda (mesma ordem de pts[]), para o apoio rígido separar degrau de rampa.</summary>
        Vector3[] nms = new Vector3[4];
        public int NoChao(Vector3 p, Quaternion rot, out Vector3 noChao, out Quaternion comCaimento, out Vector3 normal)
        {
            noChao = p; comCaimento = rot; normal = rot * Vector3.up;
            if (PosRodas.Length < 4) return 0;
            var up = rot * Vector3.up;
            Vector3 somaP = Vector3.zero, somaN = Vector3.zero; int n = 0, tocando = 0;
            if (pts.Length < PosRodas.Length) pts = new Vector3[PosRodas.Length];
            if (nms.Length < PosRodas.Length) nms = new Vector3[PosRodas.Length];
            foreach (var pr in PosRodas)
            {
                var origem = p + rot * pr + up * 0.6f;
                // T01 26/11/2026: chão/obstáculo do skate = máscara do ChaoMundo (cenário SEM a camada 13 do corpo físico CorpoAtivo). Com a máscara crua do Tri os raios acertavam os pés do próprio jogador em cima do shape (raiz "CorpoAtivo_<nome>", fora do filtro de Jogador) e a remada ficava em loop sem sair do lugar.
                var hs = Physics.RaycastAll(origem, -up, 1.6f, ChaoMundo.Mascara, QueryTriggerInteraction.Ignore);
                float melhor = float.MaxValue; Vector3 pt = Vector3.zero, nm = Vector3.up; bool ok = false;
                foreach (var h in hs)
                {
                    if (h.collider.GetComponentInParent<Skateboard>() != null || h.collider.GetComponentInParent<Jogador>() != null) continue;
                    if (h.distance < melhor) { melhor = h.distance; pt = h.point; nm = h.normal; ok = true; }
                }
                if (!ok) continue;
                pts[n] = pt; nms[n] = nm; somaP += pt; somaN += nm; n++;
                if (melhor <= 0.6f + CURSO) tocando++;                       // roda no chão (ou até 5 cm acima)
            }
            if (n == 0) return 0;
            normal = (somaN / n).normalized;
            var media = somaP / n;
            // P01 24/11: shape rígido de verdade — caimento pelos PONTOS de apoio, não pela média das normais (com rodas dos dois lados
            // de uma quina a média inclinava o shape para dentro dela), e o baixo do shape apoia na quina que passar acima dele.
            if (n == PosRodas.Length && ApoioRigido(p, rot, ref media, ref normal)) { }
            else
            {
            // 03/11/2026 (Eduardo: "ele encosta, não tem como sair" no meio-fio): o shape é rígido — com um degrau entre os eixos
            // ele apoia nas rodas de CIMA (antes ficava na média: metade das rodas entrava no meio-fio, metade flutuava). Em rampa
            // lisa os 4 pontos estão no plano e nada muda; as rodas de baixo ficam penduradas (não entram em nada).
            float sobe = 0f;
            for (int i = 0; i < n; i++) { float d = Vector3.Dot(pts[i] - media, normal); if (d <= APOIO_SOBE_MAX) sobe = Mathf.Max(sobe, d); }
            media += normal * sobe;
            }
            var f = Vector3.ProjectOnPlane(rot * Vector3.forward, normal).normalized;   // frente no plano do chão
            if (f.sqrMagnitude < 0.5f) f = rot * Vector3.forward;
            comCaimento = Quaternion.LookRotation(f, normal);
            noChao = media + normal * AlturaOrigem;
            return tocando;
        }

        /// <summary>
        /// P01 24/11/2026: apoio do shape rígido. Altura de cada roda (na vertical) → eixo da frente e de trás apoiam na roda MAIS
        /// ALTA de cada um (o truck pivota), arfagem = diferença entre os eixos, rolagem = diferença entre os lados. Depois o baixo do
        /// shape (3 cm acima do plano das rodas; nose/tail com o kick de 20° a partir de 5 cm além dos eixos) é sondado em 13 pontos
        /// da linha do meio: se o chão passa acima dele (quina de degrau, borda do bowl, lábio) até APOIO_SOBE_MAX, o shape sobe e
        /// apoia nela. Usa pts[] da chamada (as 4 rodas na ordem de PosRodas). Devolve o ponto médio das rodas no plano e a normal.
        /// </summary>
        bool ApoioRigido(Vector3 p, Quaternion rot, ref Vector3 media, ref Vector3 normal)
        {
            var up = rot * Vector3.up; var fw = rot * Vector3.forward; var rt = rot * Vector3.right;
            float zc = CentroRodas.z, xc = CentroRodas.x;
            // 01/12/2026 (bug do meio-fio): TRIPÉ / rolagem por eixo. Antes a rolagem era a diferença entre a roda mais alta de cada LADO
            // sobre a bitola (13,6 cm): uma roda só no meio-fio de 10–20 cm inclinava o shape 36–56° e o corpo inteiro ia junto (o
            // skatista "deitava" por 1–3 quadros). Agora cada truck tem a rolagem do seu par de rodas, a do shape é a média dos dois e,
            // em chão de degrau (normais das rodas quase verticais), fica a no máximo ROLAGEM_MAX da rolagem da própria superfície (em
            // rampa/bank de verdade a superfície já inclina e nada muda). Cada eixo apoia na roda que segura com essa rolagem; a outra
            // pode ficar no ar (o shape descansa em três rodas, como um rígido de verdade).
            float hFE = float.MinValue, hFD = float.MinValue, hRE = float.MinValue, hRD = float.MinValue, zF = 0f, zR = 0f, xE = 0f, xD = 0f; int nF = 0, nR = 0, nE = 0, nD = 0;
            var nMed = Vector3.zero;
            for (int i = 0; i < PosRodas.Length; i++)
            {
                var pr = PosRodas[i]; float h = Vector3.Dot(pts[i] - p, up); bool dir = pr.x >= xc;
                if (pr.z >= zc) { if (dir) hFD = Mathf.Max(hFD, h); else hFE = Mathf.Max(hFE, h); zF += pr.z; nF++; }
                else { if (dir) hRD = Mathf.Max(hRD, h); else hRE = Mathf.Max(hRE, h); zR += pr.z; nR++; }
                if (dir) { xD += pr.x; nD++; } else { xE += pr.x; nE++; }
                nMed += nms[i];
            }
            if (nF == 0 || nR == 0 || nE == 0 || nD == 0) return false;
            if (hFE == float.MinValue || hFD == float.MinValue || hRE == float.MinValue || hRD == float.MinValue) return false;
            zF /= nF; zR /= nR; xD /= nD; xE /= nE;
            float bitola = Mathf.Max(0.05f, xD - xE);
            float sx = 0.5f * ((hFD - hFE) + (hRD - hRE)) / bitola;                               // média da rolagem dos dois trucks
            nMed = nMed.sqrMagnitude > 1e-6f ? nMed.normalized : up;
            float nUp = Vector3.Dot(nMed, up);
            float sxSup = nUp > 0.2f ? -Vector3.Dot(nMed, rt) / nUp : 0f;                          // rolagem da própria superfície (normais)
            float limRol = Mathf.Tan(ROLAGEM_MAX * Mathf.Deg2Rad);
            sx = Mathf.Clamp(sx, sxSup - limRol, sxSup + limRol);
            sx = Mathf.Clamp(sx, -3.7f, 3.7f);                                                    // até ~75°
            // altura de cada eixo no centro (x = xc): a menor que deixa as rodas dele em cima do chão com a rolagem do shape
            float hF = Mathf.Max(hFE - sx * (xE - xc), hFD - sx * (xD - xc)), hR = Mathf.Max(hRE - sx * (xE - xc), hRD - sx * (xD - xc));
            float sz = (hF - hR) / Mathf.Max(0.05f, zF - zR);
            sz = Mathf.Clamp(sz, -3.7f, 3.7f);                                                    // até ~75°
            float hc = 0.5f * (hF + hR) + sz * (zc - 0.5f * (zF + zR));                            // altura do plano no centro das rodas
            // rodas acima do plano (rolagem por máximos) entram no apoio
            float sobe = 0f;
            for (int i = 0; i < PosRodas.Length; i++)
            {
                var pr = PosRodas[i]; float d = Vector3.Dot(pts[i] - p, up) - (hc + sx * (pr.x - xc) + sz * (pr.z - zc));
                if (d > 0f && d <= APOIO_SOBE_MAX) sobe = Mathf.Max(sobe, d);
            }
            // baixo do shape na linha do meio (com o kick do nose/tail)
            float meioE = 0.5f * (zF - zR);
            for (int lado = -1; lado <= 1; lado++)
            for (int k = -6; k <= 6; k++)
            {
                float z = zc + k * (meioE + 0.2f) / 6f, alem = Mathf.Max(0f, Mathf.Abs(z - zc) - meioE - 0.05f);
                var q = p + rt * (xc + lado * 0.08f) + fw * z;
                var hs = Physics.RaycastAll(q + up * 0.6f, -up, 1.6f, ChaoMundo.Mascara, QueryTriggerInteraction.Ignore);
                float melhor = float.MaxValue, hq = float.NaN;
                foreach (var h in hs)
                {
                    if (h.collider.GetComponentInParent<Skateboard>() != null || h.collider.GetComponentInParent<Jogador>() != null) continue;
                    if (h.distance < melhor) { melhor = h.distance; hq = Vector3.Dot(h.point - p, up); }
                }
                if (float.IsNaN(hq)) continue;
                float baixo = hc + sz * (z - zc) + sobe + 0.03f + alem * 0.364f;
                float falta = hq - baixo;
                if (falta > 0f && falta + sobe <= APOIO_SOBE_MAX) sobe += falta;
            }
            normal = (up - rt * sx - fw * sz).normalized;
            // P01 24/11 (2ª passada): o ponto de baixo REAL de cada roda (shape já inclinado) não pode ficar abaixo do chão na vertical
            {
                var mediaT = p + rt * xc + fw * zc + up * (hc + sobe);
                var fT = Vector3.ProjectOnPlane(fw, normal); var qT = fT.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(fT.normalized, normal) : rot;
                float maisSobe = 0f;
                foreach (var pr in PosRodas)
                {
                    var w = mediaT + qT * new Vector3(pr.x - xc, pr.y, pr.z - zc);
                    var hs2 = Physics.RaycastAll(w + up * 0.3f, -up, 0.6f, ChaoMundo.Mascara, QueryTriggerInteraction.Ignore);
                    float melhor2 = float.MaxValue, yq = float.NaN;
                    foreach (var h in hs2)
                    {
                        if (h.collider.GetComponentInParent<Skateboard>() != null || h.collider.GetComponentInParent<Jogador>() != null) continue;
                        if (h.distance < melhor2) { melhor2 = h.distance; yq = Vector3.Dot(h.point - w, up); }
                    }
                    if (!float.IsNaN(yq) && yq > maisSobe && yq <= 0.05f) maisSobe = yq;
                }
                sobe += maisSobe;
            }
            media = p + rt * xc + fw * zc + up * (hc + sobe);
            return true;
        }

        /// <summary>Altura do chão (y) e normal num ponto, ignorando o próprio skate e o jogador; false se não há chão.</summary>
        public static bool Chao(Vector3 q, out float y, out Vector3 normal)
        {
            y = q.y; normal = Vector3.up;
            var hs = Physics.RaycastAll(q + Vector3.up * 0.6f, Vector3.down, 1.6f, ChaoMundo.Mascara, QueryTriggerInteraction.Ignore);
            float melhor = float.MinValue; bool ok = false;
            foreach (var h in hs)
            {
                if (h.collider.GetComponentInParent<Skateboard>() != null || h.collider.GetComponentInParent<Jogador>() != null) continue;
                if (h.point.y > melhor) { melhor = h.point.y; normal = h.normal; ok = true; }
            }
            if (ok) y = melhor; return ok;
        }

        /// <summary>
        /// 01/12/2026 (bug 3, "obstáculo invisível" na orla): igual ao <see cref="Chao(Vector3, out float, out Vector3)"/>, mas o que
        /// estiver mais de <paramref name="acimaMax"/> m acima de q.y (a última amostra de chão de quem sonda) NÃO conta como chão:
        /// devolve o mais alto abaixo disso em y/normal/col e o mais alto ignorado em yAcima/colAcima (NaN/null = nenhum), para quem
        /// sonda decidir se é parede de verdade. Antes qualquer coisa até 0,6 m acima virava degrau ou parede.
        /// </summary>
        static readonly RaycastHit[] hitsAte = new RaycastHit[16];
        public static bool ChaoAte(Vector3 q, float acimaMax, out float y, out Vector3 normal, out Collider col, out float yAcima, out Collider colAcima)
        {
            y = q.y; normal = Vector3.up; col = null; yAcima = float.NaN; colAcima = null;
            // sem alocar (a sonda do degrau chama isto até ~120 vezes por quadro; a build é WebGL)
            int k = Physics.RaycastNonAlloc(q + Vector3.up * 0.6f, Vector3.down, hitsAte, 1.6f, ChaoMundo.Mascara, QueryTriggerInteraction.Ignore);
            float melhor = float.MinValue, melhorAcima = float.MinValue; bool ok = false;
            for (int i = 0; i < k; i++)
            {
                var h = hitsAte[i];
                if (h.collider == null || h.collider.GetComponentInParent<Skateboard>() != null || h.collider.GetComponentInParent<Jogador>() != null) continue;
                if (h.point.y > q.y + acimaMax) { if (h.point.y > melhorAcima) { melhorAcima = h.point.y; colAcima = h.collider; } continue; }
                if (h.point.y > melhor) { melhor = h.point.y; normal = h.normal; col = h.collider; ok = true; }
            }
            if (ok) y = melhor;
            if (colAcima != null) yAcima = melhorAcima;
            return ok;
        }

        /// <summary>Gira as rodas (rad acumulado = distância / raio). Eixo = X do skate (os pais das rodas não têm giro).</summary>
        public void Girar(float rad)
        {
            foreach (var r in rodas) r.t.localRotation = Quaternion.AngleAxis(rad * Mathf.Rad2Deg, r.eixo) * r.rot;   // eixo = lado do skate no espaço do pai
        }

        /// <summary>Montar: sem colisor (o jogador vai em cima). Ao descer o colisor só volta quando o jogador se afasta.</summary>
        public void Montar(bool m)
        {
            Montado = m;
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
            if (j == null || d.magnitude > 1.0f) { col.enabled = true; religar = false; }
        }

        /// <summary>Estaciona assentado no chão de verdade embaixo das 4 rodas, na direção dada.</summary>
        public void Estacionar(Vector3 pos, float yaw)
        {
            NoChao(pos, Tri.Rot(yaw), out var p, out var rc, out _);
            transform.SetPositionAndRotation(p, rc);
        }
    }
}
