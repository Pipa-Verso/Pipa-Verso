TROCAS = [
("""                    if (chaoVel.y < -1.2f) chaoVel = new Vector3(0f, -chaoVel.y * 0.18f, 0f);   // um quique pequeno
                    else { chaoVel = Vector3.zero; pousou = true; chaoRot = Quaternion.FromToRotation(chaoRot * Vector3.right, Vector3.up) * chaoRot; }""","""                    PipaVerse.Audio.SomCarretel.Toque(chaoPos, -chaoVel.y / 4f);   // o "toc" no chão (item 17)
                    if (chaoVel.y < -1.2f) chaoVel = new Vector3(0f, -chaoVel.y * 0.18f, 0f);   // um quique pequeno
                    else { chaoVel = Vector3.zero; pousou = true; chaoRot = Quaternion.FromToRotation(chaoRot * Vector3.right, Vector3.up) * chaoRot; }"""),
]
