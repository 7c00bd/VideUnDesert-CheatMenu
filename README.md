# 🏜️ Vide un Désert — Cheat Menu

[![Release](https://img.shields.io/badge/Release-v4.2.0-2EA043?style=flat&logo=github&logoColor=white)](https://github.com/7c00bd/VideUnDesert-CheatMenu/releases) [![Platform](https://img.shields.io/badge/Platform-Windows%20x64-F0B429?style=flat&logo=windows&logoColor=white)](https://github.com/7c00bd/VideUnDesert-CheatMenu) [![Jeu](https://img.shields.io/badge/Jeu%20Officiel-Vide%20un%20D%C3%A9sert-007EC6?style=flat&logo=itchdotio&logoColor=white)](https://aywenvideos.itch.io/vide-un-desert) [![BepInEx](https://img.shields.io/badge/BepInEx-6.0%20Mono-24B8A8?style=flat&logo=lightning&logoColor=white)](https://builds.bepinex.dev/projects/bepinex_be) [![C#](https://img.shields.io/badge/C%23-netstandard2.1-E6A176?style=flat&logo=dotnet&logoColor=white)](https://learn.microsoft.com/dotnet/csharp/) [![Unity](https://img.shields.io/badge/Unity-6%20Mono-5AC8FA?style=flat&logo=unity&logoColor=white)](https://unity.com/) [![HarmonyX](https://img.shields.io/badge/HarmonyX-Runtime-007EC6?style=flat&logo=nuget&logoColor=white)](https://github.com/BepInEx/HarmonyX)

> [!WARNING]
> **AVERTISSEMENT IMPORTANT**
> Ce projet est réalisé uniquement à **but éducatif** (découverte du modding C# sous Unity 6 avec BepInEx 6 et Harmony).
> Ce dépôt **ne contient aucun fichier du jeu original** : il est indispensable de posséder le jeu officiel.
> **Si Aywen réclame la suppression de ce projet, ce dépôt sera immédiatement supprimé.**

🎮 **Télécharger le jeu officiel d'Aywen sur itch.io** :
👉 **[Vide un Désert — aywenvideos.itch.io/vide-un-desert](https://aywenvideos.itch.io/vide-un-desert)**

---

## 📖 Présentation

**Vide un Désert — Cheat Menu** est un mod menu complet et modulaire développé en **C#** pour la version Windows (Unity 6 Mono) de *Vide un Désert*.
Il propose une interface sombre moderne à coins arrondis (5 thèmes de couleur, Mini-HUD permanent, échelle UI réglable) avec **8 onglets**, une vraie **Freecam**, une **3ème personne style Minecraft (`F5`)**, des **Armes WTF**, un **Changeur de modèle 3D**, la manipulation en temps réel du terrain de sable et la suppression des limites d'ouvriers/structures.

---

## 🛠️ Langages, Technologies & Architecture du code

| Langage / Outil | Rôle dans le projet |
|---|---|
| **C# (`netstandard2.1` / .NET 8 SDK)** | Langage principal du plugin, de l'interface IMGUI, des patchs Harmony et de la logique des cheats. |
| **MSBuild / `.csproj`** | Configuration de compilation et déploiement automatique de la `.dll` vers `BepInEx/plugins/`. |
| **BepInEx 6 (`Unity.Mono`)** | Injecteur/chargeur de mods compatible **Unity 6 (`6000.6.9f1`)**. |
| **HarmonyX (`0Harmony`)** | Patchs runtime (`Postfix`) sur `Bonus.Get`, `CinemachineBrain.LateUpdate`, `Structures.Slots`, `StructureSite.CanPlace` et `CanPlaceBelt`. |
| **Unity IMGUI + Textures 9-slice** | Interface graphique sans cadre générée procéduralement (`UiTheme.cs`) avec bords arrondis, sliders fins et interrupteurs. |
| **Unity URP (`Universal Render Pipeline`)** | Résolution dynamique du shader/matériau URP actif (`_BaseColor`) pour le rendu des modèles 3D et armes. |
| **Batch Windows (`.bat`)** | Lanceur `Lancer_CheatMenu.bat` contournant la limitation Windows des chemins contenant un `;`. |

```mermaid
flowchart LR
    A["BepInEx 6 (Unity.Mono)"] --> B["CheatMenuPlugin.cs (Boucle, UI, 8 Onglets)"]
    B --> C["UiTheme.cs (Design 9-slice, 5 Themes, Mini-HUD)"]
    B --> D["MiscExploits.cs (Freecam, 3e Pers, SandField NativeArray)"]
    B --> E["ModelChanger.cs (Modeles 3D URP + Parseur .OBJ)"]
    B --> F["WeaponsMod.cs (5 Armes WTF & Projectiles)"]
    B --> G["HarmonyX Postfix (Bonus, CinemachineBrain, Structures)"]
```

### Détail des fichiers sources (`CheatMenuMod/`)
- [`CheatMenuPlugin.cs`](CheatMenuMod/CheatMenuPlugin.cs) : point d'entrée `[BepInPlugin]`, gestion des raccourcis clavier (`UnityEngine.InputSystem`), boucle continue, patchs Harmony et rendu des 8 onglets.
- [`UiTheme.cs`](CheatMenuMod/UiTheme.cs) : moteur visuel procédural (textures `Texture2D` arrondies avec `HideFlags.HideAndDontSave`, scrollbar personnalisée, toggle switches, barres de progression, 5 palettes).
- [`MiscExploits.cs`](CheatMenuMod/MiscExploits.cs) : vraie Freecam (désactivation propre de `CinemachineBrain`), caméra 3e personne (`Pan` + `Tilt`, vue Dos/Face), manipulation directe du `NativeArray<float>` de `SandField` pour ajouter des dunes et des grains, reset/nouvelle partie.
- [`ModelChanger.cs`](CheatMenuMod/ModelChanger.cs) : constructeur de modèles 3D en primitives URP (*Tung Tung Sahur*, *Sonic*, *Among Us*, *Steve*, *Creeper*, *Statue Or*) + parseur léger de fichiers `.obj` externes avec auto-centrage et mise à l'échelle.
- [`WeaponsMod.cs`](CheatMenuMod/WeaponsMod.cs) : système d'armes personnalisées en main (projectiles, laser continu `LineRenderer`, cratères instantanés sur `SandField`).
- [`VideUnDesertCheatMenu.csproj`](CheatMenuMod/VideUnDesertCheatMenu.csproj) : configuration MSBuild ciblant `netstandard2.1`.

---

## ⌨️ Raccourcis clavier

| Touche | Effet |
|---|---|
| **`F1`** ou **`Inser`** | Ouvrir / Fermer le Cheat Menu (déverrouille automatiquement la souris) |
| **`F2`** | Activer / Couper la **Freecam** libre (ton personnage reste visible sur place) |
| **`F3`** | Tir de **Foreuse Laser** (creuse un gros cratère là où tu regardes) |
| **`F4`** | **Ajouter une dune de sable + grains** là où tu regardes |
| **`F5`** | Changer de vue caméra façon Minecraft (**1ère pers → 3e Dos → 3e Face**) |

**Contrôles en Freecam (`F2`) & Mode Vol :** `ZQSD` / `WASD` (ou flèches) pour se déplacer · `Espace` monter · `Ctrl` / `C` descendre · `Shift` turbo `x3` · `Molette` (en Freecam) pour ajuster la vitesse.

---

## 📋 Toutes les options disponibles (8 onglets)

<details>
<summary><b>1. 💰 Économie</b> — Argent, Éclats, Conteneur, Marcel & Recherches</summary>

- **Montant personnalisé** : saisir n'importe quel nombre pour `+ Sous`, `Fixer Sous`, `+ Éclats`, `Fixer Éclats`.
- **Presets rapides** : `+10K`, `+1M`, `+1B` Sous et `+1K`, `+100K` Éclats.
- **Sac / Conteneur & Vente** : `Remplir sac 100%`, `Vendre le sac` instantanément, `Vider le sac`.
- **Déblocages & Progression** :
  - `Tout débloquer (Shop)` (`DebugActions.UnlockAll`)
  - `Toutes les recherches` (`DebugActions.AllResearch`)
  - `Remplir la vitrine` (`DebugActions.FillShowcase`)
  - `Marcel +1 Niveau` / `Marcel Niveau Max`
  - `Finir les commandes`
  - `+1 Cadeau` / `+10 Cadeaux`
  - `Tous les Perks Marcel` (applique tous les perks de `GameConfig.Instance.marcel.perks`)

</details>

<details>
<summary><b>2. 🏃 Joueur & Freecam</b> — Freecam, Vol, Physique, Caméra & Téléportations</summary>

- **Freecam libre (`F2`)** : caméra totalement détachée avec vitesse réglable (`4` à `150`) + bouton **Téléporter mon joueur sur la Freecam**.
- **Mode Vol / Noclip joueur** : vole directement avec ton personnage et tes outils.
- **Batterie infinie** (maintient `100%`) + bouton `Recharger batterie 100%`.
- **Physique & Caméra** :
  - Multiplicateur de **vitesse de déplacement** (`0.5x` à `15x`)
  - Multiplicateur de **puissance de saut** (`0.5x` à `8x`)
  - **Gravité** personnalisable (`1` à `45`)
  - **Portée d'interaction** (`1x` à `10x`)
  - **Champ de vision (FOV)** (`50°` à `125°`)
  - Bouton `Réinitialiser physique joueur`
- **Téléportations instantanées** : au **point visé** (raycast sur le sable), au **Marchand**, au **sommet le plus haut** du sable, au **Trésor enfoui**, au **Cratère**, ou à **l'Empire**.

</details>

<details>
<summary><b>3. ⛏️ Outils & Pelleteuse</b> — Boosters d'outils, Équipement, Pelleteuse & Bonus de Stats</summary>

- **Boosters d'outils** :
  - Rayon d'action (`1x` à `20x`)
  - Débit & vitesse d'utilisation (`1x` à `30x`)
  - Portée de l'outil (`1x` à `15x`)
  - `Zéro consommation d'énergie`
  - `Zéro cooldown` (spam instantané)
  - Bouton **Preset God Tool (x15)** + bouton Reset
- **Équiper Outil / Conteneur** : liste dynamique de tous les outils et conteneurs du jeu pour les équiper en 1 clic.
- **Pelleteuse Boostée (`Excavator`)** :
  - `Débloquer Pelleteuse` et `TP devant moi`
  - Vitesse conduite & bras (`1x` à `12x`)
  - Capacité godet & rayon (`1x` à `50x`)
  - **Cycle de creusage instantané (`0.03s`)**
- **Bonus de Stats permanents** : applicateur de bonus (via Harmony sur `Bonus.Get`) sur toutes les `Stat` du jeu (`Hand`, `Reach`, `Capacity`, `Speed`, `Battery`, `Crew`, `CrewSpeed`, `Machine`, `MachineLoad`, `Price`, `Pump`, `Drones`, `EclatGain`, etc.).

</details>

<details>
<summary><b>4. 🏭 Usine & Ouvriers</b> — Ouvriers illimités & Structures sans restriction</summary>

- **Ouvriers illimités** :
  - Toggle `Supprimer la limite d'ouvriers` (`maxWorkers = 99 999`)
  - Boutons `+10`, `+50`, `+200 Ouvriers`
  - Boosters **Vitesse des ouvriers** (`1x` à `15x`) et **Capacité par trajet** (`1x` à `25x`)
- **Structures & Machines illimitées** :
  - **Slots illimités (`9999`)** sur grues, drones, pompes, extracteurs, convoyeurs (via Harmony sur `Structures.Slots`)
  - **Placer partout sans restriction** (via Harmony sur `StructureSite.CanPlace` et `CanPlaceBelt`)
  - `Donner structures`, `Construire un Empire`, `Placer une Pompe`
  - Boutons dynamiques pour ajouter **+20 de chaque structure** directement au stock.

</details>

<details>
<summary><b>5. 🌍 Monde & Temps</b> — Événements, Cycle Jour/Nuit & TimeScale</summary>

- **Événements & Trésors** : `Spawn Scarabée`, `Capturer Scarabée`, `Exposer un Trésor`, `Lancer Météorite` (aléatoire ou **sur le curseur**), `Fièvre 120s`.
- **Cycle Jour / Nuit** : affichage de l'heure actuelle, toggle `Figer l'heure`, raccourcis `8h` / `12h` / `18h` / `23h` / `+2h`.
- **Vitesse du jeu (`TimeScale`)** : presets de `x0.2` à `x25`.

</details>

<details>
<summary><b>6. 🏜️ Sable & Partie</b> — Grains réels, Sculpting, Reset & Sauvegarde</summary>

- **Progression & Grains de sable** : barre de progression en direct + ajout/retrait de **vrais grains de sable** (`+1M`, `+100M`, ou montant exact — modifie `removedVolume`, permet même de dépasser 100% du désert initial) + `Re-remplir 100% du sable`.
- **Sculpting** : réglages de la **Foreuse (`F3`)** et de l'**Ajout de Dune + Grains (`F4`)**.
- **Nettoyage massif** : `Donner le balai`, `Balayer maintenant`, `-25% sable`, `Réduire à 10%`, `Presque fini`, `Laisser 1 grain`, `Vider 100% du désert` (avec double confirmation).
- **Gestion de la partie** : `Sauvegarder maintenant`, `Retour au Menu Principal`, **`Recommencer une Nouvelle Partie (Reset complet)`** (supprime la sauvegarde et relance à zéro avec confirmation).

</details>

<details>
<summary><b>7. 🎉 Misc & Fun</b> — Armes WTF, 3e Personne, Model Changer & Chaos</summary>

- **🔫 Armes WTF (clic gauche pour creuser, puissance `0.5x` à `8x`)** :
  - **Bazooka Météorite** : lance des boules explosives qui créent des cratères et déclenchent une météorite.
  - **Laser Orbital** : rayon plasma continu (`LineRenderer`) qui vaporise le sable en temps réel.
  - **Pistolet Trou Noir** : sphère gravitationnelle qui aspire tout le sable sur son chemin avant d'imploser.
  - **Lance-TNT** : lance des blocs de TNT à gravité qui explosent à l'impact.
  - **Batte Tung Tung** : crée une double onde de choc devant toi.
- **🎥 Caméra 3ème Personne (`F5`)** :
  - Modes `1ère Personne`, `3e Pers (Dos)`, `3e Pers (Face)` avec rotation **haut/bas + gauche/droite** complète (`Pan` + `Tilt`) + distance et hauteur réglables.
  - **Caméra Bourrée (`Drunk Cam`)** : roulis et tangage continus.
- **🎭 Changeur de Modèle 3D (Marcel, Ouvriers, Joueur 3e Pers)** :
  - **Tung Tung Sahur** (bûche en bois avec yeux, sourcils et batte de baseball)
  - **Sonic** (corps bleu, pics, gants blancs, chaussures rouges)
  - **Among Us** (couleurs variées sur les ouvriers + visière + sac)
  - **Steve (Minecraft)**, **Creeper**, **Statue Or** métallique, ou **Original**
  - **Modèles `.obj` personnalisés** : dépose n'importe quel fichier `.obj` dans `BepInEx/plugins/models/` (centré et mis à l'échelle automatiquement).
- **💬 Dialogues & Trolls** : fais dire n'importe quelle phrase à **Marcel** ou crier à **tous les Ouvriers** avec des bulles de dialogue en jeu.
- **🤪 Tailles & Effets visuels** :
  - Sliders de taille pour **Joueur**, **Outil en main**, **Ouvriers** et **Marcel** (`0.25x` à `6x`).
  - **Big Head Mode** (têtes géantes `x3.2` sur Marcel et les ouvriers).
  - **Mode Toupie (`Spin Chaos`)** & **Ciel Disco RGB**.
  - `Faire célébrer les Ouvriers` & `TP Ouvriers autour de moi`.
- **🌪️ Exploits Automatiques & Chaos** : `Aura de Creusage Auto`, `Vente Automatique Continue`, `Mode Trampoline`, `Pluie de Météorites`, `Spam Scarabées + Capture Auto`, `Pluie de Cadeaux Marcel`, `Fièvre Infinie`, `Soleil Disco (Jour/Nuit rapide)`, `TP Pelleteuse sur Marcel`, `Catapulter la Pelleteuse`.
- **🎬 Cinématique de Fin & Mode Photo** : navigation dans les séquences de fin, `Afficher Reçu`, masquer/afficher le HUD du jeu, `Screenshot HD`.

</details>

<details>
<summary><b>8. ⚙️ Réglages</b> — Thème, Mini-HUD & Reset des cheats</summary>

- Afficher/masquer le **Mini-HUD** (FPS, % désert, sous, modes actifs).
- Activer/désactiver les raccourcis rapides (`F2`, `F3`, `F4`, `F5`).
- **Échelle de l'interface** (`0.80x` à `1.45x`).
- **5 palettes de couleur** : *Ambre*, *Cyan*, *Émeraude*, *Violet*, *Rubis*.
- Bouton **`Désactiver et remettre TOUS les cheats à zéro`**.

</details>

---

## 📦 Installation (Utilisation)

1. Télécharge et installe le jeu officiel depuis **[aywenvideos.itch.io/vide-un-desert](https://aywenvideos.itch.io/vide-un-desert)**.
2. Télécharge **BepInEx 6 (Unity.Mono `win-x64`)** depuis [les builds officiels BepInEx](https://builds.bepinex.dev/projects/bepinex_be) *(ex. `BepInEx-Unity.Mono-win-x64-6.0.0-be.xxx.zip` — ne pas utiliser BepInEx 5.4 ni la version IL2CPP)*.
3. Extrais le contenu de BepInEx dans le dossier du jeu (à côté de `VideUnDesert.exe`).
4. Télécharge `VideUnDesertCheatMenu-v4.2.0.zip` depuis la page **[Releases](https://github.com/7c00bd/VideUnDesert-CheatMenu/releases)** et copie `VideUnDesertCheatMenu.dll` dans :
   ```text
   <Dossier du jeu>/BepInEx/plugins/VideUnDesertCheatMenu.dll
   ```
5. *(Recommandé)* Dans `BepInEx/config/BepInEx.cfg`, règle `UnityLogListening = false` sous `[Logging]`.
6. **Attention au chemin Windows** : vérifie qu'aucun dossier parent ne contient de point-virgule `;` (sinon Windows ignore `winhttp.dll` ; tu peux utiliser `Lancer_CheatMenu.bat` inclus dans l'archive).
7. Lance `VideUnDesert.exe` et appuie sur **`F1`** en jeu !

---

## 🧑‍💻 Compiler depuis les sources

**Prérequis :** [.NET 8 SDK](https://dotnet.microsoft.com/download)

1. Place la build du jeu (avec BepInEx 6 Unity.Mono installé) dans un dossier `vide-un-desert-windows/` à la racine du dépôt.
2. Lance la compilation :
   ```powershell
   dotnet build CheatMenuMod/VideUnDesertCheatMenu.csproj -c Release
   ```
3. La DLL compilée est automatiquement générée et copiée dans `vide-un-desert-windows/BepInEx/plugins/VideUnDesertCheatMenu.dll`.
