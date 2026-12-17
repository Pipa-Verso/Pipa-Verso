using UnityEngine;
using UnityEngine.SceneManagement;

namespace PipaVerse
{
    /// <summary>
    /// Gatos soltos (08/10): um por ponto de Resources/Animais/gatos_pontos.json (5 na Vila do Relo, 5 na Laje Nova,
    /// escolhidos por tools/ue/rs/gato_pontos.cs). Modelo e animações aprovadas no Blender (Animacoes/Blender/gato.blend).
    /// </summary>
    public static class GatosMundo
    {
        public static bool Ativo = true;

        [System.Serializable] class Ponto { public string cor, bairro; public float x, y, z; }
        [System.Serializable] class Pontos { public Ponto[] gatos; }

        // 04/11/2026: uma vez em CADA carga da ReeloCity (1ª entrada vinda do menu e recarga), sem duplicar — ver CargaCidade
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Iniciar() => CargaCidade.Sempre("GatosMundo.Iniciar", IniciarNaCarga);
        static void IniciarNaCarga()
        {
            if (!Ativo || SceneManager.GetActiveScene().name != "ReeloCity") return;
            var txt = Resources.Load<TextAsset>("Animais/gatos_pontos");
            if (txt == null) { Debug.LogWarning("[Gatos] falta gatos_pontos.json"); return; }
            var pontos = JsonUtility.FromJson<Pontos>(txt.text);
            var raiz = new GameObject("Gatos").transform;
            var rnd = new System.Random(810);
            int n = 0;
            foreach (var p in pontos.gatos)
            {
                var pf = Resources.Load<GameObject>("Animais/Gatos/Gato_" + p.cor);
                if (pf == null) { Debug.LogWarning("[Gatos] falta o prefab Gato_" + p.cor); continue; }
                var casa = new Vector3(p.x, p.y, p.z);
                var go = Object.Instantiate(pf, casa, Quaternion.Euler(0, (float)rnd.NextDouble() * 360f, 0), raiz);
                go.name = $"Gato_{p.cor}_{p.bairro}_{n++}";
                go.AddComponent<Gato>().Configurar(casa, rnd.Next());
            }
            Debug.Log($"[Gatos] {n} gatos");
        }
    }

    /// <summary>
    /// Um gato: para, anda pelo seu canto (caminho testado livre e plano), senta, deita e levanta pelo caminho inverso.
    /// Se o jogador chega perto, levanta e sai andando ligeiro. A animação de andar acompanha a velocidade real
    /// (no apoio a pata recua V por segundo, medido: 0,253 m/s).
    /// </summary>
    public class Gato : MonoBehaviour
    {
        const float V = 0.2533f;
        const float RAIO_CASA = 5f;
        const float GIRO = 140f;
        const float DIST_FUGA = 2.5f;
        // durações dos clipes (quadros / 24)
        const float T_SENTAR = 36f / 24f, T_LEVANTAR = 36f / 24f, T_DEITAR = 40f / 24f, T_LEV_DEITADO = 40f / 24f;

        enum Fase { Parado, Andar, Sentando, Sentado, Levantando, Deitando, Deitado, LevantandoDeitado }

        Animator anim;
        Vector3 casa, alvo;
        Fase fase;
        float fimFase, velAtual, ySuave;
        bool fugindo, querFugir;
        string estado;
        System.Random rnd;
        static Transform jogador;

        float Rand(float a, float b) => a + (float)rnd.NextDouble() * (b - a);

        public void Configurar(Vector3 ponto, int semente)
        {
            casa = ponto; rnd = new System.Random(semente);
            anim = GetComponentInChildren<Animator>();
            foreach (var t in GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Tri.CamadaMoradores;
            ySuave = transform.position.y; Assentar(true);
            gameObject.AddComponent<ApoioNoChao>().Usar(anim.transform, true, 0.45f);   // 23/11/2026 (P09): parado também, gravidade
            { var apoioP = GetComponent<ApoioNoChao>(); if (apoioP != null) { apoioP.SolaMalha = true; apoioP.PlanoPatas = true; } }   // 26/11/2026 (P09, PP: plano das patas)
            anim.Play("Parado", 0, Rand(0f, 1f)); estado = "Parado";
            Entrar(Fase.Parado, Rand(0.5f, 5f));
        }

        void Tocar(string e, float trans = 0.2f)
        {
            if (estado == e) return;
            estado = e; anim.CrossFadeInFixedTime(e, trans, 0, 0f);
        }

        void Entrar(Fase f, float dur = 0f)
        {
            fase = f; velAtual = f == Fase.Andar ? velAtual : 0f;
            float pressa = querFugir ? 1.6f : 1f;     // levantar ligeiro quando o jogador chega
            switch (f)
            {
                case Fase.Parado: Tocar("Parado", 0.25f); anim.speed = 1f; fimFase = Time.time + (dur > 0 ? dur : Rand(3f, 8f)); fugindo = false; break;
                case Fase.Andar: Tocar("Andar", 0.2f); fimFase = Time.time + 25f; break;
                case Fase.Sentando: Tocar("Sentar", 0.15f); anim.speed = 1f; fimFase = Time.time + T_SENTAR; break;
                case Fase.Sentado: anim.speed = 1f; estado = "Sentado"; fimFase = Time.time + Rand(6f, 15f); break;   // o Animator já passa sozinho de Sentar para Sentado
                case Fase.Levantando: Tocar("Levantar", 0.1f); anim.speed = pressa; fimFase = Time.time + T_LEVANTAR / pressa; break;
                case Fase.Deitando: Tocar("Deitar", 0.1f); anim.speed = 1f; fimFase = Time.time + T_DEITAR; break;
                case Fase.Deitado: anim.speed = 1f; estado = "Deitado"; fimFase = Time.time + Rand(15f, 40f); break;
                case Fase.LevantandoDeitado: Tocar("LevantarDeitado", 0.1f); anim.speed = pressa; fimFase = Time.time + T_LEV_DEITADO / pressa; break;
            }
        }

        /// <summary>Caminho livre a 0,2 m do chão e chão plano (±0,25 m) a cada 0,5 m.</summary>
        bool CaminhoBom(Vector3 de, Vector3 para, out Vector3 chao)
        {
            chao = para;
            var d = para - de; d.y = 0; float dist = d.magnitude; if (dist < 0.3f) return false;
            if (Physics.SphereCast(de + Vector3.up * 0.2f, 0.12f, d / dist, out _, dist, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) return false;
            for (float s = 0.5f; s <= dist + 0.01f; s += 0.5f)
            {
                var q = de + d / dist * Mathf.Min(s, dist);
                if (!Physics.Raycast(q + Vector3.up * 0.6f, Vector3.down, out var h, 1.2f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) return false;
                if (Mathf.Abs(h.point.y - de.y) > 0.25f || h.normal.y < 0.9f) return false;
                chao = h.point;
            }
            return true;
        }

        bool EscolherAlvo()
        {
            for (int k = 0; k < 12; k++)
            {
                var p = casa + Quaternion.Euler(0, Rand(0, 360), 0) * Vector3.forward * Rand(1f, RAIO_CASA);
                p.y = transform.position.y;
                if (Vector3.Distance(p, transform.position) < 1.5f) continue;
                if (CaminhoBom(transform.position, p, out var c)) { alvo = c; return true; }
            }
            return false;
        }

        bool Fugir()
        {
            var longe = transform.position - jogador.position; longe.y = 0; longe.Normalize();
            for (int k = 0; k < 7; k++)
            {
                var dir = Quaternion.Euler(0, (k % 2 == 0 ? 1 : -1) * k * 25f, 0) * longe;
                if (CaminhoBom(transform.position, transform.position + dir * 3.5f, out var c)) { alvo = c; fugindo = true; querFugir = false; Entrar(Fase.Andar); return true; }
            }
            querFugir = false; return false;
        }

        void Update()
        {
            if (anim == null) return;
            if (jogador == null) { var j = GameObject.Find("Jogador"); if (j) jogador = j.transform; }

            // jogador perto: em pé foge já; sentado/deitado primeiro levanta (mais rápido)
            if (!fugindo && jogador != null)
            {
                var dj = transform.position - jogador.position; dj.y = 0;
                if (dj.magnitude < DIST_FUGA)
                {
                    if (fase == Fase.Parado) { if (Fugir()) return; }
                    else if (fase == Fase.Sentado) { querFugir = true; Entrar(Fase.Levantando); }
                    else if (fase == Fase.Deitado) { querFugir = true; Entrar(Fase.LevantandoDeitado); }
                }
            }

            switch (fase)
            {
                case Fase.Parado:
                    if (Time.time > fimFase)
                    {
                        float r = Rand(0, 1);
                        if (r < 0.30f) Entrar(Fase.Sentando);
                        else if (EscolherAlvo()) Entrar(Fase.Andar);
                        else Entrar(Fase.Parado);
                    }
                    break;
                case Fase.Andar: Andar(); break;
                case Fase.Sentando: if (Time.time > fimFase) Entrar(Fase.Sentado); break;
                case Fase.Sentado:
                    if (Time.time > fimFase) { if (Rand(0, 1) < 0.5f) Entrar(Fase.Deitando); else Entrar(Fase.Levantando); }
                    break;
                case Fase.Deitando: if (Time.time > fimFase) Entrar(Fase.Deitado); break;
                case Fase.Deitado: if (Time.time > fimFase) Entrar(Fase.LevantandoDeitado); break;
                case Fase.LevantandoDeitado:
                    if (Time.time > fimFase) { if (querFugir) Entrar(Fase.Levantando); else Entrar(Fase.Sentado, 0f); }
                    break;
                case Fase.Levantando:
                    if (Time.time > fimFase)
                    {
                        if (querFugir && jogador != null && Fugir()) break;
                        Entrar(Fase.Parado);
                    }
                    break;
            }
        }

        void Andar()
        {
            var d = alvo - transform.position; d.y = 0; float dist = d.magnitude;
            float vMax = fugindo ? V * 1.8f : V;
            if (dist < 0.08f || Time.time > fimFase) { Entrar(Fase.Parado, fugindo ? Rand(1.5f, 3f) : 0f); return; }
            var q = Quaternion.LookRotation(d / dist);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, q, GIRO * (fugindo ? 1.5f : 1f) * Time.deltaTime);
            float ang = Quaternion.Angle(transform.rotation, q);
            float alvoV = vMax * Mathf.Clamp01(Mathf.Cos(ang * Mathf.Deg2Rad)) * Mathf.Clamp01(dist / 0.3f + 0.3f);
            velAtual = Mathf.MoveTowards(velAtual, alvoV, 1.0f * Time.deltaTime);
            if (Physics.SphereCast(transform.position + Vector3.up * 0.2f, 0.12f, transform.forward, out _, 0.35f, ~0, QueryTriggerInteraction.Ignore))
            { Entrar(Fase.Parado, Rand(1f, 3f)); return; }
            transform.position += transform.forward * velAtual * Time.deltaTime;
            anim.speed = Mathf.Max(0.25f, velAtual / V);   // pé plantado: animação na mesma velocidade do corpo
            Assentar(false);
        }

        void Assentar(bool imediato)
        {
            // 23/11/2026 (P09): chão pela física única (raio de 1 m acima a 40 m abaixo; antes 0,5/0,7 m e errava longe do chão)
            if (ChaoMundo.Medir(transform.position, transform, out var chY))
            {
                ySuave = imediato ? chY : Mathf.Lerp(ySuave, chY, 1f - Mathf.Exp(-20f * Time.deltaTime));
                var p = transform.position; p.y = ySuave; transform.position = p;
            }
        }
    }
}
