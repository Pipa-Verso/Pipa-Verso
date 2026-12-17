var jogo = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogo>();
var T = typeof(PipaVerse.Jogo); var BF = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
var av = (PipaVerse.Avatares.AvatarJogador)T.GetField("avatarJogador", BF).GetValue(jogo);
var an = av.AnimatorVisivel; var H = typeof(UnityEngine.HumanBodyBones);
System.Func<UnityEngine.HumanBodyBones, UnityEngine.Transform> b = an.GetBoneTransform;
var r = "";
r += "ombros " + UnityEngine.Vector3.Distance(b(UnityEngine.HumanBodyBones.LeftUpperArm).position, b(UnityEngine.HumanBodyBones.RightUpperArm).position).ToString("F4");
r += " braco " + UnityEngine.Vector3.Distance(b(UnityEngine.HumanBodyBones.LeftUpperArm).position, b(UnityEngine.HumanBodyBones.LeftLowerArm).position).ToString("F4");
r += " antebraco " + UnityEngine.Vector3.Distance(b(UnityEngine.HumanBodyBones.LeftLowerArm).position, b(UnityEngine.HumanBodyBones.LeftHand).position).ToString("F4");
r += " quadrilY " + (b(UnityEngine.HumanBodyBones.Hips).position.y - av.Raiz.position.y).ToString("F4");
r += " escalaRaiz " + av.Raiz.lossyScale.ToString("F3") + "\ncadeia: ";
var t = b(UnityEngine.HumanBodyBones.LeftHand);
while (t != null && t != av.Raiz) { r += t.name + " < "; t = t.parent; }
return r;
