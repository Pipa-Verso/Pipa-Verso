using UnityEngine;

namespace PipaVerse.GTA4
{
    /// <summary>
    /// Monta a luta GTA IV na cena sem mexer no Jogo.cs: no jogador põe EntradaLuta + TravaAlvo + LutadorGTA + Arremesso;
    /// em cada morador com VidaNpc põe LutadorGTA + IALutaNpc + PlateiaBriga. Repassa a cada 'intervalo' s para os NPCs
    /// que aparecem depois (multidão/streaming). Basta um objeto vazio na cena com este componente.
    /// </summary>
    public class MontagemLuta : MonoBehaviour
    {
        [SerializeField] TabelaAcoesLuta tabela;          // opcional (vazio = padrão GTA IV)
        [SerializeField] float intervalo = 5f;
        [SerializeField] bool plateia = true;             // LUT-24
        [SerializeField] bool arremesso = true;           // ARM-04
        float proxima;

        void Update()
        {
            if (Time.time < proxima) return;
            proxima = Time.time + intervalo;
            var j = FindFirstObjectByType<PipaVerse.Jogador>();
            if (j != null && j.GetComponent<LutadorGTA>() == null)
            {
                if (j.GetComponent<EntradaLuta>() == null) j.gameObject.AddComponent<EntradaLuta>();
                if (j.GetComponent<TravaAlvo>() == null) j.gameObject.AddComponent<TravaAlvo>();
                j.gameObject.AddComponent<LutadorGTA>().UsarTabela(tabela);
                if (arremesso && j.GetComponent<Arremesso>() == null) j.gameObject.AddComponent<Arremesso>();
            }
            foreach (var v in FindObjectsByType<PipaVerse.VidaNpc>(FindObjectsSortMode.None))
            {
                var g = v.gameObject;
                if (g.GetComponent<LutadorGTA>() == null) { g.AddComponent<LutadorGTA>().UsarTabela(tabela); g.AddComponent<IALutaNpc>(); }
                if (plateia && g.GetComponent<PlateiaBriga>() == null) g.AddComponent<PlateiaBriga>();
            }
        }
    }
}
