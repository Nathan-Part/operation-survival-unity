using UnityEngine;

namespace Game.Runtime
{
    /// Orbe d'énergie d'une arme : tourne lentement sur l'axe du canon et pousse le liquide des tuyaux vers l'avant,
    /// plus vite et plus fort un court instant après un tir. Les dessins sont dans les shaders Game/EnergyOrb et Game/EnergyTube.
    /// Posé sur le prefab de l'arme, qui tire alors des boules de plasma (PlasmaShots).
    public class EnergyOrb : MonoBehaviour
    {
        public const string NodeName = "EnergyOrb", TubesNodeName = "EnergyTubes";
        public const float DegreesPerSecond = 24f, BoostedDegreesPerSecond = 300f;
        public const float FlowPerSecond = 0.07f, BoostedFlowPerSecond = 0.75f; // mètres de tuyau
        const float CalmPerSecond = 1.8f; // retour au calme en un peu plus d'une demi-seconde
        static readonly int FlowId = Shader.PropertyToID("_Flow"), BoostId = Shader.PropertyToID("_Boost");

        public Renderer tubes;      // liquide animé ; facultatif
        public Material plasma;     // matière des tirs ; facultatif : sans elle, tirs ordinaires
        public float muzzleDistance = 0.24f; // du centre de l'orbe au bout du canon, dans le modèle

        float boost;
        Renderer sphere;
        MaterialPropertyBlock block;

        /// Avance du liquide depuis le début, en mètres.
        public float Flow { get; private set; }

        /// Bout du canon, dans le monde (l'orbe ne tourne que sur l'axe du canon).
        public Vector3 Muzzle => transform.TransformPoint(0f, 0f, muzzleDistance);

        /// Un tir vient de partir.
        public void Boost() => boost = 1f;

        void Update() => Tick(Time.deltaTime);

        public void Tick(float deltaTime)
        {
            float push = boost * boost;
            transform.Rotate(0f, 0f, Mathf.Lerp(DegreesPerSecond, BoostedDegreesPerSecond, push) * deltaTime, Space.Self);
            Flow += Mathf.Lerp(FlowPerSecond, BoostedFlowPerSecond, push) * deltaTime;
            if (block == null) { block = new MaterialPropertyBlock(); sphere = GetComponent<Renderer>(); }
            block.SetFloat(FlowId, Flow);
            block.SetFloat(BoostId, push);
            if (sphere != null) sphere.SetPropertyBlock(block);
            if (tubes != null) tubes.SetPropertyBlock(block);
            boost = Mathf.Max(0f, boost - CalmPerSecond * deltaTime);
        }
    }
}
