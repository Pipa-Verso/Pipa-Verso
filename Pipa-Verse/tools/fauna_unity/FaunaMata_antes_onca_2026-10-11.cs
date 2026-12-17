using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace PipaVerse
{
    /// <summary>
    /// Bichos da mata (09/10/2026): capivara, quati, tatu e gambá — animações aprovadas no Blender (fauna_brasileira.blend,
    /// exportadas pela pipa-verse-ef). De dia vivem na mata (bosque do Parque e margens do lago); à noite aparecem mais deles,
    /// também pelas ruas da cidade (Eduardo: "os animais da floresta também precisam estar mais na cidade à noite").
    /// Nascem e somem sempre fora da vista da câmera.
    /// </summary>
    public class FaunaMata : MonoBehaviour
    {
        public struct Especie { public string nome, extra; public float vAndar; public int dia, noiteMata, noiteCidade; public bool deita, lago; public float escMin, escMax; }

        // velocidade do andar aprovado (m/s, escala 1) — medida no Blender (pipa-verse-ef)
        static readonly Especie[] ESPECIES =
        {
            new Especie { nome = "Capivara", extra = "Comer",   vAndar = 0.264f, dia = 6, noiteMata = 4, noiteCidade = 4, deita = true, lago = true, escMin = 0.95f, escMax = 1.08f },
            new Especie { nome = "Quati",    extra = "Fucar",   vAndar = 0.24f,  dia = 6, noiteMata = 3, noiteCidade = 6, escMin = 0.92f, escMax = 1.06f },
            new Especie { nome = "Tatu",     extra = "Cavar",   vAndar = 0.096f, dia = 2, noiteMata = 4, noiteCidade = 5, escMin = 0.92f, escMax = 1.08f },
            new Especie { nome = "Gamba",    extra = "Cheirar", vAndar = 0.112f, dia = 1, noiteMata = 4, noiteCidade = 8, escMin = 0.92f, escMax = 1.08f },
        };

        // mata: bosque do Parque e margens do lago (centros e meias-medidas lidos da cena em 09/10)
        static readonly Bounds BOSQUE = new Bounds(new Vector3(700f, 0f, 350f), new Vector3(150f, 40f, 200f));
        static readonly Vector3 LAGO = new Vector3(-95f, 0f, -236f);
        const float RAIO_LAGO_MIN = 95f, RAIO_LAGO_MAX = 150f;

        class Vivo { public GameObject go; public int esp; public bool cidade, noite; }
        readonly List<Vivo> vivos = new List<Vivo>();
        readonly System.Random rnd = new System.Random(7711);
        Transform raiz; float proximo;
        public static int Total;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Criar()
        {
            if (SceneManager.GetActiveScene().name != "ReeloCity") return;
            new GameObject("FaunaMata").AddComponent<FaunaMata>();
        }

        void Start() { raiz = new GameObject("BichosDaMata").transform; }

        void Update()
        {
            if (Time.time < proximo) return;
            proximo = Time.time + 0.5f;
            var cam = Camera.main;
            if (cam == null) return;
            float noite = Mathf.InverseLerp(0.3f, 1f, CicloDiaNoite.Noite);
            vivos.RemoveAll(v => v.go == null);
            for (int e = 0; e < ESPECIES.Length; e++)
            {
                var s = ESPECIES[e];
                Ajustar(cam, e, false, false, s.dia);                                         // os de sempre, na mata
                Ajustar(cam, e, false, true, Mathf.RoundToInt(s.noiteMata * noite));           // a mais na mata à noite
                Ajustar(cam, e, true, true, Mathf.RoundToInt(s.noiteCidade * noite));          // na cidade à noite
            }
            Total = vivos.Count;
        }

        static bool ForaDaVista(Camera cam, Vector3 p)
        {
            var d = p - cam.transform.position;
            if (d.sqrMagnitude < 25f * 25f) return false;
            if (d.sqrMagnitude > 90f * 90f) return true;
            var v = cam.WorldToViewportPoint(p);
            return v.z < 0f || v.x < -0.15f || v.x > 1.15f || v.y < -0.2f || v.y > 1.2f;
        }

        void Ajustar(Camera cam, int esp, bool cidade, bool noite, int alvo)
        {
            int n = 0; foreach (var v in vivos) if (v.esp == esp && v.cidade == cidade && v.noite == noite) n++;
            if (n > alvo)
            {
                for (int i = vivos.Count - 1; i >= 0 && n > alvo; i--)
                {
                    var v = vivos[i];
                    if (v.esp != esp || v.cidade != cidade || v.noite != noite || !ForaDaVista(cam, v.go.transform.position)) continue;
                    Destroy(v.go); vivos.RemoveAt(i); n--;
                }
                return;
            }
            for (int t = 0; t < 6 && n < alvo; t++)
            {
                if (!Ponto(esp, cidade, out var p) || !ForaDaVista(cam, p)) continue;
                var go = Nascer(esp, p, cidade);
                if (go == null) return;
                vivos.Add(new Vivo { go = go, esp = esp, cidade = cidade, noite = noite }); n++;
            }
        }

        bool Ponto(int esp, bool cidade, out Vector3 p)
        {
            p = default;
            if (cidade)
            {
                var pr = AnimaisCidade.pontosRua;
                if (pr.Count < 10) return false;
                p = pr[rnd.Next(pr.Count)]; return true;
            }
            Vector3 q;
            if (ESPECIES[esp].lago || (rnd.NextDouble() < 0.3))
            {
                float a = (float)rnd.NextDouble() * Mathf.PI * 2f, r = Mathf.Lerp(RAIO_LAGO_MIN, RAIO_LAGO_MAX, (float)rnd.NextDouble());
                q = LAGO + new Vector3(Mathf.Cos(a) * r, 5f, Mathf.Sin(a) * r);
            }
            else q = new Vector3(BOSQUE.min.x + (float)rnd.NextDouble() * BOSQUE.size.x, 5f, BOSQUE.min.z + (float)rnd.NextDouble() * BOSQUE.size.z);
            if (!NavMesh.SamplePosition(q, out var hit, 12f, NavMesh.AllAreas)) return false;
            p = hit.position; return true;
        }

        GameObject Nascer(int esp, Vector3 p, bool cidade)
        {
            var s = ESPECIES[esp];
            var pf = Resources.Load<GameObject>("Animais/Mata/" + s.nome);
            if (pf == null) return null;
            var go = Instantiate(pf, p, Quaternion.Euler(0f, (float)rnd.NextDouble() * 360f, 0f), raiz);
            go.name = s.nome + (cidade ? "_cidade" : "_mata");
            float esc = Mathf.Lerp(s.escMin, s.escMax, (float)rnd.NextDouble());
            go.transform.localScale = Vector3.one * esc;
            go.AddComponent<BichoMata>().Configurar(s, esc, p, cidade ? 18f : 26f, rnd.Next());
            return go;
        }
    }

    /// <summary>
    /// Um bicho da mata: anda pelo NavMesh em volta de casa (a animação acompanha a velocidade real, sem o pé escorregar), para,
    /// faz o gesto dele (comer/fuçar/cavar/cheirar), a capivara às vezes deita; se o jogador chega perto (&lt; 4 m) foge depressa.
    /// </summary>
    public class BichoMata : MonoBehaviour
    {
        enum Fase { Parado, Andando, Extra, Deitando, Deitado, Levantando, Fugindo }
        FaunaMata.Especie esp; float esc, raio; Vector3 casa; System.Random rnd;
        Animator anim; NavMeshAgent ag; Transform jogador;
        Fase fase; float fim; string tocando;

        float Rand(float a, float b) => a + (float)rnd.NextDouble() * (b - a);

        public void Configurar(FaunaMata.Especie e, float escala, Vector3 casa_, float raio_, int semente)
        {
            esp = e; esc = escala; casa = casa_; raio = raio_; rnd = new System.Random(semente);
            anim = GetComponentInChildren<Animator>();
            ag = gameObject.AddComponent<NavMeshAgent>();
            ag.radius = 0.12f * esc; ag.height = 0.4f * esc; ag.baseOffset = 0f; ag.angularSpeed = 240f; ag.acceleration = 3f;
            ag.autoBraking = true; ag.stoppingDistance = 0.1f; ag.obstacleAvoidanceType = ObstacleAvoidanceType.LowQualityObstacleAvoidance;
            var j = FindFirstObjectByType<Jogador>(); if (j != null) jogador = j.transform;
            Tocar("Parado", 0f, Rand(0f, 1f)); Entrar(Fase.Parado);
        }

        void Tocar(string clip, float trans, float inicio = 0f)
        {
            if (anim == null || tocando == clip) return;
            tocando = clip;
            if (trans <= 0f) anim.Play(clip, 0, inicio); else anim.CrossFadeInFixedTime(clip, trans, 0, 0f);
        }

        void Entrar(Fase f)
        {
            fase = f;
            switch (f)
            {
                case Fase.Parado: ag.isStopped = true; Tocar("Parado", 0.25f); anim.speed = 1f; fim = Time.time + Rand(3f, 9f); break;
                case Fase.Andando:
                    {
                        var q = casa + Quaternion.Euler(0f, Rand(0f, 360f), 0f) * Vector3.forward * Rand(raio * 0.2f, raio);
                        if (!NavMesh.SamplePosition(q, out var h, 4f, NavMesh.AllAreas)) { Entrar(Fase.Parado); return; }
                        ag.speed = esp.vAndar * esc; ag.isStopped = false; ag.SetDestination(h.position);
                        Tocar("Andar", 0.2f); fim = Time.time + 40f; break;
                    }
                case Fase.Extra: ag.isStopped = true; Tocar(esp.extra, 0.2f); anim.speed = 1f; fim = Time.time + 4.2f; break;      // 96 q a 24 fps
                case Fase.Deitando: ag.isStopped = true; Tocar("Deitar", 0.15f); anim.speed = 1f; fim = Time.time + 40f / 24f; break;
                case Fase.Deitado: tocando = "Deitado"; fim = Time.time + Rand(15f, 40f); break;                                    // o Animator passa sozinho para Deitado
                case Fase.Levantando: Tocar("Levantar", 0.1f); anim.speed = 1.4f; fim = Time.time + 40f / 24f / 1.4f; break;
                case Fase.Fugindo:
                    {
                        var longe = transform.position + (transform.position - jogador.position).normalized * 10f;
                        if (!NavMesh.SamplePosition(longe, out var h, 5f, NavMesh.AllAreas)) h.position = transform.position;
                        ag.speed = esp.vAndar * esc * 3f; ag.isStopped = false; ag.SetDestination(h.position);
                        Tocar("Andar", 0.1f); fim = Time.time + 6f; break;
                    }
            }
        }

        void Update()
        {
            if (anim == null || ag == null || !ag.isOnNavMesh) return;
            // a passada acompanha a velocidade real do corpo
            if (fase == Fase.Andando || fase == Fase.Fugindo) anim.speed = Mathf.Clamp(ag.velocity.magnitude / Mathf.Max(0.01f, esp.vAndar * esc), 0.2f, 3.2f);
            bool perto = jogador != null && (jogador.position - transform.position).sqrMagnitude < 4f * 4f;
            if (perto && fase != Fase.Fugindo && fase != Fase.Levantando)
            {
                if (fase == Fase.Deitado || fase == Fase.Deitando) Entrar(Fase.Levantando); else Entrar(Fase.Fugindo);
                return;
            }
            switch (fase)
            {
                case Fase.Parado:
                    if (Time.time < fim) break;
                    float x = Rand(0f, 1f);
                    if (esp.deita && x < 0.15f) Entrar(Fase.Deitando); else if (x < 0.45f) Entrar(Fase.Extra); else Entrar(Fase.Andando);
                    break;
                case Fase.Andando:
                case Fase.Fugindo:
                    if (!ag.pathPending && (ag.remainingDistance <= ag.stoppingDistance + 0.05f || Time.time > fim)) Entrar(Fase.Parado);
                    break;
                case Fase.Extra: if (Time.time >= fim) { tocando = "Parado"; Entrar(Fase.Parado); } break;
                case Fase.Deitando: if (Time.time >= fim) Entrar(Fase.Deitado); break;
                case Fase.Deitado: if (Time.time >= fim) Entrar(Fase.Levantando); break;
                case Fase.Levantando: if (Time.time >= fim) { tocando = "Parado"; Entrar(Fase.Parado); } break;
            }
        }
    }
}
