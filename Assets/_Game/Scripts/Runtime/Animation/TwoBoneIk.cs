using UnityEngine;

namespace Game.Runtime
{
    /// Bras à deux os (bras + avant-bras) : place la main sur une cible en pliant le coude vers `hint`.
    public static class TwoBoneIk
    {
        /// Logique pure : position du coude pour un bras de longueurs `upper`/`lower` partant de `shoulder`.
        /// Une cible hors de portée tend le bras vers elle ; `reached` est le point réellement atteint.
        public static Vector3 Elbow(Vector3 shoulder, Vector3 target, Vector3 hint, float upper, float lower, out Vector3 reached)
        {
            Vector3 toTarget = target - shoulder;
            float distance = Mathf.Clamp(toTarget.magnitude, Mathf.Abs(upper - lower) * 1.01f + 1e-4f, (upper + lower) * 0.995f);
            Vector3 dir = toTarget.sqrMagnitude > 1e-8f ? toTarget.normalized : Vector3.forward;
            reached = shoulder + dir * distance;

            Vector3 pole = Vector3.ProjectOnPlane(hint - shoulder, dir);
            if (pole.sqrMagnitude < 1e-8f) pole = Vector3.ProjectOnPlane(Vector3.down, dir);
            if (pole.sqrMagnitude < 1e-8f) pole = Vector3.ProjectOnPlane(Vector3.right, dir);
            float along = (upper * upper - lower * lower + distance * distance) / (2f * distance);
            float height = Mathf.Sqrt(Mathf.Max(0f, upper * upper - along * along));
            return shoulder + dir * along + pole.normalized * height;
        }

        /// Tourne les os du bras pour amener `hand` sur `target` (weight 0 = animation d'origine, 1 = cible).
        public static void Solve(Transform upperArm, Transform foreArm, Transform hand, Vector3 target, Vector3 hint, float weight)
        {
            if (weight <= 0f) return;
            target = Vector3.Lerp(hand.position, target, weight);
            float upper = Vector3.Distance(upperArm.position, foreArm.position);
            float lower = Vector3.Distance(foreArm.position, hand.position);
            Vector3 elbow = Elbow(upperArm.position, target, hint, upper, lower, out var reached);
            upperArm.rotation = Quaternion.FromToRotation(foreArm.position - upperArm.position, elbow - upperArm.position) * upperArm.rotation;
            foreArm.rotation = Quaternion.FromToRotation(hand.position - foreArm.position, reached - foreArm.position) * foreArm.rotation;
        }
    }
}
