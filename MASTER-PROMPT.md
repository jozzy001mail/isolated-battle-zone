# Isolated: Battle Zone — Master Coding Prompt

Original game brief from Owoade, 1 Dec 2026. An original game inspired by modern military Battle Royale games. Do NOT copy Call of Duty Mobile's copyrighted characters, maps, UI, sounds, models, logos, weapon names, or exact cosmetic designs. Create original equivalents.

## Tech stack
- Unity 6, C#, URP
- Photon Fusion or another authoritative multiplayer networking solution
- Addressables for downloadable assets
- Mobile-optimized rendering, Android and iOS support

## Core gameplay — 100-player Battle Royale
Flow: main menu → matchmaking → pre-match lobby → aircraft insertion → parachuting → loot collection → weapon combat → shrinking safe zone → supply drops → player elimination → squad revival → final circle → victory screen → match statistics → return to lobby.

## Player
Networked third-person controller: walking, sprinting, crouching, jumping, sliding, prone, swimming, climbing/vaulting, parachuting, vehicle interaction, weapon switching, reloading, ADS, melee, health and armor, knocked/downed state, elimination, squad revival.

## Weapon system — modular framework
- Assault rifles: AR-01, AR-07, AR-12
- Shotguns: SG-01, SG-08, SG-15
- LMGs: LMG-04, LMG-11, LMG-20
- Snipers: SR-02, SR-09, SR-17
- SMGs: SMG-03, SMG-10, SMG-14
- Pistols: P-01, P-06
Every weapon: damage, headshot multiplier, fire rate, recoil, bullet spread, magazine capacity, reload, ADS, hip fire, weapon switching, attachments, muzzle flash, bullet impact, hit detection, animation events, network synchronization.

## Loot system
Randomized loot containers: weapons, ammunition, armor, helmets, backpacks, healing items, attachments, tactical equipment, premium weapon blueprints.
Rarity: Common, Uncommon, Rare, Epic, Legendary, Mythic.

## Mythic weapon system (original cosmetic progression)
- Glorious Blaze: animated fiery energy, unique muzzle flash, ember particles, special reload animation, elimination effect, upgrade levels, custom kill-feed icon.
- Grimending: dark metallic design, smoky energy, purple/black particle effects, unique inspect animation, special elimination effect.
- Additional original mythics: Void Reaper, Frost Dominion, Celestial Ruin, Inferno Crown.
Do not reproduce existing Call of Duty Mobile weapon models or cosmetic designs.
Each mythic weapon has 6 upgrade levels: 1 base appearance, 2 animated weapon texture, 3 improved muzzle effect, 4 special reload animation, 5 unique elimination effect, 6 final evolved appearance.

## Battle Royale map (original island)
Central City, Iron Harbor, Redstone Military Base, Pine Valley, Dustfall Desert, Frost Mountain, Blackwater Dam, Old Factory, Coastal Village, Underground Research Facility. Roads, buildings, bridges, rivers, mountains, forests, loot buildings, hidden areas, vehicle spawn points, supply-drop locations.

## Safe zone
Dynamic shrinking circle: random first circle, multiple phases, increasing damage outside the zone, warning timer, map marker, minimap indicator, final small circle.

## Vehicles
SUV, motorcycle, armored truck, boat, helicopter. Driver + passenger seats, health, fuel, collision, enter/exit animations, network synchronization.

## Inventory (mobile UI)
2 primary weapon slots, 1 secondary slot, backpack, armor, helmet, healing, tactical equipment, ammunition, attachments.

## Multiplayer
Matchmaking, dedicated/server-authoritative gameplay, player synchronization, shooting synchronization, damage validation, loot synchronization, vehicle synchronization, safe-zone synchronization, squad system, reconnection, player elimination, spectating.

## Anti-cheat (server-side validation)
Impossible movement, fire-rate manipulation, damage manipulation, teleporting, invalid inventory, impossible weapon statistics.

## UI
Main menu, play button, Battle Royale mode selection, loadout, inventory, store, Battle Pass, ranked mode, settings, friends, squad lobby, matchmaking screen, in-game HUD, minimap, kill feed, health/armor bars, weapon/ammo display, safe-zone indicator, victory screen.

## Mobile controls (customizable touch)
Movement joystick, fire, ADS, jump, crouch, slide, prone, reload, weapon switch, backpack, map, interact, vehicle controls. Users can move/resize buttons, change opacity, adjust sensitivity, configure gyroscope.

## Performance (mobile)
Object pooling, LOD, occlusion culling, texture compression, GPU instancing, Addressables, dynamic resolution, quality presets (Low/Medium/High/Ultra), 30/60/90 FPS options depending on device capability.

## Code architecture (clean modular C#)
Systems: Player, Weapons, Inventory, Loot, Vehicles, Multiplayer, Match, SafeZone, UI, Audio, Cosmetics, Progression, AntiCheat. ScriptableObjects for weapons, attachments, items, characters, cosmetics, vehicles, loot tables.

## Deliverable
Generate the project structure first, then implement systems incrementally. For every system: create the required C# scripts, explain where each script belongs, provide Unity Inspector setup instructions, provide prefabs/components required, make systems communicate through clean interfaces/events, avoid placeholder pseudocode where actual implementation is possible, ensure the project compiles after each major stage. Start with the core project architecture, networked player controller, weapon framework, inventory system, Battle Royale match manager, and shrinking-zone system.
