using UnityEngine;

namespace Game.Runtime
{
    /// Fait défiler la matière d'une nappe d'eau ou d'une cascade.
    public class WaterFlow : MonoBehaviour
    {
        static readonly int BaseMap = Shader.PropertyToID("_BaseMap");
        public Vector2 speed;
        Material _material;

        void Start() => _material = GetComponent<Renderer>().material;

        void Update()
        {
            var offset = speed * Time.time;
            _material.SetTextureOffset(BaseMap, new Vector2(Mathf.Repeat(offset.x, 1f), Mathf.Repeat(offset.y, 1f)));
        }

        void OnDestroy() => Destroy(_material);
    }
}
