using System;
using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// Nível de simulação dos personagens por distância (07/10/2026, Eduardo: "em vez de reduzir quantidade ... tudo vai
    /// carregando conforme o local que estamos"). Ninguém é apagado: moradores, motoristas e cães continuam andando e fazendo
    /// o que fazem; só o acabamento caro é ligado conforme a câmera chega perto.
    ///  • Perto (até <see cref="Perto"/> m e na tela): tudo ligado.
    ///  • Médio (até <see cref="Medio"/> m e na tela): sem rosto animado e sem correção de braço no corpo (o pé colado no chão
    ///    fica ligado até o Médio: desligado, o pé flutuava 15–28 cm).
    ///  • Longe ou fora da tela: também sem cópia de pose para o avatar visível e animador só calcula o necessário
    ///    (Animator.cullingMode = CullCompletely); quando volta à tela, tudo religa no mesmo quadro de verificação (0,2 s).
    /// O jogador e a tela de criação de personagem nunca entram.
    /// </summary>
    public class LodPersonagens : MonoBehaviour
    {
        public float Perto = 35f;
        public float Medio = 90f;
        public float Intervalo = 0.2f;

        // PesNoChaoNpc na camada de pose (07/10): desligado a 35–90 m o pé flutuava 15–28 cm, visível
        static readonly string[] Acabamento = { "ExpressaoFacial", "SemPenetracao", "TingirRoupas" };
        static readonly string[] Pose = { "EspelhoHumanoide", "AndarGenies", "ObjetosNoVisual", "PoseCalculadaGenies", "PesNoChaoNpc" };

        // âncora = onde o personagem REALMENTE está (o motor/Morador). A raiz do avatar Genies não tem pai e só segue o motor
        // enquanto a cópia de pose (EspelhoHumanoide) está ligada; medir pela raiz desligada usava a posição velha e ela nunca
        // religava -> boneco congelado longe do NPC (bug de 07/10, "NPCs sem animação, fantasmas"). Todos os componentes de um
        // personagem decidem juntos pela âncora.
        class Item { public Behaviour b; public Transform ancora; public Avatares.AvatarJogador av; public int nivel; }
        class Anim { public Animator a; public AnimatorCullingMode original; }
        readonly List<Item> acab = new List<Item>(), pose = new List<Item>();
        readonly List<Anim> anims = new List<Anim>();
        // quem EU desliguei (a lista é refeita a cada 5 s; sem isto, o que eu desliguei parecia "desligado por outro" e nunca
        // mais voltava: moradores em pose T e deslizando — bug de 07/10)
        readonly HashSet<Behaviour> desligadosPorMim = new HashSet<Behaviour>();
        float proximo, proximaBusca;
        Camera cam;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Criar()
        {
            if (FindFirstObjectByType<LodPersonagens>() != null) return;
            var go = new GameObject("LodPersonagens"); DontDestroyOnLoad(go); go.AddComponent<LodPersonagens>();
        }

        static bool DoJogador(Transform t)
        {
            var r = t.root.name;
            return r == "Jogador" || r.Contains("Criacao") || r.Contains("CameraPrincipal") || t.GetComponentInParent<AvatarJogadorMarca>() != null;
        }

        void Buscar()
        {
            acab.Clear(); pose.Clear(); anims.Clear();
            var raizes = new Dictionary<Transform, Transform>();          // raiz visível (Genies) -> motor (onde o NPC está)
            var avPorRaiz = new Dictionary<Transform, Avatares.AvatarJogador>();
            foreach (var av in FindObjectsByType<Avatares.AvatarJogador>(FindObjectsSortMode.None))
                if (av != null && av.Raiz != null && av.Raiz != av.transform && !DoJogador(av.transform)) { raizes[av.Raiz] = av.transform; avPorRaiz[av.Raiz] = av; }
            Transform Ancora(Transform t)
            {
                for (var x = t; x != null; x = x.parent) if (raizes.TryGetValue(x, out var m)) return m;
                return t;
            }
            foreach (var b in FindObjectsByType<Behaviour>(FindObjectsSortMode.None))
            {
                if (b == null || DoJogador(b.transform)) continue;
                var n = b.GetType().Name;
                if (Array.IndexOf(Acabamento, n) >= 0) acab.Add(new Item { b = b, ancora = Ancora(b.transform), nivel = -1 });
                else if (Array.IndexOf(Pose, n) >= 0)
                {
                    // a cópia de pose da raiz visível também esconde/mostra o avatar: parado longe do motor seria estátua congelada
                    Avatares.AvatarJogador dono = null;
                    if (n == "EspelhoHumanoide") avPorRaiz.TryGetValue(b.transform, out dono);
                    pose.Add(new Item { b = b, ancora = Ancora(b.transform), av = dono, nivel = -1 });
                }
            }
            foreach (var a in FindObjectsByType<Animator>(FindObjectsSortMode.None))
                if (a != null && !DoJogador(a.transform)) anims.Add(new Anim { a = a, original = a.cullingMode });
        }

        void Update()
        {
            if (Time.unscaledTime < proximo) return;
            proximo = Time.unscaledTime + Intervalo;
            if (Time.unscaledTime >= proximaBusca) { Buscar(); proximaBusca = Time.unscaledTime + 5f; }     // NPCs nascem/mudam aos poucos
            if (cam == null) cam = Camera.main; if (cam == null) return;
            var olho = cam.transform.position;
            foreach (var it in acab) Aplicar(it, olho, false);
            foreach (var it in pose) Aplicar(it, olho, true);
            // Animator NÃO é mexido: o "motor" dos moradores é invisível, e com CullCompletely ele parava de animar mesmo perto
        }

        int Nivel(Vector3 p, Vector3 olho)
        {
            float d = (p - olho).magnitude;
            var v = cam.WorldToViewportPoint(p + Vector3.up);
            bool naTela = v.z > -2f && v.x > -0.25f && v.x < 1.25f && v.y > -0.4f && v.y < 1.4f;
            if (d < 8f) return 0;                                            // colado na câmera: sempre completo
            if (!naTela || d > Medio) return 2;
            return d > Perto ? 1 : 0;
        }

        void Aplicar(Item it, Vector3 olho, bool ePose)
        {
            if (it.b == null) return;
            int nv = Nivel((it.ancora != null ? it.ancora : it.b.transform).position, olho);
            if (nv == it.nivel) return;
            bool ligado = ePose ? nv < 2 : nv == 0;
            if (!it.b.enabled && !desligadosPorMim.Contains(it.b)) { it.nivel = nv; return; }   // desligado por outro sistema: não mexo
            it.b.enabled = ligado; it.nivel = nv;
            if (it.av != null) it.av.Visivel(ligado);
            if (ligado) desligadosPorMim.Remove(it.b); else desligadosPorMim.Add(it.b);
        }
    }

    /// <summary>Marca opcional para excluir um objeto (e filhos) do <see cref="LodPersonagens"/>.</summary>
    public class AvatarJogadorMarca : MonoBehaviour { }
}
