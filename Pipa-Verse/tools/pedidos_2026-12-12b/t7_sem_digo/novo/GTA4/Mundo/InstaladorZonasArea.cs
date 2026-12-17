using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PipaVerse.GTA4
{
    /// <summary>
    /// MUN-13 sem mexer na cena (16/10/2026): na ReeloCity, cria uma <see cref="ZonaNomeArea"/> em cada lugar do mapa (lojas, lazer,
    /// pontos) lido de Resources/GTA4/zonas_nome_area.json (gerado por tools/gta4/zonas_area/gerar_zonas_area.py a partir dos lugares
    /// do GPS). Entrar no lugar mostra "bairro · lugar" no HUD. Só cria se a cena ainda não tiver ZonaNomeArea posta à mão.
    /// Desligar: InstaladorZonasArea.Ativo = false.
    /// </summary>
    public static class InstaladorZonasArea
    {
        /// <summary>Interruptor geral das zonas de nome de área automáticas.</summary>
        public static bool Ativo = true;

        [System.Serializable] class ZonaJ { public string id, nome; public float[] pos, tamanho; }
        [System.Serializable] class ArquivoJ { public List<ZonaJ> zonas; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Iniciar()
        {
            SceneManager.sceneLoaded -= AoCarregar;
            SceneManager.sceneLoaded += AoCarregar;
            Criar();
        }

        static void AoCarregar(Scene s, LoadSceneMode m) { if (!PipaVerse.Mundo.CenasSetores.EhSetor(s.name)) Criar(); }   // 06/11 (QQ): cena de setor (streaming) não reinstala

        static void Criar()
        {
            if (!Ativo || SceneManager.GetActiveScene().name != "ReeloCity" || Object.FindFirstObjectByType<ZonaNomeArea>() != null) return;
            var ta = Resources.Load<TextAsset>("GTA4/zonas_nome_area");
            if (ta == null) return;
            var arq = JsonUtility.FromJson<ArquivoJ>(ta.text);
            if (arq?.zonas == null) return;
            var raiz = new GameObject("ZonasNomeArea_GTA4").transform;
            foreach (var z in arq.zonas)
            {
                if (z.pos == null || z.pos.Length < 3) continue;
                var p = new Vector3(z.pos[0], z.pos[1], z.pos[2]);
                var go = new GameObject("Zona_" + z.id); go.transform.SetParent(raiz, false); go.transform.position = p;
                var zn = go.AddComponent<ZonaNomeArea>();
                zn.bairro = ZonasCidade.Em(p)?.nome ?? "";
                zn.rua = z.nome;
                if (z.tamanho != null && z.tamanho.Length >= 3) zn.tamanho = new Vector3(z.tamanho[0], z.tamanho[1], z.tamanho[2]);
            }
        }
    }
}
