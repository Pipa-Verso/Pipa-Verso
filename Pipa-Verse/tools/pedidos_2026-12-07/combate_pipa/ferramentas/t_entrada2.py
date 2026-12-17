TROCAS = [
("""                kiteHeld |= pad.buttonWest.isPressed;""","""                kiteHeld |= pad.buttonWest.isPressed;
                espacoDesceu |= pad.buttonWest.wasPressedThisFrame;   // 07/12/2026: no controle o X faz o papel do Espaço da pipa
                espacoSegurado |= pad.buttonWest.isPressed;"""),
("""                kiteHeld |= toqueSegurando.Contains("pipa");""","""                kiteHeld |= toqueSegurando.Contains("pipa");
                espacoDesceu |= toquePressionado.Contains("pipa");   // 07/12/2026: celular fica para depois (Eduardo); segurar continua recolhendo
                espacoSegurado |= toqueSegurando.Contains("pipa");"""),
]
