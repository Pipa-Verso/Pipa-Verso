using System.Collections;
using UnityEngine;

namespace PipaVerse
{
    // 21/10/2026 (T02) — "E girar o carretel" no quarto do Prólogo (1ª pessoa; desde 02/12/2026 é o quarto único, o da criança).
    // ANIMAÇÃO NOVA, AGUARDANDO A APROVAÇÃO DO EDUARDO no Blender:
    //   Animacoes/Blender/APROVAR_girar_carretel_2026-10-21.blend (ação "girar_carretel", 228 quadros, 30 fps, corpo real do jogo).
    // Este arquivo só vai para Assets/PipaVerse/Scripts DEPOIS do "aprovado" (ver integracao/LEIA_PASSOS.txt).
    //
    // O que acontece (tudo com o carretel do quarto, o MESMO modelo "Carretel_v3" da animação):
    //  1) o jogador ANDA até o lugar (caminhada do jogo, via Jogo.DirTeste; sem deslizar); os últimos centímetros, que a cápsula
    //     de 0,32 m não deixa andar por causa da caixa, entram enquanto ele vira para a frente da animação (≤ 0,3 s);
    //  2) a pose calculada "pose_girar_carretel" roda no corpo: olha o carretel no chão, abaixa, pega com a mão direita, levanta,
    //     a mão esquerda entra por baixo e o carretel fica deitado na palma, com a face riscada (as iniciais entalhadas) virada
    //     para os olhos; o POLEGAR DIREITO dá 3 empurrões na aba e o carretel gira e vai parando (atrito);
    //  3) o carretel segue a tabela carretel_na_mao_quadros (relativa aos pés, como a foto da T01);
    //  4) câmera POR CIMA DO OMBRO olhando para o carretel, com a cabeça inteira (01/12/2026, bug 9: antes era nos olhos, com a
    //     cabeça escondida e o corpo visto por dentro); o mesmo caminho da foto: CorpoNaFoto/CameraNaFoto chamam
    //     CorpoNoCarretel/CameraNoCarretel, e as duas usam a CameraOmbro (JogoPrologo.cs);
    //  5) som da linha no 1º empurrão; o branco começa depois do 3º empurrão (com o carretel ainda girando) e, no meio do
    //     branco, SoltarCarretel devolve tudo (carretel no chão como estava, câmera, corpo) antes da Cena 2 (o quarto não troca).
    public partial class Jogo
    {
        const string CLIPE_CARRETEL = "pose_girar_carretel";
        [System.Serializable] class DadosCarretelMao { public int quadros; public float[] q; public int[] contatos; public int fim_empurrao; public float car_f, car_r; }
        DadosCarretelMao carretelMao;
        bool girandoCarretel;
        Transform carretelMovel, carretelPai0;
        Vector3 carretelPos0; Quaternion carretelRot0;
        Collider[] carretelCols;
        /// <summary>01/12/2026 (bug 9): meio tamanho (m) do carretel, medido no chão antes de pegar (o enquadramento fechado mostra isto).</summary>
        float raioCarretel = 0.08f;

        /// <summary>Corpo visível em 1ª pessoa enquanto gira o carretel (lido por CorpoNaFoto).</summary>
        public bool CorpoNoCarretel => girandoCarretel;

        /// <summary>Lugar e direção dos pés para a animação: de frente para a caixa (−Z do quarto), com o carretel do chão a
        /// car_f m à frente e car_r m à direita dos pés (medidas do Blender). O corpo inteiro foi conferido contra as peças do
        /// quarto (caixa, abas, cama) em todos os quadros (v4/conferir_quarto.py).</summary>
        const float YAW_CARRETEL = Mathf.PI;

        /// <summary>Começa a animação; <paramref name="aoBranco"/> é chamado quando o branco deve começar.</summary>
        bool GirarCarretelNaMao(System.Action aoBranco)
        {
            if (carretelMao == null)
            {
                var ta = Resources.Load<TextAsset>("carretel_na_mao_quadros");
                if (ta != null) carretelMao = JsonUtility.FromJson<DadosCarretelMao>(ta.text);
            }
            carretelMovel = PecaDaSala("Carretel_v3");
            if (carretelMao == null || carretelMao.q == null || PoseCalculadaGenies.Quadros(CLIPE_CARRETEL) == 0 || carretelMovel == null)
            {
                Debug.LogWarning("[Prologo] girar_carretel: faltam pose_girar_carretel / carretel_na_mao_quadros / Carretel_v3");
                return false;
            }
            StartCoroutine(RodarCarretelNaMao(aoBranco));
            return true;
        }

        IEnumerator RodarCarretelNaMao(System.Action aoBranco)
        {
            var d = carretelMao; int n = PoseCalculadaGenies.Quadros(CLIPE_CARRETEL);
            var rot = Tri.Rot(YAW_CARRETEL);
            var c = carretelMovel.position;                         // raiz do glb = centro do carretel
            var origem = c - rot * new Vector3(d.car_r, 0f, d.car_f);
            origem.y = salaPrologo.position.y;
            // ---- 1) anda até o lugar com a caminhada normal
            jogador.congelado = false; jogador.poseFixa = null;
            float tAnda = 0f, parado = 0f; var ult = jogador.Posicao;
            while (tAnda < 5f)
            {
                var v = origem - jogador.Posicao; v.y = 0f;
                if (v.magnitude < 0.06f || parado > 0.25f) break;
                DirTeste = v.normalized * Mathf.Clamp(v.magnitude / 0.6f, 0.35f, 0.7f); CorrerTeste = false;
                yield return null;
                tAnda += Time.deltaTime;
                parado = (jogador.Posicao - ult).sqrMagnitude < 1e-6f ? parado + Time.deltaTime : 0f; ult = jogador.Posicao;
            }
            DirTeste = null;
            // ---- 2) vira no lugar e a pose entra (quadros 0..8 da animação são em pé)
            jogador.congelado = true; jogador.poseFixa = "idle";
            var p0 = jogador.Posicao; float yaw0 = jogador.facing;
            carretelPai0 = carretelMovel.parent; carretelPos0 = carretelMovel.localPosition; carretelRot0 = carretelMovel.localRotation;
            carretelCols = carretelMovel.GetComponentsInChildren<Collider>();
            foreach (var col in carretelCols) col.enabled = false;
            carretelMovel.SetParent(salaPrologo, true);
            var rc = carretelMovel.GetComponentInChildren<Renderer>();
            raioCarretel = rc != null ? Mathf.Clamp(rc.bounds.extents.magnitude, 0.04f, 0.2f) : 0.08f;
            girandoCarretel = true; cabecaFoto = null;
            camOmbroTem = false; camFotoSaida = -1f;   // 01/12/2026 (bug 9): câmera do ombro nova (e a volta da foto, se sobrou, acaba aqui)
            bool som = false, branco = false; float t = 0f; const float ENTRA = 0.3f;
            while (girandoCarretel)
            {
                float w = Mathf.SmoothStep(0f, 1f, t / ENTRA);
                jogador.Teleportar(Vector3.Lerp(p0, origem, w));
                jogador.facing = Mathf.LerpAngle(yaw0 * Mathf.Rad2Deg, YAW_CARRETEL * Mathf.Rad2Deg, w) * Mathf.Deg2Rad;
                jogador.PesoCena = w;
                float qd = Mathf.Min(t * 30f, n - 1);
                jogador.PoseCena(CLIPE_CARRETEL, qd, origem, rot);
                carretelMovel.SetPositionAndRotation(origem + rot * PV(d.q, d.quadros, qd), rot * PQ(d.q, d.quadros, qd));
                if (!som && qd >= d.contatos[0]) { Tocar(SomLinha()); som = true; }
                if (!branco && qd >= d.fim_empurrao + 6) { branco = true; aoBranco?.Invoke(); }
                yield return null;
                t += Time.unscaledDeltaTime;
            }
        }

        /// <summary>No meio do branco: o carretel volta para o chão como estava, a câmera e o corpo voltam ao normal.</summary>
        void SoltarCarretel()
        {
            if (!girandoCarretel) return;
            girandoCarretel = false;
            EncerrarCameraOmbro();   // 01/12/2026 (bug 9): campo de visão e plano próximo voltam já (está no meio do branco)
            jogador.FimPoseCena(); jogador.PesoCena = 1f; jogador.poseFixa = null; jogador.congelado = false;
            if (carretelMovel != null)
            {
                carretelMovel.SetParent(carretelPai0, false);
                carretelMovel.localPosition = carretelPos0; carretelMovel.localRotation = carretelRot0;
                if (carretelCols != null) foreach (var col in carretelCols) if (col != null) col.enabled = true;
            }
        }

        /// <summary>
        /// Câmera do carretel. 01/12/2026 (bug 9, Eduardo: "o avatar não pode ficar sem cabeça"): por cima do ombro
        /// (<see cref="CameraOmbro"/>), olhando o carretel — abaixando para pegar do chão a câmera fica alta e de lado; com o carretel
        /// na palma o enquadramento fecha e as iniciais riscadas na face aparecem. Antes era nos olhos, com a cabeça escondida: olhando
        /// o carretel lá embaixo via o corpo sem cabeça por dentro (10/11 e de novo no vídeo de 01/12). A frente é a da ANIMAÇÃO
        /// (YAW_CARRETEL; 26/10/2026: no 1º quadro o jogador ainda está virado para onde chegou andando).
        /// </summary>
        bool CameraNoCarretel()
        {
            if (!girandoCarretel || carretelMovel == null) return false;
            if (!AcharCabecaFoto()) return false;
            return CameraOmbro(carretelMovel.position, raioCarretel, Tri.Frente(YAW_CARRETEL));
        }
        internal Vector3 TesteCarretelPos => carretelMovel != null ? carretelMovel.position : Vector3.zero;
    }
}
