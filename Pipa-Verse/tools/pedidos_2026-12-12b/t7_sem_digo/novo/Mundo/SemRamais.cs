// 01/12/2026 (bug 6, APROVADO pelo Eduardo: "tira os pontinhos no meio dos fios e os fios que ligam os postes às casas; só fica
// poste a poste"). Sem cena editada: a cada cena carregada (a cidade inteira ou um setor do streaming) saem, por nome:
//  • RAMAIS (fio do poste até a fachada): Ramal_RE_#### (621, RE_Ramais.glb — tools/energia/cidade/gerar_rede_blender.py
//    etapa_ramais), Ramal_Casa_G*_* (Vila — tools/fios_v2_blender.py, passo 5) e Ramal_LN_* (Laje Nova — gerar_energia_ln.py,
//    passo 5), com as variantes _1/_2 (primitivas do glTF), _LOD1/_LOD2 (WebLod) e _medio (anel médio). As Descida_RE_#### do
//    mesmo glb (eletroduto no poste + caixa de passagem) FICAM.
//  • ENFEITES PENDURADOS NO MEIO DO VÃO (os "pontinhos"): Rabiola_Vila_## / Rabiola_LN_## (RE_Rabiolas.glb) e Tenis_Vila_# /
//    Tenis_LN_# (RE_Tenis.glb) — tools/energia/enfeites/gerar_enfeites.py. Medido nas cenas de setor (01/12): no anel MÉDIO as
//    cópias se chamam Rabiola_Vila_07_LOD2_medio, Rabiola_Vila_07_1_LOD2_medio… — a RabiolasNosFios só reconhecia
//    "Rabiola_Vila_07_medio", então a malha antiga (linha + lacinhos de sacola) continuava pendurada a 50–150 m: lacinhos de 8 cm
//    = pontinhos coloridos no meio dos fios; os tênis (cadarço + par) idem, em todos os anéis.
// Os objetos ficam DESATIVADOS (o streaming liga/desliga a célula por forceRenderingOff; objeto inativo não desenha nem assim).
// Chave da prova: SemRamais.Ligar(false) reativa tudo o que foi desligado aqui.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PipaVerse.Mundo
{
    /// <summary>Tira os ramais (poste → casa) e os enfeites pendurados nos vãos (rabiolas e tênis) de toda cena carregada.</summary>
    public static class SemRamais
    {
        /// <summary>true = ramais e enfeites dos fios desligados; false = como antes.</summary>
        public static bool Ligado { get; private set; } = true;
        /// <summary>Contagens para o log.</summary>
        public static int Ramais, Enfeites;

        static readonly List<GameObject> desligados = new List<GameObject>();

        /// <summary>Antes da 1ª cena: o sceneLoaded daqui roda antes do da FiosLod (que nem chega a engrossar ramal desligado).</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Registrar()
        {
            SceneManager.sceneLoaded -= AoCarregar; SceneManager.sceneLoaded += AoCarregar;
        }

        static void AoCarregar(Scene s, LoadSceneMode m) => Processar(s);

        /// <summary>Ramal de serviço (do poste até a fachada), em qualquer variante de nome. Descida_RE não entra.</summary>
        public static bool EhRamal(string nome) => nome.StartsWith("Ramal_", System.StringComparison.Ordinal);

        /// <summary>Enfeite pendurado no meio de um vão (rabiola presa no fio, par de tênis pelo cadarço) ou a raiz do glb deles.</summary>
        public static bool EhEnfeiteDoFio(string nome) =>
            nome.StartsWith("Rabiola_Vila_", System.StringComparison.Ordinal) || nome.StartsWith("Rabiola_LN_", System.StringComparison.Ordinal) ||
            nome.StartsWith("Tenis_Vila_", System.StringComparison.Ordinal) || nome.StartsWith("Tenis_LN_", System.StringComparison.Ordinal) ||
            nome == "RE_Rabiolas" || nome == "RE_Tenis";

        /// <summary>Desliga ramais e enfeites da cena <paramref name="s"/> (devolve quantos objetos).</summary>
        public static int Processar(Scene s)
        {
            if (!Ligado || !s.IsValid() || !s.isLoaded) return 0;
            int n = 0;
            var pilha = new Stack<Transform>();
            var raizes = new List<GameObject>();
            s.GetRootGameObjects(raizes);
            foreach (var r in raizes) pilha.Push(r.transform);
            while (pilha.Count > 0)
            {
                var t = pilha.Pop();
                var nome = t.name;
                bool ramal = EhRamal(nome);
                if (ramal || EhEnfeiteDoFio(nome))
                {
                    if (t.gameObject.activeSelf) { t.gameObject.SetActive(false); desligados.Add(t.gameObject); n++; if (ramal) Ramais++; else Enfeites++; }
                    continue;   // os filhos (_1/_2, _LOD1/_LOD2, fitas) saem junto
                }
                for (int i = 0; i < t.childCount; i++) pilha.Push(t.GetChild(i));
            }
            return n;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Iniciar()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++) Processar(SceneManager.GetSceneAt(i));
        }

        /// <summary>Chave da prova: false reativa o que foi desligado (só os objetos ainda carregados); true volta a desligar.</summary>
        public static void Ligar(bool ligar)
        {
            Ligado = ligar;
            desligados.RemoveAll(g => g == null);
            if (!ligar) { foreach (var g in desligados) g.SetActive(true); desligados.Clear(); return; }
            for (int i = 0; i < SceneManager.sceneCount; i++) Processar(SceneManager.GetSceneAt(i));
        }
    }
}
