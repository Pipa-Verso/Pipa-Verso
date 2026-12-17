using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PipaVerse
{
    /// <summary>
    /// Galinhas soltas (06/10): 2 por terreiro (Resources/Animais/galinhas_pontos.json — 3 na Vila do Relo, 3 na Laje Nova,
    /// escolhidos por tools/ue/rs/galinha_pontos.cs). Modelo e animações aprovadas no Blender (Animacoes/Blender/galinha.blend).
    /// </summary>
    public static class GalinhasMundo
    {
        public static bool Ativo = true;

        [System.Serializable] class Terreiro { public string bairro; public float x, y, z; public int galinhas; }
        [System.Serializable] class Pontos { public Terreiro[] terreiros; }

        // 04/11/2026: uma vez em CADA carga da ReeloCity (1ª entrada vinda do menu e recarga), sem duplicar — ver CargaCidade
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Iniciar() => CargaCidade.Sempre("GalinhasMundo.Iniciar", IniciarNaCarga);
        static void IniciarNaCarga()
        {
            if (!Ativo || SceneManager.GetActiveScene().name != "ReeloCity") return;
            var txt = Resources.Load<TextAsset>("Animais/galinhas_pontos");
            var pf = Resources.Load<GameObject>("Animais/Galinha");
            if (txt == null || pf == null) { Debug.LogWarning("[Galinhas] faltam galinhas_pontos.json ou Galinha.prefab"); return; }
            var pontos = JsonUtility.FromJson<Pontos>(txt.text);
            var raiz = new GameObject("Galinhas").transform;
            var rnd = new System.Random(606);
            int n = 0;
            foreach (var t in pontos.terreiros)
            {
                var casa = new Vector3(t.x, t.y, t.z);
                for (int i = 0; i < t.galinhas; i++)
                {
                    float a = (float)rnd.NextDouble() * 360f, r = 0.6f + (float)rnd.NextDouble() * 1.2f;
                    var p = casa + Quaternion.Euler(0, a, 0) * Vector3.forward * r;
                    var go = Object.Instantiate(pf, p, Quaternion.Euler(0, (float)rnd.NextDouble() * 360f, 0), raiz);
                    go.name = $"Galinha_{t.bairro}_{n++}";
                    go.AddComponent<Galinha>().Configurar(casa, rnd.Next());
                }
            }
            Debug.Log($"[Galinhas] {n} galinhas em {pontos.terreiros.Length} terreiros");
        }
    }

    /// <summary>
    /// Uma galinha: para, bica o chão, anda até outro ponto do terreiro (caminho testado livre e plano) e sai de perto de gente.
    /// A velocidade da animação acompanha a velocidade real: no apoio o pé recua V por segundo (medido: 0,267 m/s).
    /// </summary>
    public class Galinha : MonoBehaviour
    {
        const float V = 0.2667f;          // velocidade do clipe Andar (passada no apoio / tempo de apoio)
        const float RAIO_TERREIRO = 4.5f;
        const float GIRO = 150f;          // graus/s andando
        const float DIST_FUGA = 1.8f;
        const float DIST_MORADOR = 1.0f;
        static readonly Collider[] vizinhos = new Collider[8];

        enum Fase { Parada, Bicar, Andar }

        Animator anim;
        Vector3 casa, alvo;
        Fase fase;
        float fimFase, velAtual, ySuave;
        int bicadas;
        bool fugindo;
        string estado;
        System.Random rnd;
        static Transform jogador;

        float Rand(float a, float b) => a + (float)rnd.NextDouble() * (b - a);

        public void Configurar(Vector3 terreiro, int semente)
        {
            casa = terreiro; rnd = new System.Random(semente);
            anim = GetComponentInChildren<Animator>();
            foreach (var t in GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Tri.CamadaMoradores;
            ySuave = transform.position.y;
            Assentar(true);
            gameObject.AddComponent<ApoioNoChao>().Usar(anim.transform, false, 0.3f);   // 23/11/2026 (P09): parada também, gravidade
            { var apoioP = GetComponent<ApoioNoChao>(); if (apoioP != null) { apoioP.SolaMalha = true; apoioP.PlanoPatas = true; } }   // 26/11/2026 (P09, PP: plano das patas)
            anim.Play("Parada", 0, Rand(0f, 1f));
            estado = "Parada";
            Entrar(Fase.Parada, Rand(0.5f, 4f));
        }

        void Tocar(string e, float trans = 0.2f)
        {
            if (estado == e && e != "Bicar") return;
            estado = e;
            anim.CrossFadeInFixedTime(e, trans, 0, 0f);
        }

        void Entrar(Fase f, float dur = 0f)
        {
            fase = f;
            switch (f)
            {
                case Fase.Parada: Tocar("Parada", 0.25f); anim.speed = 1f; velAtual = 0f; fimFase = Time.time + (dur > 0 ? dur : Rand(2.5f, 7f)); fugindo = false; break;
                case Fase.Bicar: velAtual = 0f; Tocar("Bicar", 0.15f); anim.speed = Rand(0.9f, 1.1f); fimFase = Time.time + 1.667f / anim.speed; break;
                case Fase.Andar: Tocar("Andar", 0.2f); fimFase = Time.time + 20f; break;
            }
        }

        /// <summary>Ponto alcançável: caminho livre a 0,2 m do chão e chão plano (±0,25 m) a cada 0,5 m.</summary>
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
                var p = casa + Quaternion.Euler(0, Rand(0, 360), 0) * Vector3.forward * Rand(0.8f, RAIO_TERREIRO);
                p.y = transform.position.y;
                if (Vector3.Distance(p, transform.position) < 1.2f) continue;
                if (CaminhoBom(transform.position, p, out var c)) { alvo = c; return true; }
            }
            return false;
        }

        bool Fugir(Transform de)
        {
            var longe = transform.position - de.position; longe.y = 0; longe.Normalize();
            for (int k = 0; k < 7; k++)
            {
                var dir = Quaternion.Euler(0, (k % 2 == 0 ? 1 : -1) * k * 25f, 0) * longe;
                var p = transform.position + dir * 3f;
                if (CaminhoBom(transform.position, p, out var c)) { alvo = c; fugindo = true; Entrar(Fase.Andar); return true; }
            }
            return false;
        }

        void Update()
        {
            if (anim == null) return;
            if (jogador == null) { var j = GameObject.Find("Jogador"); if (j) jogador = j.transform; }

            if (!fugindo && fase != Fase.Andar)
            {
                // jogador a menos de 1,8 m ou morador a menos de 1 m: sai de perto
                Transform perigo = null;
                if (jogador != null) { var dj = transform.position - jogador.position; dj.y = 0; if (dj.magnitude < DIST_FUGA) perigo = jogador; }
                if (perigo == null)
                {
                    int n = Physics.OverlapSphereNonAlloc(transform.position + Vector3.up * 0.4f, DIST_MORADOR, vizinhos, 1 << Tri.CamadaMoradores, QueryTriggerInteraction.Ignore);
                    for (int i = 0; i < n; i++) if (!vizinhos[i].transform.IsChildOf(transform)) { perigo = vizinhos[i].transform; break; }
                }
                if (perigo != null && Fugir(perigo)) return;
            }

            switch (fase)
            {
                case Fase.Parada:
                    if (Time.time > fimFase)
                    {
                        float r = Rand(0, 1);
                        if (r < 0.45f) { bicadas = rnd.Next(1, 4); Entrar(Fase.Bicar); }
                        else if (EscolherAlvo()) Entrar(Fase.Andar);
                        else Entrar(Fase.Parada);
                    }
                    break;
                case Fase.Bicar:
                    if (Time.time > fimFase)
                    {
                        if (--bicadas > 0) Entrar(Fase.Bicar);
                        else if (Rand(0, 1) < 0.5f && EscolherAlvo()) Entrar(Fase.Andar);
                        else Entrar(Fase.Parada);
                    }
                    break;
                case Fase.Andar:
                    Andar();
                    break;
            }
        }

        void Andar()
        {
            var d = alvo - transform.position; d.y = 0; float dist = d.magnitude;
            float vMax = fugindo ? V * 1.9f : V;
            if (dist < 0.08f || Time.time > fimFase) { Entrar(Fase.Parada, fugindo ? Rand(1f, 2.5f) : 0f); return; }
            // vira para o alvo; com o alvo muito de lado, anda devagar enquanto vira
            var q = Quaternion.LookRotation(d / dist);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, q, GIRO * (fugindo ? 1.6f : 1f) * Time.deltaTime);
            float ang = Quaternion.Angle(transform.rotation, q);
            float alvoV = vMax * Mathf.Clamp01(Mathf.Cos(ang * Mathf.Deg2Rad)) * Mathf.Clamp01(dist / 0.25f + 0.3f);
            velAtual = Mathf.MoveTowards(velAtual, alvoV, 1.2f * Time.deltaTime);
            // algo entrou na frente (gente, cachorro, objeto): para
            if (Physics.SphereCast(transform.position + Vector3.up * 0.2f, 0.12f, transform.forward, out _, 0.3f, ~0, QueryTriggerInteraction.Ignore))
            { velAtual = 0f; Entrar(Fase.Parada, Rand(1f, 3f)); return; }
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
