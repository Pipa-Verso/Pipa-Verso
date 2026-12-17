using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PipaVerse.Mundo
{
    /// <summary>
    /// 12/11/2026 (agente t12, vídeo "Prédio" do Eduardo): "se a gente não entrou no prédio, não precisa renderizar a parte de dentro
    /// do prédio, porque senão só pesa ... isso daqui é por dentro, não podia aparecer por dentro do prédio".
    /// <para>Interior dos prédios do Centro (Predio_Q* com loja/sede/oficina/lanchonete no térreo — móveis, divisórias, lâmpadas,
    /// prateleiras): fica DESLIGADO enquanto o jogador (e a câmera) estão fora; liga quando ele chega na porta
    /// (<see cref="PORTA_LIGA"/> m) ou está dentro do térreo, e desliga de novo quando sai (<see cref="PORTA_DESLIGA"/> m, folga para não
    /// piscar). Com o interior desligado, as vitrines do térreo (Vitrines_vidro, vidro transparente) usam o vidro opaco da própria
    /// fachada (Vidro_vitrine, o mesmo das portas e batentes): de fora não se vê sala vazia nem nada "por dentro".</para>
    /// <para>Lojas de vitrine de vidro (Vila: Reelo Pipas/Wear/Barbearia; Lojas_Rodas: bikes/skate): os detalhes internos que ficavam
    /// sempre ligados (SM_Interior_Detalhes_*, Luzes_Interior, Pipas_Realistas, Barbearia_Interior_T22) seguem a mesma regra das salas
    /// Interior_* do JogoInteriores: ligam a <see cref="LOJA_LIGA"/> m e desligam a <see cref="LOJA_DESLIGA"/> m. A vitrine aprovada
    /// continua transparente (de perto a loja aparece como foi aprovada).</para>
    /// <para>Só nomes (nada na cena): acha as peças em cada cena que carrega (núcleo e cenas de setor do streaming) e solta o que
    /// descarregou. Só mexe no que estava LIGADO ao carregar (peça desligada de propósito continua desligada).
    /// <see cref="Desligado"/> = true volta ao comportamento antigo (tudo ligado) — usado na prova para medir antes/depois.</para>
    /// </summary>
    public class InterioresPredios : MonoBehaviour
    {
        /// <summary>Raio (m, horizontal, até a caixa da porta) em que o interior do prédio liga / desliga.</summary>
        public const float PORTA_LIGA = 3.5f, PORTA_DESLIGA = 6f;
        /// <summary>Altura (m acima do chão do prédio) que ainda conta como térreo (dentro da loja).</summary>
        public const float ALTURA_TERREO = 4.5f;
        /// <summary>Raio (m) das lojas de vitrine: o mesmo LOJA_LIGAR/LOJA_DESLIGAR das salas Interior_* (JogoInteriores).</summary>
        public const float LOJA_LIGA = 30f, LOJA_DESLIGA = 40f;
        /// <summary>Intervalo (s) entre as conferências.</summary>
        public const float INTERVALO = 0.2f;

        /// <summary>true = tudo ligado como antes (medição de antes/depois na prova).</summary>
        public static bool Desligado;
        public static InterioresPredios Instancia { get; private set; }

        /// <summary>Peças do prédio que são a casca (ficam sempre): o resto filho de Predio_Q* é interior.</summary>
        static readonly HashSet<string> Casca = new HashSet<string>
        {
            "Corpo", "Janelas", "Terreo_lojas", "CaixaDagua", "CasaMaquinas", "EscadaMao", "Toldos", "Batentes",
            "Vitrines_vidro", "Piso", "Porta", "Sacadas", "Telhado", "Vaso"
        };
        /// <summary>Começo do nome dos grupos internos das lojas de vitrine.</summary>
        static readonly string[] GruposLoja = { "SM_Interior_Detalhes", "Luzes_Interior", "Pipas_Realistas", "Barbearia_Interior_T22" };

        sealed class Vitrine { public Renderer r; public Material[] aberto, fechado; }
        sealed class Predio
        {
            public string nome; public Transform raiz; public bool ligado = true;
            public readonly List<GameObject> dentro = new List<GameObject>();
            public readonly List<Renderer> corpo = new List<Renderer>(), portas = new List<Renderer>();
            public readonly List<Vitrine> vitrines = new List<Vitrine>();
            public Bounds caixa; public bool temCaixa;
        }
        sealed class GrupoLoja { public GameObject go; public Vector3 centro; public bool ligado = true; }

        readonly List<Predio> predios = new List<Predio>();
        readonly List<GrupoLoja> lojas = new List<GrupoLoja>();
        readonly HashSet<int> vistos = new HashSet<int>();
        float proxima;

        // ------------------------------------------------------------------ partida

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Zerar() { Desligado = false; Instancia = null; SceneManager.sceneLoaded -= AoCarregar; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Iniciar()
        {
            SceneManager.sceneLoaded -= AoCarregar; SceneManager.sceneLoaded += AoCarregar;
            for (int i = 0; i < SceneManager.sceneCount; i++) { var s = SceneManager.GetSceneAt(i); if (s.isLoaded) AoCarregar(s, LoadSceneMode.Additive); }
        }

        static void AoCarregar(Scene cena, LoadSceneMode modo)
        {
            if (!cena.IsValid() || !cena.isLoaded) return;
            if (Instancia != null) { Instancia.Varrer(cena); return; }
            // só nasce quando a cena tem prédio com interior ou loja de vitrine (o Quarto, o menu etc. não)
            var tmp = new List<Transform>();
            foreach (var g in cena.GetRootGameObjects())
            {
                g.GetComponentsInChildren(true, tmp);
                foreach (var t in tmp) if (EhPredio(t) || EhGrupoLoja(t)) { Criar().Varrer(cena); return; }
            }
        }

        static InterioresPredios Criar()
        {
            var go = new GameObject("InterioresPredios");
            DontDestroyOnLoad(go);
            Instancia = go.AddComponent<InterioresPredios>();
            return Instancia;
        }

        void OnDestroy() { if (Instancia == this) Instancia = null; }

        static string Base(string n) { int p = n.LastIndexOf('.'); return p > 0 && p < n.Length - 1 && char.IsDigit(n[p + 1]) ? n.Substring(0, p) : n; }
        /// <summary>Prédio do Centro (Predio_Q + número da quadra; o Predio_Quiosque_Praca da Laje Nova não entra).</summary>
        static bool EhPredio(Transform t) => t.name.Length > 8 && t.name.StartsWith("Predio_Q", System.StringComparison.Ordinal) && char.IsDigit(t.name[8]) && t.childCount > 0;
        static bool EhGrupoLoja(Transform t)
        {
            foreach (var g in GruposLoja) if (t.name.StartsWith(g, System.StringComparison.Ordinal))
                    return !(t.parent != null && t.parent.parent != null && t.parent.parent.name == "Interiores");   // salas Interior_*: JogoInteriores
            return false;
        }

        // ------------------------------------------------------------------ registro

        /// <summary>Acha os prédios com interior e os grupos internos das lojas numa cena que acabou de carregar.</summary>
        public void Varrer(Scene cena)
        {
            var tmp = new List<Transform>();
            foreach (var g in cena.GetRootGameObjects())
            {
                g.GetComponentsInChildren(true, tmp);
                foreach (var t in tmp)
                {
                    if (t == null || !vistos.Add(t.GetInstanceID())) continue;
                    if (EhPredio(t)) RegistrarPredio(t);
                    else if (EhGrupoLoja(t) && t.gameObject.activeSelf) RegistrarLoja(t);
                }
            }
            Conferir(true);
        }

        static Material vidroOpaco;
        /// <summary>Vidro opaco das fachadas (Vidro_vitrine) já carregado na cena — para prédio sem Batentes/Janelas/Terreo_lojas com ele.</summary>
        static Material VidroOpaco()
        {
            if (vidroOpaco != null) return vidroOpaco;
            foreach (var m in Resources.FindObjectsOfTypeAll<Material>())
                if (m != null && m.name == "Vidro_vitrine" && m.renderQueue < 2500) { vidroOpaco = m; break; }
            return vidroOpaco;
        }

        void RegistrarPredio(Transform raiz)
        {
            var p = new Predio { nome = raiz.name, raiz = raiz };
            Material fechado = null;
            var vits = new List<Renderer>();
            foreach (Transform c in raiz)
            {
                var b = Base(c.name);
                var r = c.GetComponent<Renderer>();
                if (b == "Corpo" && r != null) p.corpo.Add(r);
                else if (b == "Porta" && r != null) p.portas.Add(r);
                else if (b == "Vitrines_vidro" && r != null) vits.Add(r);
                else if (!Casca.Contains(b) && c.gameObject.activeSelf) p.dentro.Add(c.gameObject);
                // vidro opaco da própria fachada (Batentes/Janelas/Terreo_lojas): o mesmo das portas
                if (fechado == null && r != null && (b == "Batentes" || b == "Janelas" || b == "Terreo_lojas"))
                    foreach (var m in r.sharedMaterials)
                        if (m != null && m.name.StartsWith("Vidro_vitrine", System.StringComparison.Ordinal) && m.renderQueue < 2500) { fechado = m; break; }
            }
            if (p.dentro.Count == 0) return;   // prédio sem interior
            // sem malha de porta (Q4_018, a oficina: só o vão): a frente da loja é a das vitrines
            if (p.portas.Count == 0) p.portas.AddRange(vits);
            foreach (var r in vits)
            {
                if (fechado == null) fechado = VidroOpaco();   // rodada2 (12/11): Q4_018 não tem Terreo_lojas: usa o Vidro_vitrine opaco da cena
                if (fechado == null) break;
                var ab = r.sharedMaterials; var fe = new Material[ab.Length];
                for (int i = 0; i < fe.Length; i++) fe[i] = fechado;
                p.vitrines.Add(new Vitrine { r = r, aberto = ab, fechado = fe });
            }
            foreach (var r in p.corpo)
            {
                if (r == null) continue;
                if (!p.temCaixa) { p.caixa = r.bounds; p.temCaixa = true; } else p.caixa.Encapsulate(r.bounds);
            }
            predios.Add(p);
        }

        void RegistrarLoja(Transform t)
        {
            Vector3 soma = Vector3.zero; int n = 0;
            foreach (var r in t.GetComponentsInChildren<Renderer>(true)) { soma += r.bounds.center; n++; }
            if (n == 0) foreach (var l in t.GetComponentsInChildren<Light>(true)) { soma += l.transform.position; n++; }
            lojas.Add(new GrupoLoja { go = t.gameObject, centro = n > 0 ? soma / n : t.position });
        }

        // ------------------------------------------------------------------ conferência

        void Update()
        {
            if (Time.unscaledTime < proxima) return;
            proxima = Time.unscaledTime + INTERVALO;
            Conferir(false);
        }

        /// <summary>Liga/desliga cada interior pela posição do jogador e da câmera. <paramref name="tudo"/>: aplica mesmo sem mudança.</summary>
        void Conferir(bool tudo)
        {
            if (predios.Count == 0 && lojas.Count == 0) return;   // fora da cidade: nem procura o jogador
            var j = Jogador.Atual;
            var cam = Camera.main;
            bool temJ = j != null, temC = cam != null;
            Vector3 pj = temJ ? j.Posicao : Vector3.zero, pc = temC ? cam.transform.position : Vector3.zero;

            for (int i = predios.Count - 1; i >= 0; i--)
            {
                var p = predios[i];
                if (p.raiz == null) { predios.RemoveAt(i); continue; }   // a cena do setor descarregou
                bool ligar = Desligado || (!temJ && !temC)
                    || (temJ && (DentroDoTerreo(p, pj) || PertoDaPorta(p, pj, p.ligado ? PORTA_DESLIGA : PORTA_LIGA)))
                    || (temC && DentroDoTerreo(p, pc));
                if (ligar != p.ligado || tudo) Aplicar(p, ligar);
            }
            for (int i = lojas.Count - 1; i >= 0; i--)
            {
                var l = lojas[i];
                if (l.go == null) { lojas.RemoveAt(i); continue; }
                float raio = l.ligado ? LOJA_DESLIGA : LOJA_LIGA;
                bool ligar = Desligado || (!temJ && !temC) || (temJ && Plano(pj, l.centro) < raio * raio) || (temC && Plano(pc, l.centro) < raio * raio);
                if (ligar != l.ligado || tudo) { l.ligado = ligar; if (l.go.activeSelf != ligar) l.go.SetActive(ligar); }
            }
        }

        static float Plano(Vector3 a, Vector3 b) { float dx = a.x - b.x, dz = a.z - b.z; return dx * dx + dz * dz; }

        static bool DentroDoTerreo(Predio p, Vector3 x)
        {
            if (!p.temCaixa) return false;
            var b = p.caixa;
            return x.x > b.min.x - 0.3f && x.x < b.max.x + 0.3f && x.z > b.min.z - 0.3f && x.z < b.max.z + 0.3f
                && x.y > b.min.y - 1f && x.y < b.min.y + ALTURA_TERREO;
        }

        static bool PertoDaPorta(Predio p, Vector3 x, float raio)
        {
            foreach (var r in p.portas)
            {
                if (r == null) continue;
                var b = r.bounds;
                if (x.y < b.min.y - 1.5f || x.y > b.max.y + 1.5f) continue;
                float dx = Mathf.Max(b.min.x - x.x, 0f, x.x - b.max.x), dz = Mathf.Max(b.min.z - x.z, 0f, x.z - b.max.z);
                if (dx * dx + dz * dz < raio * raio) return true;
            }
            return false;
        }

        static void Aplicar(Predio p, bool ligar)
        {
            p.ligado = ligar;
            foreach (var g in p.dentro) if (g != null && g.activeSelf != ligar) g.SetActive(ligar);
            foreach (var v in p.vitrines) if (v.r != null) v.r.sharedMaterials = ligar ? v.aberto : v.fechado;
        }

        // ------------------------------------------------------------------ medição (prova)

        /// <summary>Resumo para a prova: prédios/grupos registrados, quantos ligados e quantas peças/malhas internas.</summary>
        public string Resumo()
        {
            int pl = 0, pecas = 0, lj = 0; long tris = 0;
            foreach (var p in predios)
            {
                if (p.ligado) pl++;
                foreach (var g in p.dentro) if (g != null) { pecas++; var mf = g.GetComponent<MeshFilter>(); if (mf != null && mf.sharedMesh != null) tris += Tris(mf.sharedMesh); }
            }
            foreach (var l in lojas) if (l.ligado) lj++;
            return $"prédios com interior {predios.Count} (ligados {pl}), peças internas {pecas} ({tris} triângulos); grupos de loja {lojas.Count} (ligados {lj})";
        }

        static long Tris(Mesh m) { long t = 0; for (int s = 0; s < m.subMeshCount; s++) t += m.GetIndexCount(s) / 3; return t; }

        /// <summary>Nomes dos prédios registrados e o estado de cada um (prova).</summary>
        public string Lista()
        {
            var sb = new System.Text.StringBuilder();
            foreach (var p in predios) sb.Append($"{p.nome}:{(p.ligado ? "ligado" : "desligado")}({p.dentro.Count} peças, {p.vitrines.Count} vitrines, {p.portas.Count} portas) ");
            foreach (var l in lojas) if (l.go != null) sb.Append($"{l.go.name}:{(l.ligado ? "ligado" : "desligado")} ");
            return sb.ToString();
        }
    }
}
