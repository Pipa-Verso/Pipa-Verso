using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.Demo
{
    /// <summary>
    /// Peça de roupa dos packs Genies da Asset Store (After Dark, Alpine Winter,
    /// Endless Summer). Não são peças da nuvem Genies: são FBX com o esqueleto do
    /// avatar Genies (HipsBind, Spine2Bind, *TwistNBind…), vestidas religando os ossos.
    /// </summary>
    [System.Serializable]
    public class RoupaGeniesDef
    {
        public string id;
        public string nome;
        /// <summary>"cima", "baixo" ou "inteira" (vestido ocupa cima e baixo)</summary>
        public string parte;
        /// <summary>FBX com SkinnedMeshRenderer no esqueleto Genies</summary>
        public GameObject modelo;
        /// <summary>versão estática no cabide (arara da loja e prévia do painel)</summary>
        public GameObject vitrine;
    }

    /// <summary>Veste as roupas Genies locais no avatar Genies do jogador.</summary>
    public static class RoupasGenies
    {
        /// <summary>
        /// Instancia a peça e prende cada osso dela ao osso de mesmo nome do avatar.
        /// Devolve o objeto da roupa (filho de <paramref name="raiz"/>) ou null.
        /// </summary>
        /// <param name="moldarAoCorpo">Falso para peça já encaixada no corpo no Blender (mochila): não passa por FormaCorpo.</param>
        public static GameObject Vestir(Transform raiz, GameObject modelo, int camada, bool moldarAoCorpo = true)
        {
            if (raiz == null || modelo == null) return null;
            var ossos = new Dictionary<string, Transform>();
            foreach (var t in raiz.GetComponentsInChildren<Transform>(true))
                if (!ossos.ContainsKey(t.name)) ossos[t.name] = t;
            if (!ossos.ContainsKey("HipsBind") && !ossos.ContainsKey("Hips"))
            {
                Debug.LogWarning("Roupa Genies: o corpo visível não tem esqueleto Genies");
                return null;
            }
            var inst = Object.Instantiate(modelo);
            var g = new GameObject("roupa_genies_" + modelo.name);
            g.transform.SetParent(raiz, false);
            int faltou = 0;
            var semPar = new List<string>();
            foreach (var smr in inst.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var velhos = smr.bones;
                var novos = new Transform[velhos.Length];
                // para a FormaCorpo o osso sem par conta como a raiz (o que era antes de 03/11): ela usa liga[nome] × bindpose do
                // osso ORIGINAL — com o pai no lugar a matriz sairia errada e a roupa da loja com osso extra se deslocava
                var paraForma = new Transform[velhos.Length];
                for (int i = 0; i < velhos.Length; i++)
                {
                    if (velhos[i] != null && ossos.TryGetValue(velhos[i].name, out var o)) { novos[i] = paraForma[i] = o; continue; }
                    paraForma[i] = raiz;
                    // 03/11/2026: osso que o avatar não tem segue o pai mais próximo que ele tem (antes ia para a raiz, no chão,
                    // e puxava a mochila do jogador para os pés — sumia)
                    Transform achado = null;
                    for (var p = velhos[i] != null ? velhos[i].parent : null; p != null && achado == null; p = p.parent)
                        ossos.TryGetValue(p.name, out achado);
                    novos[i] = achado != null ? achado : raiz;
                    faltou++;
                    if (semPar.Count < 12) semPar.Add((velhos[i] != null ? velhos[i].name : "null") + "->" + novos[i].name);
                }
                var rb = smr.rootBone != null && ossos.TryGetValue(smr.rootBone.name, out var r) ? r : null;
                smr.transform.SetParent(g.transform, false);
                smr.bones = novos;
                // 29/10/2026: a roupa ganha a mesma forma do corpo do menino/menina (senão o corpo atravessa)
                var montado = raiz.GetComponentInParent<PipaVerse.AvatarProprio.AvatarMontado>();
                if (montado != null && moldarAoCorpo) smr.sharedMesh = PipaVerse.AvatarProprio.FormaCorpo.Malha(smr.sharedMesh, paraForma, montado.Forma, montado.CatalogoPecas);
                if (rb != null) smr.rootBone = rb;
                smr.updateWhenOffscreen = false;
                smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;   // T04 (26/11)
                smr.gameObject.layer = camada;
            }
            g.layer = camada;
            Object.Destroy(inst);
            if (faltou > 0) Debug.LogWarning($"Roupa Genies {modelo.name}: {faltou} ossos sem par no avatar ({string.Join(", ", semPar)})");
            return g;
        }
    }
}
