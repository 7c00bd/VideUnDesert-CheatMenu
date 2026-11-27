# Vide un Désert — Cheat Menu (BepInEx 6 Mono)

Mod menu complet en C# pour **Vide un Désert** (Unity 6 / Mono) basé sur **BepInEx 6 (Unity.Mono)**.

## Fonctionnalités principales

- **Économie & Shop** : Ajout/fixation de Sous et d'Éclats, remplissage/vente instantanée du sac, déblocage complet du shop, toutes les recherches, vitrine, commandes, cadeaux, niveaux & perks de Marcel.
- **Joueur & Freecam (`F2`)** : Vraie Freecam libre avec téléportation du joueur sur la caméra, Mode Vol / Noclip, batterie infinie, vitesse, saut, gravité, portée d'interaction, FOV, téléportations rapides.
- **Outils & Pelleteuse** : Boosters de rayon, débit, portée, zéro énergie, zéro cooldown, équipement direct de n'importe quel outil/conteneur, boost pelleteuse + cycle instantané (`0.03s`), bonus de stats permanents.
- **Usine & Ouvriers illimités** : Suppression de la limite d'ouvriers (`99 999`), embauche en masse, boost vitesse/capacité, slots de structures illimités (`9999`), placement partout sans restriction.
- **Monde & Temps** : Scarabées, météorites (aléatoires ou sur curseur), fièvre, trésors, contrôle complet du cycle jour/nuit et `TimeScale`.
- **Sable & Partie** : Ajout/retrait réel de grains de sable, foreuse laser (`F3`), ajout de dunes (`F4`), restauration à 100% du désert, nettoyage massif, reset complet / nouvelle partie.
- **Misc & Fun** :
  - **Caméra 3ème personne (`F5`)** façon Minecraft (1ère pers / 3e Dos / 3e Face) avec rotation haut/bas + avatar visible en Freecam et 3e personne.
  - **Changeur de modèle 3D** pour Marcel, les Ouvriers et le Joueur (*Tung Tung Sahur*, *Sonic*, *Among Us*, *Steve*, *Creeper*, *Statue Or* + support de fichiers `.obj` dans `BepInEx/plugins/models/`).
  - **Armes WTF** (clic gauche pour creuser) : *Bazooka Météorite*, *Laser Orbital*, *Pistolet Trou Noir*, *Lance-TNT*, *Batte Tung Tung*.
  - Dialogues custom sur Marcel et les ouvriers, *Big Head Mode*, *Mode Toupie*, *Ciel Disco RGB*, tailles géant/fourmi, pluie de météorites/cadeaux/scarabées, vente auto, mode trampoline.

---

## Raccourcis clavier

| Touche | Action |
|---|---|
| `F1` ou `Inser` | Ouvrir / Fermer le Cheat Menu |
| `F2` | Activer / Quitter la Freecam |
| `F3` | Tir de Foreuse Laser (creuse là où tu vises) |
| `F4` | Ajouter une dune de sable + grains là où tu vises |
| `F5` | Changer de vue caméra (1ère pers / 3e Dos / 3e Face) |

---

## Installation (pour les joueurs)

1. Télécharge **BepInEx 6 (Unity.Mono win-x64)** depuis [les builds officiels BepInEx](https://builds.bepinex.dev/projects/bepinex_be) et extrais-le dans le dossier du jeu (à côté de `VideUnDesert.exe`).
2. Télécharge `VideUnDesertCheatMenu.zip` depuis la section **Releases** de ce dépôt et place `VideUnDesertCheatMenu.dll` dans `BepInEx/plugins/`.
3. *(Important sur Windows)* : assure-toi que le chemin du dossier du jeu ne contient **aucun point-virgule (`;`)** (sinon utilise `Lancer_CheatMenu.bat` inclus dans la release).
4. Lance `VideUnDesert.exe` et appuie sur **`F1`** en jeu !

> Note : Ce dépôt contient uniquement le code source et la DLL du mod, sans aucun fichier du jeu original.

---

## Compiler depuis les sources

Prérequis : **.NET 8 SDK**.

1. Place les fichiers du jeu dans un dossier `vide-un-desert-windows/` à la racine (avec BepInEx 6 Unity.Mono installé dedans).
2. Compile en Release :
   ```powershell
   dotnet build CheatMenuMod/VideUnDesertCheatMenu.csproj -c Release
   ```
3. La DLL générée est automatiquement copiée dans `vide-un-desert-windows/BepInEx/plugins/VideUnDesertCheatMenu.dll`.
