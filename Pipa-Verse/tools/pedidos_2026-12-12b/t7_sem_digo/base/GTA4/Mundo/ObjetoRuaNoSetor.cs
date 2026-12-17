using UnityEngine;

namespace PipaVerse.GTA4
{
    /// <summary>
    /// 06/11/2026 (agente QQ, streaming): marca, gravada pelo pipeline da build (WebSetoresCenas), num objeto de rua da tabela que foi
    /// para uma cena de setor. O <see cref="InstaladorObjetosRua"/> só varre a cidade uma vez na partida; quando a cena do setor chega,
    /// esta marca instala no objeto a física/quebra que ele teria (a decisão — nome, caminho original e exceções do instalador — foi
    /// tirada no pipeline com o objeto ainda no lugar original). Sai junto com a cena.
    /// </summary>
    public class ObjetoRuaNoSetor : MonoBehaviour
    {
        void Start()
        {
            if (InstaladorObjetosRua.Desligado() || GetComponent<ObjetoDeRua>() != null) return;
            var tab = TabelaObjetosRua.Atual; if (tab == null) return;
            var f = tab.Achar(name, null);
            if (f != null && f.tomba) InstaladorObjetosRua.Instalar(gameObject, f, tab);
        }
    }
}
