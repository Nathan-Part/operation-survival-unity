using Game.Data;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime
{
    /// Boutons tactiles de la grenade et de la trousse de soin. Comme au clavier, chaque type de grenade garde sa propre touche :
    /// « Type » ouvre le choix, puis le bouton de lancer simule la touche du type choisi. Rien d'autre que PlayerInputBridge ne lance.
    public class TouchGrenades : MonoBehaviour
    {
        public const string MedkitKey = "medkit";
        public static readonly (string key, string path)[] Grenades =
        {
            ("frag", "<Keyboard>/b"), ("flashbang", "<Keyboard>/n"), ("smoke", "<Keyboard>/h"),
            ("sticky", "<Keyboard>/j"), ("molotov", "<Keyboard>/k"), ("emp", "<Keyboard>/o")
        };
        public const string MedkitPath = "<Keyboard>/z";

        public const int ChoiceRow = 3; // le choix s'ouvre au-dessus de Raptor et Robot : rangées 3 et 4, colonnes 1 à 3
        const float Spent = 0.4f;

        ConsumableThrower thrower;
        System.Func<bool> blocked;
        TouchTile medkit, type;
        readonly TouchTile[] throws = new TouchTile[Grenades.Length], choices = new TouchTile[Grenades.Length];
        int selected;

        public string Selected => Grenades[selected].key;
        public bool ChoiceOpen { get; private set; }
        public bool MedkitVisible => medkit.Visible;
        public bool ThrowVisible => throws[selected].Visible;

        /// Sans écran tactile, touchRoot est null : rien n'est créé.
        public static TouchGrenades Install(GameObject touchRoot, GameDatabase db, ConsumableThrower thrower, System.Func<bool> blocked)
        {
            if (touchRoot == null) return null;
            var touch = touchRoot.AddComponent<TouchGrenades>();
            touch.thrower = thrower; touch.blocked = blocked;
            touch.Build(db);
            return touch;
        }

        void Build(GameDatabase db)
        {
            var root = (RectTransform)transform;
            medkit = TouchTile.Create(root, db, MedkitKey, MedkitKey, TouchControlsRoot.Cell(2, 0), MedkitPath);
            type = TouchTile.Create(root, db, "grenade-type", null, TouchControlsRoot.Cell(2, 1), null);
            type.Label.text = "Type";
            type.OnTap(() => ChoiceOpen = !ChoiceOpen);
            for (int i = 0; i < Grenades.Length; i++)
            {
                int index = i;
                string key = Grenades[i].key;
                throws[i] = TouchTile.Create(root, db, "lancer-" + key, key, TouchControlsRoot.Cell(1, 1), Grenades[i].path);
                choices[i] = TouchTile.Create(root, db, "choix-" + key, key, TouchControlsRoot.Cell(1, ChoiceRow), null);
                choices[i].OnTap(() => Select(index));
            }
            selected = Mathf.Max(0, System.Array.FindIndex(Grenades, g => thrower.HasStock(g.key))); // au départ, le premier type en stock
            Update();
        }

        void Select(int index) { selected = index; ChoiceOpen = false; Update(); }

        void Update()
        {
            if (thrower == null) return;
            bool free = PlayerMount.Carrier == null && (blocked == null || !blocked()); // à bord ou transformé, le clavier ne lance rien non plus
            medkit.Show(free && !thrower.Hardcore && thrower.HasStock(MedkitKey));
            medkit.SetStock(thrower.Stock(MedkitKey));

            int types = 0;
            foreach (var g in Grenades) if (thrower.HasStock(g.key)) types++;
            bool any = free && types > 0;
            bool other = types > (thrower.HasStock(Selected) ? 1 : 0);
            if (!any || !other) ChoiceOpen = false;
            type.Show(any && other);
            int shown = 0;
            for (int i = 0; i < Grenades.Length; i++)
            {
                int stock = thrower.Stock(Grenades[i].key);
                throws[i].Show(any && i == selected, stock > 0 ? 1f : Spent); // type épuisé : grisé, jamais remplacé d'office par un autre
                throws[i].SetStock(stock);
                choices[i].Show(ChoiceOpen && stock > 0);
                choices[i].SetStock(stock);
                if (!ChoiceOpen || stock <= 0) continue;
                choices[i].Rect.anchoredPosition = TouchControlsRoot.Cell(1 + shown % 3, ChoiceRow + shown / 3);
                shown++;
            }
        }
    }
}
