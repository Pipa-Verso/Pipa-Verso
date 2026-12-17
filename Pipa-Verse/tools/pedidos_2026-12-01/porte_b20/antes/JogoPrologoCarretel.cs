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
    //  4) câmera nos OLHOS olhando para o carretel, a cabeça some da câmera e o corpo aparece (o mesmo caminho da foto:
    //     CorpoNaFoto/CameraNaFoto chamam CorpoNoCarretel/CameraNoCarretel);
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
        Vector3? olhoLocalCarretel;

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
            girandoCarretel = true; cabecaFoto = null; olhoLocalCarretel = null;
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
            girandoCarretel = false; camCarTem = false;
            MostrarCabeca();
            if (nearAntes > 0f) { rig.camera.nearClipPlane = nearAntes; nearAntes = -1f; }
            jogador.FimPoseCena(); jogador.PesoCena = 1f; jogador.poseFixa = null; jogador.congelado = false;
            if (carretelMovel != null)
            {
                carretelMovel.SetParent(carretelPai0, false);
                carretelMovel.localPosition = carretelPos0; carretelMovel.localRotation = carretelRot0;
                if (carretelCols != null) foreach (var col in carretelCols) if (col != null) col.enabled = true;
            }
        }

        /// <summary>Câmera nos OLHOS olhando para o carretel (mesmo ponto da animação no Blender: cabeça + 7,5 cm para cima +
        /// 8,5 cm para a frente, no referencial da cabeça medido em pé).</summary>
        bool CameraNoCarretel()
        {
            if (!girandoCarretel || carretelMovel == null) return false;
            if (cabecaFoto == null)
                foreach (var a in jogador.GetComponentsInChildren<Animator>())
                    if (a.isHuman && a.gameObject.activeInHierarchy && a.GetBoneTransform(HumanBodyBones.Head) is Transform h) { cabecaFoto = h; break; }
            if (cabecaFoto == null) return false;
            // medido no 1º quadro, com o corpo ainda em pé e de frente para jogador.facing (como no Blender, quadro 0)
            // 26/10/2026: a frente é a da ANIMAÇÃO (YAW_CARRETEL), não jogador.facing — no 1º quadro o jogador ainda está virado para
            // onde chegou andando e o "frente" saía para trás da cabeça: agachado, a câmera via as costas e a regata por dentro
            if (olhoLocalCarretel == null) olhoLocalCarretel = cabecaFoto.InverseTransformDirection(Vector3.up * 0.075f + Tri.Frente(YAW_CARRETEL) * 0.085f);
            var olhos = cabecaFoto.position + cabecaFoto.TransformDirection(olhoLocalCarretel.Value);
            var cam = rig.camera;
            if (nearAntes < 0f) nearAntes = cam.nearClipPlane;
            cam.nearClipPlane = 0.08f;   // 22/10/2026: 0,02 deixava ver por dentro a gola da regata ao olhar para baixo (mão/foto/carretel ficam a > 25 cm)
            // 10/11/2026 (Eduardo: "a câmera do carretel tá zoada e mostra o avatar sem cabeça"; teste em Play, quadros 3–7):
            // agachado para pegar o carretel do chão, ele fica embaixo/atrás dos olhos e o LookRotation(carretel − olhos) virava a
            // câmera para TRÁS — via as próprias pernas de frente e o corpo sem a cabeça (escondida da câmera). Como na foto (06/11):
            // a direção vem por guinada (no máximo CAR_GUINADA da frente da animação) e inclinação (no máximo CAR_INCLINACAO para
            // baixo, nunca passa da vertical nem olha para trás), com rotação suave (sem corte)
            var fr = Tri.Frente(YAW_CARRETEL);
            var dc = carretelMovel.position - olhos;
            var dh = new Vector3(dc.x, 0f, dc.z);
            float guinada = dh.sqrMagnitude > 1e-4f && Vector3.Dot(dh.normalized, fr) > 0f ? Mathf.Clamp(Vector3.SignedAngle(fr, dh, Vector3.up), -CAR_GUINADA, CAR_GUINADA) : 0f;
            float frenteDist = Mathf.Max(Vector3.Dot(dh, fr), 0.05f);
            float inclina = Mathf.Clamp(Mathf.Atan2(-dc.y, frenteDist) * Mathf.Rad2Deg, -10f, CAR_INCLINACAO);
            var alvo = Quaternion.LookRotation(Quaternion.AngleAxis(guinada, Vector3.up) * fr, Vector3.up) * Quaternion.Euler(inclina, 0f, 0f);
            if (!camCarTem) { camCarRot = cam.transform.rotation; camCarTem = true; }
            camCarRot = Quaternion.Slerp(camCarRot, alvo, 1f - Mathf.Exp(-Time.unscaledDeltaTime / 0.15f));
            cam.transform.SetPositionAndRotation(olhos, camCarRot);
            EsconderCabeca();
            return true;
        }
        const float CAR_GUINADA = 75f, CAR_INCLINACAO = 88f;
        internal Vector3 TesteCarretelPos => carretelMovel != null ? carretelMovel.position : Vector3.zero;
        bool camCarTem; Quaternion camCarRot;
    }
}
