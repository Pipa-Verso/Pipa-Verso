using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.FutebolPES
{
    /// <summary>
    /// Tocador dos clipes de futebol do PES num NPC Genies (15/10/2026). Aplica direto nos ossos, como o PoseCalculadaGenies
    /// (rotação relativa ao repouso medido pela pele: osso = R · D · repouso; quadril = origem + R · quadril·escala), com o que o
    /// PES faz e o PoseCalculadaGenies não faz:
    ///  • clipe de 30 fps tocado a 60 Hz: cada passo da pelada (1/60 s) anda MEIO quadro do clipe (× ritmo nos laços de
    ///    locomoção); entre dois passos a pose é interpolada pelo resto do acumulador (sem degrau na tela);
    ///  • mistura entre clipes de 8 quadros a 60 Hz (o "blend 8" de FUN_00e183b0): a pose do clipe antigo continua andando e é
    ///    misturada em rotação de mundo até sumir;
    ///  • espelho para o pé esquerdo (ClipesPES.Pegar(id, true));
    ///  • root motion do quadril: a trilha da raiz do clipe (o PES anima a pelve no lugar, até 0,25 m) vai junto, escalada pela
    ///    perna deste avatar; o deslocamento do corpo vem do motor (velocidade × direção do PES), não do clipe;
    ///  • evento de CONTATO: ao cruzar o quadro de contato do clipe (tabela 0x38 / evento 0x24) chama AoContato — a PeladaPES usa
    ///    esse instante para o toque na bola (o MotorPES dispara o Golpe pelo mesmo quadro: PreparoDoClipe).
    /// Peso 0 = a animação normal do Personagem (andar/correr) fica; a passagem entre as duas também leva 8 quadros.
    /// Reação/revide (golpe do jogador) têm prioridade: o tocador não mexe nos ossos enquanto eles estão ativos.
    /// </summary>
    [DefaultExecutionOrder(20500)]
    public class TocadorPES : MonoBehaviour
    {
        public const float MISTURA_QUADROS = 8f;     // 8 quadros a 60 Hz (blend 8 = 0x41000000 do PES)
        const float CANELA_COXA_CLIPE = 0.6678f;     // coxa + canela do esqueleto em que os clipes foram exportados (genies_repouso.json)

        Avatares.AvatarJogador av; Transform raiz; ReacaoNpc reacao; RevideNpc revide;
        Dictionary<Transform, Quaternion> repousoRaiz; Dictionary<string, Quaternion> localRepouso;
        string[] ossosMapa; Transform[] alvo; Quaternion[] repouso;

        public ClipePES Atual { get; private set; }
        ClipePES anterior; float quadroAnt, ritmoAnt;
        /// <summary>Quadro do clipe atual (30 fps, fracionário).</summary>
        public float Quadro { get; private set; }
        float mistura = 1f, passoMistura;             // 0 → 1: do clipe anterior para o atual
        float peso, pesoAlvo;                         // 0 = animação normal; 1 = clipe do PES
        /// <summary>Velocidade de reprodução dos laços de locomoção (1 = a do PES).</summary>
        public float Ritmo = 1f;
        /// <summary>Fração (0..1) do próximo passo de 60 Hz já decorrida — a pose é interpolada por ela.</summary>
        public float Alfa;
        public float Escala { get; private set; } = 1f;
        public System.Action<TocadorPES, ClipePES> AoContato;
        public int Contatos { get; private set; }
        /// <summary>Quantas vezes um osso do clipe não foi achado neste avatar (deve ficar 0).</summary>
        public int OssosFaltando { get; private set; }

        public bool Pronto => av != null && av.Pronto && av.Raiz != null;
        public bool Livre => Atual == null || (!Atual.laco && Quadro >= Atual.quadros - 1.001f);
        public bool TocandoPES => peso > 0.001f && Atual != null;
        bool Prioridade => (reacao != null && reacao.Ativo) || (revide != null && revide.Ativo);

        void Awake() { av = GetComponent<Avatares.AvatarJogador>(); }

        /// <summary>Começa um clipe (do quadro q0), misturando com o que estava tocando em 8 quadros de 60 Hz.</summary>
        public void Tocar(ClipePES c, float q0 = 0f, float ritmo = 1f, float quadrosMistura = MISTURA_QUADROS)
        {
            if (c == null) return;
            if (Atual == c && c.laco) { Ritmo = ritmo; pesoAlvo = 1f; return; }       // o mesmo laço continua (não reinicia a passada)
            if (Atual != null && peso > 0.001f) { anterior = Atual; quadroAnt = Quadro; ritmoAnt = Ritmo; mistura = 0f; passoMistura = 1f / Mathf.Max(1f, quadrosMistura); }
            else { anterior = null; mistura = 1f; }
            Atual = c; Quadro = Mathf.Clamp(q0, 0f, c.quadros - 1); Ritmo = ritmo; pesoAlvo = 1f;
            if (peso <= 0.001f) passoPeso = 1f / Mathf.Max(1f, quadrosMistura);
        }
        float passoPeso = 1f / MISTURA_QUADROS;

        /// <summary>Clipe dirigido pelo motor (condução: CondutorPES.QClipe): põe o quadro do motor sem reiniciar nem misturar.</summary>
        public void Sincronizar(float quadro) { if (Atual == null) return; Quadro = Mathf.Clamp(quadro, 0f, Atual.quadros - 1); Ritmo = 0f; pesoAlvo = 1f; }

        /// <summary>Volta para a animação normal do Personagem (em 8 quadros).</summary>
        public void Soltar(float quadrosMistura = MISTURA_QUADROS) { pesoAlvo = 0f; passoPeso = 1f / Mathf.Max(1f, quadrosMistura); }

        /// <summary>Passo de 1/60 s (chamado pela PeladaPES no mesmo passo do motor).</summary>
        public void Passo60()
        {
            peso = Mathf.MoveTowards(peso, pesoAlvo, passoPeso);
            if (peso <= 0f && pesoAlvo <= 0f) { Atual = null; anterior = null; return; }
            if (anterior != null)
            {
                quadroAnt = Avancar(anterior, quadroAnt, 0.5f * ritmoAnt);
                mistura = Mathf.MoveTowards(mistura, 1f, passoMistura);
                if (mistura >= 1f) anterior = null;
            }
            if (Atual == null) return;
            float q0 = Quadro;
            Quadro = Avancar(Atual, Quadro, 0.5f * (Atual.laco ? Ritmo : 1f));
            if (Atual.contato >= 0)
            {
                bool cruzou = Atual.laco && Quadro < q0 ? (q0 < Atual.contato || Quadro >= Atual.contato) : (q0 < Atual.contato && Quadro >= Atual.contato);
                if (cruzou) { Contatos++; AoContato?.Invoke(this, Atual); }
            }
        }

        static float Avancar(ClipePES c, float q, float dq)
        {
            q += dq;
            if (c.laco) { float n = c.quadros - 1; if (n > 0f) q = Mathf.Repeat(q, n); }
            else q = Mathf.Min(q, c.quadros - 1);
            return q;
        }

        // ------------------------------------------------------------------ ossos e repouso (mesmo método do PoseCalculadaGenies)
        bool Mapear(ClipePES c)
        {
            if (!Pronto) return false;
            if (raiz != av.Raiz) { raiz = av.Raiz; repousoRaiz = null; localRepouso = null; ossosMapa = null; MedirEscala(); }
            if (ossosMapa == c.ossos || (ossosMapa != null && Igual(ossosMapa, c.ossos))) return true;
            if (repousoRaiz == null) MedirRepouso();
            var todos = new Dictionary<string, Transform>();
            foreach (var t in raiz.GetComponentsInChildren<Transform>(true)) if (!todos.ContainsKey(t.name)) todos[t.name] = t;
            alvo = new Transform[c.nOssos]; repouso = new Quaternion[c.nOssos]; OssosFaltando = 0;
            for (int i = 0; i < c.nOssos; i++)
            {
                todos.TryGetValue(c.ossos[i], out alvo[i]);
                if (alvo[i] == null || !Repouso(alvo[i], out repouso[i])) { alvo[i] = null; OssosFaltando++; }
            }
            if (OssosFaltando > 0) Debug.LogWarning($"[FutebolPES] {name}: {OssosFaltando} ossos do clipe sem par no avatar");
            ossosMapa = c.ossos;
            return true;
        }
        static bool Igual(string[] a, string[] b) { if (a.Length != b.Length) return false; for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false; return true; }

        void MedirEscala()
        {
            var an = av.AnimatorVisivel; Escala = 1f;
            if (an == null || !an.isHuman) return;
            var c = an.GetBoneTransform(HumanBodyBones.LeftUpperLeg); var j = an.GetBoneTransform(HumanBodyBones.LeftLowerLeg); var p = an.GetBoneTransform(HumanBodyBones.LeftFoot);
            if (c == null || j == null || p == null) return;
            float L = Vector3.Distance(c.position, j.position) + Vector3.Distance(j.position, p.position);
            if (L > 0.2f) Escala = Mathf.Clamp(L / CANELA_COXA_CLIPE, 0.5f, 1.6f);
        }

        void MedirRepouso()
        {
            repousoRaiz = new Dictionary<Transform, Quaternion>();
            var inv = Quaternion.Inverse(raiz.rotation);
            foreach (var smr in raiz.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (smr.sharedMesh == null) continue;
                var bp = smr.sharedMesh.bindposes; var ossos = smr.bones; var smrRaiz = inv * smr.transform.rotation;
                for (int i = 0; i < ossos.Length && i < bp.Length; i++)
                    if (ossos[i] != null && !repousoRaiz.ContainsKey(ossos[i])) repousoRaiz[ossos[i]] = smrRaiz * bp[i].inverse.rotation;
            }
        }

        bool Repouso(Transform osso, out Quaternion r)
        {
            if (repousoRaiz.TryGetValue(osso, out r)) return true;
            if (localRepouso == null)
            {
                localRepouso = new Dictionary<string, Quaternion>();
                var an = raiz.GetComponentInChildren<Animator>(true);
                if (an != null && an.avatar != null) foreach (var b in an.avatar.humanDescription.skeleton) localRepouso[b.name] = b.rotation;
            }
            var fila = new Queue<(Transform t, Quaternion q)>();
            foreach (Transform c in osso) fila.Enqueue((c, Local(c)));
            while (fila.Count > 0)
            {
                var (t, q) = fila.Dequeue();
                if (repousoRaiz.TryGetValue(t, out var rb)) { r = rb * Quaternion.Inverse(q); return true; }
                foreach (Transform c in t) fila.Enqueue((c, q * Local(c)));
            }
            return false;
        }
        Quaternion Local(Transform t) => localRepouso != null && localRepouso.TryGetValue(t.name, out var q) ? q : t.localRotation;

        // ------------------------------------------------------------------ aplicar
        Quaternion[] rotAnim, rotPes; Vector3 quadrilAnim;

        void LateUpdate()
        {
            if (peso <= 0.001f || Atual == null) return;
            if (reacao == null) reacao = GetComponent<ReacaoNpc>();
            if (revide == null) revide = GetComponent<RevideNpc>();
            if (Prioridade || !Mapear(Atual)) return;
            int n = Atual.nOssos;
            if (rotAnim == null || rotAnim.Length != n) { rotAnim = new Quaternion[n]; rotPes = new Quaternion[n]; }
            for (int i = 0; i < n; i++) if (alvo[i] != null) rotAnim[i] = alvo[i].rotation;
            quadrilAnim = alvo[0] != null ? alvo[0].position : transform.position;
            var R = transform.rotation; var O = transform.position;
            // pose do clipe atual (interpolada pelo Alfa entre dois passos de 60 Hz)
            float dq = 0.5f * Alfa * (Atual.laco ? Ritmo : 1f);
            Amostrar(Atual, Quadro + dq, R, O, out var hip, rotPes);
            if (anterior != null && mistura < 1f && anterior.nOssos == n)
            {
                var r2 = new Quaternion[n];
                Amostrar(anterior, quadroAnt + 0.5f * Alfa * ritmoAnt, R, O, out var hip2, r2);
                float m = Mathf.Clamp01(mistura + passoMistura * Alfa);
                hip = Vector3.Lerp(hip2, hip, m);
                for (int i = 0; i < n; i++) rotPes[i] = Quaternion.Slerp(r2[i], rotPes[i], m);
            }
            float w = Mathf.Clamp01(peso + (pesoAlvo > peso ? passoPeso : -passoPeso) * Alfa);
            if (alvo[0] != null) alvo[0].position = Vector3.Lerp(quadrilAnim, hip, w);
            // de pai para filho (a lista começa no Hips e segue a hierarquia): rotação de mundo
            for (int i = 0; i < n; i++) if (alvo[i] != null) alvo[i].rotation = w >= 0.999f ? rotPes[i] : Quaternion.Slerp(rotAnim[i], rotPes[i], w);
        }

        void Amostrar(ClipePES c, float q, Quaternion R, Vector3 O, out Vector3 hip, Quaternion[] saida)
        {
            if (c.laco) { float nq = c.quadros - 1; q = nq > 0 ? Mathf.Repeat(q, nq) : 0f; }
            q = Mathf.Clamp(q, 0f, c.quadros - 1);
            int a = Mathf.FloorToInt(q), b = Mathf.Min(a + 1, c.quadros - 1); float t = q - a;
            hip = O + R * (Vector3.Lerp(c.quadril[a], c.quadril[b], t) * Escala);
            int n = c.nOssos;
            for (int i = 0; i < n; i++)
                saida[i] = alvo[i] == null ? Quaternion.identity : R * Quaternion.Slerp(c.rot[a * n + i], c.rot[b * n + i], t) * repouso[i];
        }

        /// <summary>Posição do osso no mundo (medidas do teste: pé no chão, mãos na bola).</summary>
        public Transform Osso(HumanBodyBones b) => av != null && av.AnimatorVisivel != null ? av.AnimatorVisivel.GetBoneTransform(b) : null;
    }
}
