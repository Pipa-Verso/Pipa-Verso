using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.GTA4
{
    // EXE-20 / NPC-15: os 4 níveis do Relationships.dat (Hate, Dislike, Like, Respect) + Neutro (sem linha no arquivo).
    public enum NivelRelacao { Respeito, Gosta, Neutro, NaoGosta, Odeia }

    // Tabela de relações entre grupos (Relationships.dat do GTA IV, versão final) + relações pessoais (a favela é pessoal — NPC-15).
    // Uso: RelacoesGrupos.Relacao(GrupoPed.Policia, GrupoPed.Gangue) → Odeia.
    //      RelacoesGrupos.Relacao(quem, outro)  (GameObjects; olha primeiro a relação pessoal, depois o grupo de cada um).
    public static class RelacoesGrupos
    {
        static readonly int N = System.Enum.GetValues(typeof(GrupoPed)).Length;
        static NivelRelacao[,] tabela;
        static readonly Dictionary<long, NivelRelacao> pessoais = new Dictionary<long, NivelRelacao>();
        static readonly Dictionary<int, GrupoPed> grupoDe = new Dictionary<int, GrupoPed>();
        static readonly Dictionary<string, float> reputacaoJogador = new Dictionary<string, float>();

        static RelacoesGrupos() { Restaurar(); }

        // Valores do Relationships.dat final [confirmado — 03_ia_npcs.md NPC-15 / 06_executavel.md EXE-20]:
        //  CIVMALE/CIVFEMALE: respeito mútuo comentado → civis NEUTROS entre si e com o jogador.
        //  COP: odeia CRIMINAL/DEALER, respeita MEDIC/FIREMAN/COP. MEDIC/FIREMAN: respeitam COP e um ao outro.
        //  CRIMINAL/PROSTITUTE: odeiam COP. Gangues: só respeitam a si mesmas (ódio entre gangues ficou comentado).
        public static void Restaurar()
        {
            tabela = new NivelRelacao[N, N];
            for (int a = 0; a < N; a++) for (int b = 0; b < N; b++) tabela[a, b] = NivelRelacao.Neutro;
            Def(GrupoPed.Policia, GrupoPed.Gangue, NivelRelacao.Odeia);
            Def(GrupoPed.Policia, GrupoPed.Policia, NivelRelacao.Respeito);
            Def(GrupoPed.Policia, GrupoPed.Medico, NivelRelacao.Respeito);
            Def(GrupoPed.Policia, GrupoPed.Bombeiro, NivelRelacao.Respeito);
            Def(GrupoPed.Medico, GrupoPed.Policia, NivelRelacao.Respeito);
            Def(GrupoPed.Medico, GrupoPed.Bombeiro, NivelRelacao.Respeito);
            Def(GrupoPed.Medico, GrupoPed.Medico, NivelRelacao.Respeito);
            Def(GrupoPed.Bombeiro, GrupoPed.Policia, NivelRelacao.Respeito);
            Def(GrupoPed.Bombeiro, GrupoPed.Medico, NivelRelacao.Respeito);
            Def(GrupoPed.Bombeiro, GrupoPed.Bombeiro, NivelRelacao.Respeito);
            Def(GrupoPed.Gangue, GrupoPed.Policia, NivelRelacao.Odeia);
            Def(GrupoPed.Gangue, GrupoPed.Gangue, NivelRelacao.Respeito);
            // Pipa Verse (NPC-15 "No Pipa Verse"): o povo respeita quem trabalha no bairro. [ajuste nosso, não está no .dat]
            Def(GrupoPed.Morador, GrupoPed.Comerciante, NivelRelacao.Gosta);
            Def(GrupoPed.Crianca, GrupoPed.Comerciante, NivelRelacao.Gosta);
            Def(GrupoPed.Morador, GrupoPed.Crianca, NivelRelacao.Gosta);
            Def(GrupoPed.Comerciante, GrupoPed.Morador, NivelRelacao.Gosta);
            pessoais.Clear();
        }

        public static void Def(GrupoPed de, GrupoPed para, NivelRelacao n) => tabela[(int)de, (int)para] = n;

        public static NivelRelacao Relacao(GrupoPed a, GrupoPed b) => tabela[(int)a, (int)b];

        // Grupo de um objeto: o registrado (CerebroNpc registra), senão Jogador se tiver o componente Jogador, senão Morador.
        public static void Registrar(GameObject go, GrupoPed g) { if (go != null) grupoDe[go.GetInstanceID()] = g; }
        public static void Esquecer(GameObject go) { if (go != null) grupoDe.Remove(go.GetInstanceID()); }
        public static GrupoPed GrupoDe(GameObject go)
        {
            if (go == null) return GrupoPed.Morador;
            if (grupoDe.TryGetValue(go.GetInstanceID(), out var g)) return g;
            if (go.GetComponentInParent<Jogador>() != null) return GrupoPed.Jogador;
            return GrupoPed.Morador;
        }

        static long Chave(GameObject a, GameObject b) => ((long)a.GetInstanceID() << 32) ^ (uint)b.GetInstanceID();

        // Relação pessoal (ex.: dona Cida gosta do Digo). Vale só no sentido a → b.
        public static void DefinirPessoal(GameObject a, GameObject b, NivelRelacao n) { if (a != null && b != null) pessoais[Chave(a, b)] = n; }
        public static void ApagarPessoal(GameObject a, GameObject b) { if (a != null && b != null) pessoais.Remove(Chave(a, b)); }

        // Reputação do jogador com um morador (slug da ficha), −1 (odeia) … +1 (respeita). Missões/brigas mexem nela (NPC-15 bônus).
        public static void MudarReputacao(string slug, float delta)
        {
            if (string.IsNullOrEmpty(slug)) return;
            reputacaoJogador.TryGetValue(slug, out float r);
            reputacaoJogador[slug] = Mathf.Clamp(r + delta, -1f, 1f);
        }
        public static float Reputacao(string slug) => !string.IsNullOrEmpty(slug) && reputacaoJogador.TryGetValue(slug, out float r) ? r : 0f;
        public static NivelRelacao NivelDaReputacao(float r) =>
            r >= 0.75f ? NivelRelacao.Respeito : r >= 0.3f ? NivelRelacao.Gosta : r > -0.3f ? NivelRelacao.Neutro : r > -0.75f ? NivelRelacao.NaoGosta : NivelRelacao.Odeia;

        // Relação de 'quem' com 'outro': pessoal > reputação com o jogador > tabela de grupos.
        public static NivelRelacao Relacao(GameObject quem, GameObject outro, string slugQuem = null)
        {
            if (quem == null || outro == null) return NivelRelacao.Neutro;
            if (pessoais.TryGetValue(Chave(quem, outro), out var n)) return n;
            var go = GrupoDe(outro);
            if (go == GrupoPed.Jogador && slugQuem != null && reputacaoJogador.ContainsKey(slugQuem)) return NivelDaReputacao(Reputacao(slugQuem));
            return Relacao(GrupoDe(quem), go);
        }
    }
}
