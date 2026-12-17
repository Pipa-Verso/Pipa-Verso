using System;
using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.Avatares
{
    /// <summary>
    /// 30/10/2026 (Eduardo: o Digo troca de roupa a cada dia das missões; 4 conjuntos APROVADOS no Blender): mostra no Digo novo
    /// só o conjunto do dia. 0 = camiseta vermelha + bermuda; 1 = camiseta listrada Q1 + bermuda B2 + boné N1; 2 = moletom M5 +
    /// calça C1; 3 = camiseta Q3 + boné N3 + calça C4 (tênis e meias em todos). O dia é o mesmo das Missões Diárias
    /// (<see cref="Diarias.RegrasDiarias.Hoje"/>, meia-noite de Brasília) e a roupa gira de um em um dia, sem repetir em dias seguidos.
    /// </summary>
    public class DigoRoupaDoDia : MonoBehaviour
    {
        [Serializable]
        public class Conjunto
        {
            public string nome;
            /// <summary>Objetos do conjunto (corpo recortado debaixo dele + peças).</summary>
            public List<GameObject> objetos = new List<GameObject>();
        }

        public List<Conjunto> conjuntos = new List<Conjunto>();
        /// <summary>-1 = pelo dia das diárias; 0..3 = fixo (teste).</summary>
        public int fixo = -1;

        int atual = -2;
        float proxima;

        /// <summary>Conjunto que o Digo usa no dia (de 0 a n-1).</summary>
        public static int DoDia(int dia, int n) => n <= 0 ? 0 : ((dia % n) + n) % n;

        public int Atual => atual;

        void OnEnable() { atual = -2; Aplicar(); }

        void Update()
        {
            if (Time.unscaledTime < proxima) return;
            proxima = Time.unscaledTime + 5f;
            Aplicar();
        }

        void Aplicar()
        {
            int n = fixo >= 0 ? fixo : DoDia(Diarias.RegrasDiarias.Hoje(), conjuntos.Count);
            if (n == atual) return;
            atual = n;
            // apaga primeiro e acende depois: tênis e meias estão em todos os conjuntos
            for (int i = 0; i < conjuntos.Count; i++)
                if (i != n) foreach (var o in conjuntos[i].objetos) if (o != null) o.SetActive(false);
            if (n >= 0 && n < conjuntos.Count) foreach (var o in conjuntos[n].objetos) if (o != null) o.SetActive(true);
            SoltarDesligados(n);
        }

        /// <summary>
        /// 07/11/2026 (agente QQ, b10/b11; censo da b10: 35 MB de textura de personagem só em objeto desligado — Moletom_M5_Digo,
        /// Camiseta_Q1/Q3_Digo, Calca_C1/C4_Digo, Bone_N1/N3, 1024 cada, cor + normal + metal): os 3 conjuntos fora do dia ficavam com
        /// as texturas na memória. No player elas voltam ao disco (Resources.UnloadAsset; o prefab do Digo é de Resources): o objeto
        /// continua valendo e o Unity relê do disco quando o conjunto acender (troca de dia). As do conjunto do dia não saem.
        /// </summary>
        void SoltarDesligados(int n)
        {
#if !UNITY_EDITOR
            var ficam = new System.Collections.Generic.HashSet<Texture>(); var ids = new System.Collections.Generic.List<int>();
            void Juntar(GameObject o, System.Collections.Generic.HashSet<Texture> em)
            {
                foreach (var r in o.GetComponentsInChildren<Renderer>(true))
                    foreach (var m in r.sharedMaterials)
                    {
                        if (m == null) continue;
                        m.GetTexturePropertyNameIDs(ids);
                        foreach (var id in ids) { var t = m.GetTexture(id); if (t != null) em.Add(t); }
                    }
            }
            if (n >= 0 && n < conjuntos.Count) foreach (var o in conjuntos[n].objetos) if (o != null) Juntar(o, ficam);
            var sair = new System.Collections.Generic.HashSet<Texture>();
            for (int i = 0; i < conjuntos.Count; i++) if (i != n) foreach (var o in conjuntos[i].objetos) if (o != null) Juntar(o, sair);
            foreach (var t in sair)
            {
                if (ficam.Contains(t) || t is RenderTexture) continue;
                try { Resources.UnloadAsset(t); } catch (Exception) { /* criada em tempo de execução: fica */ }
            }
#endif
        }
    }
}
