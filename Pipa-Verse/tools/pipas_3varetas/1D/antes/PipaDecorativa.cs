using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// 17/10/2026: pipa (ou tira de rabiola) de cenário com a pipa REALISTA aprovada (<see cref="PipaRealista"/>), no lugar das
    /// pipas lisas dos modelos (Hall da Fama, oficina do Digo, quarto do Prólogo, casa G129). Fica na cena só com cor e
    /// tamanho; a malha e os materiais (que nascem em tempo de jogo) são montados no Awake.
    /// Pipa: bico em +Y, frente (lado do cabresto) em +Z; o objeto fica no centro do losango.
    /// Tira: atravessada em X, ao longo da linha em Y (pendurada num varal: girar o objeto).
    /// </summary>
    public class PipaDecorativa : MonoBehaviour
    {
        public enum Tipo { Pipa, Tira }
        public Tipo tipo = Tipo.Pipa;
        public Color cima = Color.white, baixo = Color.white;
        /// <summary>Altura do losango (m) ou, na tira, comprimento de ponta a ponta.</summary>
        public float altura = 0.62f;
        public bool comRabiola;
        public Color[] coresRabiola;
        /// <summary>Encolhe a rabiola parada (1 = 2 m na pipa de 62 cm).</summary>
        public float escalaRabiola = 1f;
        /// <summary>18/10/2026: material da vela (papel, plástico liso ou tecido de guarda-chuva — as impermeáveis da loja).</summary>
        public MaterialPipa material = MaterialPipa.Papel;

        void Awake()
        {
            if (tipo == Tipo.Tira)
            {
                var t = new GameObject("tira", typeof(MeshFilter), typeof(MeshRenderer));
                t.transform.SetParent(transform, false);
                t.transform.localScale = Vector3.one * (altura / 0.27f);   // a malha do laço tem 27 cm
                t.GetComponent<MeshFilter>().sharedMesh = Rabiola.MalhaLaco();
                t.GetComponent<MeshRenderer>().sharedMaterial = Rabiola.MaterialLaco(cima);
                return;
            }
            // 11/11/2026 (Eduardo: "coloca rabiola em todas"): toda pipa de cenário tem rabiola; a que não tinha ganha uma curta
            var g = PipaRealista.Construir(cima, baixo, true, coresRabiola, comRabiola ? escalaRabiola : 0.3f, material: material);
            g.transform.SetParent(transform, false);
            // o Corpo tem 1 m (ponta de baixo −0,45, bico +0,55): centro do losango em +0,05
            g.transform.localScale = Vector3.one * altura;
            g.transform.localPosition = new Vector3(0f, -0.05f * altura, 0f);
            foreach (var x in g.GetComponentsInChildren<Transform>(true)) x.gameObject.layer = gameObject.layer;
        }
    }
}
