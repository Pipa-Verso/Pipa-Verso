using UnityEngine;
using UnityEngine.AI;

namespace PipaVerse.Diarias
{
    /// <summary>
    /// Missão diária (terça): o gato da Dona Cida. Usa o mesmo modelo e as mesmas animações aprovadas dos gatos da cidade
    /// (Resources/Animais/Gatos, estados "Parado" e "Andar" do Animator). Fica parado na viela; quando o jogador chega perto,
    /// foge por um percurso curto e alcançável (malha de navegação, só chão: ChaoAlcancavel.EhChao); depois de pego, acompanha o
    /// jogador pelo chão até a casa. Se ficar preso longe, reaparece perto do jogador.
    /// A animação acompanha a velocidade real: "Andar" (pata plantada a 0,253 m/s no clipe) e, na fuga e quando corre atrás do
    /// jogador, "Correr" (galope aprovado em 28/10/2026, pata plantada a 1,32 m/s no clipe).
    /// </summary>
    public class GatoMissao : MonoBehaviour
    {
        public enum Modo { Esperando, Fugindo, Seguindo }
        public Modo modo = Modo.Esperando;
        public Transform jogador;
        /// <summary>Até onde a fuga pode ir a partir do ponto onde ele estava (percurso curto, Bíblia).</summary>
        public float raioFuga = 14f;

        const float V_CLIPE = 0.2533f, V_CLIPE_CORRER = 1.32f, V_FUGA = 1.32f, V_SEGUIR = 1.1f, V_CORRER_ATRAS = 1.5f;
        const float CORRE_ACIMA = 0.75f, ANDA_ABAIXO = 0.55f;   // troca andar/correr com folga (não fica piscando entre os dois)
        const float DIST_ASSUSTA = 3.5f, PERTO = 1.4f, PERDIDO = 30f;
        Animator anim;
        Vector3 origem;
        NavMeshPath caminho;
        Vector3[] cantos = new Vector3[0];
        int canto;
        float velAtual, proxPlano, cansaco;
        string estado = "";

        void Start()
        {
            anim = GetComponentInChildren<Animator>();
            if (anim != null) gameObject.AddComponent<ApoioNoChao>().Usar(anim.transform, true, 0.45f);   // 25/11/2026 (P09, física única)
            origem = transform.position;
            caminho = new NavMeshPath();
            Tocar("Parado");
        }

        void Tocar(string e) { if (anim == null || estado == e) return; estado = e; anim.CrossFadeInFixedTime(e, 0.2f, 0, 0f); }

        /// <summary>Pego pelo jogador: passa a acompanhar.</summary>
        public void Pegar(Transform quem) { jogador = quem; modo = Modo.Seguindo; cantos = new Vector3[0]; }

        void Planejar(Vector3 destino)
        {
            cantos = new Vector3[0]; canto = 0;
            if (!NavMesh.SamplePosition(transform.position, out var de, 2f, NavMesh.AllAreas)) return;
            if (!NavMesh.SamplePosition(destino, out var ate, 3f, NavMesh.AllAreas)) return;
            if (NavMesh.CalculatePath(de.position, ate.position, NavMesh.AllAreas, caminho) && caminho.status == NavMeshPathStatus.PathComplete)
            { cantos = caminho.corners; canto = cantos.Length > 1 ? 1 : 0; }
        }

        /// <summary>Um ponto de fuga longe do jogador, dentro do raio da viela e no chão de verdade.</summary>
        Vector3? PontoDeFuga()
        {
            var fora = transform.position - jogador.position; fora.y = 0f;
            if (fora.sqrMagnitude < 0.01f) fora = transform.forward;
            fora.Normalize();
            for (int i = 0; i < 12; i++)
            {
                var dir = Quaternion.Euler(0f, Random.Range(-70f, 70f), 0f) * fora;
                var p = transform.position + dir * Random.Range(5f, 9f);
                if ((p - origem).magnitude > raioFuga) continue;
                if (!NavMesh.SamplePosition(p, out var h, 2f, NavMesh.AllAreas)) continue;
                if (!ChaoAlcancavel.EhChao(h.position)) continue;
                return h.position;
            }
            return null;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (jogador == null) return;
            float d = Vector3.Distance(Plano(jogador.position), Plano(transform.position));
            float velQuer = 0f;
            switch (modo)
            {
                case Modo.Esperando:
                    if (d < DIST_ASSUSTA && cansaco <= 0f) { var f = PontoDeFuga(); if (f != null) { Planejar(f.Value); modo = Modo.Fugindo; } }
                    cansaco -= dt;
                    break;
                case Modo.Fugindo:
                    velQuer = V_FUGA;
                    if (canto >= cantos.Length) { modo = Modo.Esperando; cansaco = 2.5f; }   // chegou: para um pouco (a hora de alcançar)
                    break;
                case Modo.Seguindo:
                    if (d > PERDIDO)
                    {
                        if (NavMesh.SamplePosition(jogador.position - jogador.forward * 1.2f, out var h, 3f, NavMesh.AllAreas)) transform.position = h.position;
                        cantos = new Vector3[0];
                    }
                    else if (d > PERTO)
                    {
                        if (Time.time > proxPlano) { proxPlano = Time.time + 0.5f; Planejar(jogador.position); }
                        velQuer = d > 5f ? V_CORRER_ATRAS : V_SEGUIR;
                    }
                    else cantos = new Vector3[0];
                    break;
            }
            Andar(velQuer, dt);
        }

        static Vector3 Plano(Vector3 p) => new Vector3(p.x, 0f, p.z);

        void Andar(float velQuer, float dt)
        {
            bool temCaminho = canto < cantos.Length;
            velAtual = Mathf.MoveTowards(velAtual, temCaminho ? velQuer : 0f, 3f * dt);
            if (velAtual < 0.02f) { Tocar("Parado"); if (anim != null) anim.speed = 1f; return; }
            bool correr = estado == "Correr" ? velAtual > ANDA_ABAIXO : velAtual > CORRE_ACIMA;
            Tocar(correr ? "Correr" : "Andar");
            if (anim != null) anim.speed = correr ? Mathf.Clamp(velAtual / V_CLIPE_CORRER, 0.5f, 1.4f) : Mathf.Max(0.25f, velAtual / V_CLIPE);   // pé plantado: animação na velocidade do corpo
            if (!temCaminho) return;
            var alvo = cantos[canto];
            var para = Plano(alvo) - Plano(transform.position);
            if (para.magnitude < 0.15f) { canto++; return; }
            var dir = para.normalized;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(dir, Vector3.up), 300f * dt);
            var p = transform.position + dir * velAtual * dt;
            if (ChaoMundo.Medir(p, transform, out var chY, out _, out _, 0.5f)) p.y = chY;   // 25/11/2026 (P09, física única) (era raio de 0,5/0,7 m; parte de 0,5 m como antes: não sobe em banco/mesa)
            transform.position = p;
        }
    }
}
