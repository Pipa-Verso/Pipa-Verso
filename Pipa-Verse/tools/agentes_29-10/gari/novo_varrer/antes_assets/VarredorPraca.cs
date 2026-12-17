using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace PipaVerse
{
    /// <summary>
    /// Gari da praça (30/09/2026): varre o pé das muretas que cercam a laje da praça, sem parar —
    /// mureta leste até o canto, mureta norte até a casa azul, anda com a vassoura na mão pela
    /// abertura da escada, varre a outra mureta norte até o fim e volta andando ao começo.
    /// As animações foram feitas à mão no Blender para esse lugar (Animacoes/Blender/varredor_genies.blend):
    /// varrer_ida (mureta à direita; duas varridas e um passo de 30 cm por ciclo) e andar_vassoura.
    /// Os clipes tocam direto no avatar Genies visível (sem o motor invisível); a vassoura vem, quadro a
    /// quadro, no referencial anatômico da mão direita (pulso→médio, indicador→mindinho, polegar).
    /// </summary>
    [DefaultExecutionOrder(25000)]
    public class VarredorPraca : MonoBehaviour, IPoseVisual
    {
        class Clipe
        {
            public AnimationClip clip;
            public float passo, alturaQuadril, duracao;
            public int n;
            public Vector3[] cerdas, cabo, largura;
            public float[] avanco;
            public Vector3[] cerR, caboR, largR;   // vassoura no referencial do corpo (x direita, y cima, z frente)
            public float[] pegaC, pegaB;           // pegadas no cabo, a partir das cerdas (m)
        }

        struct Trecho { public Vector3 a, b; public bool varrer; }

        // Pontos em coordenadas da Unity (Blender (x, y, z) → Unity (−x, z, −y)); faces das muretas medidas no
        // Blender: leste x = −46,0 (z −12 a −40), norte z = −40,0 (x −46 a −30 e −22 a −6). Caminho a 0,62 m da face.
        static readonly Trecho[] Rota =
        {
            new Trecho { a = new Vector3(-45.38f, 6.02f, -12.6f),  b = new Vector3(-45.38f, 6.02f, -38.9f),  varrer = true  },
            new Trecho { a = new Vector3(-45.38f, 6.02f, -39.38f), b = new Vector3(-30.5f, 6.02f, -39.38f),  varrer = true  },
            new Trecho { a = new Vector3(-30.5f, 6.02f, -39.38f),  b = new Vector3(-21.7f, 6.02f, -39.38f),  varrer = false },
            new Trecho { a = new Vector3(-21.7f, 6.02f, -39.38f),  b = new Vector3(-6.5f, 6.02f, -39.38f),   varrer = true  },
            new Trecho { a = new Vector3(-6.5f, 6.02f, -39.38f),   b = new Vector3(-45.38f, 6.02f, -12.6f),  varrer = false },
        };

        public static bool EhDaPraca(Morador m) => m != null && m.name.Contains("Gari varrendo");

        Morador morador;
        Transform vassoura, raiz;
        float comprimento;
        Animator anim;        // esqueleto que toca os clipes: o motor (modelo Meshy) do morador
        Animator maoAnim;     // esqueleto visível que segura a vassoura (Genies, se carregou; senão o próprio motor)
        PlayableGraph graph;
        AnimationMixerPlayable mixer;
        AnimationClipPlayable pAtual, pAnterior;
        Clipe varrer, andar, atual, anterior;
        float fade = 1f;
        const float FADE = 0.3f;

        int trecho, ciclo, ciclos;
        Vector3 inicio, dir;
        float guinada, guinadaDe, tGiro;
        float escala = 1f;

        // eixos da vassoura no pivô (Objetos.Normalizar: maior eixo em Y, centro na origem)
        float sinalCabo = 1f;
        bool larguraEmX = true;

        public void Configurar(Morador m, Transform broom, float comp)
        {
            morador = m;
            vassoura = broom;
            comprimento = comp;
            varrer = Carregar("varrer_ida");
            andar = Carregar("andar_vassoura");
            if (varrer == null || andar == null) { Debug.LogWarning("VarredorPraca: clipes ausentes em Resources/Varrer"); enabled = false; return; }
            m.rotaPropria = true;
            var cc = GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            MedirVassoura();
            trecho = 0;
            ComecarTrecho(Rota[0].a, true);
            transform.SetPositionAndRotation(NoChao(inicio), Quaternion.LookRotation(dir));
            Montar();
        }

        static Clipe Carregar(string nome)
        {
            var clip = Resources.Load<AnimationClip>("Varrer/" + nome);
            var js = Resources.Load<TextAsset>("Varrer/" + nome);
            if (clip == null || js == null) return null;
            var o = JObject.Parse(js.text);
            var fr = (JArray)o["frames"];
            var c = new Clipe
            {
                clip = clip, n = fr.Count, passo = (float)o["passo_ciclo"],
                alturaQuadril = (float?)o["altura_quadril"] ?? 0.869f,
                cerdas = new Vector3[fr.Count], cabo = new Vector3[fr.Count], largura = new Vector3[fr.Count], avanco = new float[fr.Count],
            };
            c.duracao = (c.n - 1) / 30f;
            for (int i = 0; i < fr.Count; i++)
            {
                c.cerdas[i] = V(fr[i]["cerdas"]); c.cabo[i] = V(fr[i]["cabo"]); c.largura[i] = V(fr[i]["largura"]);
                c.avanco[i] = (float)fr[i]["avanco"];
                if (fr[i]["cerdas_r"] != null)
                {
                    c.cerR ??= new Vector3[fr.Count]; c.caboR ??= new Vector3[fr.Count]; c.largR ??= new Vector3[fr.Count]; c.pegaC ??= new float[fr.Count]; c.pegaB ??= new float[fr.Count];
                    c.cerR[i] = V(fr[i]["cerdas_r"]); c.caboR[i] = V(fr[i]["cabo_r"]); c.largR[i] = V(fr[i]["largura_r"]);
                    c.pegaC[i] = (float?)fr[i]["pega_cima"] ?? 0f; c.pegaB[i] = (float?)fr[i]["pega_baixo"] ?? 0f;
                }
            }
            return c;
        }

        static Vector3 V(JToken t) => new Vector3((float)t[0], (float)t[1], (float)t[2]);

        void MedirVassoura()
        {
            // cerdas: a ponta mais larga do maior eixo; largura: eixo com mais espalhamento nessa ponta
            float cima = 0f, baixo = 0f, sx = 0f, sz = 0f;
            float meio = comprimento * 0.3f / Mathf.Max(1e-4f, vassoura.lossyScale.y);
            foreach (var mf in vassoura.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.sharedMesh == null) continue;
                foreach (var v in mf.sharedMesh.vertices)
                {
                    var p = vassoura.InverseTransformPoint(mf.transform.TransformPoint(v));
                    float lat = new Vector2(p.x, p.z).magnitude;
                    if (p.y > meio) cima = Mathf.Max(cima, lat);
                    if (p.y < -meio) baixo = Mathf.Max(baixo, lat);
                    if (Mathf.Abs(p.y) > meio) { sx = Mathf.Max(sx, Mathf.Abs(p.x)); sz = Mathf.Max(sz, Mathf.Abs(p.z)); }
                }
            }
            sinalCabo = cima > baixo ? -1f : 1f;   // +1: cerdas em −Y
            larguraEmX = sx >= sz;
        }

        /// <summary>
        /// Os clipes tocam no motor (modelo Meshy, o que aparece quando o avatar Genies não carrega). O Personagem do
        /// morador para de tocar as animações antigas; o motor ganha um avatar Humanoid montado pelos ossos Mixamo.
        /// Se o Genies carregar, o EspelhoHumanoide copia a pose do motor para ele, como nos outros moradores.
        /// </summary>
        void Montar()
        {
            var p = GetComponent<Personagem>();
            var a = p != null ? p.Animator : GetComponentInChildren<Animator>();
            if (a == null) { Debug.LogWarning("VarredorPraca: sem Animator no motor"); return; }
            if (p != null) p.Pausar();
            if (a.avatar == null || !a.avatar.isValid || !a.avatar.isHuman) a.avatar = Avatares.EsqueletoHumano.Construir(a.transform);
            a.Rebind();
            if (a.avatar == null || !a.avatar.isHuman) { Debug.LogWarning("VarredorPraca: motor sem esqueleto humano"); return; }
            anim = a; maoAnim = a; raiz = a.transform;
            if (graph.IsValid()) graph.Destroy();
            graph = PlayableGraph.Create(name + "_varrer");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            mixer = AnimationMixerPlayable.Create(graph, 2);
            AnimationPlayableOutput.Create(graph, "varrer", anim).SetSourcePlayable(mixer);
            atual = null; pAtual = default; pAnterior = default;
            Trocar(Rota[trecho].varrer ? varrer : andar);
            graph.Evaluate(0f);
            var quadril = anim.GetBoneTransform(HumanBodyBones.Hips);
            float hq = quadril != null ? quadril.position.y - transform.position.y : 0f;
            escala = hq > 0.3f ? hq / Mathf.Max(0.3f, varrer.alturaQuadril) : 1f;
            ComecarTrecho(inicio, true);
            Debug.Log($"VarredorPraca: motor {a.name} humano={a.isHuman} quadril {hq:F3} m escala {escala:F3}");
        }

        /// <summary>O avatar Genies (visível) segue o motor pelo espelho; aqui só passa a vassoura para a mão dele.</summary>
        public void UsarVisual(Transform r)
        {
            if (r == null) return;
            foreach (var x in r.GetComponentsInChildren<Animator>(true))
                if (x.avatar != null && x.avatar.isValid && x.avatar.isHuman) { maoAnim = x; break; }
        }

        void Trocar(Clipe c)
        {
            if (atual == c) return;
            if (pAnterior.IsValid()) { graph.Disconnect(mixer, 1); pAnterior.Destroy(); }
            if (pAtual.IsValid())
            {
                graph.Disconnect(mixer, 0);
                pAnterior = pAtual;
                pAnterior.SetTime(0);            // quadro 0 = último quadro sem o avanço: casa com a raiz nova
                pAnterior.SetSpeed(0);
                graph.Connect(pAnterior, 0, mixer, 1);
            }
            anterior = atual;
            atual = c;
            pAtual = AnimationClipPlayable.Create(graph, c.clip);
            pAtual.SetApplyFootIK(false);
            pAtual.SetTime(0);
            graph.Connect(pAtual, 0, mixer, 0);
            fade = anterior == null ? 1f : 0f;
        }

        void ComecarTrecho(Vector3 de, bool primeiro)
        {
            var t = Rota[trecho];
            inicio = de;
            var d = t.b - de; d.y = 0f;
            float len = d.magnitude;
            dir = len > 1e-3f ? d / len : transform.forward;
            var c = t.varrer ? varrer : andar;
            ciclos = Mathf.Max(1, t.varrer ? Mathf.FloorToInt(len / (c.passo * escala)) : Mathf.RoundToInt(len / (c.passo * escala)));
            ciclo = 0;
            guinadaDe = primeiro ? Tri.YawDe(dir) : Tri.YawDe(transform.forward);
            guinada = Tri.YawDe(dir);
            tGiro = primeiro ? 1f : 0f;
            if (graph.IsValid()) Trocar(c);
        }

        Vector3 NoChao(Vector3 p)
        {
            if (Physics.Raycast(p + Vector3.up * 1.5f, Vector3.down, out var h, 4f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore))
                p.y = h.point.y;
            return p;
        }

        float tAtual;

        // pose do motor antes da cópia para o Genies (EspelhoHumanoide, LateUpdate)
        void Update()
        {
            if (!graph.IsValid() || anim == null || atual == null) return;
            float dt = Time.deltaTime;
            float t = (float)pAtual.GetTime() + dt;
            if (t >= atual.duracao)
            {
                t -= atual.duracao;
                ciclo++;
                if (ciclo >= ciclos)
                {
                    // próximo trecho começa onde o corpo está
                    var corpo = inicio + dir * (atual.passo * escala * ciclo);
                    trecho = (trecho + 1) % Rota.Length;
                    ComecarTrecho(corpo, false);
                    t = 0f;
                }
            }
            pAtual.SetTime(t);
            fade = Mathf.Min(1f, fade + dt / FADE);
            mixer.SetInputWeight(0, fade);
            mixer.SetInputWeight(1, pAnterior.IsValid() ? 1f - fade : 0f);
            if (fade >= 1f && pAnterior.IsValid()) { graph.Disconnect(mixer, 1); pAnterior.Destroy(); anterior = null; }

            // raiz: início do trecho + ciclos completos (o avanço dentro do ciclo já está na pose)
            tGiro = Mathf.Min(1f, tGiro + dt / 1.2f);
            float g = Mathf.LerpAngle(guinadaDe * Mathf.Rad2Deg, guinada * Mathf.Rad2Deg, Mathf.SmoothStep(0f, 1f, tGiro)) * Mathf.Deg2Rad;
            var pos = NoChao(inicio + dir * (atual.passo * escala * ciclo));
            transform.SetPositionAndRotation(pos, Tri.Rot(g));
            graph.Evaluate(0f);
            tAtual = t;
        }

        // vassoura na mão que se vê, depois da cópia de pose
        void LateUpdate()
        {
            if (!graph.IsValid() || atual == null) return;
            if (atual.cerR != null) VassouraNoCorpo(tAtual); else ColocarVassoura(tAtual);
        }

        void ColocarVassoura(float t)
        {
            if (!BaseMao(out var h, out var X, out var Y, out var Z)) { ColocarVassouraSemDedos(); return; }
            AmostrarClipe(atual, t, out var cer, out var cab, out var lar);
            if (anterior != null && fade < 1f)
            {
                AmostrarClipe(anterior, 0f, out var cer0, out var cab0, out var lar0);
                cer = Vector3.Lerp(cer0, cer, fade); cab = Vector3.Slerp(cab0, cab, fade); lar = Vector3.Slerp(lar0, lar, fade);
            }
            var cerdas = h + X * cer.x + Y * cer.y + Z * cer.z;
            var up = (X * cab.x + Y * cab.y + Z * cab.z).normalized;
            var larg = (X * lar.x + Y * lar.y + Z * lar.z);
            larg = (larg - up * Vector3.Dot(larg, up)).normalized;
            var cima = up * sinalCabo;
            var frente = larguraEmX ? Vector3.Cross(larg, cima) : larg;
            if (frente.sqrMagnitude < 1e-6f) return;
            vassoura.SetPositionAndRotation(cerdas + up * (comprimento * 0.5f), Quaternion.LookRotation(frente, cima));
        }


        /// <summary>
        /// Vassoura exatamente na trajetória do Blender (no referencial do corpo, na escala deste morador) e as mãos do
        /// motor fechadas no cabo por IK de dois ossos: varrendo, a esquerda na pegada de cima e a direita na de baixo;
        /// andando, só a direita.
        /// </summary>
        void VassouraNoCorpo(float t)
        {
            var c = atual;
            float f = Mathf.Clamp(t * 30f, 0f, c.n - 1.001f); int i = (int)f; float k = f - i;
            var cerL = Vector3.Lerp(c.cerR[i], c.cerR[i + 1], k);
            var cabL = Vector3.Slerp(c.caboR[i], c.caboR[i + 1], k);
            var larL = Vector3.Slerp(c.largR[i], c.largR[i + 1], k);
            float pc = Mathf.Lerp(c.pegaC[i], c.pegaC[i + 1], k), pb = Mathf.Lerp(c.pegaB[i], c.pegaB[i + 1], k);
            var r = transform;
            Vector3 L(Vector3 v) => r.right * v.x + r.up * v.y + r.forward * v.z;
            var cerdas = r.position + L(cerL) * escala;
            var eixo = L(cabL).normalized;
            var larg = L(larL); larg = (larg - eixo * Vector3.Dot(larg, eixo)).normalized;
            var cimaV = eixo * sinalCabo;
            var frente = larguraEmX ? Vector3.Cross(larg, cimaV) : larg;
            if (frente.sqrMagnitude > 1e-6f)
                vassoura.SetPositionAndRotation(cerdas + eixo * (comprimento * 0.5f), Quaternion.LookRotation(frente, cimaV));
            var a = anim; if (a == null) return;
            if (pc > 0.01f) Pegar(a, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, cerdas + eixo * (pc * escala), -r.right);
            if (pb > 0.01f) Pegar(a, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, cerdas + eixo * (pb * escala), r.right);
        }

        /// <summary>Leva o centro do punho (7 cm além do pulso) ao ponto do cabo; cotovelo para fora e para trás.</summary>
        void Pegar(Animator a, HumanBodyBones ombro, HumanBodyBones cotovelo, HumanBodyBones pulso, Vector3 alvo, Vector3 fora)
        {
            var o = a.GetBoneTransform(ombro); var c = a.GetBoneTransform(cotovelo); var p = a.GetBoneTransform(pulso);
            if (o == null || c == null || p == null) return;
            for (int it = 0; it < 2; it++)
            {
                var dirMao = (p.position - c.position).normalized;
                var dica = c.position + fora * 0.3f - transform.forward * 0.25f - Vector3.up * 0.2f;
                IK.DoisOssos(o, c, p, alvo - dirMao * (0.07f * escala), dica);
            }
        }

        /// <summary>Centro do punho fechado: 7 cm além do pulso, na direção do antebraço (o rig Meshy não tem dedos).</summary>
        static Vector3 Punho(Animator a, HumanBodyBones mao, HumanBodyBones antebraco, float esc)
        {
            var m = a.GetBoneTransform(mao); var ab = a.GetBoneTransform(antebraco);
            if (m == null || ab == null) return m != null ? m.position : Vector3.zero;
            return m.position + (m.position - ab.position).normalized * (0.07f * esc);
        }

        /// <summary>
        /// Esqueleto sem dedos (modelo Meshy): varrendo, o cabo passa pelos dois punhos (mão esquerda em cima, como no
        /// Blender) e as cerdas ficam a 1,25 m do punho de cima, nunca abaixo do chão; andando, a vassoura fica na mão
        /// direita, em pé, levemente inclinada para a frente.
        /// </summary>
        void ColocarVassouraSemDedos()
        {
            var a = anim; if (a == null) return;
            var up = Vector3.up; var fr = transform.forward;
            Vector3 cima, eixo;
            if (atual == varrer)
            {
                cima = Punho(a, HumanBodyBones.LeftHand, HumanBodyBones.LeftLowerArm, escala);
                var baixo = Punho(a, HumanBodyBones.RightHand, HumanBodyBones.RightLowerArm, escala);
                eixo = cima - baixo;
                if (eixo.sqrMagnitude < 1e-4f || eixo.normalized.y < 0.25f) eixo = up * 0.6f + fr * 0.4f;
                eixo.Normalize();
            }
            else
            {
                cima = Punho(a, HumanBodyBones.RightHand, HumanBodyBones.RightLowerArm, escala);
                eixo = (up + fr * 0.1f).normalized;
            }
            float dist = (atual == varrer ? 1.25f : 0.74f) * escala;
            float chao = transform.position.y + 0.005f;
            if (Physics.Raycast(cima, Vector3.down, out var hc, 3f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) chao = hc.point.y + 0.005f;
            if (eixo.y > 1e-3f) dist = Mathf.Min(dist, (cima.y - chao) / eixo.y);
            var cerdas = cima - eixo * dist;
            var larg = fr - eixo * Vector3.Dot(fr, eixo);
            if (larg.sqrMagnitude < 1e-4f) larg = transform.right;
            larg.Normalize();
            var cimaV = eixo * sinalCabo;
            var frente = larguraEmX ? Vector3.Cross(larg, cimaV) : larg;
            vassoura.SetPositionAndRotation(cerdas + eixo * (comprimento * 0.5f), Quaternion.LookRotation(frente, cimaV));
        }

        static void AmostrarClipe(Clipe c, float t, out Vector3 cer, out Vector3 cab, out Vector3 lar)
        {
            float f = Mathf.Clamp(t * 30f, 0f, c.n - 1.001f);
            int i = (int)f; float k = f - i;
            cer = Vector3.Lerp(c.cerdas[i], c.cerdas[i + 1], k);
            cab = Vector3.Slerp(c.cabo[i], c.cabo[i + 1], k);
            lar = Vector3.Slerp(c.largura[i], c.largura[i + 1], k);
        }

        /// <summary>Mesmo referencial do Blender: Y pulso→médio, X indicador→mindinho, Z para o polegar.</summary>
        bool BaseMao(out Vector3 h, out Vector3 X, out Vector3 Y, out Vector3 Z)
        {
            h = X = Y = Z = Vector3.zero;
            var a = maoAnim != null ? maoAnim : anim;
            if (a == null) return false;
            var mao = a.GetBoneTransform(HumanBodyBones.RightHand);
            var medio = a.GetBoneTransform(HumanBodyBones.RightMiddleProximal);
            var ind = a.GetBoneTransform(HumanBodyBones.RightIndexProximal);
            var min = a.GetBoneTransform(HumanBodyBones.RightLittleProximal);
            var pol = a.GetBoneTransform(HumanBodyBones.RightThumbProximal);
            if (mao == null || medio == null || ind == null || min == null || pol == null) return false;
            h = mao.position;
            Y = (medio.position - h).normalized;
            X = min.position - ind.position; X = (X - Y * Vector3.Dot(X, Y)).normalized;
            Z = pol.position - h; Z = (Z - Y * Vector3.Dot(Z, Y) - X * Vector3.Dot(Z, X)).normalized;
            return true;
        }

        void OnDestroy()
        {
            if (graph.IsValid()) graph.Destroy();
        }
    }
}
