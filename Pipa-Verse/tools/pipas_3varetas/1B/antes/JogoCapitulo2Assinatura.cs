using System.Collections;
using PipaVerse.Demo;
using PipaVerse.Historia;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// Missão 2.3 "A assinatura" (Bíblia Mestra P1, Capítulo 2; roteiro APROVADO pelo Eduardo em 17/10/2026): o Digo quer um desenho
    /// exagerado, a Bia prefere uma marca legível. O jogador monta o primeiro símbolo com recortes de papel de seda (EditorSimboloUI),
    /// recorta e cola na pipa (segurar E) e dá o nome da pipa. Símbolo e nome ficam na primeira pipa (item) e o nome na campanha
    /// ({pipa} nas falas); o símbolo fica guardado para virar o emblema da equipe (missão 3.5).
    /// </summary>
    public partial class Jogo
    {
        EditorSimboloUI editorSimbolo;

        void RegistrarEventosAssinatura()
        {
            var ev = historia.eventos;
            ev["pipa_na_bancada"] = (p, ok) => { OficinaDia2(); Bancada("Cabresto"); ok(); };
            ev["editor_simbolo"] = (p, ok) => AbrirEditorSimbolo(ok);
            ev["colar_simbolo"] = (p, ok) => StartCoroutine(ColarSimbolo(ok));
            ev["nome_pipa"] = (p, ok) => NomeDaPipa(ok);
            historia.AoReiniciarMissao += () => { if (editorSimbolo != null && editorSimbolo.Ativo) editorSimbolo.Fechar(); };
            historia.AoConcluirMissao += mid => { if (mid == "2.3") hud.Toast("Missão concluída · A assinatura", "bom", 4f); };
        }

        /// <summary>Altura do cruzamento no mapa do papel de cada formato (onde a folha de cima encontra a de baixo).</summary>
        static float VCruz(string formato) => formato == "comprida" ? 0.50f / 0.74f : formato == "raia" ? 0.32f / 0.66f : 0.42f / 0.64f;

        void AbrirEditorSimbolo(System.Action ok)
        {
            if (editorSimbolo == null)
            {
                editorSimbolo = gameObject.AddComponent<EditorSimboloUI>();
                editorSimbolo.Configurar(hud.canvas, entrada, Oficina());
            }
            string f = Esc("formato");
            var cima = DeHex(Esc("cima"), Color.white); var baixo = DeHex(Esc("baixo"), cima);
            hud.Objetivo("Monte o símbolo da sua pipa", true);
            editorSimbolo.Abrir(PipaRealista.Modelo(f, Esc("vareta")), cima, baixo, ImperfAtual(), Esc("simbolo_escolhido"), VCruz(f), s =>
            {
                Grav("simbolo_escolhido", s);
                estado.Salvar();
                hud.Objetivo("", false);
                ok();
            });
        }

        IEnumerator ColarSimbolo(System.Action ok)
        {
            var meio = P("oficina_conserto") + Vector3.up * 0.05f;
            hud.Objetivo("Recorte e cole o símbolo", true);
            yield return Segurar(meio, "recortar o papel de seda e colar o símbolo", 2.0f, null, pipaBancada != null ? pipaBancada.transform : null);   // T15: o triângulo da animação fica colado até a Bancada("Cabresto")
            Grav("simbolo", Esc("simbolo_escolhido"));
            var p = PrimeiraPipaItem();
            if (p != null) p.simbolo = Esc("simbolo");
            estado.Salvar();
            Bancada("Cabresto");
            AplicarPipaEquipada();
            hud.Objetivo("", false);
            ok();
        }

        ItemEq PrimeiraPipaItem() => string.IsNullOrEmpty(Esc("item")) ? null : Equip.De(estado.equip, Esc("item"));

        void NomeDaPipa(System.Action ok)
        {
            if (campoTexto == null) { campoTexto = gameObject.AddComponent<CampoTextoUI>(); campoTexto.Configurar(hud.canvas, entrada); }
            string atual = !string.IsNullOrEmpty(estado.campanha.primeiraPipa) ? estado.campanha.primeiraPipa : "Primeira";
            campoTexto.Perguntar("Como a pipa vai se chamar?", "Nome da pipa", atual, n =>
            {
                n = string.IsNullOrWhiteSpace(n) ? "Primeira" : n.Trim();
                estado.campanha.primeiraPipa = n;
                var p = PrimeiraPipaItem();
                if (p != null) p.nome = n;
                estado.Salvar();
                ok();
            });
        }
    }
}
