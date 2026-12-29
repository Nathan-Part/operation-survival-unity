using Game.Data;
using Game.Data.Rules;
using UnityEngine;

namespace Game.Runtime
{
    /// Câblage runtime de la scène Slice : perso par défaut, arme de départ,
    /// dégâts de chute, HUD, contrôles tactiles, puis lancement de la boucle de vagues.
    public class SliceBootstrap : MonoBehaviour
    {
        public GameContext context;
        public PlayerMotor motor;
        public PlayerLook look;
        public PlayerHealth health;
        public WeaponController weapon;
        public WaveManager waveManager;

        void Start()
        {
            // Mort pendant la dernière image de la partie précédente : son écran de fin gelait le temps de celle-ci, pour toujours.
            if (FindAnyObjectByType<LoadingVeil>() == null) Time.timeScale = 1f;
            if (context == null || context.database == null)
            {
                Debug.LogError("SliceBootstrap: missing GameContext or database.");
                return;
            }
            var db = context.database;

            // Save chargée d'abord : perso/arme sélectionnés + niveaux d'upgrade en dépendent
            var meta = gameObject.AddComponent<MetaProgress>();
            meta.LoadOrCreate();
            var save = meta.Data;

            string wantedCharacter = string.IsNullOrEmpty(save.selectedCharacterId) ? "perso:blue-soldier" : save.selectedCharacterId;
            CharacterData character = null;
            foreach (var c in db.characters)
                if (c != null && c.id == wantedCharacter) { character = c; break; }
            if (character == null && db.characters.Length > 0) character = db.characters[0];

            string wantedWeapon = string.IsNullOrEmpty(save.selectedWeapon) ? "default" : save.selectedWeapon;
            WeaponData weaponData = null;
            foreach (var w in db.weapons)
                if (w != null && w.id == wantedWeapon) { weaponData = w; break; }
            if (weaponData == null && db.weapons.Length > 0) weaponData = db.weapons[0];

            if (character == null || weaponData == null || db.movementConfig == null)
            {
                Debug.LogError("SliceBootstrap: database incomplete (character/weapon/movementConfig).");
                return;
            }

            // Difficulté + hardcore + entraînement (Lot 7, T24) — réglages persistants + one-shot posé par l'accueil.
            context.SelectedDifficultyId = save.settings.difficulty;   // facile/normal/difficile
            bool hardcore = save.settings.hardcore;
            bool training = LaunchParams.Training; LaunchParams.Reset();

            int UpgLevel(string key) => save.playerUpgrades.TryGetValue(key, out int lvl) ? lvl : 0;
            // Personnage + masque + costume + ensemble : chiffres dans Resources/GearConfig.
            save.equipped.TryGetValue("helmet", out string helmetId);
            save.equipped.TryGetValue("costume", out string costumeId);
            var helmet = System.Array.Find(db.accessories, a => a != null && a.id == helmetId);
            var costume = System.Array.Find(db.accessories, a => a != null && a.id == costumeId);
            var gear = GearRules.Total(GearCatalog.Config, character.id, helmetId, costumeId);
            motor.Init(db.movementConfig, StatFormulas.SpeedMult(character.baseSpeed, UpgLevel("speed"), gear.speed));
            motor.jumpMult = GearRules.JumpMult(gear.jump);
            health.Init(character, db.movementConfig, UpgLevel("health"), UpgLevel("regen"), gear.health, gear.regen);
            health.resistance = gear.resistance;
            weapon.reloadMult = 1f - gear.reload;
            weapon.spreadMult = 1f - gear.precision;
            health.shield = new ShieldModel();
            health.hardcore = hardcore; // web: aucune régén PV/bouclier en hardcore
            if (hardcore) health.DisableSecondWind(); // web: pas de dernier souffle en hardcore
            weapon.Init(weaponData, ShopRules.WeaponUpgradeLevelsOf(save, weaponData.id));
            weapon.health = health;
            weapon.motor = motor;
            weapon.LongShot += (money, xp) => { waveManager.AddBonusMoney(money); meta.Data.xp += xp; };
            motor.FellFrom += health.ApplyFallDamage;
            if (look != null) look.sensitivity = 0.12f * save.settings.sensitivity; // réglage web × base slice

            // Effets de statut (stun du stunner, gel des zones cryo)
            var status = motor.gameObject.AddComponent<PlayerStatusEffects>();
            status.motor = motor;

            // Audio synthétisé (parité web audio.js, T26) : 8 sons construits une fois, câblés sur les events de gameplay.
            var audio = motor.gameObject.AddComponent<AudioKit>();
            audio.SetVolume(save.settings.volume);
            weapon.Fired += () => audio.Play("shot");
            weapon.HitConfirmed += (_, __, ___) => audio.Play("hit");
            weapon.ReloadingChanged += r => { if (r) audio.Play("reload"); };
            health.DamagedFrom += (_, __) => audio.Play("playerHit");
            health.Died += () => audio.Play("gameover");
            waveManager.EnemyKilled += (_, __) => audio.Play("enemyDie");

            // Progression persistante : argent/XP/records alimentés par les vagues
            waveManager.EnemyKilled += (enemy, money) =>
                meta.OnKill(enemy != null && enemy.LastHitHead, enemy != null && enemy.IsVip, money);
            waveManager.WaveCleared += _ => meta.OnWaveCleared();

            // Avatar 3ᵉ personne (modèle du perso + anims + arme en main)
            var avatar = motor.gameObject.AddComponent<PlayerAvatar>();
            System.Action<GameObject, string> paint = (model, id) => ModelPainter.Apply(model, db, meta.Data, id); // couleurs de la boutique
            avatar.Painter = paint;
            avatar.Init(context.ResolveCharacterModel(character), db.animationLibrary, motor,
                weaponData.ResolveWorldModel(db.placeholders), weaponData,
                character, costume);
            weapon.ReloadingChanged += r => { if (r) avatar.PlayReload(weapon.ReloadSeconds); else avatar.StopReload(); };
            avatar.AttachHelmet(helmet);

            // Vue 1ʳᵉ/3ᵉ personne (V) + visée (Q) + séquence de mort
            var view = motor.gameObject.AddComponent<PlayerViewController>();
            view.playerCamera = weapon.aimCamera;
            view.cameraPivot = look != null ? look.cameraPivot : null;
            view.look = look;
            view.avatar = avatar;
            view.tracers = new GameObject("Tracers").AddComponent<TracerPool>();
            view.weapon = weapon;
            view.health = health;
            view.motor = motor;
            view.inputBridge = motor.GetComponent<PlayerInputBridge>();
            if (view.inputBridge != null)
            {
                view.inputBridge.viewController = view;
                view.inputBridge.audioKit = audio; // M (mute) — remplace le mécanisme provisoire du T25
            }
            view.Painter = paint;
            view.HoldWeapon(weaponData);

            // Danses choisies en boutique (web: touches 1/2/3)
            var dance = motor.gameObject.AddComponent<PlayerDance>();
            dance.Init(view, avatar, motor, weapon, health, System.Array.ConvertAll(save.selectedDances.ToArray(), id =>
            {
                var data = System.Array.Find(db.dances, d => d != null && d.id == id);
                return data != null ? data.animationClip : null;
            }));
            if (view.inputBridge != null) view.inputBridge.dance = dance;

            // Lancer/usage de consommables (frag/collante/molotov/emp/flashbang/fumigène/medkit)
            var thrower = motor.gameObject.AddComponent<ConsumableThrower>();
            thrower.Init(db, meta, weapon.aimCamera, waveManager, health);
            weapon.IgniteRequested += thrower.Ignite;
            thrower.Hardcore = hardcore; // web: medkit désactivé en hardcore
            if (view.inputBridge != null) view.inputBridge.thrower = thrower;

            // Mêlée (web #45, X) : coup de crosse à courte portée.
            var melee = motor.gameObject.AddComponent<PlayerMelee>();
            melee.Init(weapon.aimCamera.transform, waveManager);
            if (view.inputBridge != null) view.inputBridge.melee = melee;

            // Ramassage d'arme sur cadavre (web #tranche23, G, 2.5 m) : loot run-based, n'altère pas la save.
            var pickup = motor.gameObject.AddComponent<WeaponPickup>();
            pickup.Init(motor.transform, weapon, db);
            pickup.PickedUp += picked =>
            {
                avatar.HoldWeapon(picked.ResolveWorldModel(db.placeholders), picked);
                view.HoldWeapon(picked);
            };
            if (view.inputBridge != null) view.inputBridge.pickup = pickup;

            // Power-ups (web #34+, Lot 5) : cadre + drops (12%) + effets prioritaires, composant unique sur le joueur.
            var powerups = motor.gameObject.AddComponent<PowerUpRuntime>();
            powerups.health = health;
            powerups.waves = waveManager;
            weapon.powerups = powerups;
            motor.powerups = powerups;
            melee.powerups = powerups;
            waveManager.powerups = powerups;
            meta.powerups = powerups;

            // Barils explosifs (web #41) : reposés à chaque vague autour du départ.
            motor.gameObject.AddComponent<ExplosiveBarrel.Field>().Init(waveManager, motor.transform.position);

            // Killstreaks (web #58) : rechargement instantané / bouclier / argent ×2
            var killstreak = motor.gameObject.AddComponent<KillstreakController>();
            killstreak.Init(waveManager, weapon, health);
            killstreak.powerups = powerups; // compose avec kevlar sur PlayerHealth.incomingMult (pas d'écrasement)

            // Série de points loadout (web #156) : mine/turret/airstrike/carepackage/dog, seuils EconomyConfig
            var loadout = motor.gameObject.AddComponent<LoadoutController>();
            var loadoutThresholds = new System.Collections.Generic.Dictionary<string, int>
            {
                { "turret", db.economyConfig.loadoutThresholds.turret },
                { "mine", db.economyConfig.loadoutThresholds.mine },
                { "airstrike", db.economyConfig.loadoutThresholds.airstrike },
                { "carepackage", db.economyConfig.loadoutThresholds.carepackage },
                { "dog", db.economyConfig.loadoutThresholds.dog },
                { "raptor", db.economyConfig.loadoutThresholds.raptor },
                { "exosuit", db.economyConfig.loadoutThresholds.exosuit },
            };
            loadout.Init(save.selectedLoadout, loadoutThresholds, waveManager);
            var props = db.placeholders; // peut être absent : primitives de secours
            loadout.SetTrigger("mine", () => ProximityMine.Place(GroundInFront(motor, 1.5f), waveManager, props != null ? props.mineModel : null));
            loadout.SetTrigger("turret", () => Turret.Deploy(GroundInFront(motor, 1.5f), waveManager, props != null ? props.turretModel : null));
            loadout.SetTrigger("airstrike", () => Airstrike.CallOnAim(this, weapon.aimCamera, waveManager));
            loadout.SetTrigger("carepackage", () => CarePackage.Spawn(GroundInFront(motor, 2f), motor.transform, meta, health, Time.frameCount, props != null ? props.carePackageModel : null));
            var pets = PetSession.Install(motor.gameObject, meta, props, waveManager, health); // niveaux, formes et pouvoirs du familier
            if (pets != null) pets.LeveledUp += CalloutEvents.Raise;
            loadout.SetTrigger("dog", () =>
            {
                var at = GroundInFront(motor, 1.2f);
                if (pets != null) pets.Summon(at);
                else PetController.Summon(at, motor.transform, waveManager, props != null ? props.ResolvePet(save.selectedPet) : null);
            });
            if (view.inputBridge != null) view.inputBridge.loadout = loadout;

            // Raptor monture (une fois par vague) et bonus « Forme bestiale » : jamais les deux à la fois.
            var ride = RaptorRide.Install(motor, look, health, weapon, view, dance, avatar, waveManager, props, audio);
            var beast = BeastForm.Install(motor, look, health, weapon, view, dance, avatar, powerups, waveManager, props, audio);
            ride.Blocked = () => beast.Active;
            loadout.SetTriggerIf("raptor", () =>
            {
                if (!ride.TrySummon()) return false;
                loadout.Model.Lock("raptor");
                return true;
            });
            waveManager.WaveStarted += _ => loadout.Model.Unlock("raptor");
            if (view.inputBridge != null) view.inputBridge.beast = beast;

            // Caisse de ravitaillement auto (web #156) : toutes les 4 vagues nettoyées
            waveManager.CarePackageDue += () => CarePackage.Spawn(GroundInFront(motor, 2f), motor.transform, meta, health, Time.frameCount, props != null ? props.carePackageModel : null);

            // Suivi de partie (Lot 6, T23) : succès/contrats quotidiens/level-up, toasts HUD.
            var tracker = motor.gameObject.AddComponent<RunTracker>();
            tracker.Init(meta, db, waveManager, weapon, melee, health, training);

            // Deplace apres la creation de tracker (Phase 5.1) : le leaderboard/game-over riche a
            // besoin de kills/headshots/precision de la run, qui ne sont connus que via RunTracker.
            health.Died += () =>
            {
                var stats = tracker.CurrentStats;
                meta.OnRunEnded(waveManager.CurrentWave, waveManager.Money, waveManager.BestComboThisRun,
                    stats.runKills, stats.runHeadshots, stats.Accuracy);
            };

            var hudGo = new GameObject("HUD");
            var hud = hudGo.AddComponent<HudController>();
            hud.Init(health, weapon, waveManager, motor, motor.transform, weapon.aimCamera, view, meta, thrower, killstreak, loadout, powerups, tracker);
            view.hud = hud;
            if (view.inputBridge != null) view.inputBridge.pauseMenu = hud.PauseMenu; // Échap (T25)

            if (save.settings.defaultView == "third") view.SetMode(ViewMode.Third); // réglage « vue » du web

            var touchRoot = TouchControlsRoot.CreateIfNeeded(look);
            System.Func<bool> transformed = () => beast != null && beast.Active;
            TouchGadgets.Install(touchRoot, db, thrower, transformed);
            TouchGrenades.Install(touchRoot, db, thrower, transformed);
            TouchPickup.Install(touchRoot, db, pickup, transformed);
            TouchStreaks.Install(touchRoot, db, loadout, health, weapon.aimCamera, transformed, save.settings.vibration);
            hud.AddRaptor(ride);
            if (touchRoot != null) hud.UseTouchLayout();
            if (save.selectedLoadout.Contains("exosuit") || DevMode.Active)
                ExosuitPilot.Install(motor, health, weapon, PlayerMount.For(motor, look, health, weapon, view, dance, avatar), waveManager, hud,
                    props != null ? props.exosuitModel : null).Offer(loadout);
            System.Func<VehicleDriver> installVehicles = () =>
                VehicleDriver.InstallIfNeeded(motor, look, health, weapon, view, dance, avatar, waveManager, hud, save.settings.volume);
            installVehicles(); // cartes avec véhicules
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (DevMode.Active) DevPanel.Install(motor, look, health, weapon, view, waveManager, meta, db, loadout, powerups, thrower, pickup, hud, installVehicles);
#endif

            // Entraînement (Lot 7, T24) : pas de vagues, munitions infinies ; sinon lancement normal des vagues.
            if (training) { weapon.infiniteAmmo = true; CalloutEvents.Raise("🎯 ENTRAÎNEMENT"); }
            else waveManager.Begin();
        }

        /// Projette un point devant le joueur sur le sol (raycast vers le bas) pour poser un gadget (T13) ;
        /// repli sur la position du joueur si le raycast ne touche rien.
        static Vector3 GroundInFront(PlayerMotor m, float dist)
        {
            Vector3 origin = m.transform.position + m.transform.forward * dist + Vector3.up * 2f;
            if (Physics.Raycast(origin, Vector3.down, out var hit, 10f)) return hit.point;
            return m.transform.position;
        }
    }
}
