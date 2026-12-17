using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PipaVerse.GTA4
{
    /// <summary>
    /// 23/11/2026 (P03, Eduardo: "bancos quebrados — ripas soltas, atravessadas, encosto torto"). Desde a cidade por partes
    /// (06/11, levada ao Play do editor no O12F de 12–13/11), o gerador de setores deixa no NÚCLEO o colisor dos bancos e dos
    /// postes de rua (<c>CidadeSetoresCenas.ColisorFica</c>: "banco", "rua"…) num objeto separado "&lt;nome&gt;_colisor", e o visual
    /// desce sozinho para a cena perto com a marca <see cref="ObjetoRuaNoSetor"/>. Ao chegar, o <see cref="InstaladorObjetosRua"/>
    /// não achava colisor no objeto e punha uma CAIXA nova, com corpo e quebra — e o colisor antigo continuava parado no lugar,
    /// invisível. Resultado: dois sólidos no mesmo lugar; o banco solto/quebrado nascia dentro do fantasma, os pedaços ficavam
    /// presos nele (ripas atravessadas no ar no formato do banco) e, depois, sobrava um banco invisível onde se bate.
    /// <para>Aqui o objeto volta a ser como era antes das partes: o colisor do núcleo é COPIADO para o próprio objeto (mesma malha
    /// e mesmas medidas) e o do núcleo fica desligado enquanto o objeto existe. Quando a cena do setor sai (o objeto é destruído),
    /// o do núcleo volta a valer, para quem sonda a cidade longe do jogador (lugares de sentar, NPCs, trânsito).</para>
    /// </summary>
    public class ColisorDoSetorNoObjeto : MonoBehaviour
    {
        /// <summary>Colisores do núcleo assumidos por este objeto (religados quando ele sai).</summary>
        readonly List<Collider> fantasmas = new List<Collider>();

        static Dictionary<string, List<Collider>> indice;
        static Scene cenaIndice;
        /// <summary>Quantos objetos assumiram o colisor do núcleo nesta partida (prova).</summary>
        public static int Assumidos { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Zerar() { indice = null; Assumidos = 0; }

        /// <summary>Colisores separados no núcleo ("…_colisor" com <see cref="PipaVerse.Mundo.ColisorSetor"/>), por nome do original.</summary>
        static Dictionary<string, List<Collider>> Indice()
        {
            bool velho = indice == null || !cenaIndice.IsValid() || !cenaIndice.isLoaded;
            if (!velho) return indice;
            indice = new Dictionary<string, List<Collider>>();
            foreach (var m in Object.FindObjectsByType<PipaVerse.Mundo.ColisorSetor>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var n = m.name; if (!n.EndsWith("_colisor")) continue;
                n = n.Substring(0, n.Length - "_colisor".Length);
                if (!indice.TryGetValue(n, out var l)) indice[n] = l = new List<Collider>();
                foreach (var c in m.GetComponents<Collider>()) l.Add(c);
                cenaIndice = m.gameObject.scene;
            }
            return indice;
        }

        /// <summary>
        /// O objeto (sem colisor sólido próprio) tem o colisor separado no núcleo, no mesmo lugar? Copia para ele, desliga o do núcleo
        /// e devolve true. Sem colisor separado, false (quem chama segue como antes: caixa das malhas).
        /// </summary>
        public static bool Assumir(GameObject go)
        {
            if (go == null || !Indice().TryGetValue(go.name, out var lista)) return false;
            var t = go.transform; ColisorDoSetorNoObjeto dono = null;
            foreach (var f in lista)
            {
                if (f == null || f.isTrigger) continue;
                var ft = f.transform;
                // o mesmo objeto: mesma posição e giro (o gerador copia o transform do original no mundo)
                if ((ft.position - t.position).sqrMagnitude > 0.05f * 0.05f || Quaternion.Angle(ft.rotation, t.rotation) > 1f) continue;
                if (!Copiar(f, go)) continue;
                // 01/12/2026: TryGetComponent — no editor o GetComponent sem o componente devolve um "nulo falso" que o ?? não pega
                // (o dono virava um objeto morto: o OnDestroy nunca rodava e o colisor do núcleo não voltava)
                if (dono == null && !go.TryGetComponent(out dono)) dono = go.AddComponent<ColisorDoSetorNoObjeto>();
                dono.fantasmas.Add(f);
                f.enabled = false;
            }
            if (dono == null) return false;
            Assumidos++;
            return true;
        }

        static bool Copiar(Collider de, GameObject para)
        {
            Collider novo;
            switch (de)
            {
                case MeshCollider m:
                    if (m.sharedMesh == null) return false;
                    var nm = para.AddComponent<MeshCollider>(); nm.sharedMesh = m.sharedMesh; nm.convex = m.convex; nm.cookingOptions = m.cookingOptions; novo = nm; break;
                case BoxCollider b:
                    var nb = para.AddComponent<BoxCollider>(); nb.center = b.center; nb.size = b.size; novo = nb; break;
                case SphereCollider s:
                    var ns = para.AddComponent<SphereCollider>(); ns.center = s.center; ns.radius = s.radius; novo = ns; break;
                case CapsuleCollider c:
                    var nc = para.AddComponent<CapsuleCollider>(); nc.center = c.center; nc.radius = c.radius; nc.height = c.height; nc.direction = c.direction; novo = nc; break;
                default: return false;
            }
            novo.sharedMaterial = de.sharedMaterial;
            novo.isTrigger = false;
            // a escala do fantasma é a lossyScale do original; a do objeto é a mesma (mesmo transform no mundo)
            return true;
        }

        void OnDestroy()
        {
            // a cena do setor saiu (ou o jogo acabou): o colisor do núcleo volta a valer. Banco quebrado/solto NÃO religa (OnDisable não).
            // 01/12/2026 (bug 3): colisor de vegetação do núcleo segue a regra do ColisorSoComVisual (só ligado com o visual carregado),
            // senão o tronco invisível voltava assim que a cena saía
            foreach (var f in fantasmas)
            {
                if (f == null) continue;
                if (ColisorSoComVisual.Controla(f)) ColisorSoComVisual.Reaplicar(f); else f.enabled = true;
            }
            fantasmas.Clear();
        }
    }
}
