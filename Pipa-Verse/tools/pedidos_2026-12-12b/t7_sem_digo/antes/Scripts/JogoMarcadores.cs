using System.Collections;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using PipaVerse.Historia;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// Marcadores de missão estilo GTA (APROVADO pelo Eduardo em 18/10/2026; dados em Resources/Historia/marcadores.json): do
    /// Capítulo 3 em diante cada missão começa num ponto do mapa em vez de emendar na anterior. 19/10/2026: o Capítulo 1 (para quem
    /// escolheu explorar no fim do Prólogo) e o Capítulo 2 também começam pelo marcador ("inicia": pisar começa a missão). O marcador aparece quando o que ele
    /// "requer" está feito (missão ou capítulo), entra no GPS (círculo com a letra de quem dá a missão: laranja = história, azul =
    /// secundária), ganha uma coluna de luz e um rótulo no mundo, e some quando a missão é concluída. Durante uma missão os
    /// marcadores somem (como no GTA). Por enquanto as missões ainda não existem: chegar no marcador mostra "em breve".
    /// </summary>
    public partial class Jogo
    {
        class MarcadorMissao
        {
            public string id, missao, titulo, letra, tipo, quem; public JToken onde; public List<string> requer = new List<string>();
            public Vector3 pos; public GameObject mundo; public UI.RotulosMundo.Rotulo rotulo; public bool dentro, ativo;
            /// <summary>Pisar no marcador começa a missão (MotorHistoria.Continuar); sem isto, "em breve".</summary>
            public bool inicia;
        }
        readonly List<MarcadorMissao> marcadoresMissao = new List<MarcadorMissao>();
        readonly List<(string texto, List<string> requer)> linhasMissao = new List<(string, List<string>)>();
        string linhasAntes = "";

        void LigarMarcadoresMissao()
        {
            var ta = Resources.Load<TextAsset>("Historia/marcadores");
            if (ta == null) { Debug.LogWarning("[Marcadores] falta Resources/Historia/marcadores.json"); return; }
            var j = JObject.Parse(ta.text);
            foreach (JObject m in (JArray)j["marcadores"])
            {
                if (ModoJogo.SemCampanhaDigo && (string)m["tipo"] == "historia") continue;   // 01/12/2026: no online (e, desde 11/12/2026, sem as missões do Digo), nenhum marcador da história
                if (!ModoJogo.Online && (string)m["id"] == "dona_cida") continue;   // 11/12/2026: diárias da Dona Cida fora da história (outra etapa)
                var mm = new MarcadorMissao { id = (string)m["id"], missao = (string)m["missao"], titulo = (string)m["titulo"], letra = (string)m["letra"], tipo = (string)m["tipo"], quem = (string)m["quem"] ?? (string)m["titulo"], onde = m["pos"] ?? m["ponto"], inicia = (bool?)m["inicia"] ?? false };
                foreach (var r in (JArray)m["requer"]) mm.requer.Add((string)r);
                var p = PontoHistoria(mm.onde); if (p == null) { Debug.LogWarning("[Marcadores] sem posição: " + mm.id); continue; }
                mm.pos = p.Value;
                marcadoresMissao.Add(mm);
            }
            if (j["linhas"] is JArray ls && !ModoJogo.SemCampanhaDigo)   // 01/12/2026: linhas da história (o online só tem as das diárias)
                foreach (JObject l in ls) { var req = new List<string>(); foreach (var r in (JArray)l["requer"]) req.Add((string)r); linhasMissao.Add(((string)l["texto"], req)); }
            StartCoroutine(AtualizarMarcadoresMissao());
            if (ModoJogo.Online) LigarDiarias();   // 28/10/2026: missões diárias (JogoDiarias.cs); 11/12/2026: na história ficam para outra etapa (documento do Otávio)
            LigarRodaVila();  // 09/12/2026: missões "A roda da Vila" com o Otávio (JogoRodaVila.cs)
            LigarDesafioDigo();  // 10/12/2026: o Digo sozinho na Praça do Vento chama para um relô (JogoDesafioDigo.cs)
        }

        bool Feito(string req)
        {
            var c = estado?.campanha; if (c == null) return false;
            // 01/12/2026 (Modo Online): sem a história, o Prólogo e os capítulos não seguram nada (a Dona Cida e as diárias pedem "cap02")
            if (ModoJogo.SemCampanhaDigo && (req == "prologo" || req.StartsWith("cap"))) return true;
            if (req == "prologo") return c.prologoConcluido;
            return req.StartsWith("cap") ? c.capitulosConcluidos.Contains(req) : c.Concluiu(req);
        }

        IEnumerator AtualizarMarcadoresMissao()
        {
            while (true)
            {
                bool livre = tela == TelaDemo.Jogo && !emPrologo && !MotorHistoria.EmMissao && !MotorHistoria.EmCena;
                foreach (var m in marcadoresMissao)
                {
                    // o que começa capítulo só aparece com nenhuma missão em andamento (o capítulo emenda as dele)
                    bool liberado = estado?.campanha != null && m.requer.TrueForAll(Feito) && !Feito(m.missao)
                                    && (!m.inicia || string.IsNullOrEmpty(estado.campanha.missao));
                    bool mostrar = livre && liberado;
                    if (mostrar != m.ativo) { if (mostrar) MostrarMarcador(m); else EsconderMarcador(m); }
                    if (!m.ativo) continue;
                    // chegou no marcador (estilo GTA: pisar no círculo): começa a missão (ou "em breve", se ela ainda não existe)
                    // 20/10/2026: só a pé, como no GTA (de skate passando pela calçada a missão começava no meio da remada)
                    bool aPe = jogador.grounded && !(skate != null && skate.Ativo) && !(pedalar != null && pedalar.Ativo) && !(planador != null && planador.Ativo);
                    bool dentro = aPe && Vector3.Distance(jogador.Posicao, m.pos) < 1.8f && Mathf.Abs(jogador.Posicao.y - m.pos.y) < 2.5f;
                    bool entrou = dentro && !m.dentro;
                    m.dentro = dentro;
                    if (entrou && m.inicia) { EsconderMarcador(m); historia.Continuar(); break; }
                    if (entrou && m.id == "dona_cida") continue;   // 28/10/2026: a Dona Cida está ali (JogoDiarias): fala-se com ela
                    if (entrou) hud.Toast($"{NomeMarcador(m)} — em breve", m.tipo == "historia" ? "bom" : "neutro", 3.5f);
                }
                // linhas sem lugar (10 cortes do dia) na lista do mapa
                var linhas = new List<string>();
                if (estado?.campanha != null) foreach (var l in linhasMissao) if (l.requer.TrueForAll(Feito)) linhas.Add(l.texto);
                if (ModoJogo.Online) linhas.AddRange(LinhasDiarias());   // 28/10/2026: cortes do dia e ajuda à Dona Cida, com a contagem de verdade
                linhas.AddRange(LinhasDigo());      // 11/12/2026: tutorial do Digo e relô na Praça do Vento (JogoDesafioDigo.cs)
                linhas.AddRange(LinhasRodaVila());  // 09/12/2026: a missão liberada da roda da Vila
                var chave = string.Join("|", linhas);
                if (chave != linhasAntes) { linhasAntes = chave; gps.linhasMissoes.Clear(); gps.linhasMissoes.AddRange(linhas); gps.RefazerLista(); }
                yield return new WaitForSeconds(0.25f);
            }
        }

        static string NomeMarcador(MarcadorMissao m) => m.tipo == "historia" ? $"Missão {m.missao} · {m.titulo}" : m.titulo;

        void MostrarMarcador(MarcadorMissao m)
        {
            m.ativo = true; m.dentro = false;
            gps.MarcadorMissao(m.id, NomeMarcador(m), m.tipo, m.pos, m.letra);
            if (m.mundo == null) m.mundo = ColunaMarcador(m);
            m.mundo.SetActive(true);
            m.rotulo = rotulos.Add("lugar", $"{m.letra} · {m.quem}", m.pos, 2.4f);   // curto: a pílula do rótulo tem 140 px
            rotulos.SetVisible(m.rotulo, true);
        }

        void EsconderMarcador(MarcadorMissao m)
        {
            m.ativo = false;
            gps.RemoverMarcador(m.id);
            if (m.mundo != null) m.mundo.SetActive(false);
            if (m.rotulo != null) { rotulos.Remove(m.rotulo); m.rotulo = null; }
        }

        /// <summary>No mundo: o círculo no chão (anel do GPS), um cilindro baixo de luz (estilo GTA) e um facho alto para ver de longe.</summary>
        GameObject ColunaMarcador(MarcadorMissao m)
        {
            var cor = m.tipo == "historia" ? new Color(1f, 0.55f, 0.08f) : new Color(0.25f, 0.55f, 1f);
            var g = new GameObject("Marcador_" + m.id); g.transform.position = m.pos;
            GameObject Peca(PrimitiveType t, Vector3 escala, Vector3 local, Material mat)
            {
                var p = GameObject.CreatePrimitive(t); Destroy(p.GetComponent<Collider>());
                p.transform.SetParent(g.transform, false); p.transform.localScale = escala; p.transform.localPosition = local;
                var r = p.GetComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
                return p;
            }
            Peca(PrimitiveType.Cylinder, new Vector3(1.6f, 0.55f, 1.6f), new Vector3(0f, 0.55f, 0f), MaterialAditivo(new Color(cor.r, cor.g, cor.b, 0.28f)));
            Peca(PrimitiveType.Cylinder, new Vector3(0.35f, 12f, 0.35f), new Vector3(0f, 12f, 0f), MaterialAditivo(new Color(cor.r, cor.g, cor.b, 0.10f)));
            var anel = Peca(PrimitiveType.Quad, Vector3.one * 2.0f, new Vector3(0f, 0.06f, 0f), MaterialAditivo(new Color(cor.r, cor.g, cor.b, 0.7f)));
            anel.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            anel.GetComponent<MeshRenderer>().sharedMaterial.SetTexture("_BaseMap", AnelTextura());
            return g;
        }
    }
}
