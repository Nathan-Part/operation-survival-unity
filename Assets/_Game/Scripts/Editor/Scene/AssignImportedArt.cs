using Game.Data;
using UnityEditor;
using UnityEngine;

namespace Game.Runtime.Editor
{
    /// Branche les GLB importés dans Assets/_Game/Art sur les fiches de données.
    /// Idempotent ; n'écrase jamais un champ déjà assigné à la main.
    public static class AssignImportedArt
    {
        const string DatabasePath = "Assets/_Game/Data/GameDatabase.asset";
        const string LibraryPath = "Assets/_Game/Data/Config/PlaceholderLibrary.asset";

        static readonly (string id, string path)[] CharacterModels =
        {
            ("perso:blue-soldier", "Assets/_Game/Art/Characters/blue-soldier.glb"),
            ("perso:guard", "Assets/_Game/Art/Characters/guard.glb"),
            ("perso:robot", "Assets/_Game/Art/Characters/robot.glb"),
        };

        const string GenericEnemyPath = "Assets/_Game/Art/Enemies/enemie-generic.glb";
        const string AnimationLibraryPath = "Assets/_Game/Data/Config/AnimationLibrary.asset";
        const string DefaultWeaponModelPath = "Assets/_Game/Art/Weapons/ar-15.glb";
        const string DefaultWeaponLightModelPath = "Assets/_Game/Art/Weapons/ar-15-light.glb";

        // Task 13 (boutique Accessoires) : PNG copiés en Task 1 (Assets/_Game/Art/UI/Accessories/),
        // jamais branchés sur les ScriptableObjects AccessoryData jusqu'ici — mapping vérifié contre
        // le rapport de Task 1 (source web exacte par id, voir task-1-report.md).
        static readonly (string id, string path)[] AccessoryImages =
        {
            ("helm:insect", "Assets/_Game/Art/UI/Accessories/insect-viber-mask.png"),
            ("helm:skull-soldier", "Assets/_Game/Art/UI/Accessories/squelette-soldier.png"),
            ("helm:skull-ram", "Assets/_Game/Art/UI/Accessories/squelette-belier.png"),
            ("cost:insect", "Assets/_Game/Art/UI/Accessories/insect-viber-suit.png"),
            ("cost:bone", "Assets/_Game/Art/UI/Accessories/skeleton-ram-suit.png"),
        };

        // Modèles 3D des accessoires (accrochés à la tête par HeadAccessory).
        static readonly (string id, string path)[] AccessoryModels =
        {
            ("helm:skull-ram", "Assets/_Game/Art/Accessories/crane-belier.glb"),
            ("helm:skull-soldier", "Assets/_Game/Art/Accessories/squelette-soldier.glb"),
            ("helm:insect", "Assets/_Game/Art/Accessories/insect-viber.glb"),
            // Costumes : corps entier riggé, remplace celui du héros (SuitedModel).
            ("cost:insect", "Assets/_Game/Art/Suits/insect-viber-suit.glb"),
            ("cost:bone", "Assets/_Game/Art/Suits/skeleton-ram-suit.glb"),
        };

        // Armes : seuls les modèles qui se tiennent en main sont reliés. Les autres images d'armes représentent
        // un objet d'exposition sur socle : modèles créés dans Art/Weapons, volontairement non reliés.
        static readonly (string id, string file)[] WeaponModels =
        {
            ("cyclone", "cyclone-mk3"), ("sniper", "eclipse-sr"), ("shotgun", "devastator-870"),
            ("breacher", "breacher-mk2"), ("jackal", "jackal-45"),
            ("combat_knife", "bowie-sanglante"), ("phantom_blade", "lame-fantome"),
            // Modélisées dans Blender (tools/blender_weapon.py)
            ("raptor", "raptor-x5"), ("smg", "hornet-pdw"), ("storm", "storm-9"), ("phantom_sr", "phantom-l115"),
            ("pistol", "specter-p"), ("lmg", "thunderer-lmg"), ("knife", "lame-franche"),
        };

        static readonly (string id, string file)[] BoostModels =
        {
            ("boost:boots1", "boots"), ("boost:boots2", "boots-wings"), ("boost:medal1", "medal"),
            ("boost:medal2", "medal-gold"), ("boost:vest1", "vest-light"), ("boost:vest2", "vest-heavy"),
        };

        // ar-15.glb : canon modélisé sur l'axe X, ramené vers +Z.
        static readonly Vector3 DefaultWeaponModelEuler = new Vector3(0f, -90f, 0f);

        /// Un modèle dédié par type d'ennemi : déposer `enemie-<id>.glb` dans ce dossier suffit.
        public static string EnemyModelPath(string enemyId) => $"Assets/_Game/Art/Enemies/enemie-{enemyId}.glb";

        // ar-15.glb mesuré ~2,00 m de long tel qu'exporté (mesh brut, aucune correction d'échelle
        // dans le GLB) — un AR-15 réel fait ~0,85-1,00 m : défaut d'export Blender (même famille de
        // problème que d'autres GLB du projet). Corrigé ici en attendant un ré-export à la bonne
        // échelle depuis Blender.
        const float DefaultWeaponModelScale = 0.45f;

        const string DanceClipFolder = "Assets/_Game/Art/Animations/Dances";

        static readonly (string role, string path)[] AnimationClips =
        {
            ("idle", "Assets/_Game/Art/Animations/anim-idle.glb"),
            ("walk", "Assets/_Game/Art/Animations/anim-walk.glb"),
            ("run", "Assets/_Game/Art/Animations/anim-run.glb"),
            ("attack", "Assets/_Game/Art/Animations/anim-attack.glb"),
            ("dead", "Assets/_Game/Art/Animations/anim-dead.glb"),
            ("lobby", "Assets/_Game/Art/Animations/anim-lobby.glb"), // Casual_Walk web (marche calme du lobby)
        };

        [MenuItem("Tools/Game/Assign Imported Art")]
        public static void Assign()
        {
            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>(DatabasePath);
            if (db == null) { Debug.LogError($"AssignImportedArt: database introuvable a {DatabasePath}"); return; }

            // 1. PlaceholderLibrary (créée si absente)
            var library = AssetDatabase.LoadAssetAtPath<PlaceholderLibrary>(LibraryPath);
            if (library == null)
            {
                library = ScriptableObject.CreateInstance<PlaceholderLibrary>();
                AssetDatabase.CreateAsset(library, LibraryPath);
            }
            var genericEnemy = AssetDatabase.LoadAssetAtPath<GameObject>(GenericEnemyPath);
            if (library.enemyPlaceholder == null && genericEnemy != null) { library.enemyPlaceholder = genericEnemy; EditorUtility.SetDirty(library); }
            var soldier = AssetDatabase.LoadAssetAtPath<GameObject>(CharacterModels[0].path);
            if (library.characterPlaceholder == null && soldier != null) { library.characterPlaceholder = soldier; EditorUtility.SetDirty(library); }
            if (db.placeholders == null) { db.placeholders = library; EditorUtility.SetDirty(db); }

            // 2. Modèles des personnages jouables
            int assigned = 0;
            foreach (var (id, path) in CharacterModels)
            {
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (model == null) { Debug.LogWarning($"AssignImportedArt: GLB manquant {path}"); continue; }
                foreach (var character in db.characters)
                {
                    if (character == null || character.id != id || character.modelPrefab != null) continue;
                    character.modelPrefab = model;
                    EditorUtility.SetDirty(character);
                    assigned++;
                }
            }

            // 2 bis. Têtes seules (tools/hero_head.py), portées par-dessus un costume
            int heads = 0;
            foreach (var (id, path) in CharacterModels)
                foreach (var character in db.characters)
                    if (character != null && character.id == id)
                        Fill(character, ref character.headModel, $"Assets/_Game/Art/Characters/Heads/{System.IO.Path.GetFileNameWithoutExtension(path)}-head.glb", ref heads);

            // 3. AnimationLibrary (créée si absente, clips assignés si champs vides)
            var animLib = AssetDatabase.LoadAssetAtPath<AnimationLibrary>(AnimationLibraryPath);
            if (animLib == null)
            {
                animLib = ScriptableObject.CreateInstance<AnimationLibrary>();
                AssetDatabase.CreateAsset(animLib, AnimationLibraryPath);
            }
            int clips = 0;
            foreach (var (role, path) in AnimationClips)
            {
                var raw = FirstClipAt(path);
                if (raw == null) { Debug.LogWarning($"AssignImportedArt: clip manquant {path}"); continue; }
                // Phase 5 bis (point 6, torse rétréci) : les clips GLB portent des curves de POSITION
                // locales calibrées sur le rig source — appliquées telles quelles à un perso aux
                // proportions différentes, elles écrasent ses longueurs d'os (torse compressé).
                // On assigne une copie filtrée : rotations + position des hanches uniquement.
                var clip = FilteredClipFor(role, raw);
                switch (role)
                {
                    case "idle": if (animLib.idle == null || animLib.idle == raw) { animLib.idle = clip; clips++; } break;
                    case "walk": if (animLib.walk == null || animLib.walk == raw) { animLib.walk = clip; clips++; } break;
                    case "run": if (animLib.run == null || animLib.run == raw) { animLib.run = clip; clips++; } break;
                    case "attack": if (animLib.attack == null || animLib.attack == raw) { animLib.attack = clip; clips++; } break;
                    case "dead": if (animLib.dead == null || animLib.dead == raw) { animLib.dead = clip; clips++; } break;
                    case "lobby": if (animLib.lobby == null || animLib.lobby == raw) { animLib.lobby = clip; clips++; } break;
                }
            }
            if (clips > 0) EditorUtility.SetDirty(animLib);
            if (db.animationLibrary == null) { db.animationLibrary = animLib; EditorUtility.SetDirty(db); }

            // 3 bis. Danses de la boutique : squelette + animation seuls (tools/strip_anim_glb.py)
            foreach (var dance in db.dances)
            {
                if (dance == null || dance.animationClip != null || string.IsNullOrEmpty(dance.clipName)) continue;
                AnimationClip raw = null;
                foreach (var sub in AssetDatabase.LoadAllAssetsAtPath($"{DanceClipFolder}/dance-{dance.clipName}.glb"))
                    if (sub is AnimationClip c && !c.name.StartsWith("__")) { raw = c; break; }
                if (raw == null) { Debug.LogWarning($"AssignImportedArt: clip de danse manquant pour {dance.id} ({dance.clipName})"); continue; }
                dance.animationClip = FilteredClipFor($"dance-{dance.clipName}", raw);
                EditorUtility.SetDirty(dance);
            }

            // 4. Modèle de l'arme de départ (Viper-AR / AR-15)
            var weaponModel = AssetDatabase.LoadAssetAtPath<GameObject>(DefaultWeaponModelPath);
            if (weaponModel == null) Debug.LogWarning($"AssignImportedArt: GLB manquant {DefaultWeaponModelPath}");
            else foreach (var weapon in db.weapons)
            {
                if (weapon == null || weapon.id != "default") continue;
                if (weapon.modelPrefab == null) { weapon.modelPrefab = weaponModel; EditorUtility.SetDirty(weapon); }
                // Correctif d'échelle connu pour ce GLB précis ; ne touche pas si Nathan a déjà réglé la valeur à la main.
                if (Mathf.Approximately(weapon.modelScale, 1f)) { weapon.modelScale = DefaultWeaponModelScale; EditorUtility.SetDirty(weapon); }
                if (weapon.modelPrefab == weaponModel && weapon.modelEuler == Vector3.zero) { weapon.modelEuler = DefaultWeaponModelEuler; EditorUtility.SetDirty(weapon); }
                // Portée par les ennemis et le joueur vu de l'extérieur : 7 000 triangles au lieu de 196 000.
                var light = AssetDatabase.LoadAssetAtPath<GameObject>(DefaultWeaponLightModelPath);
                if (light != null && weapon.modelPrefab == weaponModel && weapon.worldModelPrefab == null) { weapon.worldModelPrefab = light; EditorUtility.SetDirty(weapon); }
            }

            // 5. Images des accessoires (Task 13 : essai en direct boutique) — idempotent, ne touche
            // jamais un `image` déjà assigné à la main.
            int accessoryImages = 0;
            foreach (var (id, path) in AccessoryImages)
            {
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sprite == null) { Debug.LogWarning($"AssignImportedArt: sprite manquant {path}"); continue; }
                foreach (var accessory in db.accessories)
                {
                    if (accessory == null || accessory.id != id || accessory.image != null) continue;
                    accessory.image = sprite;
                    EditorUtility.SetDirty(accessory);
                    accessoryImages++;
                }
            }

            // 6. Modèles 3D des accessoires et des ennemis
            int accessoryModels = 0;
            foreach (var (id, path) in AccessoryModels)
            {
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (model == null) { Debug.LogWarning($"AssignImportedArt: GLB manquant {path}"); continue; }
                foreach (var accessory in db.accessories)
                {
                    if (accessory == null || accessory.id != id || accessory.modelPrefab != null) continue;
                    accessory.modelPrefab = model;
                    EditorUtility.SetDirty(accessory);
                    accessoryModels++;
                }
            }
            int objects = AssignObjects(db) + AssignLoadoutProps(library);
            int enemyModels = AssignEnemyModels(db.enemies, AssetDatabase.LoadAssetAtPath<GameObject>);

            AssetDatabase.SaveAssets();
            Debug.Log($"AssignImportedArt: OK - placeholders branches, {assigned} modele(s) de perso, {clips} clip(s) d'animation assigne(s), {accessoryImages} image(s) et {accessoryModels} modele(s) d'accessoire, {objects} modele(s)/icone(s) d'objet, {enemyModels} modele(s) d'ennemi assigne(s).");
        }

        const string ObjectFolder = "Assets/_Game/Art/Accessories/";

        /// Armes, boosts, consommables et power-ups. Ne remplit que les champs vides.
        static int AssignObjects(GameDatabase db)
        {
            int count = 0;
            foreach (var (id, file) in WeaponModels)
                foreach (var w in db.weapons)
                    if (w != null && w.id == id) Fill(w, ref w.modelPrefab, $"Assets/_Game/Art/Weapons/{file}.glb", ref count);
            // Icônes de profil rendues depuis les modèles (tools/weapon_icons.py).
            foreach (var w in db.weapons)
                if (w != null && w.modelPrefab != null) Fill(w, ref w.icon, $"Assets/_Game/Art/UI/Weapons/{w.modelPrefab.name}.png", ref count);
            foreach (var (id, file) in BoostModels)
                foreach (var b in db.boosts)
                    if (b != null && b.id == id)
                    {
                        Fill(b, ref b.modelPrefab, $"{ObjectFolder}{file}.glb", ref count);
                        Fill(b, ref b.icon, IconPath(file), ref count);
                    }
            foreach (var c in db.consumables)
                if (c != null && !string.IsNullOrEmpty(c.key))
                {
                    Fill(c, ref c.modelPrefab, $"{ObjectFolder}{c.key}.glb", ref count);
                    Fill(c, ref c.icon, IconPath(c.key), ref count);
                }
            foreach (var p in db.powerUps)
                if (p != null && !string.IsNullOrEmpty(p.id)) Fill(p, ref p.modelPrefab, $"{ObjectFolder}{p.id.Replace('_', '-')}.glb", ref count);
            return count;
        }

        const string PetPath = "Assets/_Game/Art/Pets/chien2.glb";
        const string PetAnimationsPath = "Assets/_Game/Data/Config/PetAnimationLibrary.asset";

        /// Tourelle, mine, colis et chien de guerre. Ne remplit que les champs vides.
        static int AssignLoadoutProps(PlaceholderLibrary library)
        {
            int count = 0;
            Fill(library, ref library.turretModel, ObjectFolder + "turret.glb", ref count);
            Fill(library, ref library.mineModel, ObjectFolder + "mine.glb", ref count);
            Fill(library, ref library.carePackageModel, ObjectFolder + "care-package.glb", ref count);
            Fill(library, ref library.petModel, PetPath, ref count);
            if (library.petAnimations != null || library.petModel == null) return count;
            var clips = AssetDatabase.LoadAssetAtPath<AnimationLibrary>(PetAnimationsPath);
            if (clips == null)
            {
                clips = ScriptableObject.CreateInstance<AnimationLibrary>();
                AssetDatabase.CreateAsset(clips, PetAnimationsPath);
            }
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(PetPath))
            {
                if (!(asset is AnimationClip clip)) continue;
                if (clip.name.Contains("Walk")) clips.walk = clip;
                if (clip.name.Contains("Attack")) clips.attack = clip;
            }
            EditorUtility.SetDirty(clips);
            library.petAnimations = clips;
            EditorUtility.SetDirty(library);
            return count + 1;
        }

        static string IconPath(string file) => $"Assets/_Game/Art/UI/Objects/{file}.png";

        static void Fill<T>(Object owner, ref T field, string path, ref int count) where T : Object
        {
            if (field != null || !System.IO.File.Exists(path)) return;
            if (typeof(T) == typeof(Sprite) && AssetImporter.GetAtPath(path) is TextureImporter importer && importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }
            field = AssetDatabase.LoadAssetAtPath<T>(path);
            if (field == null) return;
            EditorUtility.SetDirty(owner);
            count++;
        }

        /// Relie chaque type d'ennemi à son GLB quand il existe. Sans GLB, la fiche reste vide et le
        /// modèle générique continue de servir ; une assignation déjà faite n'est jamais écrasée.
        public static int AssignEnemyModels(EnemyData[] enemies, System.Func<string, GameObject> load)
        {
            int count = 0;
            foreach (var enemy in enemies)
            {
                if (enemy == null || string.IsNullOrEmpty(enemy.id) || enemy.modelPrefab != null) continue;
                var model = load(EnemyModelPath(enemy.id));
                if (model == null) continue;
                enemy.modelPrefab = model;
                EditorUtility.SetDirty(enemy);
                count++;
            }
            return count;
        }

        static AnimationClip FirstClipAt(string assetPath)
        {
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(assetPath))
                if (asset is AnimationClip clip)
                    return clip;
            return null;
        }

        /// Copie du clip sans les curves de position/échelle des os (les hanches gardent leur
        /// position : c'est le balancement de la marche). Les longueurs d'os restent donc celles
        /// du perso qui joue le clip — même rig partagé, proportions propres (point 6).
        static AnimationClip FilteredClipFor(string role, AnimationClip source)
        {
            const string dir = "Assets/_Game/Art/Animations/Filtered";
            string path = $"{dir}/{role}.anim";
            var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (existing != null) return existing; // idempotent : régénérer = supprimer le .anim d'abord

            System.IO.Directory.CreateDirectory(dir);
            var copy = new AnimationClip { name = $"{role} (filtered)", frameRate = source.frameRate, wrapMode = source.wrapMode };
            foreach (var binding in AnimationUtility.GetCurveBindings(source))
            {
                // Playtest 2026-07-10 soir : les variantes sans positions (rotations pures)
                // déformaient TOUS les persos (jambes/épaules) — les positions de ce clip font
                // partie de la pose (comportement web, three.js les applique aussi). On ne retire
                // que les curves d'échelle ; le vrai retarget par gabarit reste un chantier asset.
                bool isScale = binding.propertyName.StartsWith("m_LocalScale");
                if (isScale) continue;
                AnimationUtility.SetEditorCurve(copy, binding, AnimationUtility.GetEditorCurve(source, binding));
            }
            AssetDatabase.CreateAsset(copy, path);
            return copy;
        }
    }
}
