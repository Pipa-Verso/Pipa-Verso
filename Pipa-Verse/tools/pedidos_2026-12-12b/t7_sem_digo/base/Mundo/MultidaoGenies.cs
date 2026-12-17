#if GENIES_SDK
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using PipaVerse.Avatares;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// Pedestres da multidão PERTO da câmera como avatares Genies completos (08/10/2026, Eduardo: "os avatares vai ter que ser só o
    /// genies mesmo"). Um grupo de avatares carregados uma vez (dois por ficha das variantes da multidão); a cada quadro os pedestres
    /// a menos de <see cref="Raio"/> m da câmera recebem um avatar do grupo da MESMA ficha; quem passa de <see cref="RaioSolta"/> m
    /// devolve. Longe não aparece nada (sem cópias leves).
    /// Cada avatar é animado como os moradores: um Personagem no esqueleto Genies (AvatarJogador.UsarRigProprioNpc — animações
    /// aprovadas do jogador, classificação de NPC, refaz se o Genies remontar o esqueleto) tocando "andar" na velocidade do pedestre,
    /// e PesNoChaoNpc com a sola na calçada. (A 1ª versão posava os ossos por conta própria e deixava o pedestre enterrado até a
    /// cintura / na ponta dos pés.)
    /// </summary>
    public class MultidaoGenies : MonoBehaviour
    {
        public static MultidaoGenies Instancia;
        public const float Raio = 55f, RaioSolta = 62f;
        /// <summary>Avatares a mais além de um por ficha.</summary>
        public int Extras = 34;

        class Membro { public string ficha; public GameObject go; public AvatarJogador av; public Personagem p; public int agente = -1; }

        readonly List<Membro> membros = new List<Membro>();
        readonly Dictionary<int, Membro> porAgente = new Dictionary<int, Membro>();
        bool[] comGenies;

        public bool[] ComGenies => comGenies;
        public int Carregados => membros.Count;
        public int EmUso => porAgente.Count;

        void Awake() { Instancia = this; transform.position = new Vector3(0f, -1000f, 0f); gameObject.AddComponent<AvatarJogadorMarca>(); }

        /// <summary>Carrega o grupo (um avatar por ficha + extras), um de cada vez.</summary>
        public async UniTaskVoid Carregar(IReadOnlyList<string> fichas, int totalAgentes)
        {
            comGenies = new bool[totalAgentes];
            var lista = new List<string>(fichas);
            int extras = Extras;   // 12/10: o corte para 6 em placa fraca foi desfeito (Eduardo: "otimizar, não remover NPCs")
            for (int i = 0; i < extras && fichas.Count > 0; i++) lista.Add(fichas[i % fichas.Count]);
            foreach (var f in lista)
            {
                if (this == null) return;
                var ta = Resources.Load<TextAsset>("GeniesNpcs/" + f);
                if (ta == null || !NpcsGenies.FichaBoa(ta.text)) continue;
                var go = new GameObject("PedestreGenies_" + f); go.transform.SetParent(transform, false); go.layer = Tri.CamadaMoradores;
                var av = go.AddComponent<AvatarJogador>(); av.Configurar(go.layer); av.igualarAltura = true;
                var tv = Resources.Load<TextAsset>("GeniesNpcs/" + f + "_visual");
                if (tv != null) { try { var vis = JsonUtility.FromJson<NpcsGenies.Visual>(tv.text); if (vis != null) { if (vis.altura > 0.5f) av.alturaAlvo = vis.altura; if (vis.escala > 0.3f) av.escala = vis.escala; } } catch { } }
                // 04/11/2026 (travadas): peças em segundo plano e uma montagem por quadro (NpcsGeniesPreCarga)
                await NpcsGeniesPreCarga.Garantir(ta.text, go);
                await NpcsGeniesPreCarga.Vez();
                if (this == null) return;
                try { await av.Carregar(ta.text); }
                catch (System.Exception e) { Debug.LogWarning("[Multidão] Genies " + f + ": " + e.Message); }
                if (this == null) return;
                if (av == null || av.Raiz == null || av.AnimatorVisivel == null || !av.AnimatorVisivel.isHuman) { if (go != null) go.SetActive(false); continue; }
                // Personagem num filho criado desligado (para o Awake esperar o rig humanoide)
                var mg = new GameObject("motor"); mg.SetActive(false); mg.transform.SetParent(go.transform, false); mg.layer = go.layer;
                var p = mg.AddComponent<Personagem>(); p.aguardarHumanoide = true; mg.SetActive(true);
                av.UsarRigProprioNpc(p, 1.55f);
                if (p.Animator != av.AnimatorVisivel) { go.SetActive(false); continue; }
                p.TocarAgora("andar");
                go.AddComponent<PesNoChaoNpc>().Usar(av.AnimatorVisivel);   // sola na calçada
                foreach (var r in av.Raiz.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
                membros.Add(new Membro { ficha = f, go = go, av = av, p = p });
            }
            Debug.Log($"[Multidão] {membros.Count} pedestres Genies completos no grupo");
        }

        /// <summary>Chamado pela multidão depois da simulação: dá/tira avatares pela distância e põe cada um no lugar do pedestre.</summary>
        public void Atualizar(int n, System.Func<int, string> fichaDe, System.Func<int, int> varDe, Vector3[] pos, float[] yaw, float[] vel, Vector3 olho)
        {
            if (comGenies == null || membros.Count == 0) return;
            float r2 = Raio * Raio, s2 = RaioSolta * RaioSolta;
            soltar.Clear();
            foreach (var kv in porAgente) if ((pos[kv.Key] - olho).sqrMagnitude > s2) soltar.Add(kv.Key);
            foreach (var k in soltar) Soltar(k);
            for (int k = 0; k < n; k++)
            {
                if (comGenies[k] || (pos[k] - olho).sqrMagnitude > r2) continue;
                var f = fichaDe(varDe(k)); Membro livre = null;
                foreach (var m in membros) if (m.agente < 0 && m.ficha == f && m.av != null && m.av.Raiz != null) { livre = m; break; }
                if (livre == null) continue;
                livre.agente = k; porAgente[k] = livre; comGenies[k] = true;
                livre.go.transform.SetPositionAndRotation(pos[k], Tri.Rot(yaw[k]));
                foreach (var r in livre.av.Raiz.GetComponentsInChildren<Renderer>(true)) r.enabled = true;
            }
            foreach (var kv in porAgente)
            {
                var m = kv.Value; int k = kv.Key;
                if (m.go == null || m.p == null) continue;
                m.go.transform.SetPositionAndRotation(pos[k], Tri.Rot(yaw[k]));
                // 04/12/2026 (item 8): parado (abaixo de 0,15 m/s, o VEL_ANDA de todos) toca a espera — antes tocava o andar a 0,08 de ritmo
                // com o corpo parado (pé a 0,08 × 0,88 ≈ 0,07 m/s). Andando, o caminho único do Personagem (ritmo = vel / v_natural).
                if (vel[k] <= PipaVerse.Demo.PersonagemMovel.VEL_ANDA) { m.p.Tocar("idle_peso", 0.25f); continue; }
                m.p.TocarLocomocao(vel[k], 0f, "andar", "correr", 3.2f, 0.25f, 0.25f);
            }
        }

        readonly List<int> soltar = new List<int>();

        void Soltar(int k)
        {
            if (!porAgente.TryGetValue(k, out var m)) return;
            porAgente.Remove(k); comGenies[k] = false; m.agente = -1;
            if (m.av != null && m.av.Raiz != null) foreach (var r in m.av.Raiz.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
            if (m.go != null) m.go.transform.position = transform.position;   // guardado longe (o assentamento dos pés não acha chão)
        }
    }
}
#endif
