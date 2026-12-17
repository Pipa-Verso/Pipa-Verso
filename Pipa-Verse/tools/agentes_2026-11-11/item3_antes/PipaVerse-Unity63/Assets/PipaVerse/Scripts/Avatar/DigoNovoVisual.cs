using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.Avatares
{
    /// <summary>
    /// 30/10/2026 (Eduardo APROVOU o Digo novo — cabeça do Meshy no corpo Genies, roupa 0 e os 3 conjuntos): o Digo da cena passa
    /// a aparecer com o modelo novo (Resources/DigoGenies2/Digo_genies2, malhas presas ao esqueleto padrão dos avatares).
    /// O modelo antigo continua por baixo, invisível, como "motor": o Personagem dele segue tocando as animações feitas à mão
    /// para o Digo (acenar, falar, comemorar, pipa, BMX) e o olhar; a pose humanoide é copiada a cada quadro para o modelo novo
    /// (<see cref="EspelhoHumanoide"/>, o mesmo caminho dos moradores antigos). Assim tudo que procura o Digo, a mão dele ou o
    /// Personagem continua igual. Rosto: piscar e olhar pela <see cref="ExpressaoFacial"/> (formas EYES_* da cabeça nova).
    /// </summary>
    public class DigoNovoVisual : MonoBehaviour
    {
        public const string Caminho = "DigoGenies2/Digo_genies2";

        static readonly Dictionary<string, Avatar> avataresMotor = new Dictionary<string, Avatar>();

        public Transform Visual { get; private set; }
        public Transform Motor { get; private set; }
        readonly List<Renderer> antigos = new List<Renderer>();
        EspelhoHumanoide espelho;
        CarretelNaMao carretelVisto;

        GameObject prefab;

        IEnumerator Start()
        {
            // 05/11/2026 (agente HH, ativação travada): o Resources.Load síncrono do Digo novo lia malhas e texturas do disco num
            // quadro da barra (~200–500 ms). Agora o prefab vem em segundo plano (LoadAsync) enquanto o Personagem prepara o modelo
            // antigo, e a montagem (igual à de antes) entra na FilaCarga — a tela de carregamento espera por ela.
            var rq = Resources.LoadAsync<GameObject>(Caminho);
            // espera o Personagem preparar o modelo antigo (Animator e clipes)
            for (int i = 0; i < 3; i++) yield return null;
            while (!rq.isDone) yield return null;
            prefab = rq.asset as GameObject;
            FilaCarga.Pedir(this, "DigoNovoVisual.Montar", Montar);
        }

        /// <summary>Raiz do modelo antigo ativo (a que tem a malha e o "Hips"); os desligados (Digo_antigo_desligado_*) ficam de fora.</summary>
        Transform AcharMotor()
        {
            for (int i = 0; i < transform.childCount; i++)
            {
                var c = transform.GetChild(i);
                if (!c.gameObject.activeInHierarchy || c == Visual) continue;
                if (c.GetComponentInChildren<SkinnedMeshRenderer>(false) == null) continue;
                if (Achar(c, "Hips") != null) return c;
            }
            return null;
        }

        static Transform Achar(Transform t, string nome)
        {
            if (t.name == nome) return t;
            for (int i = 0; i < t.childCount; i++)
            {
                var r = Achar(t.GetChild(i), nome);
                if (r != null) return r;
            }
            return null;
        }

        void Montar()
        {
            var pf = prefab != null ? prefab : Resources.Load<GameObject>(Caminho);
            if (pf == null) { Debug.LogWarning("DigoNovoVisual: prefab ausente (Resources/" + Caminho + ")"); return; }
            Motor = AcharMotor();
            if (Motor == null) { Debug.LogWarning("DigoNovoVisual: modelo antigo do Digo não achado"); return; }
            string chave = Motor.name;
            if (!avataresMotor.TryGetValue(chave, out var av) || av == null)
                avataresMotor[chave] = av = EsqueletoHumano.Construir(Motor);
            if (av == null) { Debug.LogWarning("DigoNovoVisual: sem avatar humanoide do modelo antigo"); return; }
            var go = Instantiate(pf, transform, false);
            go.name = "Digo_visual_novo";
            Visual = go.transform;
            Visual.localPosition = Vector3.zero; Visual.localRotation = Quaternion.identity; Visual.localScale = Vector3.one;
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = gameObject.layer;
            var anim = go.GetComponent<Animator>();
            anim.runtimeAnimatorController = null;
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            espelho = go.AddComponent<EspelhoHumanoide>();
            espelho.Configurar(av, Motor, anim, Visual);
            if (!espelho.Ativo)
            {
                Debug.LogWarning("DigoNovoVisual: cópia de pose não montou; fica o modelo antigo");
                Destroy(go); Visual = null; return;
            }
            if (go.GetComponent<ExpressaoFacial>() == null) go.AddComponent<ExpressaoFacial>();
            antigos.Clear();
            antigos.AddRange(Motor.GetComponentsInChildren<SkinnedMeshRenderer>(true));
            Esconder();
            Debug.Log($"DIGO_NOVO: visual montado sobre {Motor.name} (conjunto {go.GetComponent<DigoRoupaDoDia>()?.Atual})");
        }

        void Esconder()
        {
            foreach (var r in antigos) if (r != null && r.enabled) r.enabled = false;
        }

        void LateUpdate()
        {
            if (Visual == null) return;
            Esconder();   // quem religar a malha antiga (LOD, cena) não pode mostrar os dois Digos
            // a linha do carretel sai da mão do modelo novo, não da do motor escondido (o carretel nasce quando o Digo empina)
            var car = GetComponent<CarretelNaMao>();
            if (car != carretelVisto) { carretelVisto = car; if (car != null) car.UsarVisual(Visual); }
        }

        void OnDestroy()
        {
            foreach (var r in antigos) if (r != null) r.enabled = true;
        }
    }
}
