# Griffouille

Un petit animal qui remplace la flèche de la souris sous Windows : créateur de personnage, mode clair et sombre, et des réactions à ce que tu fais sur l'ordinateur.

**[Télécharger Griffouille pour Windows (zip)](https://github.com/xouuxi/griffouille/releases/latest/download/Griffouille-Windows.zip)** : extraire le zip, puis lancer `Griffouille.exe`.

Curieux ? Commencer par [Découvrir Griffouille](DECOUVRIR.md). Pour l'installer : [INSTALLATION.md](INSTALLATION.md).

Gratuit, sans compte et sans connexion Internet.

![Le créateur de personnage](docs/plus-clair.png)

## Fonctionnement

- Le chat suit le curseur : il marche, court, s'assoit, s'étire et s'endort quand tu ne bouges plus.
- Il réagit à la souris : une tape de patte au clic, il tire à deux pattes quand tu glisses, il roule avec la molette, il saute au double-clic.
- Il écrit avec toi : tant qu'une touche est enfoncée, il tape sur un petit clavier.
- Il suit les pages : un sablier pendant un chargement, et il est triste (et le dit dans une bulle) devant une erreur 404, 403 ou 500.
- Il joue : une pelote de laine apparaît sur l'écran, tu peux la lancer et il la pousse.
- Tout se règle depuis l'icône près de l'horloge, **Personnaliser…** :
  - `Mon personnage` : espèce, motif et couleurs du pelage, yeux, proportions, accessoires, contour. Un personnage se duplique et se supprime, y compris ceux d'origine.
  - `Réactions` : ce que le chat fait pour chaque événement.
  - `Réglages` : taille du chat, taille du point, opacité, bruitages, lancement au démarrage de Windows.
- `Ctrl + Alt + Shift + C` active ou coupe le chat depuis n'importe où.

La fenêtre prend la couleur d'accentuation de Windows et suit son mode clair ou sombre, ou celui qu'on choisit avec le soleil et la lune.

![Les réactions](docs/plus-reactions.png)

## Vie privée

- Aucune connexion réseau.
- Le programme demande à Windows si une touche est enfoncée, jamais laquelle, et ne garde rien de ce qui est tapé.
- Le titre de la fenêtre active est lu pour repérer un chargement ou une erreur, puis oublié.
- Les personnages et les réglages sont dans `%APPDATA%\Griffouille`.

## Sous le capot

### Technologies

| Partie | Technologies |
| --- | --- |
| Le chat à l'écran | C# (.NET Framework 4.8), Direct3D 11, HLSL, fenêtre transparente qui laisse passer les clics |
| Fenêtre de réglages | WPF qui héberge WebView2 (le moteur d'Edge, déjà dans Windows 11) |
| Interface | React 19, TypeScript, Vite, Tailwind CSS v4, Radix, Motion, Zustand, TanStack Query |
| Sélecteur de couleur | react-colorful et la pipette de Windows |

### Un chat dessiné par le code

Aucun modèle 3D n'est importé. Le corps, les pattes, les oreilles, la queue et les accessoires sont des capsules assemblées par du code (`Rig.cs`), puis dessinées par un shader (`cat.hlsl`). Les poses sont des positions d'articulations tirées par des ressorts (`Pose.cs`) : changer d'animation change la cible des ressorts et le mouvement se raccorde tout seul. Le clavier de l'animation « Écrit » est ajouté de la même façon :

```csharp
if (keyboard)
{
    Add(new V3(25, -14, 3.2f), 3.2f, new V3(25, 14, 3.2f), 3.2f, Part.white, 0);
    Add(new V3(36, -14, 3.2f), 3.2f, new V3(36, 14, 3.2f), 3.2f, Part.white, 0);
}
```

Le moteur accepte au plus 100 formes par personnage, ce qui limite le nombre de touches dessinées.

### Une page web dans une fenêtre Windows

Le chat reste dessiné par le programme Windows. La page ne fait que l'afficher et envoyer des ordres, par messages texte (`chrome.webview.postMessage`). L'image du chat passe par une mémoire partagée : le programme y écrit chaque image et la page la lit sans la copier ni la compresser.

| Avec une page web | Avec des fenêtres WPF |
| --- | --- |
| Animations, sélecteur de couleur et thème faciles à soigner | Chaque effet demande beaucoup de code |
| Des composants prêts (Radix, react-colorful) | Tout est à écrire |
| Modifications rapides | Modifications lentes |
| Un dossier `ui` et WebView2 en plus | Un seul fichier |
| Un peu plus de mémoire quand la fenêtre est ouverte | Très léger |

La fenêtre ne s'ouvre que quelques minutes : le poids compte peu, et le chat tourne comme avant une fois la fenêtre fermée.

### Taper sans lire le clavier

```csharp
for (int vk = 8; vk < 0xFF; vk++)
{
    if (EstModificateur(vk) || EstMedia(vk)) continue;
    if ((GetAsyncKeyState(vk) & 0x8001) != 0) return true;   // une touche est enfoncée
}
```

Les boutons de souris, Maj, Ctrl et Alt seuls et les touches de volume (qui le font miauler) sont ignorés. Tant qu'on écrit, le clavier compte comme une activité : le chat ne s'endort pas.

### Rester fluide

- Les images sont calées sur le rafraîchissement de l'écran (`DwmFlush`), et leur durée est lissée pour que le mouvement ne tremble pas.
- La lecture du titre des autres fenêtres se fait dans un fil séparé, pour ne jamais bloquer l'animation.
- Le chat ralentit son rythme quand il ne se passe rien.
- Dans la fenêtre, la zone de droite réserve la place de sa barre de défilement : rien ne bouge quand elle apparaît.

## Compiler

Il faut le SDK .NET 8 (ou plus récent) et Node.js 20 ou plus.

```powershell
cd webui
npm install
npm run build        # crée webui/dist

cd ..\windows
dotnet build -c Release -o ..\sortie
```

Le dossier `sortie` contient `Griffouille.exe` et le dossier `ui` : ils doivent rester ensemble.

Tests intégrés (ils ouvrent des fenêtres et prennent des captures) :

```powershell
& "..\sortie\Griffouille.exe" --logictest             # les comportements du chat
& "..\sortie\Griffouille.exe" --webtest ..\captures   # la fenêtre de réglages, comme à la main
& "..\sortie\Griffouille.exe" --screentest ..\captures  # le chat à l'écran, avec une souris simulée
```

## Personnalisation

| À modifier | Emplacement |
| --- | --- |
| Palettes de couleurs proposées | `webui/src/lib/data.ts` |
| Personnages de départ, accessoires | `windows/Style.cs` |
| Formes du chat et des accessoires | `windows/Rig.cs` |
| Animations | `windows/Pose.cs` |
| Phrases dites sur une erreur, mots reconnus dans le titre | `PageWatch` dans `windows/Bubble.cs` |
| Bruitages | `Sounds/` |

## Limites

- Windows seulement.
- Le programme n'est pas signé : Windows ou Defender peuvent le signaler (voir [INSTALLATION.md](INSTALLATION.md)).
- Une page en chargement ou en erreur est repérée par le titre de la fenêtre active : ça marche quand le navigateur affiche « 404 », « Not Found », « Page introuvable »…, pas avec une page d'erreur dont le titre est normal.
- La fenêtre de réglages a besoin de WebView2. Sans lui, le chat fonctionne mais la fenêtre ne s'ouvre pas.

<sub>Dérivé de [Cat Cursor](https://github.com/brocketdesign/cat-cursor) de brocketdesign.</sub>
