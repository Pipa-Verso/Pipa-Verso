using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace PipaVerse
{
    /// <summary>
    /// Grupos de moradores andando juntos (09/10/2026, design/research/comportamento-humano-npcs.md): na rua boa parte das pessoas
    /// anda acompanhada — quase sempre em dupla, às vezes em três. A dupla anda LADO A LADO (~0,7 m entre os ombros), um pouco mais
    /// devagar que quem anda só; em calçada estreita um vai atrás e depois volta ao lado; trio em linha (um de cada lado do líder).
    /// Conversam andando (falas alternadas, olham um para o outro, às vezes gesticulam). Se um para (conversa com o jogador), o outro
    /// espera; o amigo acompanha o líder na vitrine/barraca (olha para o mesmo lado), fica de pé conversando com quem sentou no banco
    /// e entra junto em casa (visita), saindo junto.
    /// Este componente fica no ACOMPANHANTE; o líder segue a própria agenda (AgendaNpc) e é só esperado/acompanhado.
    /// </summary>
    public class GrupoNpc : MonoBehaviour
    {
        const float LADO = 0.72f, ATRAS = 0.95f;

        public GrupoNpc lider;            // não usado (reservado para cadeia); o líder é 'chefe'
        public NavegacaoNpc chefe; public int lado = 1;
        NavegacaoNpc nav; VidaNpc vida, vidaChefe; Morador m, mChefe; AgendaNpc agChefe; GestosNpc gestos, gestosChefe;
        Avatares.AvatarJogador av; float proximo, proximaFala, fimOlhar; bool escondido, falaChefe;
        float velBaseChefe, velBase;
        readonly System.Random rnd = new System.Random();

        public static readonly List<GrupoNpc> todos = new List<GrupoNpc>();

        public void Configurar(NavegacaoNpc lider_, int lado_)
        {
            chefe = lider_; lado = lado_;
            nav = GetComponent<NavegacaoNpc>(); vida = GetComponent<VidaNpc>(); m = GetComponent<Morador>(); gestos = GetComponent<GestosNpc>();
            av = GetComponent<Avatares.AvatarJogador>();
            vidaChefe = chefe.GetComponent<VidaNpc>(); mChefe = chefe.GetComponent<Morador>(); agChefe = chefe.GetComponent<AgendaNpc>();
            gestosChefe = chefe.GetComponent<GestosNpc>();
            var ag = GetComponent<AgendaNpc>(); if (ag != null) ag.SoltarParaGrupo();
            // grupo anda ~7% mais devagar que o mais lento (pesquisa: grupos são mais lentos que pedestres sozinhos)
            velBase = nav.VelocidadeBase; velBaseChefe = chefe.VelocidadeBase;
            chefe.DefinirVelocidade(Mathf.Min(velBase, velBaseChefe) * 0.93f);
            proximaFala = Time.time + 3f + (float)rnd.NextDouble() * 5f;
            todos.Add(this);
        }

        void OnDestroy() { todos.Remove(this); }

        public void Desfazer()
        {
            if (chefe != null) { chefe.Esperar(false); chefe.DefinirVelocidade(velBaseChefe); }
            if (nav != null) { nav.Seguindo = false; nav.IrPara(null); nav.OlharParado = null; }
            var ag = GetComponent<AgendaNpc>(); if (ag != null) ag.enabled = true;
            todos.Remove(this); Destroy(this);
        }

        bool Ocupado(VidaNpc v, Component c) => (v != null && (v.Conversando || v.Irritacao >= 0.6f)) ||
                                                 (c.GetComponent<ReacaoNpc>() is ReacaoNpc r && r.Ativo) || (c.GetComponent<RevideNpc>() is RevideNpc rv && rv.Ativo);

        void Update()
        {
            if (chefe == null || nav == null || !chefe.isActiveAndEnabled) { Desfazer(); return; }
            if (Time.time < proximo) return;
            proximo = Time.time + 0.2f;
            var pc = chefe.transform.position; var eu = transform.position;
            bool chefeEscondido = agChefe != null && agChefe.Escondido;
            // ---------- visita: o líder entrou em casa → o amigo vai até a porta e entra também; saem juntos
            if (chefeEscondido)
            {
                if (!escondido)
                {
                    nav.Seguindo = false;
                    nav.IrPara(agChefe.PosicaoLugar ?? pc);
                    if ((eu - (agChefe.PosicaoLugar ?? pc)).sqrMagnitude < 0.8f * 0.8f) { escondido = true; Mostrar(false); nav.Suspender(true); }
                }
                return;
            }
            if (escondido)
            {
                escondido = false;
                var f = Tri.Frente(mChefe.Yaw); var r = new Vector3(f.z, 0f, -f.x);
                transform.position = pc + r * (LADO * lado) - f * 0.3f;
                nav.Suspender(false); Mostrar(true);
            }
            // ---------- quem está ocupado (conversa com o jogador, briga) segura o grupo
            bool euOcupado = Ocupado(vida, this), chefeOcupado = Ocupado(vidaChefe, chefe);
            float dist = Vector3.Distance(new Vector3(eu.x, 0, eu.z), new Vector3(pc.x, 0, pc.z));
            chefe.Esperar(euOcupado || dist > 3.5f || (chefe.Esperando && dist > 1.6f));
            if (euOcupado) { nav.Seguindo = false; nav.IrPara(null); return; }
            // ---------- posição ao lado do líder (ou atrás, se a calçada não cabe)
            var vL = chefe.Velocidade; vL.y = 0f; float sL = vL.magnitude;
            var fw = sL > 0.2f ? vL / sL : Tri.Frente(mChefe.Yaw); var rt = new Vector3(fw.z, 0f, -fw.x);
            var alvo = pc + rt * (LADO * lado) + vL * 0.45f;
            bool cabe = NavMesh.SamplePosition(alvo, out var hit, 0.25f, NavMesh.AllAreas) && !NavMesh.Raycast(pc, hit.position, out _, NavMesh.AllAreas);
            if (!cabe) alvo = pc - fw * ATRAS + rt * (0.15f * lado) + vL * 0.3f;
            else alvo = hit.position;
            // velocidade: a do líder + correção pela distância ao lugar (sem trancos)
            float erro = Vector3.Dot(alvo - eu, fw);
            float v = Mathf.Clamp(sL + Mathf.Clamp(erro * 0.9f, -0.35f, 0.7f), 0.25f, Mathf.Max(velBase * 1.45f, 1.9f));
            nav.DefinirVelocidade(v);
            nav.IrPara(alvo);
            // 02/12/2026 (lote 01/12, item 06 — "npc andando sem animaçao so flutuando"): com o líder andando o acompanhante segue o alvo
            // sem "chegar" (o alvo a ~0,5 m caía no "chegou" a 0,45 m: parava, tocava a espera e voltava a andar a cada 0,2 s). Só com o
            // líder parado (< 0,15 m/s) ele usa a chegada e o OlharParado, como antes.
            nav.Seguindo = sL > 0.2f || (nav.Seguindo && sL >= 0.15f);
            // parados (vitrine, barraca, banco): olha para onde o líder olha, ou para o líder se ele sentou
            nav.OlharParado = sL < 0.15f ? (agChefe != null && agChefe.Sentado ? Tri.YawDe(pc - eu) : mChefe.Yaw) : (float?)null;
            Conversa(chefeOcupado);
        }

        /// <summary>Falas alternadas andando/parados; quem ouve olha para quem fala; às vezes fala com as mãos.</summary>
        void Conversa(bool chefeOcupado)
        {
            if (vida == null || vidaChefe == null || vida.ficha == null || vidaChefe.ficha == null || chefeOcupado) return;
            if (Time.time >= fimOlhar) { vida.olharPadrao = null; if (agChefe == null || !agChefe.Ocupada) vidaChefe.olharPadrao = null; }
            if (Time.time < proximaFala) return;
            var fala = falaChefe ? vidaChefe : vida; var ouve = falaChefe ? vida : vidaChefe;
            var l = fala.ficha.falas.conversa;
            if (l != null && l.Length > 0 && fala.Falar(l[rnd.Next(l.Length)], true, 3f))
            {
                var g = falaChefe ? gestosChefe : gestos;
                if (g != null && g.Livre && rnd.NextDouble() < 0.25f + fala.ficha.soc * 0.4f) g.Tocar(GestosNpc.Gesto.Gesticular, 3f);
                ouve.olharPadrao = fala.transform.position + Vector3.up * 1.5f;       // quem ouve olha
                if (rnd.NextDouble() < 0.5) fala.olharPadrao = ouve.transform.position + Vector3.up * 1.5f;   // quem fala olha às vezes
                fimOlhar = Time.time + 2.6f;
                falaChefe = !falaChefe;
            }
            float soc = (vida.ficha.soc + vidaChefe.ficha.soc) * 0.5f;
            proximaFala = Time.time + Mathf.Lerp(14f, 6f, soc) + (float)rnd.NextDouble() * 4f;
        }

        /// <summary>06/11/2026 (agente VV): escondido no lugar do grupo (avatar remontado nasce escondido também).</summary>
        public bool Escondido => escondido;

        void Mostrar(bool v)
        {
            if (av != null && av.Raiz != null) foreach (var r in av.Raiz.GetComponentsInChildren<Renderer>(true)) r.enabled = v;
            foreach (var c in GetComponents<Collider>()) c.enabled = v;
            if (vida != null) vida.enabled = v;
            if (!v) gestos?.Parar();
        }
    }

    /// <summary>
    /// Forma os grupos uma vez (quando os pedestres já estão andando e os lugares prontos): ~35% dos pedestres sociáveis andam
    /// acompanhados — duplas entre vizinhos próximos, e 1 em cada 4 duplas vira trio se houver um terceiro perto.
    /// Criança com criança ou com adulto (pai/mãe, irmão); idoso com quem anda devagar.
    /// </summary>
    public class GruposCidade : MonoBehaviour
    {
        // 04/11/2026: uma vez em CADA carga da ReeloCity (1ª entrada vinda do menu e recarga), sem duplicar — ver CargaCidade
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Criar() => CargaCidade.Sempre("GrupoNpc.Criar", CriarNaCarga);
        static void CriarNaCarga()
        {
            if (SceneManager.GetActiveScene().name != "ReeloCity") return;
            new GameObject("GruposCidade").AddComponent<GruposCidade>();
        }

        System.Collections.IEnumerator Start()
        {
            // espera os pedestres Genies existirem e pararem de nascer
            int ultimo = -1, estavel = 0;
            while (estavel < 3)
            {
                yield return new WaitForSeconds(3f);
                int n = FindObjectsByType<AgendaNpc>(FindObjectsSortMode.None).Length;
                if (n > 0 && n == ultimo) estavel++; else estavel = 0;
                ultimo = n;
            }
            Formar();
        }

        public static string Resumo = "";

        public static void Formar()
        {
            var rnd = new System.Random(91);
            var cand = new List<AgendaNpc>();
            foreach (var a in FindObjectsByType<AgendaNpc>(FindObjectsSortMode.None))
            {
                var v = a.GetComponent<VidaNpc>(); var n = a.GetComponent<NavegacaoNpc>();
                if (v == null || v.ficha == null || n == null || !n.Ativa || a.GetComponent<GrupoNpc>() != null || !a.PodeAgrupar) continue;
                if (v.ficha.soc < 0.4f) continue;
                cand.Add(a);
            }
            int alvoGente = Mathf.RoundToInt(cand.Count * 0.35f), emGrupo = 0, duplas = 0, trios = 0;
            var usados = new HashSet<AgendaNpc>();
            cand.Sort((x, y) => x.name.CompareTo(y.name));
            foreach (var a in cand)
            {
                if (emGrupo >= alvoGente) break;
                if (usados.Contains(a) || a.GetComponent<GrupoNpc>() != null) continue;
                AgendaNpc par = null; float melhor = 30f * 30f;   // vizinhos a até 30 m: o encontro é curto
                foreach (var b in cand)
                {
                    if (b == a || usados.Contains(b)) continue;
                    float d = (b.transform.position - a.transform.position).sqrMagnitude;
                    if (d < melhor && Compativel(a, b)) { melhor = d; par = b; }
                }
                if (par == null) continue;
                var navA = a.GetComponent<NavegacaoNpc>();
                usados.Add(a); usados.Add(par);
                par.gameObject.AddComponent<GrupoNpc>().Configurar(navA, 1); emGrupo += 2; duplas++;
                if (rnd.NextDouble() < 0.25)
                {
                    AgendaNpc ter = null; melhor = 40f * 40f;
                    foreach (var c in cand)
                    {
                        if (usados.Contains(c)) continue;
                        float d = (c.transform.position - a.transform.position).sqrMagnitude;
                        if (d < melhor && Compativel(a, c)) { melhor = d; ter = c; }
                    }
                    if (ter != null) { usados.Add(ter); ter.gameObject.AddComponent<GrupoNpc>().Configurar(navA, -1); emGrupo++; trios++; duplas--; }
                }
            }
            Resumo = $"{cand.Count} candidatos → {duplas} duplas, {trios} trios ({emGrupo} pessoas em grupo)";
            Debug.Log("[Grupos] " + Resumo);
        }

        static bool Compativel(AgendaNpc a, AgendaNpc b)
        {
            var va = a.GetComponent<VidaNpc>(); var vb = b.GetComponent<VidaNpc>();
            bool idA = va.ficha.ene <= 0.3f, idB = vb.ficha.ene <= 0.3f;
            if (idA != idB && Mathf.Abs(va.ficha.ene - vb.ficha.ene) > 0.45f) return false;      // idoso anda com quem anda devagar
            return true;
        }
    }
}
