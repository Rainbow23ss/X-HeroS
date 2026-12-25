using UnityEngine;

namespace XHeroS.Battle
{
    // Shine and vignette for the drawn scene. The interface is drawn afterwards and stays untouched.
    public class Post : MonoBehaviour
    {
        public float Bloom = 0.34f, Threshold = 0.95f, Vignette = 0.55f;
        Material mat;

        void Awake() => mat = new Material(Resources.Load<Shader>("Shaders/Post"));
        void OnDestroy() => Destroy(mat);

        void OnRenderImage(RenderTexture from, RenderTexture to)
        {
            const int steps = 5; int w = from.width / 2, h = from.height / 2; var chain = new RenderTexture[steps];
            mat.SetFloat("_Threshold", Threshold); mat.SetFloat("_Vignette", Vignette); mat.SetFloat("_Strength", Bloom / steps * 1.6f);
            for (int i = 0; i < steps; i++) { chain[i] = RenderTexture.GetTemporary(Mathf.Max(1, w >> i), Mathf.Max(1, h >> i), 0, RenderTextureFormat.ARGBHalf); Graphics.Blit(i == 0 ? from : chain[i - 1], chain[i], mat, i == 0 ? 0 : 1); }
            for (int i = steps - 1; i > 0; i--) Graphics.Blit(chain[i], chain[i - 1], mat, 2);
            mat.SetTexture("_Bloom", chain[0]); Graphics.Blit(from, to, mat, 3);
            foreach (var c in chain) RenderTexture.ReleaseTemporary(c);
        }
    }
}
