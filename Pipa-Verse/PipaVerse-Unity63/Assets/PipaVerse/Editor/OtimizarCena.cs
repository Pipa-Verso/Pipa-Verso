using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace PipaVerse.Editor
{
    /// <summary>
    /// Último passo do MontarTudo: tira da cena o que pesa sem aparecer.
    /// - Vasos e detalhes pequenos: sem sombra projetada e numa camada que a câmera corta
    ///   a 60 m (DistanciaDeCorte).
    /// - Carros: peças com esqueleto (o fusca veio assim) viram malha comum; o carro
    ///   inteiro some quando fica pequeno na tela (LODGroup).
    /// - Árvores: somem quando ficam minúsculas na tela; as do morro de fundo não
    ///   projetam sombra (estão fora da distância de sombra de qualquer jeito).
    /// - Salas das lojas: desligadas; o Jogo liga só a sala em que o jogador entra.
    /// Idempotente: pode rodar de novo na mesma cena.
    /// </summary>
    public static class OtimizarCena
    {
        [MenuItem("Pipa Verse/Otimizar cena")]
        public static string Otimizar()
        {
            var antes = Contar();
            int vasos = 0, carros = 0, pecasEsqueleto = 0, arvores = 0, salas = 0;

            // ------------------------------------------------ vasos / detalhes
            var raizVasos = GameObject.Find("Vasos");
            if (raizVasos != null)
                foreach (var r in raizVasos.GetComponentsInChildren<Renderer>(true))
                {
                    r.shadowCastingMode = ShadowCastingMode.Off;
                    r.gameObject.layer = DistanciaDeCorte.Camada;
                    vasos++;
                }

            // ------------------------------------------------ cidade: fios finos e morro de fundo sem sombra
            int semSombra = 0;
            var cidade = GameObject.Find("ReeloCity");
            if (cidade != null)
                foreach (var r in cidade.GetComponentsInChildren<Renderer>(true))
                {
                    bool fio = r.sharedMaterial != null && r.sharedMaterial.name.ToLower().Contains("fio");
                    bool morro = r.bounds.max.z < -115f;
                    if ((fio || morro) && r.shadowCastingMode != ShadowCastingMode.Off) { r.shadowCastingMode = ShadowCastingMode.Off; semSombra++; }
                }

            // ------------------------------------------------ carros e árvores
            var modelos = GameObject.Find("ModelosCenario");
            if (modelos != null)
                foreach (Transform t in modelos.transform)
                {
                    if (t.name.StartsWith("carro_"))
                    {
                        pecasEsqueleto += SemEsqueleto(t.gameObject);
                        Sumir(t.gameObject, 0.012f); // ~100 m para um carro
                        carros++;
                    }
                    else if (t.name.StartsWith("arvore_") || t.name.StartsWith("palmeira"))
                    {
                        Sumir(t.gameObject, 0.02f);
                        if (t.position.z < -115f)
                            foreach (var r in t.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.Off;
                        arvores++;
                    }
                }

            // ------------------------------------------------ salas das lojas
            var interiores = GameObject.Find("Interiores");
            if (interiores != null)
                foreach (Transform s in interiores.transform) { s.gameObject.SetActive(false); salas++; }

            // ------------------------------------------------ câmera
            var cam = Camera.main;
            if (cam != null && cam.GetComponent<DistanciaDeCorte>() == null) cam.gameObject.AddComponent<DistanciaDeCorte>();

            var depois = Contar();
            var r2 = $"Otimização: fios/morro sem sombra={semSombra} vasos={vasos} carros={carros} (peças com esqueleto convertidas={pecasEsqueleto}) árvores={arvores} salas desligadas={salas} | " +
                     $"sombras {antes.sombra}→{depois.sombra}, renderers ativos {antes.ativos}→{depois.ativos}, com esqueleto {antes.skin}→{depois.skin}";
            Debug.Log(r2);
            return r2;
        }

        /// <summary>Objeto some quando ocupa menos que "tela" da altura da tela (LOD único).</summary>
        static void Sumir(GameObject g, float tela)
        {
            var rs = g.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return;
            var lg = g.GetComponent<LODGroup>();
            if (lg == null) lg = g.AddComponent<LODGroup>();
            lg.SetLODs(new[] { new LOD(tela, rs) });
            lg.RecalculateBounds();
        }

        /// <summary>Peças com esqueleto num objeto parado viram malha comum (assada na pose atual).</summary>
        static int SemEsqueleto(GameObject carro)
        {
            int n = 0;
            string pasta = $"Assets/PipaVerse/Cenario/_estatico/{carro.name}";
            foreach (var sk in carro.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (sk.sharedMesh == null) continue;
                if (!AssetDatabase.IsValidFolder("Assets/PipaVerse/Cenario/_estatico")) AssetDatabase.CreateFolder("Assets/PipaVerse/Cenario", "_estatico");
                if (!AssetDatabase.IsValidFolder(pasta)) AssetDatabase.CreateFolder("Assets/PipaVerse/Cenario/_estatico", carro.name);
                var caminho = $"{pasta}/{Limpo(sk.name)}_{n}.asset";
                var malha = AssetDatabase.LoadAssetAtPath<Mesh>(caminho);
                if (malha == null) { malha = new Mesh(); AssetDatabase.CreateAsset(malha, caminho); }
                sk.BakeMesh(malha);
                malha.RecalculateBounds();
                EditorUtility.SetDirty(malha);
                var go = sk.gameObject;
                var mats = sk.sharedMaterials;
                var sombra = sk.shadowCastingMode;
                Object.DestroyImmediate(sk);
                go.AddComponent<MeshFilter>().sharedMesh = malha;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterials = mats;
                mr.shadowCastingMode = sombra;
                go.isStatic = true;
                n++;
            }
            if (n > 0) AssetDatabase.SaveAssets();
            return n;
        }

        static string Limpo(string s)
        {
            foreach (var c in Path.GetInvalidFileNameChars()) s = s.Replace(c, '_');
            return s.Length > 40 ? s.Substring(0, 40) : s;
        }

        struct Contagem { public int ativos, sombra, skin; }

        static Contagem Contar()
        {
            var c = new Contagem();
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
                c.ativos++;
                if (r.shadowCastingMode != ShadowCastingMode.Off) c.sombra++;
                if (r is SkinnedMeshRenderer) c.skin++;
            }
            return c;
        }
    }
}
