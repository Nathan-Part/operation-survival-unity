using Game.Data;
using UnityEngine;

namespace Game.Runtime
{
    /// Orbe de power-up (web #34+, PICKUP_R=1.6m) : lâché par WaveManager.OnEnemyDied (12% de chance),
    /// ramassage au contact avec le joueur → active l'effet sur le PowerUpRuntime unique de la partie
    /// (composant posé sur le joueur, cf. SliceBootstrap) puis se détruit. Thin : aucune logique de jeu ici.
    public class PowerUpPickup : MonoBehaviour
    {
        const float SpinDegreesPerSecond = 60f; // visuel seulement

        PowerUpData data;
        PowerUpRuntime powerups;

        public static PowerUpPickup Spawn(Vector3 pos, PowerUpData data)
        {
            bool hasModel = data.modelPrefab != null;
            var go = hasModel ? Instantiate(data.modelPrefab) : GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = $"PowerUp_{data.id}";
            go.transform.position = pos + Vector3.up * 0.5f;
            if (!hasModel) go.transform.localScale = Vector3.one * 0.4f;
            foreach (var c in go.GetComponentsInChildren<Collider>()) c.enabled = false; // ramassage par distance, pas par trigger

            var renderer = hasModel ? null : go.GetComponent<Renderer>(); // la couleur ne sert qu'à l'orbe de secours
            if (renderer != null && ColorUtility.TryParseHtmlString(data.colorHex, out Color color))
            {
                if (renderer.material.HasProperty("_BaseColor")) renderer.material.SetColor("_BaseColor", color);
                else renderer.material.color = color;
            }

            var p = go.AddComponent<PowerUpPickup>();
            p.data = data;
            return p;
        }

        void Update()
        {
            if (data == null) return;
            transform.Rotate(0f, SpinDegreesPerSecond * Time.deltaTime, 0f, Space.World);
            if (powerups == null) powerups = FindAnyObjectByType<PowerUpRuntime>();
            if (powerups == null) return;
            if (Vector3.Distance(transform.position, powerups.transform.position) > PowerUpRuntime.PickupR) return;

            if (Give(powerups, data)) Destroy(gameObject);
        }

        /// Donne le bonus au joueur. Faux s'il est refusé (transformé ou monté).
        public static bool Give(PowerUpRuntime powerups, PowerUpData data)
        {
            if (!powerups.CanTake(data.id)) return false;
            powerups.Activate(data.id, data.duration, data.isInstant);
            CalloutEvents.Raise($"POWER-UP : {data.displayName}");
            return true;
        }
    }
}
