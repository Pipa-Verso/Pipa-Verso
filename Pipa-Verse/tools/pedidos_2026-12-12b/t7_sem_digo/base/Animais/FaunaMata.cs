using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace PipaVerse
{
    /// <summary>
    /// Bichos da mata: capivara, quati, tatu, gambá e onça — animações aprovadas no Blender (fauna_brasileira.blend).
    /// 28/10/2026 (T28, reclamação do Eduardo: onça nas praças e de dia, gambá de dia em todo lugar):
    /// - ONDE: as zonas antigas (BOSQUE 700,350 e anel do LAGO −95,−236 com raio 95–150 m, "lidos da cena em 09/10") caíam hoje
    ///   no bosque do PARQUE (trilhas, bancos e palco: mediana 2,2 m de coisa de gente) e o anel do lago subia até as casas da Vila.
    ///   Agora os pontos vêm de <see cref="FaunaMataPontos"/>, gerados da cena de hoje (navmesh + árvores da FlorestaReelo +
    ///   casas/ruas/praças): Fundo (onça) ≥ 80 m de qualquer casa, rua ou praça; Mata ≥ 30 m; Margem = beira do lago (1–12 m da
    ///   água) ≥ 30 m. A mata de verdade com chão andável é a do morro ao sul da Vila (x −160..200, z −280..−140).
    /// - QUANDO: cada espécie segue a curva dela pela hora do CicloDiaNoite (<see cref="HorarioAnimais"/>), não mais o "Noite".
    ///   Gambá e tatu nunca de dia; quati só de dia (dorme na árvore); capivara nos crepúsculos e à noite, de dia só umas poucas
    ///   descansando na margem; onça só do anoitecer ao amanhecer, uma só, no fundo da mata e nem toda noite.
    /// - Na cidade só o gambá, e só à noite (é sinantrópico: anda em quintal e rua arborizada). Quati, tatu e capivara não vão mais
    ///   para as ruas; a onça nunca.
    /// Nascem e somem sempre fora da vista da câmera. Cada bicho passeia preso à sua casa (coleira: ver <see cref="BichoMata"/>).
    /// </summary>
    public class FaunaMata : MonoBehaviour
    {
        public struct Especie
        {
            public string nome, extra, extra2; public float vAndar; public bool deita; public float escMin, escMax;
            public bool onca;            // passeia e foge: de perto para, encara rosnando e vai embora andando (não corre)
            public float raioAg, altAg;  // tamanho do NavMeshAgent (0 = bicho pequeno: 0,12 × 0,4 m)
            public HorarioAnimais.Bicho horario;
            public int fundo, mata, margem, cidade;   // máximo por zona (na hora de pico da espécie)
        }

        public enum Zona { Fundo, Mata, Margem, Cidade }

        // velocidade do andar aprovado (m/s, escala 1) — medida no Blender (pipa-verse-ef)
        static readonly Especie[] ESPECIES =
        {
            new Especie { nome = "Capivara", extra = "Comer",   vAndar = 0.264f, deita = true, escMin = 0.95f, escMax = 1.08f, horario = HorarioAnimais.Bicho.Capivara, margem = 8 },
            new Especie { nome = "Quati",    extra = "Fucar",   vAndar = 0.24f,  escMin = 0.92f, escMax = 1.06f, horario = HorarioAnimais.Bicho.Quati, mata = 8 },
            new Especie { nome = "Tatu",     extra = "Cavar",   vAndar = 0.096f, escMin = 0.92f, escMax = 1.08f, horario = HorarioAnimais.Bicho.Tatu, mata = 5, margem = 2 },
            new Especie { nome = "Gamba",    extra = "Cheirar", vAndar = 0.112f, escMin = 0.92f, escMax = 1.08f, horario = HorarioAnimais.Bicho.Gamba, mata = 4, margem = 2, cidade = 8 },
            new Especie { nome = "Onca", extra = "Lamber", extra2 = "Espreguicar", vAndar = 0.434f, deita = true,
                          escMin = 0.95f, escMax = 1.05f, onca = true, raioAg = 0.3f, altAg = 0.8f, horario = HorarioAnimais.Bicho.Onca, fundo = 1 },
        };

        /// <summary>Raio do passeio em volta da casa por zona (m). A coleira (BichoMata) é 1,3 × isto.</summary>
        public static float RaioPasseio(Especie s, Zona z) => s.onca ? 18f : z == Zona.Cidade ? 18f : z == Zona.Margem ? 10f : 14f;

        class Vivo { public GameObject go; public int esp; public Zona zona; }
        readonly List<Vivo> vivos = new List<Vivo>();
        readonly System.Random rnd = new System.Random(7711);
        Transform raiz; float proximo, horaAntes = -1f;
        int noite;                      // número da noite do jogo (conta a cada meio-dia): sorteio da onça
        public static int Total;

        // 04/11/2026: uma vez em CADA carga da ReeloCity (1ª entrada vinda do menu e recarga), sem duplicar — ver CargaCidade
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Criar() => CargaCidade.Sempre("FaunaMata.Criar", CriarNaCarga);
        static void CriarNaCarga()
        {
            if (SceneManager.GetActiveScene().name != "ReeloCity") return;
            new GameObject("FaunaMata").AddComponent<FaunaMata>();
        }

        void Start() { raiz = new GameObject("BichosDaMata").transform; }

        /// <summary>Quantos de uma espécie a fauna quer numa zona àquela hora (a mesma conta do Update; usada no teste).</summary>
        public static int Alvo(int esp, Zona z, float hora, int noite)
        {
            var s = ESPECIES[esp];
            int max = z == Zona.Fundo ? s.fundo : z == Zona.Mata ? s.mata : z == Zona.Margem ? s.margem : s.cidade;
            if (max == 0) return 0;
            if (s.onca && !HorarioAnimais.NoiteComOnca(noite)) return 0;
            var curva = z == Zona.Cidade && s.horario == HorarioAnimais.Bicho.Gamba ? HorarioAnimais.Bicho.GambaCidade : s.horario;
            return HorarioAnimais.Quantos(curva, hora, max);
        }

        void Update()
        {
            if (Time.time < proximo) return;
            proximo = Time.time + 0.5f;
            var cam = Camera.main;
            if (cam == null) return;
            float h = CicloDiaNoite.Hora;
            if (horaAntes >= 0f && horaAntes < 12f && h >= 12f) noite++;   // passou do meio-dia: a próxima noite é outra
            horaAntes = h;
            vivos.RemoveAll(v => v.go == null);
            for (int e = 0; e < ESPECIES.Length; e++)
                for (int z = 0; z < 4; z++)
                    Ajustar(cam, e, (Zona)z, Alvo(e, (Zona)z, h, noite), h);
            Total = vivos.Count;
        }

        static bool ForaDaVista(Camera cam, Vector3 p)
        {
            var d = p - cam.transform.position;
            if (d.sqrMagnitude < 25f * 25f) return false;
            if (d.sqrMagnitude > 90f * 90f) return true;
            var v = cam.WorldToViewportPoint(p);
            return v.z < 0f || v.x < -0.15f || v.x > 1.15f || v.y < -0.2f || v.y > 1.2f;
        }

        void Ajustar(Camera cam, int esp, Zona zona, int alvo, float hora)
        {
            int n = 0; foreach (var v in vivos) if (v.esp == esp && v.zona == zona) n++;
            if (n > alvo)
            {
                for (int i = vivos.Count - 1; i >= 0 && n > alvo; i--)
                {
                    var v = vivos[i];
                    if (v.esp != esp || v.zona != zona || !ForaDaVista(cam, v.go.transform.position)) continue;
                    Destroy(v.go); vivos.RemoveAt(i); n--;
                }
                return;
            }
            for (int t = 0; t < 6 && n < alvo; t++)
            {
                if (!Ponto(zona, out var p) || !ForaDaVista(cam, p)) continue;
                var go = Nascer(esp, p, zona, hora);
                if (go == null) return;
                vivos.Add(new Vivo { go = go, esp = esp, zona = zona }); n++;
            }
        }

        bool Ponto(Zona zona, out Vector3 p)
        {
            p = default;
            if (zona == Zona.Cidade)
            {
                var pr = AnimaisCidade.pontosRua;
                if (pr.Count < 10) return false;
                p = pr[rnd.Next(pr.Count)]; return true;
            }
            var lista = zona == Zona.Fundo ? FaunaMataPontos.Fundo : zona == Zona.Mata ? FaunaMataPontos.Mata : FaunaMataPontos.Margem;
            int k = rnd.Next(lista.Length / 3) * 3;
            var q = new Vector3(lista[k], lista[k + 1], lista[k + 2]);
            // o ponto já está no navmesh (lido do disco); só encaixa, sem deixar escorregar para longe
            if (!NavMesh.SamplePosition(q + Vector3.up * 0.5f, out var hit, 2.5f, NavMesh.AllAreas)) return false;
            var d = hit.position - q; d.y = 0f;
            if (d.sqrMagnitude > 2f * 2f) return false;
            p = hit.position; return true;
        }

        GameObject Nascer(int esp, Vector3 p, Zona zona, float hora)
        {
            var s = ESPECIES[esp];
            var pf = Resources.Load<GameObject>("Animais/Mata/" + s.nome);
            if (pf == null) return null;
            var go = Instantiate(pf, p, Quaternion.Euler(0f, (float)rnd.NextDouble() * 360f, 0f), raiz);
            go.name = s.nome + "_" + zona;
            float esc = Mathf.Lerp(s.escMin, s.escMax, (float)rnd.NextDouble());
            go.transform.localScale = Vector3.one * esc;
            // fora do pico (ex.: capivara de dia) o bicho está descansando: deita mais e anda menos
            bool descansando = HorarioAnimais.Atividade(s.horario, hora) < 0.5f;
            go.AddComponent<BichoMata>().Configurar(s, esc, p, RaioPasseio(s, zona), rnd.Next(), descansando);
            return go;
        }
    }
}
