var g = UnityEngine.GameObject.Find("Moradores");
UnityEngine.Transform gari = null;
foreach (UnityEngine.Transform t in g.transform) if (t.name.Contains("Gari")) gari = t;
if (gari == null) return "sem gari";
var an = gari.GetComponentInChildren<UnityEngine.Animator>();
var hips = an.GetBoneTransform(UnityEngine.HumanBodyBones.Hips);
var head = an.GetBoneTransform(UnityEngine.HumanBodyBones.Head);
var mao = an.GetBoneTransform(UnityEngine.HumanBodyBones.RightHand);
var av = gari.GetComponent<PipaVerse.Avatares.AvatarJogador>();
// leva o jogador para perto do gari
var j = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogador>();
var alvo = gari.position + gari.forward * 3f + gari.right * 1.5f;
j.transform.position = alvo + UnityEngine.Vector3.up * 0.2f;
UnityEngine.Physics.SyncTransforms();
return $"gari {gari.position:F2} anim={an.name} human={an.isHuman} hips={(hips? hips.position.ToString("F2"):"-")} head={(head? head.position.ToString("F2"):"-")} mao={(mao? mao.position.ToString("F2"):"-")} genies={(av!=null && av.Pronto)} avatar={an.avatar?.name}";
