# Cat Cursor Plus

Un petit animal qui remplace la flèche de la souris sous Windows, avec un créateur de personnage façon Sims, un mode clair et sombre, et des réactions à ce que tu fais : il écrit quand tu tapes, dort quand tu t'arrêtes, attend quand une page charge et se désole devant une erreur 404.

Projet dérivé de [Cat Cursor](https://github.com/brocketdesign/cat-cursor) de brocketdesign. Le moteur du chat, les sons et la version Mac viennent du projet d'origine (voir [README.original.md](README.original.md)). Ici : la version Windows, avec une nouvelle interface et de nouveaux comportements.

![Le créateur de personnage, en clair](docs/plus-clair.png)

**Installer sans compiler : [INSTALLATION.md](INSTALLATION.md)**

## Fonctionnement

- **Il te suit** : marche, court, s'assoit, s'étire et s'endort après un moment sans bouger.
- **Il réagit à la souris** : une tape de patte au clic, il tire à deux pattes quand tu glisses, il roule avec la molette, il saute au double-clic et il a le tournis si tu secoues fort.
- **Il écrit avec toi** : quand une touche est enfoncée, il tape sur un petit clavier. Il ne dort pas tant que tu écris.
- **Il suit les pages** : si le titre de la fenêtre active ressemble à une page en chargement, un sablier apparaît ; une erreur 404, 403 ou 500 le rend triste et il le dit dans une bulle.
- **Un créateur de personnage** : espèce (chat, renard, lapin, ours, chien, image ou emoji), motif et couleurs du pelage, yeux, proportions, accessoires (collier, nœud, bonnet, couronne, lunettes), contour. Chaque personnage se duplique et se supprime, y compris ceux d'origine.
- **Tout se règle dans la fenêtre** : réactions, taille du chat, taille du point, bruitages, lancement au démarrage de Windows. La couleur d'accentuation de la fenêtre suit celle de Windows.

![Le créateur en mode sombre](docs/plus-sombre.png)

Raccourci : `Ctrl + Alt + Shift + C` active ou coupe le chat depuis n'importe où. L'icône près de l'horloge ouvre le menu.

### Vie privée

Rien n'est envoyé sur Internet et le programme n'a aucun accès réseau. Il regarde seulement si une touche est enfoncée en ce moment, jamais laquelle, et ne garde rien. Le titre de la fenêtre active est lu pour repérer un chargement ou une erreur, puis oublié. Les réglages et les personnages sont dans `%APPDATA%\Cat Cursor`.

## Sous le capot

### Technologies

| Partie | Technologies |
| --- | --- |
| Le chat à l'écran | C# (.NET Framework 4.8), Direct3D 11 et HLSL, fenêtre transparente qui laisse passer les clics |
| Fenêtre de réglages | WPF qui héberge WebView2 (le moteur d'Edge, déjà présent dans Windows 11) |
| Interface | React 19, TypeScript, Vite, Tailwind CSS v4, Radix, Motion, Zustand, TanStack Query |
| Sélecteur de couleur | react-colorful, pipette de Windows |

### Un chat dessiné par le code

Aucun modèle 3D n'est importé. Le corps, les pattes, les oreilles, la queue et les accessoires sont des capsules assemblées par du code (`Rig.cs`), puis dessinées par un shader (`cat.hlsl`). Les poses sont des positions d'articulations tirées par des ressorts (`Pose.cs`) : changer d'animation change la cible des ressorts, et le mouvement se raccorde tout seul. Le clavier de l'animation « Écrit » est ajouté de la même façon :

```csharp
if (keyboard)
{
    Add(new V3(25, -14, 3.2f), 3.2f, new V3(25, 14, 3.2f), 3.2f, Part.white, 0);
    Add(new V3(36, -14, 3.2f), 3.2f, new V3(36, 14, 3.2f), 3.2f, Part.white, 0);
}
```

Le moteur accepte au plus 100 formes par personnage, ce qui limite le nombre de touches dessinées.

### Une interface web dans une fenêtre Windows

Le chat reste dessiné par le programme Windows, l'interface web ne fait que l'afficher et envoyer des ordres. Les deux se parlent par messages texte (`chrome.webview.postMessage`). L'aperçu du personnage passe par une mémoire partagée : le programme y écrit chaque image, la page la lit sans la copier ni la compresser.

### Taper sans lire le clavier

Le programme demande à Windows si une touche est enfoncée, sans jamais regarder laquelle ni garder ce qui est tapé. Les boutons de souris, Maj/Ctrl/Alt seuls et les touches de volume sont ignorés.

```csharp
for (int vk = 8; vk < 0xFF; vk++)
{
    if (EstSouris(vk) || EstModificateur(vk) || EstMedia(vk)) continue;
    if ((GetAsyncKeyState(vk) & 0x8001) != 0) return true;   // une touche est enfoncée
}
```

### Rester fluide

- Les images sont calées sur le rafraîchissement de l'écran (`DwmFlush`), et leur durée est lissée.
- La lecture du titre des autres fenêtres se fait dans un fil séparé, pour ne jamais bloquer l'animation.
- Le chat ralentit son rythme quand il ne se passe rien.

## Compiler soi-même

Il faut le SDK .NET 8 (ou plus récent) et Node.js 20 ou plus.

```powershell
cd webui
npm install
npm run build        # crée webui/dist

cd ..\windows
dotnet build -c Release -o ..\sortie
```

Le dossier `sortie` contient `Cat Cursor.exe` et le dossier `ui` : ils doivent rester ensemble.

Tests intégrés (ils ouvrent des fenêtres et prennent des captures) :

```powershell
& ".\sortie\Cat Cursor.exe" --logictest          # comportements du chat
& ".\sortie\Cat Cursor.exe" --webtest .\captures  # la fenêtre de réglages, comme à la main
```

## Limites

- Cette version part du projet d'origine tel qu'il était au commit `6c4a85c`. Ce qu'il a ajouté ensuite côté Windows (langues, jouets) n'est pas repris ici.
- Windows seulement pour cette version (la version Mac est celle du projet d'origine).
- L'application n'est pas signée : Windows ou Defender peuvent la signaler. Voir [INSTALLATION.md](INSTALLATION.md).
- Détecter une page en chargement ou une erreur se fait par le titre de la fenêtre : ça marche avec les navigateurs qui l'affichent (« 404 », « Not Found », « Page introuvable »…), pas avec une page d'erreur dont le titre est normal.
