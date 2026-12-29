using UnityEngine;

namespace Game.Runtime
{
    /// Petit mouvement de décor : rotation, flottement, balancement ou aller-retour avec arrêt au milieu. Sans collision.
    public class Drift : MonoBehaviour
    {
        public float spin;    // degrés par seconde autour de la verticale
        public float bob;     // mètres
        public float sway;    // degrés
        public float travel;  // mètres de part et d'autre, le long de z
        public float period = 40f;
        Vector3 _position;
        Quaternion _rotation;
        float _phase;

        void Start()
        {
            _position = transform.position;
            _rotation = transform.rotation;
            _phase = _position.x * 0.7f + _position.z * 1.3f;
        }

        void Update()
        {
            float t = Time.time;
            float angle = spin * t + sway * (Mathf.Sin(t * 0.9f + _phase) + 0.4f * Mathf.Sin(t * 2.3f + _phase)) / 1.4f;
            var offset = Vector3.up * (bob * Mathf.Sin(t * 0.6f + _phase));
            if (travel > 0f)
            {
                float s = Mathf.Sin(t * 2f * Mathf.PI / period);
                offset += Vector3.forward * (travel * s * s * s); // le cube fait ralentir la navette au quai
            }
            transform.SetPositionAndRotation(_position + offset, Quaternion.AngleAxis(angle, Vector3.up) * _rotation);
        }
    }
}
