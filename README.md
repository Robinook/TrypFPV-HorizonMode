# Tryp Horizon Mode : mod BepInEx pour TRYP FPV

Ce mod ajoute le **mode Horizon de Betaflight** au simulateur TRYP FPV :

- Manches au centre, le drone revient à plat. Si tu pousses un peu le manche, il prend une inclinaison proportionnelle (comme en Angle).
- Plus tu pousses le manche, moins l'auto-level agit. Au-delà de 75 % de débattement, il est coupé et tu as l'acro pur : flips et rolls possibles.
- Pendant un flip (au-delà de 135° d'inclinaison), le mod n'intervient pas.
- Les rates acro réglés dans le jeu restent inchangés. Le mod ne fait que corriger l'attitude à chaque pas de physique.

La radio est lue **directement par Windows** (joystick USB). Le mod ne dépend donc pas du système d'input du jeu.

---

## 1. Savoir quel BepInEx installer

Ouvre le dossier du jeu (Steam → clic droit TRYP FPV → Gérer → Parcourir les fichiers locaux) :

| Ce que tu vois | Type de build | BepInEx à installer |
|---|---|---|
| `TRYP FPV_Data\Managed\Assembly-CSharp.dll` | **Mono** | BepInEx **5.4.x** win x64 |
| `GameAssembly.dll` à la racine | **IL2CPP** | BepInEx **6 Bleeding Edge**, version *Unity.IL2CPP-win-x64* |

Décompresse BepInEx à la racine du jeu, à côté du `.exe`. Lance ensuite le jeu une fois puis ferme-le : les dossiers `BepInEx\plugins`, `config` (et `interop` pour IL2CPP) sont alors créés.

## 2. Compiler (VS Code + .NET SDK 8)

1. Installe le [.NET SDK 8](https://dotnet.microsoft.com/download) et l'extension C# de VS Code.
2. Si le jeu n'est pas dans le dossier Steam par défaut, corrige `<GameDir>` dans `TrypHorizon.csproj`.
3. Dans le terminal de VS Code, à la racine du projet :

```powershell
# Jeu Mono
dotnet build -c Release

# Jeu IL2CPP
dotnet build -c Release -p:Backend=IL2CPP
```

La DLL est copiée automatiquement dans `BepInEx\plugins\TrypHorizon\`.

## 3. Régler la radio (RadioMaster en mode joystick USB)

1. Branche la radio en **USB Joystick (HID)**.
2. En jeu, appuie sur **F8** pour ouvrir l'overlay de debug.
3. Bouge le manche de roll, repère quel axe réagit, puis fais pareil pour le pitch.
4. Vérifie dans l'overlay que **manche à droite donne un roll positif** et que **manche vers l'avant donne un pitch positif**. Sinon, change `InvertRoll` / `InvertPitch`.
5. Ferme le jeu et édite `BepInEx\config\fr.robinood.tryphorizon.cfg`. Un exemple commenté est fourni dans [`config/`](config/fr.robinood.tryphorizon.cfg).

Avec EdgeTX en ordre AETR, la configuration habituelle est roll = axe 0 (X) et pitch = axe 1 (Y). L'overlay sert à le confirmer.

### Activer Horizon

- **Touche `H`** : active ou coupe le mode.
- **Inter AUX de la radio** (comme dans l'onglet Modes de Betaflight) : mets `AuxAxis` sur l'axe de l'inter, visible dans l'overlay, et `AuxThreshold = 0.3`. Exemple : inter 3 positions avec Horizon en position haute.
- **Bouton** : renseigne `AuxButton` avec son numéro.

Le mot **HORIZON** s'affiche en vert en haut de l'écran quand le mode est actif.

## 4. Réglages (équivalents Betaflight)

| Clé | Défaut | Équivalent BF | Effet |
|---|---|---|---|
| `LevelStrength` | 6 | horizon_level_strength | Force de remise à plat (°/s par degré). 4 = doux, 10 = sec. |
| `AngleLimit` | 55 | angle_limit | Inclinaison visée à plein manche, partie auto-level. |
| `LimitSticks` | 0.75 | horizon_limit_sticks | Débattement à partir duquel l'auto-level est coupé. |
| `LimitDegrees` | 135 | horizon_limit_degrees | Inclinaison au-delà de laquelle on laisse finir le flip. |
| `TransitionMs` | 60 | horizon_delay_ms | Lissage du retour de l'auto-level après un flip. |
| `MaxCorrectionRate` | 400 | — | Vitesse max de la correction. |

## 5. Si le drone n'est pas trouvé

L'overlay affiche « Drone : non trouvé » quand la détection automatique échoue. Celle-ci cherche le Rigidbody parent de la caméra FPV.

Dans ce cas :

1. Installe **UnityExplorer** (la version qui correspond à ton BepInEx).
2. En vol, cherche dans la hiérarchie l'objet qui porte le `Rigidbody` du drone.
3. Mets son nom exact dans `DroneObjectName`.

Le log `BepInEx\LogOutput.log` indique quel objet a été détecté.

## Linux / Steam Deck (Proton)

TRYP FPV tourne sous Linux via Proton : c'est la version Windows du jeu, donc le mod Windows fonctionne tel quel (Wine fournit `winmm.dll` et `user32.dll`).

1. **BepInEx** : prends la version **Windows x64**, pas la version Linux, et décompresse-la à côté du `.exe`.
2. **Options de lancement Steam** du jeu :
   ```
   WINEDLLOVERRIDES="winhttp=n,b" %command%
   ```
3. **Steam Input** : désactive-le pour la radio (propriétés du jeu → Contrôleur), sinon elle risque de ne pas être vue comme joystick.
4. **Compiler sous Linux** : installe le .NET SDK 8 (`sudo apt install dotnet-sdk-8.0`, ou `dotnet-sdk` sur Arch/SteamOS via le gestionnaire de paquets), puis :
   ```bash
   dotnet build -c Release
   # si le jeu est ailleurs (autre bibliothèque Steam, Flatpak...) :
   dotnet build -c Release -p:GameDir="$HOME/.var/app/com.valvesoftware.Steam/data/Steam/steamapps/common/TRYP FPV"
   ```
   La DLL est copiée automatiquement dans `BepInEx/plugins/TrypHorizon/`.
5. En vol, **F8** pour vérifier que la radio est détectée.

## ⚠️ Mode RACE / classement

Le mode Horizon facilite le pilotage. Coupe le mod (`Enabled = false`) avant de faire des temps qui partent dans le classement mondial.

## Licence

MIT. Voir [LICENSE](LICENSE). Mod non officiel, sans lien avec les développeurs de TRYP FPV.
