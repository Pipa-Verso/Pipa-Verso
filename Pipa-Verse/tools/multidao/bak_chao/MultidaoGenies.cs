#if GENIES_SDK
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using PipaVerse.Avatares;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace PipaVerse
{
    /// <summary>
    /// Pedestres da multidão PERTO da câmera como avatares Genies completos (08/10/2026, Eduardo: "os NPCs era pra tu usar avatares
    /// do genies"; escolheu "Genies de verdade perto"). Um grupo de avatares carregados uma vez (um por ficha das variantes da
    /// multidão, mais extras); a cada quadro os pedestres a menos de <see cref="Raio"/> m da câmera recebem um avatar do grupo da
    /// MESMA ficha (o de longe é a cópia leve dessa pessoa, então a troca não muda a roupa) e deixam de ser desenhados pela cópia leve.
    /// O avatar anda com a caminhada aprovada do jogador (AnimacoesJogadorGenies/andar, guinada média descontada), na fase da
    /// caminhada do pedestre — a passada continua igual na troca. Quem passa de <see cref="RaioSolta"/> m devolve o avatar.
    /// </summary>
    public class MultidaoGenies : MonoBehaviour
    {
        public static MultidaoGenies Instancia;
        public const float Raio = 55f, RaioSolta = 62f;
        /// <summary>Avatares a mais além de um por ficha (só Genies: o grupo é toda a gente que aparece perto).</summary>
        public int Extras = 34;

        class Membro
        {
            public string ficha; public AvatarJogador av; public Transform raiz; public Animator anim;
            public PlayableGraph g; public AnimationClipPlayable andar; public HumanPoseHandler h; public HumanPose pose;
            public Quaternion corr = Quaternion.identity; public float dur, escalaBase = 1f; public int agente = -1; public Transform quadril;
            public UnityEngine.Avatar avatarUsado;
        }

        readonly List<Membro> membros = new List<Membro>();
        readonly Dictionary<int, Membro> porAgente = new Dictionary<int, Membro>();
        AnimationClip clipAndar;
        bool[] comGenies;

        /// <summary>Pedestre k está com avatar Genies completo (a cópia leve não desenha).</summary>
        public bool[] ComGenies => comGenies;
        public int Carregados => membros.Count;
        public int EmUso => porAgente.Count;

        void Awake() { Instancia = this; transform.position = new Vector3(0f, -1000f, 0f); gameObject.AddComponent<AvatarJogadorMarca>(); }

        /// <summary>Carrega o grupo (um avatar por ficha + extras das primeiras), um de cada vez.</summary>
        public async UniTaskVoid Carregar(IReadOnlyList<string> fichas, int totalAgentes)
        {
            comGenies = new bool[totalAgentes];
            clipAndar = Resources.Load<AnimationClip>("AnimacoesJogadorGenies/andar");
            var lista = new List<string>(fichas);
            for (int i = 0; i < Extras && fichas.Count > 0; i++) lista.Add(fichas[i % fichas.Count]);
            foreach (var f in lista)
            {
                if (this == null) return;
                var ta = Resources.Load<TextAsset>("GeniesNpcs/" + f);
                if (ta == null || !NpcsGenies.FichaBoa(ta.text)) continue;
                var go = new GameObject("PedestreGenies_" + f); go.transform.SetParent(transform, false); go.layer = Tri.CamadaMoradores;
                var av = go.AddComponent<AvatarJogador>(); av.Configurar(go.layer);
                try { await av.Carregar(ta.text); }
                catch (System.Exception e) { Debug.LogWarning("[Multidão] Genies " + f + ": " + e.Message); }
                if (this == null) return;
                if (av == null || av.Raiz == null || av.AnimatorVisivel == null || !av.AnimatorVisivel.isHuman) { if (go != null) go.SetActive(false); continue; }
                var m = new Membro { ficha = f, av = av, raiz = av.Raiz, anim = av.AnimatorVisivel };
                m.raiz.SetParent(go.transform, false); m.raiz.localPosition = Vector3.zero; m.raiz.localRotation = Quaternion.identity;
                // altura da ficha (como os moradores): cadeia do esqueleto × 1,35
                float alvo = 1.55f;
                var tv = Resources.Load<TextAsset>("GeniesNpcs/" + f + "_visual");
                if (tv != null) { try { var vis = JsonUtility.FromJson<NpcsGenies.Visual>(tv.text); if (vis != null && vis.altura > 0.5f) alvo = vis.altura * (vis.escala > 0.3f ? vis.escala : 1f); } catch { } }
                float cadeia = Cadeia(m.anim);
                if (cadeia > 0.3f) m.escalaBase = Mathf.Clamp(alvo / (cadeia * 1.35f), 0.4f, 1.6f);
                m.raiz.localScale = Vector3.one * m.escalaBase;
                if (!Montar(m)) { go.SetActive(false); continue; }
                go.AddComponent<PesNoChaoNpc>().Usar(m.anim);   // sola no chão (o pedestre pisa a calçada de verdade)
                foreach (var r in m.raiz.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
                membros.Add(m);
            }
            Debug.Log($"[Multidão] {membros.Count} pedestres Genies completos no grupo");
        }

        /// <summary>
        /// Grafo da caminhada e leitor de pose no esqueleto ATUAL do Genies. O Genies remonta o esqueleto depois de criado (carga
        /// progressiva): ler a pose com ossos destruídos derruba o Unity (crash nativo em GetHumanPose, 08/10/2026 — o mesmo do
        /// AndarGenies em 05/10). Por isso <see cref="Valido"/> confere a cada quadro e, se mudou, monta de novo.
        /// </summary>
        bool Montar(Membro m)
        {
            if (m.g.IsValid()) m.g.Destroy();
            m.h?.Dispose(); m.h = null;
            m.anim = null;
            foreach (var a in m.raiz.GetComponentsInChildren<Animator>(true))
                if (a.avatar != null && a.avatar.isValid && a.avatar.isHuman) { m.anim = a; break; }
            if (m.anim == null) return false;
            m.quadril = m.anim.GetBoneTransform(HumanBodyBones.Hips); if (m.quadril == null) return false;
            m.avatarUsado = m.anim.avatar;
            m.g = PlayableGraph.Create("pedestre_" + m.ficha); m.g.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            m.andar = AnimationClipPlayable.Create(m.g, clipAndar); m.andar.SetApplyFootIK(false);
            AnimationPlayableOutput.Create(m.g, "andar", m.anim).SetSourcePlayable(m.andar);
            m.h = new HumanPoseHandler(m.anim.avatar, m.anim.transform);
            m.dur = clipAndar.length;
            var soma = Vector3.zero;
            for (int i = 0; i < 8; i++) { m.andar.SetTime(m.dur * i / 8f); m.g.Evaluate(0f); m.h.GetHumanPose(ref m.pose); var fw = m.pose.bodyRotation * Vector3.forward; fw.y = 0f; if (fw.sqrMagnitude > 1e-6f) soma += fw.normalized; }
            if (soma.sqrMagnitude > 1e-6f) m.corr = Quaternion.Inverse(Quaternion.LookRotation(soma.normalized, Vector3.up));
            return true;
        }

        /// <summary>O esqueleto que o leitor de pose conhece ainda é o do avatar?</summary>
        static bool Valido(Membro m) => m.anim != null && m.h != null && m.g.IsValid() && m.quadril != null && m.anim.avatar == m.avatarUsado
                                        && m.anim.GetBoneTransform(HumanBodyBones.Hips) == m.quadril;

        static float Cadeia(Animator a)
        {
            float s = 0f;
            HumanBodyBones[][] cs = {
                new[] { HumanBodyBones.Hips, HumanBodyBones.Spine, HumanBodyBones.Chest, HumanBodyBones.UpperChest, HumanBodyBones.Neck, HumanBodyBones.Head },
                new[] { HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot } };
            foreach (var ch in cs) { Transform ant = null; foreach (var b in ch) { var t = a.GetBoneTransform(b); if (t == null) continue; if (ant != null) s += Vector3.Distance(ant.position, t.position); ant = t; } }
            return s;
        }

        /// <summary>
        /// Chamado pela multidão depois da simulação: dá/tira avatares pela distância e posa quem tem avatar.
        /// <paramref name="fichaDe"/>: ficha da variante; <paramref name="pos"/>/<paramref name="yaw"/>/<paramref name="fase"/>/<paramref name="escala"/> por pedestre.
        /// </summary>
        public void Atualizar(int n, System.Func<int, string> fichaDe, System.Func<int, int> varDe, Vector3[] pos, float[] yaw, float[] fase, float[] escala, Vector3 olho)
        {
            if (comGenies == null || membros.Count == 0) return;
            float r2 = Raio * Raio, s2 = RaioSolta * RaioSolta;
            // devolve quem se afastou
            var soltar = ListaTemp; soltar.Clear();
            foreach (var kv in porAgente) if ((pos[kv.Key] - olho).sqrMagnitude > s2) soltar.Add(kv.Key);
            foreach (var k in soltar) Soltar(k);
            // dá avatar a quem chegou perto (da mesma ficha; sem membro livre dessa ficha, continua a cópia leve)
            for (int k = 0; k < n; k++)
            {
                if (comGenies[k] || (pos[k] - olho).sqrMagnitude > r2) continue;
                var f = fichaDe(varDe(k)); Membro livre = null;
                foreach (var m in membros) if (m.agente < 0 && m.ficha == f) { livre = m; break; }
                if (livre == null) continue;
                livre.agente = k; porAgente[k] = livre; comGenies[k] = true;
                foreach (var r in livre.raiz.GetComponentsInChildren<Renderer>(true)) r.enabled = true;
            }
            // posa
            foreach (var kv in porAgente)
            {
                var m = kv.Value; int k = kv.Key;
                if (m.raiz == null) continue;
                if (!Valido(m)) { if (!Montar(m)) continue; }     // esqueleto remontado pelo Genies: refaz antes de ler a pose
                m.av.transform.SetPositionAndRotation(pos[k], Tri.Rot(yaw[k]));
                m.raiz.SetPositionAndRotation(pos[k], Tri.Rot(yaw[k]));
                m.raiz.localScale = Vector3.one * m.escalaBase * escala[k];
                m.h.GetHumanPose(ref m.pose); var x0 = m.pose.bodyPosition;
                m.andar.SetTime(fase[k] * m.dur); m.g.Evaluate(0f);
                m.h.GetHumanPose(ref m.pose);
                m.pose.bodyPosition = new Vector3(0f, m.pose.bodyPosition.y, 0f);     // quem anda é o pedestre: o quadril fica no lugar
                m.pose.bodyRotation = m.corr * m.pose.bodyRotation;
                m.h.SetHumanPose(ref m.pose);
            }
        }

        readonly List<int> ListaTemp = new List<int>();

        void Soltar(int k)
        {
            if (!porAgente.TryGetValue(k, out var m)) return;
            porAgente.Remove(k); comGenies[k] = false; m.agente = -1;
            if (m.raiz != null) foreach (var r in m.raiz.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
        }

        void OnDestroy()
        {
            foreach (var m in membros) { if (m.g.IsValid()) m.g.Destroy(); m.h?.Dispose(); }
        }
    }
}
#endif
