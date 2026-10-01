# 1. Présentation du jeu

**Titre :**  
**Genre :** Plateforme, Combat  
**Plateforme :** PC (Desktop)  
**Public cible :** Tout public  
**Pitch (1-2 phrases) :** Jeu de combat 2D sur plateforme

# 2. Concept et objectif

**Objectif du joueur :** Être le premier à 3 victoires  
**Condition de défaite :** Pas trois victoires  
**Ambiance / ton :** [Joyeux, sombre, humoristique, etc.]

# 3. Gameplay

**Boucle de jeu principale :** Les 4 joueurs spawn dans un des 3 biomes et doivent se combattre avec leurs attaques spécifiques à leur personnage, dans un jeu de plateforme afin de remporter la manche. Il y’aura également un événement qui permettra d’acquérir à chaque manche un item spécial donnant un avantage à celui qui l'acquiert.

**Mécaniques principales :**

- Déplacement de translation
- Sauter
- S’accroupir
- Attaquer
  - Attaquer vers le haut/bas/gauche/droite
  - Attaque spéciale
  - Attaque ultime (après un certain nombre de dégâts infligés)
  - Lancer des projectiles
- Bloquer des attaques
- Accomplir un défi/évènement permettant d’avoir un power up
- Différent biomes

**Progression :** N/A

# 4. Contrôles

| Action | Touche |
| --- | --- |
| Se déplacer | [Flèches / WASD] |
| Sauter | [Espace] |
| Attaque de base | [J] |
| Attaque spéciale | [K] |
| Utiliser item | [Q] |
| Esquiver | [Shift] |
| Bloquer | [L] |
| Pause | [Échap] |

# 5. Personnages

**Joueur(s) :**

- **Nom :** ADLANE
  - **Description :** [À voir]

- **Nom :** ANTHONY
  - **Description :** [À voir]

- **Nom :** ALPHA
  - **Description :** [À voir]

- **Nom :** SARAH
  - **Description :** [À voir]

# 6. Niveaux

**Nombre de niveaux prévus :** [Par exemple : 3]

- **Niveau 1 :** Le niveau reste le même, mais on accède à différente zones du niveau.

# 7. Interface (UI)

- **Menu principal :** [Jouer, Options, Quitter]
- **HUD en jeu :** [Vies, score/classement, timer, cooldown d’attaques / bloquer / esquiver, etc.]
- **Écran de fin :** [Victoire / Défaite, bouton Rejouer, bouton Quitter]

# 8. Direction artistique et son

**Style visuel :** Pixel art  
**Ressources graphiques :** Faites maison / assets gratuits (Unity Asset Store, itch.io, [Kenney.nl](http://kenney.nl))

**Musique et effets sonores :** Ambiance voulue et source des sons

# 9. Aspects techniques (Unity)

**Scènes prévues :** [MainMenu, Biome1, Biome2, Biome3, GameOver]

**Scripts principaux :**

- `PlayerController` : [déplacements, saut]
- `GameManager` : [score, vies, changement de scène]
- [Autre script]

**Outils / packages :** [Tilemap, Cinemachine, TextMeshPro, etc.]

# 10. Répartition des tâches

| Membre | Rôle / tâches |
| --- | --- |
| [Nom] | [Programmation joueur] |
| [Nom] | [Level design] |
| [Nom] | [Art / UI] |

# 11. Échéancier

| Étape | Date cible |
| --- | --- |
| Prototype jouable (mouvement + 1 niveau + 1 personnage + Attaque de base/spéciale) | [18 octobre] |
| Tous les niveaux + ennemis | [À determiner] |
| UI, sons, polish | [À determiner] |
| Version finale | [20 décembre (disponible sur steam)] |
