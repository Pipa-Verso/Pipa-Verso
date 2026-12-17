using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.GTA4
{
    /// <summary>
    /// Chuva etapa 4 — bichos. Cães (CaoDeRua: AnimaisCidade, PovoarCidade, NoiteCidade), gatos (Gato) e galinhas (Galinha) somem aos
    /// poucos na chuva e voltam quando seca; pássaros e borboletas da FaunaCidade (NVJOB Boids) também; os peixes ficam.
    /// Sempre FORA DA VISTA (o mesmo critério da NoiteCidade/ReguladorPedestres: VistaCamera.Escondido), nunca na frente do jogador.
    /// Cada bicho tem um limiar estável (0–1): some quando a fração que fica na rua cai abaixo dele — garoa leva poucos, chuva quase
    /// todos. Cães/gatos/galinhas: SetActive (o NoiteCidade continua dono dos dele; desligado não briga com a contagem dele).
    /// Aves e borboletas: só o renderizador de cada uma (o NVBoids continua rodando — as corrotinas dele não voltam se o bando for
    /// desligado). Barato: terrestres a cada 0,5 s; aves 200 por passo.
    /// 28/10/2026 (T28): também o HORÁRIO de cada bicho (HorarioAnimais, pela hora do CicloDiaNoite) — a fração que fica fora é
    /// chuva × horário: galinhas sobem no poleiro ao escurecer e descem ao clarear; pássaros dormem à noite (voltam antes do sol,
    /// no coro do amanhecer); borboletas só voam com sol (~8h–16h). Cães e gatos fixos não têm horário aqui (os A MAIS da noite são
    /// do NoiteCidade, que segue as curvas deles). Mesmo critério de antes: só some/volta FORA DA VISTA.
    /// </summary>
    public class ChuvaAnimais : MonoBehaviour
    {
        class Bicho { public GameObject go; public float limiar; public bool sumido, galinha; }
        class Ave { public Transform t; public Renderer[] rs; public float limiar; public bool sumida, borboleta; }

        readonly Dictionary<GameObject, Bicho> bichos = new Dictionary<GameObject, Bicho>();
        readonly List<Bicho> listaBichos = new List<Bicho>();
        readonly List<Ave> aves = new List<Ave>();
        float proximo, proximaLista, proximaFauna; int cursorAves; bool faunaAchada;
        float fTerra = 1f, fAr = 1f;

        /// <summary>Teste: quantos estão escondidos pela chuva agora.</summary>
        public static int BichosSumidos, AvesSumidas;

        void Update()
        {
            if (!faunaAchada && Time.time >= proximaFauna) { proximaFauna = Time.time + 5f; AcharFauna(); }
            if (Time.time >= proximaLista) { proximaLista = Time.time + 5f; AtualizarLista(); }
            if (Time.time < proximo) return;
            proximo = Time.time + 0.5f;

            float c = ChuvaPopulacao.Chuva;
            if (ChuvaPopulacao.Chovendo)
            {
                fTerra = 1f - Mathf.InverseLerp(0.10f, 0.55f, c) * 0.95f;      // chuva forte: sobra ~5 % (o vira-lata que não liga)
                fAr = 1f - Mathf.Clamp01((c - 0.06f) * 2.5f);                    // o mesmo ritmo em que o som dos passarinhos some
            }
            else if (ChuvaPopulacao.Seco) { fTerra = 1f; fAr = 1f; }

            float hora = CicloDiaNoite.Hora;
            float fGalinha = fTerra * HorarioAnimais.Atividade(HorarioAnimais.Bicho.Galinha, hora);
            float fPassaro = fAr * HorarioAnimais.Atividade(HorarioAnimais.Bicho.Passaro, hora);
            float fBorboleta = fAr * HorarioAnimais.Atividade(HorarioAnimais.Bicho.Borboleta, hora);
            int sumidos = 0;
            for (int i = listaBichos.Count - 1; i >= 0; i--)
            {
                var b = listaBichos[i];
                if (b.go == null) { listaBichos.RemoveAt(i); continue; }
                bool deve = b.limiar >= (b.galinha ? fGalinha : fTerra);
                if (deve != b.sumido && VistaCamera.Escondido(b.go.transform.position, 25f))
                {
                    b.sumido = deve;
                    b.go.SetActive(!deve);
                }
                if (b.sumido) sumidos++;
            }
            BichosSumidos = sumidos;

            int n = Mathf.Min(200, aves.Count), sa = 0;
            for (int k = 0; k < n; k++)
            {
                cursorAves = (cursorAves + 1) % aves.Count;
                var a = aves[cursorAves];
                if (a.t == null) continue;
                bool deve = a.limiar >= (a.borboleta ? fBorboleta : fPassaro);
                if (deve == a.sumida || !VistaCamera.Escondido(a.t.position, 25f)) continue;
                a.sumida = deve;
                foreach (var r in a.rs) if (r != null) r.enabled = !deve;
            }
            foreach (var a in aves) if (a.sumida) sa++;
            AvesSumidas = sa;
        }

        void AtualizarLista()
        {
            foreach (var c in FindObjectsByType<CaoDeRua>(FindObjectsSortMode.None)) Registrar(c.gameObject, 11);
            foreach (var g in FindObjectsByType<Gato>(FindObjectsSortMode.None)) Registrar(g.gameObject, 12);
            foreach (var g in FindObjectsByType<Galinha>(FindObjectsSortMode.None)) Registrar(g.gameObject, 13);
        }

        void Registrar(GameObject go, int sal)
        {
            if (bichos.ContainsKey(go)) return;
            var b = new Bicho { go = go, limiar = ChuvaPopulacao.Sorteio(go.GetInstanceID(), sal), galinha = sal == 13 };
            bichos[go] = b; listaBichos.Add(b);
        }

        void AcharFauna()
        {
            var f = GameObject.Find("FaunaCidade"); if (f == null) return;
            faunaAchada = true;
            foreach (var grupo in new[] { "Passaros", "Insetos" })              // Peixes: ficam
            {
                var g = f.transform.Find(grupo); if (g == null) continue;
                foreach (Transform bando in g)
                    foreach (Transform t in bando)
                    {
                        if (!t.name.Contains("(Clone)")) continue;               // as esferas de rumo do NVBoids não
                        var rs = t.GetComponentsInChildren<Renderer>(true); if (rs.Length == 0) continue;
                        aves.Add(new Ave { t = t, rs = rs, limiar = ChuvaPopulacao.Sorteio(t.GetInstanceID(), 21), borboleta = grupo == "Insetos" });
                    }
            }
            Debug.Log($"[Chuva etapa 4] fauna: {aves.Count} pássaros/borboletas somem na chuva (peixes ficam)");
        }

        void OnDisable()
        {
            foreach (var b in listaBichos) if (b.go != null && b.sumido) b.go.SetActive(true);
            foreach (var a in aves) if (a.sumida) foreach (var r in a.rs) if (r != null) r.enabled = true;
            foreach (var b in listaBichos) b.sumido = false;
            foreach (var a in aves) a.sumida = false;
        }
    }
}
