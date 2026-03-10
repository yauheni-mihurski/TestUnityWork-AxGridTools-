using UnityEngine;

namespace Core.Views
{
    /// <summary>
    /// Вешается на префаб ReelStopEffect. Принимает спрайт в инспекторе и применяет его к ParticleSystemRenderer —
    /// частицы разлетаются как копии этого спрайта (эффект салюта на 360°).
    /// </summary>
    [RequireComponent(typeof(ParticleSystem))]
    public class ReelStopEffectSprite : MonoBehaviour
    {
        [SerializeField] private Sprite _sprite;

        private void Awake()
        {
            ApplySprite();
        }

        private void OnValidate()
        {
            if (Application.isPlaying) return;
            ApplySprite();
        }

        public void SetSprite(Sprite sprite)
        {
            _sprite = sprite;
            ApplySprite();
        }

        private void ApplySprite()
        {
            var renderer = GetComponent<ParticleSystemRenderer>();
            if (renderer == null) return;
            if (_sprite != null && _sprite.texture != null)
            {
                renderer.renderMode = ParticleSystemRenderMode.Billboard;
                var shader = Shader.Find("Sprites/Default") ?? Shader.Find("Sprites/Diffuse");
                if (shader != null)
                {
                    var mat = new Material(shader);
                    mat.mainTexture = _sprite.texture;
                    renderer.material = mat;
                }
            }
        }
    }
}
