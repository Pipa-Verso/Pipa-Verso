TROCAS = [
("""            velocity.y += aj.impulsoCortada * Mathf.Clamp01(h0 / Mathf.Max(1f, aj.alturaImpulsoCortada));
            if (!Finito(velocity)) velocity = Vector3.zero;""","""            // 07/12/2026 (reformulação do combate, item 11: "a cortada não dispara"): sem impulso para cima (só não sobe) e a velocidade de
            // lado do corte (até 11 m/s da puxada, CURSOR_CORTE) entra no planeio já limitada a 2× velMaxHorizCortada; o resto cai suave
            // no PassoCortada
            if (velocity.y > 0f) velocity.y = 0f;
            var vHc = Vector3.ClampMagnitude(new Vector3(velocity.x, 0f, velocity.z), 2f * Mathf.Max(0.5f, aj.velMaxHorizCortada));
            velocity = new Vector3(vHc.x, velocity.y, vHc.z);
            if (!Finito(velocity)) velocity = Vector3.zero;"""),
("""            var vH = new Vector3(velocity.x, 0f, velocity.z);
            vH += (alvoH - vH) * aH;""","""            var vH = new Vector3(velocity.x, 0f, velocity.z);
            // 07/12/2026 (item 11): deriva de no máximo derivaMaxCortada m na horizontal desde o corte — o vento que leva vai sumindo nos
            // últimos 30% e, no teto, a parte que afasta é tirada (ela desce ali); velocidade de lado acima de velMaxHorizCortada cai suave
            var fora = position - corteOrigem; fora.y = 0f;
            float dMax = Mathf.Max(5f, aj.derivaMaxCortada), dist = fora.magnitude;
            alvoH *= Mathf.Clamp01((dMax - dist) / (0.3f * dMax));
            vH += (alvoH - vH) * aH;
            float vMaxH = Mathf.Max(0.5f, aj.velMaxHorizCortada), mH = vH.magnitude;
            if (mH > vMaxH) vH *= Mathf.Lerp(1f, vMaxH / mH, 1f - Mathf.Exp(-dt / 0.3f));
            if (dist >= dMax && dist > 1e-3f) { var u = fora / dist; float sai = Vector3.Dot(vH, u); if (sai > 0f) vH -= u * sai; }"""),
]
