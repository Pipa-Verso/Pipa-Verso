TROCAS = [
("""            foreach (var col in Physics.OverlapSphere(position, r + 0.4f, mask, QT))
            {
                var rb = col.attachedRigidbody; if (rb == null) continue;""","""            // 07/12/2026 (reformulação do combate, item 18): sem lixo por quadro (era OverlapSphere que aloca um vetor novo a cada chamada)
            int nOv = Physics.OverlapSphereNonAlloc(position, r + 0.4f, bufParede, mask, QT);
            for (int iOv = 0; iOv < nOv; iOv++)
            {
                var col = bufParede[iOv];
                var rb = col.attachedRigidbody; if (rb == null) continue;"""),
("""            var dentro = Physics.OverlapSphere(position, 0.03f, mask, QT);
            if (dentro.Length > 0) invasor = dentro[0];""","""            if (Physics.OverlapSphereNonAlloc(position, 0.03f, bufParede, mask, QT) > 0) invasor = bufParede[0];"""),
]
