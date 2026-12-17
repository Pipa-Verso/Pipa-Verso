using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.Mundo
{
    /// <summary>
    /// Muro invisível em volta da Reelo City (06/12/2026, item 10 do Eduardo: "colocar um muro invisível gigante em volta da cidade pra
    /// não acontecer de nenhum jogador ir até os limites do mapa e acabar caindo do mapa").
    /// <para>Paredes: só <see cref="BoxCollider"/> (nenhum renderizador), uma por trecho de até <c>comprimentoMaxParede</c> m ao longo do
    /// contorno do chão jogável (Resources/muro_cidade.json), deslocado <c>folga</c> m para dentro da borda do chão; a face de dentro fica
    /// na linha e a espessura vai para fora (ainda em cima do chão). Ficam num objeto próprio da cena da cidade, criado pelo jogo a cada
    /// carga da ReeloCity (<see cref="CargaCidade.Sempre"/>), independente das cenas de setor do streaming.</para>
    /// <para>Camada: <see cref="Tri.CamadaPanorama"/> (padrão do json). Ela colide com Jogador (CharacterController, também na bike e no
    /// skate), Moradores e Default (carros), mas fica FORA de <see cref="Tri.MascaraCenario"/> e de <see cref="Tri.MascaraCamera"/>: a
    /// câmera não bate nela, os raios de chão/escalada/rodas não a tomam por chão nem por muro escalável. A física da pipa (Pipa × Panorama)
    /// é desligada aqui quando <c>ignorarPipa</c>.</para>
    /// <para>Rede de segurança: se o jogador (ou o veículo em que está) fica abaixo de <c>limiteY</c> ou fora do contorno, volta para o
    /// último ponto seguro registrado (no chão, longe da borda, fora de interior), com a linha <c>[Muro] resgate</c> no log.</para>
    /// </summary>
    public class MuroInvisivelCidade : MonoBehaviour
    {
        /// <summary>Ponto do contorno no plano x/z (m, mundo).</summary>
        [System.Serializable]
        public class Ponto { public float x, z; }

        /// <summary>Ajustes lidos de Resources/muro_cidade.json (valores abaixo = padrão se o json faltar um campo).</summary>
        [System.Serializable]
        public class Ajustes
        {
            public bool ligado = true;
            /// <summary>Borda do chão jogável (polígono, qualquer sentido).</summary>
            public Ponto[] contorno = new Ponto[0];
            /// <summary>m para dentro da borda onde fica a face interna do muro.</summary>
            public float folga = 12f;
            /// <summary>Espessura de cada parede (m), para fora da linha.</summary>
            public float espessura = 10f;
            public float comprimentoMaxParede = 200f;
            /// <summary>y do pé e do topo das paredes (mundo).</summary>
            public float alturaBase = -60f, alturaTopo = 300f;
            /// <summary>Camada das paredes (11 = Panorama).</summary>
            public int camada = Tri.CamadaPanorama;
            public bool ignorarPipa = true;
            /// <summary>Abaixo deste y o jogador é resgatado.</summary>
            public float limiteY = -30f;
            /// <summary>m além da linha do muro (para fora) que já contam como "fora do contorno".</summary>
            public float margemForaContorno = 1f;
            /// <summary>s entre registros do ponto seguro.</summary>
            public float intervaloRegistro = 0.5f;
            /// <summary>Distância máxima (m) do pé ao chão medido para o ponto valer como seguro.</summary>
            public float toleranciaChao = 1.2f;
            /// <summary>Ponto seguro só a esta distância (m) da linha do muro, para dentro.</summary>
            public float distanciaMinBorda = 6f;
            public float esperaEntreResgates = 2f;
            /// <summary>Ponto de reserva (x, z) se ainda não houver ponto seguro registrado.</summary>
            public float reservaX, reservaZ;
        }

        /// <summary>Instância da carga atual da cidade (null fora da cidade).</summary>
        public static MuroInvisivelCidade Instancia { get; private set; }
        /// <summary>Quantas paredes e o perímetro da linha do muro (m) — prova/teste.</summary>
        public static int Paredes { get; private set; }
        public static float Perimetro { get; private set; }
        /// <summary>Resgates feitos nesta carga (teste).</summary>
        public static int Resgates { get; private set; }

        Ajustes aj;
        Vector2[] linha;               // contorno já deslocado para dentro (linha da face interna do muro)

        // 06/12/2026: uma vez em CADA carga da ReeloCity (menu → cidade, recarga), sem duplicar — ver CargaCidade
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Criar() => CargaCidade.Sempre("MuroInvisivelCidade.Criar", CriarNaCarga);

        static void CriarNaCarga()
        {
            if (!CargaCidade.NaCidade) return;
            var a = Ler();
            if (a == null || !a.ligado || a.contorno == null || a.contorno.Length < 3)
            {
                Debug.LogWarning("[Muro] desligado ou sem contorno em Resources/muro_cidade.json");
                return;
            }
            var go = new GameObject("MuroInvisivelCidade");
            go.AddComponent<MuroInvisivelCidade>().Montar(a);
        }

        /// <summary>Lê Resources/muro_cidade.json (null se faltar).</summary>
        public static Ajustes Ler()
        {
            var ta = Resources.Load<TextAsset>("muro_cidade");
            if (ta == null) return null;
            var a = JsonUtility.FromJson<Ajustes>(ta.text);
            Resources.UnloadAsset(ta);
            return a;
        }

        void OnDestroy() { if (Instancia == this) Instancia = null; }

        /// <summary>Cria as paredes pelo contorno de <paramref name="a"/>.</summary>
        public void Montar(Ajustes a)
        {
            Instancia = this; aj = a; Resgates = 0;
            linha = Deslocar(a.contorno, a.folga);
            int camada = Mathf.Clamp(a.camada, 0, 31);
            if (a.ignorarPipa) Physics.IgnoreLayerCollision(camada, Tri.CamadaPipa, true);
            Physics.IgnoreLayerCollision(camada, Tri.CamadaSoCamera, true);
            gameObject.layer = camada;

            float sinal = Area(linha) > 0f ? -1f : 1f;   // anti-horário: dentro fica à esquerda, fora = -esquerda
            float alt = Mathf.Max(1f, a.alturaTopo - a.alturaBase), yMeio = (a.alturaTopo + a.alturaBase) * 0.5f;
            float esp = Mathf.Max(0.5f, a.espessura), maxL = Mathf.Max(10f, a.comprimentoMaxParede);
            int n = 0; float per = 0f;
            for (int i = 0; i < linha.Length; i++)
            {
                Vector2 p0 = linha[i], p1 = linha[(i + 1) % linha.Length];
                Vector2 d = p1 - p0; float L = d.magnitude; if (L < 0.01f) continue;
                per += L; d /= L;
                Vector2 fora = new Vector2(-d.y, d.x) * sinal;
                int partes = Mathf.CeilToInt(L / maxL);
                float lp = L / partes;
                float yaw = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg;   // eixo z local ao longo do trecho
                for (int k = 0; k < partes; k++)
                {
                    // cada pedaço passa esp/2 das pontas: a quina fica fechada (sem fresta onde dois trechos se encontram)
                    Vector2 c = p0 + d * (lp * (k + 0.5f)) + fora * (esp * 0.5f);
                    var w = new GameObject($"Muro_{i}_{k}");
                    w.layer = camada;
                    w.transform.SetParent(transform, false);
                    w.transform.SetPositionAndRotation(new Vector3(c.x, yMeio, c.y), Quaternion.Euler(0f, yaw, 0f));
                    var bc = w.AddComponent<BoxCollider>();
                    bc.size = new Vector3(esp, alt, lp + esp);
                    n++;
                }
            }
            Paredes = n; Perimetro = per;
            Debug.Log($"[Muro] paredes={n} perimetro={per:F0}m vertices={linha.Length} folga={a.folga:F1}m espessura={esp:F1}m " +
                      $"y={a.alturaBase:F0}..{a.alturaTopo:F0} camada={camada} pipa={(a.ignorarPipa ? "atravessa" : "colide")}");
        }

        // ------------------------------------------------------------------ rede de segurança

        /// <summary>
        /// Carro que o jogador dirige agora (gancho para o script de entrar/sair do carro: pôr ao entrar, null ao sair).
        /// Sem ele, vale o <see cref="GTA4.CarroDirigivel"/> acima do jogador na hierarquia ou o que está com <c>lerTeclado</c>
        /// ligado (hoje é o único jeito de o jogador dirigir: GTA4/Veiculos/CarroDirigivel.cs:42 e :138).
        /// </summary>
        public static GTA4.CarroDirigivel CarroDoJogador;

        /// <summary>Um corpo vigiado (o jogador a pé/bike/skate, ou o carro dele) e o último ponto seguro dele.</summary>
        sealed class Vigiado { public Vector3 seguro; public bool tem; public float proxRegistro, proxResgate; }
        readonly Vigiado vPe = new Vigiado(), vCarro = new Vigiado();
        GTA4.CarroDirigivel carroVisto; float proxBuscaCarro;

        void Update()
        {
            var j = Jogador.Atual; if (j == null || aj == null) return;
            if (CameraInterior.Ativo) return;                    // interior: posição própria, não vale nem resgata
            var carro = CarroAtual(j);
            if (carro != null)
            {
                if (carro != carroVisto) { carroVisto = carro; vCarro.tem = false; }
                Vigiar(carro.transform, carro.GetComponent<Rigidbody>(), vCarro, j);
                // dirigindo pelo teclado de teste o jogador fica fora do carro: ele também continua vigiado (a pé)
                if (!j.transform.IsChildOf(carro.transform)) Vigiar(j.transform, null, vPe, j);
            }
            else Vigiar(j.transform, null, vPe, j);
        }

        /// <summary>
        /// Carro dirigido pelo jogador: <see cref="CarroDoJogador"/>; senão o CarroDirigivel acima dele; senão (a cada 1 s) o
        /// CarroDirigivel ativo com lerTeclado. A bike e o skate NÃO são carro: movem o próprio CharacterController do Jogador
        /// (Pedalar.cs:155 pega o cc do Jogador e :646 faz cc.Move; Skate.cs:508 e :811 idem) e são vigiados como "a pé".
        /// </summary>
        GTA4.CarroDirigivel CarroAtual(Jogador j)
        {
            if (CarroDoJogador != null && CarroDoJogador.isActiveAndEnabled) return CarroDoJogador;
            var pai = j.GetComponentInParent<GTA4.CarroDirigivel>();
            if (pai != null) return pai;
            if (Time.time >= proxBuscaCarro)
            {
                proxBuscaCarro = Time.time + 1f;
                carroVisto = null;
                foreach (var c in FindObjectsByType<GTA4.CarroDirigivel>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                    if (c.lerTeclado) { carroVisto = c; break; }
                if (carroVisto == null) vCarro.tem = false;
                return carroVisto;
            }
            return carroVisto != null && carroVisto.isActiveAndEnabled && carroVisto.lerTeclado ? carroVisto : null;
        }

        void Vigiar(Transform t, Rigidbody rb, Vigiado v, Jogador j)
        {
            Vector3 p = rb != null ? rb.position : t.position;
            bool abaixo = p.y < aj.limiteY;
            bool fora = !Dentro(p, -aj.margemForaContorno);
            if ((abaixo || fora) && Time.time >= v.proxResgate) { Resgatar(j, t, rb, v, p, abaixo ? "abaixo do chão" : "fora do contorno"); return; }
            if (Time.time < v.proxRegistro) return;
            v.proxRegistro = Time.time + Mathf.Max(0.1f, aj.intervaloRegistro);
            if (StreamingSetores.Segurando || abaixo || !Dentro(p, aj.distanciaMinBorda)) return;
            // chão embaixo, ignorando o próprio corpo (ChaoMundo.Medir pula colisores filhos de t: carroceria e rodas do carro)
            float tol = rb != null ? aj.toleranciaChao + 1.5f : aj.toleranciaChao;   // pivô do carro fica acima do chão (suspensão)
            if (!ChaoMundo.Medir(p, t, out float yChao) || Mathf.Abs(p.y - yChao) > tol) return;
            v.seguro = new Vector3(p.x, yChao, p.z); v.tem = true;
        }

        void Resgatar(Jogador j, Transform t, Rigidbody rb, Vigiado v, Vector3 de, string motivo)
        {
            v.proxResgate = Time.time + Mathf.Max(0.2f, aj.esperaEntreResgates);
            Vector3 para;
            if (v.tem) para = v.seguro;
            else if (rb != null && vPe.tem) para = vPe.seguro;   // carro sem registro ainda: último ponto do jogador
            else
            {
                para = new Vector3(aj.reservaX, aj.alturaTopo, aj.reservaZ);
                if (Physics.Raycast(para, Vector3.down, out var h, aj.alturaTopo - aj.alturaBase, ChaoMundo.Mascara, QueryTriggerInteraction.Ignore)) para = h.point;
                else para.y = 0f;
            }
            if (rb == null)
            {
                para += Vector3.up * 0.05f;
                var cc = j.cc;
                bool on = cc != null && cc.enabled;
                if (cc != null) cc.enabled = false;
                // o pivô do Jogador é o pé (Jogador.cs:570, cc.center = CENTRO_AOS_PES acima dele): o ponto guarda o y do chão
                t.position = para;
                if (cc != null) cc.enabled = on;
            }
            else
            {
                para += Vector3.up * 1f;
                var rot = Quaternion.Euler(0f, rb.rotation.eulerAngles.y, 0f);   // mantém o rumo, sem inclinação/capotado
                if (!rb.isKinematic) { rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero; }
                rb.position = para; rb.rotation = rot;
                t.SetPositionAndRotation(para, rot);
            }
            Physics.SyncTransforms();
            Resgates++;
            Debug.Log($"[Muro] resgate de ({de.x:F1}, {de.y:F1}, {de.z:F1}) para ({para.x:F1}, {para.y:F1}, {para.z:F1}) motivo={motivo} " +
                      $"{(rb == null ? "a pé" : "veículo " + t.name)} pontoSeguro={(v.tem ? "sim" : "reserva")}");
        }

        // ------------------------------------------------------------------ geometria (estática para teste)

        /// <summary>
        /// true se (x, z) de <paramref name="p"/> está dentro da linha do muro e a pelo menos <paramref name="margem"/> m dela
        /// (margem negativa = aceita até |margem| m para fora).
        /// </summary>
        public bool Dentro(Vector3 p, float margem) => DentroDe(linha, new Vector2(p.x, p.z), margem);

        /// <summary>Ponto dentro do polígono <paramref name="poli"/> com <paramref name="margem"/> m da borda (negativa = folga para fora).</summary>
        public static bool DentroDe(Vector2[] poli, Vector2 q, float margem)
        {
            if (poli == null || poli.Length < 3) return true;
            bool dentro = false;
            for (int i = 0, k = poli.Length - 1; i < poli.Length; k = i++)
            {
                Vector2 a = poli[i], b = poli[k];
                if ((a.y > q.y) != (b.y > q.y) && q.x < (b.x - a.x) * (q.y - a.y) / (b.y - a.y) + a.x) dentro = !dentro;
            }
            float d = DistanciaBorda(poli, q);
            return margem >= 0f ? dentro && d >= margem : dentro || d <= -margem;
        }

        /// <summary>Menor distância de <paramref name="q"/> aos lados do polígono (m).</summary>
        public static float DistanciaBorda(Vector2[] poli, Vector2 q)
        {
            float m = float.MaxValue;
            for (int i = 0; i < poli.Length; i++)
            {
                Vector2 a = poli[i], b = poli[(i + 1) % poli.Length], ab = b - a;
                float t = ab.sqrMagnitude > 1e-6f ? Mathf.Clamp01(Vector2.Dot(q - a, ab) / ab.sqrMagnitude) : 0f;
                m = Mathf.Min(m, Vector2.Distance(q, a + ab * t));
            }
            return m;
        }

        /// <summary>Área com sinal (positiva = anti-horário no plano x/z).</summary>
        public static float Area(Vector2[] p)
        {
            float s = 0f;
            for (int i = 0; i < p.Length; i++) { var a = p[i]; var b = p[(i + 1) % p.Length]; s += a.x * b.y - b.x * a.y; }
            return s * 0.5f;
        }

        /// <summary>Contorno deslocado <paramref name="folga"/> m para dentro (cada lado paralelo ao original, quinas pela interseção).</summary>
        public static Vector2[] Deslocar(Ponto[] c, float folga)
        {
            int n = c.Length; var p = new Vector2[n];
            for (int i = 0; i < n; i++) p[i] = new Vector2(c[i].x, c[i].z);
            float sinal = Area(p) > 0f ? 1f : -1f;   // anti-horário: dentro = esquerda
            var r = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                Vector2 a = p[(i - 1 + n) % n], b = p[i], cc = p[(i + 1) % n];
                Vector2 d0 = (b - a).normalized, d1 = (cc - b).normalized;
                Vector2 n0 = new Vector2(-d0.y, d0.x) * sinal, n1 = new Vector2(-d1.y, d1.x) * sinal;
                Vector2 bis = n0 + n1; float cos = Vector2.Dot(bis.normalized, n0);
                r[i] = bis.sqrMagnitude < 1e-6f || cos < 0.2f ? b + n0 * folga : b + bis.normalized * (folga / cos);
            }
            return r;
        }
    }
}
