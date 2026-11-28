using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PipaVerse.Mundo
{
    /// <summary>
    /// 18/11/2026 (T14, Eduardo: "a casa do jogador tem guarda-roupa e espelho faz tempo"). Desde 06/11 o gerador de setores
    /// (CidadeSetoresCenas, raiz "Interiores") deixa no núcleo só o nó da sala (Interiores/Interior_*) e leva os MÓVEIS para a cena
    /// de setor PERTO da célula deles, soltos na raiz "Perto_x_y" (sem o pai Interior_casa). Dois defeitos vinham disso:
    /// <list type="number">
    /// <item>as salas são gravadas DESLIGADAS na ReeloCity (o jogo liga a da vez) e o gerador grava a peça movida com o
    ///   activeInHierarchy de antes — desligada para sempre: a casa ficava sem piso, paredes, guarda-roupa e baú (o jogador caía
    ///   no vão), a Reelo Wear sem o provador e os manequins, a barbearia sem a cadeira T22;</item>
    /// <item>quem procurava a peça dentro da sala (guarda-roupa, espelho, lâmpadas, caixa da câmera) não achava nada.</item>
    /// </list>
    /// Aqui cada sala registrada (<see cref="Registrar"/>) passa a mandar nas suas peças das cenas perto carregadas: as subárvores
    /// da raiz da cena com a origem na área da sala (sala fechada: origem ± <see cref="MARGEM_XZ"/>, ela fica a ~300 m de altura,
    /// longe de tudo; loja no mapa: a caixa do piso colisao/chao) que estão desligadas ligam junto com a sala e desligam com ela.
    /// Só se desliga o que foi ligado aqui. Sem cenas de setor (ReeloCity inteira no editor) nada acontece.
    /// Ref: docs/architecture/setores-cidade-streaming.md §5 (mesmo padrão do ObjetosSetor/TrafegoCidade.CarrosProntos).
    /// </summary>
    public static class PecasDaSala
    {
        /// <summary>Folga horizontal (m) em volta da origem da sala fechada (a casa: garagem +4,4 m e quarto −3,2 m).</summary>
        public const float MARGEM_XZ = 12f;
        /// <summary>Faixa vertical (m) a partir da origem da sala fechada (piso): um pouco abaixo e até acima do telhado.</summary>
        public const float ABAIXO = 1.5f, ACIMA = 6f;
        /// <summary>Loja no mapa: folga (m) da caixa do piso para os lados e altura acima do piso.</summary>
        public const float LOJA_FOLGA = 0.3f, LOJA_ALTURA = 3.5f;

        sealed class Sala
        {
            public Transform t; public bool temCaixa; public Bounds caixa; public bool ligada;
            public readonly List<Transform> ligadas = new List<Transform>();
            public readonly List<System.Action<List<Transform>>> aoLigar = new List<System.Action<List<Transform>>>();
        }

        static readonly List<Sala> salas = new List<Sala>();
        static bool inscrito;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Zerar() { salas.Clear(); inscrito = false; }

        /// <summary>
        /// A sala passa a ligar/desligar as suas peças das cenas perto junto com ela. <paramref name="piso"/> = caixa do piso da
        /// loja no mapa (null = sala fechada fora do mapa, área pela origem).
        /// </summary>
        public static void Registrar(Transform sala, Bounds? piso)
        {
            if (sala == null || Achar(sala) != null) return;
            var s = new Sala { t = sala, ligada = false };
            if (piso.HasValue)
            {
                var b = piso.Value;
                s.caixa = new Bounds(new Vector3(b.center.x, b.max.y + LOJA_ALTURA * 0.5f - 0.25f, b.center.z),
                    new Vector3(b.size.x + 2f * LOJA_FOLGA, LOJA_ALTURA + 0.5f, b.size.z + 2f * LOJA_FOLGA));
                s.temCaixa = true;
            }
            salas.Add(s);
            if (!inscrito) { inscrito = true; ObjetosSetor.AoCarregarCena(null, CenaChegou); }
        }

        /// <summary>
        /// Chamado com as peças que acabaram de ligar (sala ligou, ou chegou uma cena com peças dela com a sala ligada). As que já
        /// estavam carregadas e ligadas chegam na hora.
        /// </summary>
        public static void AoLigar(Transform sala, System.Action<List<Transform>> acao)
        {
            var s = Achar(sala); if (s == null || acao == null) return;
            s.aoLigar.Add(acao);
            if (s.ligadas.Count > 0) Chamar(acao, new List<Transform>(s.ligadas));
        }

        /// <summary>Peças da sala ligadas agora (cenas perto carregadas).</summary>
        public static List<Transform> Ligadas(Transform sala) { var s = Achar(sala); return s != null ? s.ligadas : new List<Transform>(); }

        /// <summary>Caixa do piso pelo colisor colisao/chao da sala (vale com a sala desligada; null = sem).</summary>
        public static Bounds? CaixaDoPiso(Transform sala)
        {
            var chao = sala != null ? sala.Find("colisao/chao") : null;
            var bc = chao != null ? chao.GetComponent<BoxCollider>() : null;
            if (bc == null) return null;
            var b = new Bounds(bc.transform.TransformPoint(bc.center), Vector3.zero);
            for (int i = 0; i < 8; i++)
                b.Encapsulate(bc.transform.TransformPoint(bc.center + Vector3.Scale(bc.size * 0.5f, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1))));
            return b;
        }

        /// <summary>A sala ligou/desligou? (chamado a cada quadro pelo <see cref="ObjetosSetorRelogio"/>; 4 salas, custo ~0).</summary>
        internal static void Processar()
        {
            for (int i = salas.Count - 1; i >= 0; i--)
            {
                var s = salas[i];
                if (s.t == null) { salas.RemoveAt(i); continue; }
                bool on = s.t.gameObject.activeInHierarchy;
                if (on == s.ligada) continue;
                s.ligada = on;
                if (on) { var novas = new List<Transform>(); for (int k = 0; k < SceneManager.sceneCount; k++) LigarNaCena(s, SceneManager.GetSceneAt(k), novas); Avisar(s, novas); }
                else
                {
                    foreach (var p in s.ligadas) if (p != null) p.gameObject.SetActive(false);
                    s.ligadas.Clear();
                }
            }
        }

        static void CenaChegou(Scene cena)
        {
            foreach (var s in salas)
            {
                if (s.t == null || !s.t.gameObject.activeInHierarchy) continue;
                var novas = new List<Transform>();
                LigarNaCena(s, cena, novas);
                Avisar(s, novas);
            }
            // a cena que sai leva as peças: tira as destruídas da lista
            foreach (var s in salas) s.ligadas.RemoveAll(p => p == null);
        }

        static void LigarNaCena(Sala s, Scene cena, List<Transform> novas)
        {
            if (!cena.IsValid() || !cena.isLoaded || !ObjetosSetor.EhPerto(cena.name)) return;
            foreach (var raiz in cena.GetRootGameObjects())
            {
                var rt = raiz.transform;
                for (int i = 0; i < rt.childCount; i++)
                {
                    var t = rt.GetChild(i);
                    if (t.gameObject.activeSelf || !NaArea(s, t.position)) continue;
                    if (t.name.StartsWith("Cap2_", System.StringComparison.Ordinal)) continue;   // desligado de propósito (JogoCapitulo2Resenha)
                    // loja no mapa: a caixa do piso encosta na fachada — porta/sacada do prédio (Casa_G1xx_*) desligada de propósito
                    // (entrada aberta da loja) não é peça da sala (medido em Play: Casa_G122_Porta_02, Casa_G121_Porta_03, Casa_G124_Porta_09)
                    if (s.temCaixa && t.name.StartsWith("Casa_", System.StringComparison.Ordinal)) continue;
                    t.gameObject.SetActive(true);
                    s.ligadas.Add(t); novas.Add(t);
                }
            }
        }

        static void Avisar(Sala s, List<Transform> novas)
        {
            if (novas.Count == 0) return;
            foreach (var a in s.aoLigar) Chamar(a, novas);
            // a caixa da câmera do cômodo conta as paredes de verdade
            if (CameraInterior.SalaAtual == s.t) CameraInterior.Recalcular();
            Debug.Log($"[PecasDaSala] {s.t.name}: {novas.Count} peças ligadas das cenas perto ({s.ligadas.Count} ao todo)");
        }

        static void Chamar(System.Action<List<Transform>> a, List<Transform> l)
        {
            try { a(l); } catch (System.Exception e) { Debug.LogException(e); }
        }

        static Sala Achar(Transform sala) { foreach (var s in salas) if (s.t == sala) return s; return null; }

        static bool NaArea(Sala s, Vector3 p)
        {
            if (s.temCaixa) return s.caixa.Contains(p);
            var o = s.t.position;
            return Mathf.Abs(p.x - o.x) <= MARGEM_XZ && Mathf.Abs(p.z - o.z) <= MARGEM_XZ && p.y >= o.y - ABAIXO && p.y <= o.y + ACIMA;
        }

        /// <summary>Peça pelo nome (exato primeiro, depois o começo) entre as subárvores dadas.</summary>
        public static Transform Achar(List<Transform> pecas, string nome)
        {
            Transform comeco = null;
            foreach (var p in pecas)
            {
                if (p == null) continue;
                foreach (var t in p.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name == nome) return t;
                    if (comeco == null && t.name.StartsWith(nome, System.StringComparison.Ordinal)) comeco = t;
                }
            }
            return comeco;
        }
    }
}
