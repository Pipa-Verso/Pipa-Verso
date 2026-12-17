using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.GTA4
{
    /// <summary>
    /// Ponte segura com os moradores existentes (AgendaNpc/NavegacaoNpc/VidaNpc), sem editar esses scripts.
    /// Só mexe em quem está LIVRE: passeando (atividade Passear da agenda), fora de grupo, sem conversa, briga ou reação.
    /// "Recolher" = some fora da vista (como o AgendaNpc faz ao entrar em casa); "Soltar" = volta (POP-12: nasce fora da vista).
    /// </summary>
    public static class ControleMorador
    {
        /// <summary>Marca de quem está recolhido pelo regulador (pool para "nascer" de novo em outro lugar).</summary>
        public class Recolhido : MonoBehaviour { public float desde; }

        public static readonly List<AgendaNpc> todos = new List<AgendaNpc>();
        static float proximaBusca;

        /// <summary>Lista de moradores com agenda (refeita a cada 5 s).</summary>
        public static List<AgendaNpc> Todos()
        {
            if (Time.time >= proximaBusca || todos.Count == 0)
            {
                proximaBusca = Time.time + 5f;
                todos.Clear();
                todos.AddRange(Object.FindObjectsByType<AgendaNpc>(FindObjectsInactive.Exclude, FindObjectsSortMode.None));
            }
            todos.RemoveAll(a => a == null);
            return todos;
        }

        /// <summary>O GruposCidade forma as duplas/trios uma vez, ~10 s depois do início: antes disso ninguém é mexido
        /// (senão um morador recolhido ou num cenário entraria num grupo e dois sistemas o conduziriam).</summary>
        public static bool GruposFormados => !string.IsNullOrEmpty(GruposCidade.Resumo) || Time.timeSinceLevelLoad > 90f;

        public static bool EhChefeDeGrupo(NavegacaoNpc nav)
        {
            foreach (var g in GrupoNpc.todos) if (g != null && g.chefe == nav) return true;
            return false;
        }

        /// <summary>Livre para o regulador ou para um cenário: passeando, sem grupo, sem conversa/irritação/briga.</summary>
        public static bool Livre(AgendaNpc ag)
        {
            if (ag == null || !ag.enabled || !ag.isActiveAndEnabled) return false;
            if (!ag.Descricao.StartsWith("Passear") || !ag.PodeAgrupar) return false;
            var go = ag.gameObject;
            if (go.GetComponent<GrupoNpc>() != null || go.GetComponent<OcupanteCenario>() != null || go.GetComponent<Recolhido>() != null) return false;
            var nav = go.GetComponent<NavegacaoNpc>(); if (nav == null || !nav.Ativa || EhChefeDeGrupo(nav)) return false;
            var vida = go.GetComponent<VidaNpc>(); if (vida != null && (vida.Conversando || vida.Irritacao >= 0.3f)) return false;
            var r = go.GetComponent<ReacaoNpc>(); if (r != null && r.Ativo) return false;
            var v = go.GetComponent<RevideNpc>(); if (v != null && v.Ativo) return false;
            if (CerebroOcupado(go)) return false;
            return true;
        }

        // Frente de IA dos NPCs (GTA4/Npcs/CerebroNpc): se o cérebro está com uma tarefa (reação, cenário dele), não mexe.
        // Lido por reflexão para esta frente compilar com ou sem a outra.
        static System.Type tipoCerebro; static System.Reflection.PropertyInfo propOcupado; static bool procurouCerebro;
        static bool CerebroOcupado(GameObject go)
        {
            if (!procurouCerebro)
            {
                procurouCerebro = true;
                foreach (var asm in System.AppDomain.CurrentDomain.GetAssemblies())
                {
                    tipoCerebro = asm.GetType("PipaVerse.GTA4.CerebroNpc");
                    if (tipoCerebro != null) { propOcupado = tipoCerebro.GetProperty("Ocupado"); break; }
                }
            }
            if (tipoCerebro == null || propOcupado == null) return false;
            var c = go.GetComponent(tipoCerebro) as Behaviour;
            return c != null && c.enabled && propOcupado.GetValue(c) is bool b && b;
        }

        /// <summary>Tira a agenda do controle (mesmo caminho do GrupoNpc: SoltarParaGrupo).</summary>
        public static void Assumir(AgendaNpc ag)
        {
            ag.SoltarParaGrupo();
        }

        /// <summary>Devolve o morador à agenda dele.</summary>
        public static void Devolver(AgendaNpc ag)
        {
            if (ag == null) return;
            var nav = ag.GetComponent<NavegacaoNpc>();
            if (nav != null) { nav.AgendaAnima = false; nav.OlharParado = null; nav.Suspender(false); nav.IrPara(null); }
            var vida = ag.GetComponent<VidaNpc>(); if (vida != null) vida.olharPadrao = null;
            ag.enabled = true;
        }

        static readonly Dictionary<GameObject, List<Renderer>> ultimosLigados = new Dictionary<GameObject, List<Renderer>>();

        /// <summary>06/11/2026 (agente VV): o morador está recolhido (Visivel false sem o true depois).</summary>
        public static bool EstaRecolhido(GameObject go) => go != null && ultimosLigados.ContainsKey(go);

        public static void Visivel(Component c, bool v)
        {
            var av = c.GetComponent<Avatares.AvatarJogador>();
            if (av != null && av.Raiz != null) foreach (var r in av.Raiz.GetComponentsInChildren<Renderer>(true)) r.enabled = v;
            // 15/10/2026: religar TODOS os renderizadores trazia de volta o corpo Meshy por baixo do Genies. Só o que estava ligado
            // antes de recolher volta a aparecer (o resto — modelo antigo, adereços escondidos — continua desligado)
            if (!v)
            {
                var ligados = new List<Renderer>();
                foreach (var r in c.GetComponentsInChildren<Renderer>(true))
                    if (r.enabled && (av == null || av.Raiz == null || !r.transform.IsChildOf(av.Raiz))) { ligados.Add(r); r.enabled = false; }
                ultimosLigados[c.gameObject] = ligados;
            }
            else if (ultimosLigados.TryGetValue(c.gameObject, out var ligados))
            {
                foreach (var r in ligados) if (r != null) r.enabled = true;
                ultimosLigados.Remove(c.gameObject);
            }
            foreach (var k in c.GetComponents<Collider>()) k.enabled = v;
            var vida = c.GetComponent<VidaNpc>(); if (vida != null) vida.enabled = v;
        }

        /// <summary>POP-12: some (fora da vista). Fica no pool para nascer de novo.</summary>
        public static void Recolher(AgendaNpc ag)
        {
            Assumir(ag);
            var nav = ag.GetComponent<NavegacaoNpc>(); if (nav != null) nav.Suspender(true);
            Visivel(ag, false);
            var rc = ag.gameObject.AddComponent<Recolhido>(); rc.desde = Time.time;
        }

        /// <summary>POP-12: volta (em <paramref name="onde"/>, se dado — ponto de calçada fora da vista).</summary>
        public static void Soltar(AgendaNpc ag, Vector3? onde)
        {
            var rc = ag.GetComponent<Recolhido>(); if (rc != null) Object.Destroy(rc);
            var m = ag.GetComponent<Morador>();
            if (onde.HasValue && m != null) m.Reposicionar(onde.Value, m.Yaw);
            Visivel(ag, true);
            Devolver(ag);
        }
    }
}
