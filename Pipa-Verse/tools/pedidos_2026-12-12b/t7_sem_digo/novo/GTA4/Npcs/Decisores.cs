using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.GTA4
{
    // Decision makers por arquétipo (NPC-02/05/06/07/08, EXE-06) + ajuste pela personalidade (NPC-11/29) + sorteio do choque (NPC-12/13).
    // Pesos copiados dos .ped do GTA IV (03_ia_npcs.md). Para mudar sem recompilar: asset PerfilDecisao em Resources/GTA4/Decisores/<nome>.
    public static class Decisores
    {
        // IDs de evento do exe usados pelos .ped (EXE-06).
        public const int EvArrancadoDoCarro = 7, EvDano = 9, EvCorpo = 11, EvVaiSerAtropelado = 12, EvTiro = 15,
                         EvArmaApontada = 31, EvViuQuemOdeia = 36, EvAgressao = 43, EvFogo = 46, EvViuPolicial = 72,
                         EvFerido = 119, EvBriga = 125;

        // TipoEvento → ID do evento do .ped. -1 = sem bloco no decisor (vai pela via do choque).
        public static int EventoGta(TipoEvento t)
        {
            switch (t)
            {
                case TipoEvento.LevouGolpe: case TipoEvento.LevouTiro: case TipoEvento.Empurrado: return EvDano;
                case TipoEvento.VeiculoRoubado: return EvArrancadoDoCarro;
                case TipoEvento.Tiro: return EvTiro;
                case TipoEvento.ArmaApontada: return EvArmaApontada;
                case TipoEvento.Ameacado: return EvAgressao;
                case TipoEvento.QuaseAtropelado: return EvVaiSerAtropelado;
                case TipoEvento.CorpoNoChao: case TipoEvento.Ferido: return EvCorpo;   // NPC-19: ferido = corpo (investigar 90 % se conhecido)
                case TipoEvento.Briga: case TipoEvento.GolpeVisto: case TipoEvento.PolicialAgredido: case TipoEvento.BrigaDeGangue: return EvBriga;
                case TipoEvento.CorrendoArmado: return EvViuQuemOdeia;
                case TipoEvento.ViuPolicial: return EvViuPolicial;
                case TipoEvento.Fogo: return EvFogo;
                default: return -1;
            }
        }

        static RespostaDecisao R(IdTarefa t, float r, float o, float g, float n) => new RespostaDecisao(t, r, o, g, n);
        static readonly Dictionary<string, PerfilDecisao> cache = new Dictionary<string, PerfilDecisao>();

        public static PerfilDecisao Perfil(string nome)
        {
            if (cache.TryGetValue(nome, out var p) && p != null) return p;
            p = Resources.Load<PerfilDecisao>("GTA4/Decisores/" + nome);
            if (p == null) { p = ScriptableObject.CreateInstance<PerfilDecisao>(); p.nomeGta = nome; Preencher(p, nome); p.AcrescentarDesviosFixos(); }
            cache[nome] = p;
            return p;
        }

        // Pesos R/O/G/N dos .ped [confirmado em 03_ia_npcs.md; onde o relatório dá um só número, repeti nas colunas citadas].
        static void Preencher(PerfilDecisao p, string nome)
        {
            switch (nome)
            {
                case "m_norm": // NPC-05
                    p.Add(EvDano, R(IdTarefa.Combate, 0, 100, 50, 100), R(IdTarefa.Xingar, 0, 100, 0, 100));
                    p.Add(EvArrancadoDoCarro, R(IdTarefa.Combate, 0, 80, 80, 50), R(IdTarefa.Nada, 100, 0, 0, 0), R(IdTarefa.RoubarDeVolta, 0, 20, 20, 50));
                    p.Add(EvTiro, R(IdTarefa.Combate, 0, 80, 0, 0), R(IdTarefa.Susto, 50, 0, 100, 100), R(IdTarefa.Nada, 50, 0, 0, 0), R(IdTarefa.Abaixar, 0, 20, 0, 0));
                    p.Add(EvArmaApontada, R(IdTarefa.Combate, 0, 100, 0, 0), R(IdTarefa.MaosAoAlto, 100, 0, 0, 0), R(IdTarefa.ReagirArma, 0, 0, 100, 100));
                    p.Add(EvAgressao, R(IdTarefa.Combate, 0, 80, 80, 80), R(IdTarefa.FugirEntidade, 0, 20, 20, 20), R(IdTarefa.Nada, 100, 0, 0, 0));
                    p.Add(EvCorpo, R(IdTarefa.InvestigarCorpo, 4, 0, 90, 0), R(IdTarefa.Nada, 96, 0, 10, 0), R(IdTarefa.Susto, 0, 100, 0, 0));
                    p.Add(EvVaiSerAtropelado, R(IdTarefa.SairDoCaminho, 100, 100, 100, 100));
                    p.Add(EvBriga, R(IdTarefa.Nada, 75, 0, 0, 0), R(IdTarefa.Combate, 0, 75, 70, 60));
                    p.Add(EvFerido, R(IdTarefa.Nada, 0, 0, 0, 100), R(IdTarefa.Combate, 0, 100, 0, 0));
                    break;
                case "m_weak": // NPC-06
                    p.Add(EvTiro, R(IdTarefa.FugirEntidade, 75, 75, 75, 75), R(IdTarefa.Abaixar, 25, 25, 25, 25));
                    p.Add(EvDano, R(IdTarefa.Abaixar, 50, 0, 0, 0), R(IdTarefa.Nada, 50, 0, 0, 0), R(IdTarefa.FugirPonto, 0, 90, 90, 90));
                    p.Add(EvArmaApontada, R(IdTarefa.MaosAoAlto, 100, 50, 50, 50), R(IdTarefa.FugirPonto, 0, 40, 40, 40), R(IdTarefa.Encolher, 0, 10, 10, 10));
                    p.Add(EvArrancadoDoCarro, R(IdTarefa.FugirEntidade, 100, 100, 100, 100));
                    p.Add(EvViuQuemOdeia, R(IdTarefa.FugirEntidade, 100, 100, 100, 100));
                    p.Add(EvAgressao, R(IdTarefa.FugirEntidade, 0, 100, 100, 100), R(IdTarefa.Nada, 100, 0, 0, 0));
                    p.Add(EvCorpo, R(IdTarefa.InvestigarCorpo, 0, 0, 90, 0), R(IdTarefa.Nada, 100, 0, 10, 0));
                    p.Add(EvVaiSerAtropelado, R(IdTarefa.SairDoCaminho, 100, 100, 100, 100));
                    p.Add(EvBriga, R(IdTarefa.FugirEntidade, 0, 100, 100, 100), R(IdTarefa.Nada, 100, 0, 0, 0));
                    break;
                case "m_tough": // NPC-06
                    p.Add(EvTiro, R(IdTarefa.Susto, 100, 0, 100, 100), R(IdTarefa.Combate, 0, 100, 0, 0));
                    p.Add(EvDano, R(IdTarefa.Combate, 0, 100, 100, 100), R(IdTarefa.Abaixar, 50, 0, 0, 0), R(IdTarefa.Nada, 50, 0, 0, 0));
                    p.Add(EvArmaApontada, R(IdTarefa.Combate, 100, 100, 100, 100));
                    p.Add(EvArrancadoDoCarro, R(IdTarefa.Combate, 100, 100, 50, 50), R(IdTarefa.RoubarDeVolta, 0, 0, 50, 50));
                    p.Add(EvViuQuemOdeia, R(IdTarefa.Combate, 100, 100, 100, 100));
                    p.Add(EvAgressao, R(IdTarefa.Combate, 0, 100, 100, 100), R(IdTarefa.Nada, 100, 0, 0, 0));
                    p.Add(EvCorpo, R(IdTarefa.Nada, 100, 100, 100, 100));
                    p.Add(EvVaiSerAtropelado, R(IdTarefa.SairDoCaminho, 100, 100, 100, 100));
                    p.Add(EvBriga, R(IdTarefa.Combate, 0, 100, 100, 100), R(IdTarefa.Nada, 100, 0, 0, 0));
                    break;
                case "R_Norm": // NPC-07 (= Fireman.ped): trabalhadores
                    p.Add(EvAgressao, R(IdTarefa.Combate, 0, 60, 60, 60), R(IdTarefa.Nada, 100, 40, 40, 40));
                    p.Add(EvBriga, R(IdTarefa.Combate, 0, 60, 60, 60), R(IdTarefa.Nada, 100, 40, 40, 40));
                    p.Add(EvDano, R(IdTarefa.Combate, 0, 60, 60, 60), R(IdTarefa.FugirEntidade, 0, 40, 40, 40));   // [inferido do 43]
                    p.Add(EvArrancadoDoCarro, R(IdTarefa.FugirEntidade, 75, 75, 75, 75), R(IdTarefa.Combate, 10, 10, 10, 10), R(IdTarefa.RoubarDeVolta, 15, 15, 15, 15));
                    p.Add(EvCorpo, R(IdTarefa.InvestigarCorpo, 70, 70, 70, 70), R(IdTarefa.FugirEntidade, 20, 20, 20, 20), R(IdTarefa.Nada, 10, 10, 10, 10));
                    p.Add(EvArmaApontada, R(IdTarefa.ReagirArma, 100, 100, 100, 100));
                    p.Add(EvTiro, R(IdTarefa.Susto, 50, 0, 100, 100), R(IdTarefa.Nada, 50, 0, 0, 0), R(IdTarefa.FugirEntidade, 0, 100, 0, 0)); // [inferido do m_norm]
                    p.Add(EvVaiSerAtropelado, R(IdTarefa.SairDoCaminho, 100, 100, 100, 100));
                    break;
                case "Cop": // NPC-07
                    foreach (int ev in new[] { EvTiro, EvDano, EvArmaApontada, 49, EvBriga, EvAgressao })
                        p.Add(ev, R(IdTarefa.Combate, 0, 100, 100, 100), R(IdTarefa.Nada, 100, 0, 0, 0));
                    p.Add(EvArrancadoDoCarro, R(IdTarefa.RoubarDeVolta, 100, 100, 100, 100));
                    p.Add(117, R(IdTarefa.Combate, 100, 100, 100, 100));
                    p.Add(EvViuPolicial, R(IdTarefa.Nada, 100, 100, 100, 100));
                    p.Add(EvVaiSerAtropelado, R(IdTarefa.Encolher, 0, 0, 0, 100), R(IdTarefa.SairDoCaminho, 100, 100, 100, 0));
                    p.Add(EvCorpo, R(IdTarefa.InvestigarCorpo, 100, 100, 100, 100));
                    break;
                case "GangMbr": // NPC-08
                    p.Add(EvBriga, R(IdTarefa.Combate, 0, 80, 70, 60), R(IdTarefa.FugirEntidade, 10, 10, 10, 10), R(IdTarefa.Abaixar, 10, 20, 10, 10), R(IdTarefa.Susto, 25, 25, 25, 25));
                    p.Add(EvDano, R(IdTarefa.Combate, 100, 100, 100, 100));
                    p.Add(EvTiro, R(IdTarefa.Susto, 100, 0, 100, 100), R(IdTarefa.Combate, 0, 100, 0, 0));
                    // EXE-20: o aviãozinho vê a PM → corre ou passa o rádio [inferido; GangMbr não tem o 72]
                    p.Add(EvViuPolicial, R(IdTarefa.SairApressado, 60, 60, 60, 60), R(IdTarefa.UsarCelular, 40, 40, 40, 40));
                    p.Add(EvVaiSerAtropelado, R(IdTarefa.Encolher, 0, 0, 0, 100), R(IdTarefa.SairDoCaminho, 100, 100, 100, 0));
                    break;
                case "GP_Norm": // NPC-08: membro de grupo repassa ao líder
                    foreach (int ev in new[] { EvViuPolicial, EvArmaApontada, 41, 73 })
                        p.Add(ev, R(IdTarefa.RepassarLider, 100, 100, 100, 100));
                    break;
            }
        }

        static readonly Dictionary<IdTarefa, float> soma = new Dictionary<IdTarefa, float>(16);
        static readonly List<KeyValuePair<IdTarefa, float>> lista = new List<KeyValuePair<IdTarefa, float>>(16);

        static void Acumular(PerfilDecisao p, int ev, NivelRelacao rel, bool aPe, float fator)
        {
            if (fator <= 0f || p == null) return;
            var b = p.Bloco(ev); if (b == null) return;
            foreach (var r in b.respostas)
            {
                if (aPe ? !r.aPe : !r.emVeiculo) continue;
                float w = r.Peso(rel) * fator; if (w <= 0f) continue;
                soma.TryGetValue(r.tarefa, out float x); soma[r.tarefa] = x + w;
            }
        }

        // NPC-06: o morador interpola m_weak ↔ m_norm ↔ m_tough pela coragem da ficha.
        static void PesosDoArquetipo(Personalidade p, int ev, NivelRelacao rel, bool aPe, bool membroDeGrupo)
        {
            soma.Clear();
            if (membroDeGrupo) { Acumular(Perfil("GP_Norm"), ev, rel, aPe, 1f); if (soma.Count > 0) return; }
            switch (p.arquetipo)
            {
                case ArquetipoNpc.Policial: Acumular(Perfil("Cop"), ev, rel, aPe, 1f); break;
                case ArquetipoNpc.Gangue: Acumular(Perfil("GangMbr"), ev, rel, aPe, 1f); if (soma.Count == 0) Acumular(Perfil("m_tough"), ev, rel, aPe, 1f); break;
                case ArquetipoNpc.Comerciante: Acumular(Perfil("R_Norm"), ev, rel, aPe, 1f); if (soma.Count == 0) Acumular(Perfil("m_norm"), ev, rel, aPe, 1f); break;
                case ArquetipoNpc.Crianca: Acumular(Perfil("m_weak"), ev, rel, aPe, 1f); break;
                default:
                    float c = Mathf.Clamp01(p.cor);
                    if (c < 0.5f) { Acumular(Perfil("m_weak"), ev, rel, aPe, 1f - c * 2f); Acumular(Perfil("m_norm"), ev, rel, aPe, c * 2f); }
                    else { Acumular(Perfil("m_norm"), ev, rel, aPe, 2f - c * 2f); Acumular(Perfil("m_tough"), ev, rel, aPe, c * 2f - 1f); }
                    break;
            }
        }

        // Pode partir para a briga? (VidaNpc.PodeBrigar: criança/idoso nunca; cor ≥ 0,6 e pav ≥ 0,6) — Coward.cmb só recua (NPC-22).
        public static bool PodeBrigar(Personalidade p) => !p.Crianca && !p.Idoso && p.postura != PosturaCombate.Covarde && p.cor >= 0.6f && p.pav >= 0.6f;

        // Decide pelo .ped. Devolve false se o perfil não tem resposta para o evento (aí vale a via do choque).
        public static bool Decidir(Personalidade p, int eventoGta, NivelRelacao rel, bool aPe, bool membroDeGrupo, System.Random rnd, out IdTarefa tarefa)
        {
            tarefa = IdTarefa.Nada;
            if (eventoGta < 0) return false;
            PesosDoArquetipo(p, eventoGta, rel, aPe, membroDeGrupo);
            if (soma.Count == 0) return false;
            AjustarPersonalidade(p);
            tarefa = Sortear(rnd);
            return true;
        }

        // NPC-11 / NPC-29 / NPC-22: o combate vira revidar só em quem pode brigar; o resto vira o estilo de reação a crime da ficha.
        static void AjustarPersonalidade(Personalidade p)
        {
            lista.Clear(); lista.AddRange(soma);
            float total = 0f; foreach (var kv in lista) total += kv.Value;
            foreach (var kv in lista)
            {
                if (kv.Key != IdTarefa.Combate) continue;
                float w = kv.Value; soma.Remove(IdTarefa.Combate);
                bool briga = PodeBrigar(p) || p.Tem(ReacaoCrime.PartirPraCima) && !p.Crianca && !p.Idoso && p.cor >= 0.45f;
                if (briga) { Somar(IdTarefa.Revidar, w); continue; }
                // Coward.cmb: só recua. Distribui pelo estilo da ficha.
                int n = 0;
                if (p.Tem(ReacaoCrime.XingarDeLonge)) n++;
                if (p.Tem(ReacaoCrime.Fugir)) n++;
                if (p.Tem(ReacaoCrime.LigarPraAlguem)) n++;
                if (n == 0) { Somar(IdTarefa.SairApressado, w); continue; }
                if (p.Tem(ReacaoCrime.XingarDeLonge)) Somar(IdTarefa.SacudirPunho, w / n);
                if (p.Tem(ReacaoCrime.Fugir)) Somar(IdTarefa.FugirEntidade, w / n);
                if (p.Tem(ReacaoCrime.LigarPraAlguem)) Somar(IdTarefa.ChamarPolicia, w / n);
            }
            // NPC-29: pavio curto puxa xingar; curiosidade puxa investigar
            if (total > 0f)
            {
                if (soma.ContainsKey(IdTarefa.Xingar) || soma.ContainsKey(IdTarefa.SacudirPunho)) Somar(IdTarefa.SacudirPunho, total * p.pav * (1f - p.cor) * 0.6f * 0.25f);
                if (soma.TryGetValue(IdTarefa.InvestigarCorpo, out float inv)) soma[IdTarefa.InvestigarCorpo] = inv * (0.6f + p.cur * 0.8f);
            }
            // RoubarDeVolta (702) não existe no Pipa Verse (NPC-20 fora): vira revidar ou xingar
            if (soma.TryGetValue(IdTarefa.RoubarDeVolta, out float rv)) { soma.Remove(IdTarefa.RoubarDeVolta); Somar(PodeBrigar(p) ? IdTarefa.Revidar : IdTarefa.SacudirPunho, rv); }
        }

        static void Somar(IdTarefa t, float w) { if (w <= 0f) return; soma.TryGetValue(t, out float x); soma[t] = x + w; }

        static IdTarefa Sortear(System.Random rnd)
        {
            float tot = 0f; foreach (var kv in soma) tot += kv.Value;
            if (tot <= 0f) return IdTarefa.Nada;
            float x = (float)rnd.NextDouble() * tot;
            foreach (var kv in soma) { x -= kv.Value; if (x <= 0f) return kv.Key; }
            return IdTarefa.Nada;
        }

        // NPC-12/13: via do choque — rola o % do tipo de observador e sorteia O/A/I/S/F; a personalidade tempera (NPC-29).
        public static IdTarefa DecidirChoque(Personalidade p, TipoEvento t, bool autorJogador, bool noCarro, System.Random rnd, out float tempoAssistir)
        {
            var c = TabelaEventos.Choque(t);
            tempoAssistir = Mathf.Lerp(c.assistirMin, c.assistirMax, (float)rnd.NextDouble());
            float chance = noCarro ? c.chanceNoCarro : autorJogador ? c.chanceJogadorAutor : c.chancePed;
            if (rnd.NextDouble() >= chance) return IdTarefa.Nada;
            if (noCarro) return IdTarefa.Olhar;                       // no carro só olha
            var w = autorJogador ? c.jogadorAutor : c.ped;
            float o = w.olhar, a = w.assistir, i = w.irVer, s = w.sairApressado, f = w.fugir;
            // NPC-29: P(fugir) ∝ 0,75·(1−cor) ; assistir briga com pico na coragem média (watchfight); curioso vai ver
            float medo = 1f - p.cor;
            f *= 0.5f + medo;                     // corajoso foge menos
            s *= 0.6f + medo * 0.8f;
            bool briga = t == TipoEvento.Briga || t == TipoEvento.GolpeVisto || t == TipoEvento.BrigaDeGangue;
            if (briga) a *= p.Tem(Habitos.AssisteBriga) ? 1.8f : 0.6f + p.cur * (1f - Mathf.Abs(p.cor - 0.5f) * 2f);
            i *= 0.4f + p.cur * 1.2f;
            if (p.Crianca) { i *= 1.3f; f *= 1.2f; }
            if (p.Idoso) { i *= 0.6f; s *= 1.2f; }
            float tot = o + a + i + s + f;
            if (tot <= 0f) return IdTarefa.Nada;
            float x = (float)rnd.NextDouble() * tot;
            if ((x -= o) <= 0f) return IdTarefa.Olhar;
            if ((x -= a) <= 0f) return IdTarefa.Assistir;
            if ((x -= i) <= 0f) return t == TipoEvento.Ferido || t == TipoEvento.CorpoNoChao || t == TipoEvento.Atropelamento ? IdTarefa.InvestigarCorpo : IdTarefa.IrVer;
            if ((x -= s) <= 0f) return IdTarefa.SairApressado;
            return IdTarefa.FugirChoque;
        }
    }
}
