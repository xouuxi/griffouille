# Installer Cat Cursor Plus

Deux façons : le fichier zip (le plus simple) ou la compilation à partir du code (le plus sûr à vérifier).

## Avec le fichier zip

1. Va sur la page [Releases](../../releases) et télécharge `Cat-Cursor-Plus-Windows.zip`.
2. Clic droit sur le zip, **Extraire tout…**, et choisis un dossier que tu gardes, par exemple `Documents\Cat Cursor Plus`. Ne lance pas le programme depuis l'intérieur du zip.
3. Garde tous les fichiers ensemble dans ce dossier : `Cat Cursor.exe`, le dossier `ui`, le dossier `runtimes` et les fichiers `.dll`.
4. Double-clique sur `Cat Cursor.exe`. Le chat apparaît à côté de ta souris et une icône s'ajoute près de l'horloge.
5. Clique sur l'icône, puis **Personnaliser…** pour ouvrir la fenêtre de réglages.

Pour lancer le chat à chaque démarrage : Réglages, **Lancer au démarrage de Windows**.

### Ce qu'il faut

- Windows 10 ou 11.
- WebView2, qui est déjà dans Windows 11 et dans la plupart des Windows 10. S'il manque, la fenêtre de réglages se rabat sur une ancienne interface plus simple, et tu peux installer WebView2 depuis le site de Microsoft pour avoir la nouvelle.

### Si Windows bloque le fichier

L'application n'est pas signée numériquement (la signature est payante), donc elle n'a pas de réputation auprès de Windows.

- **Écran bleu « Windows a protégé votre ordinateur » (SmartScreen)** : c'est le message habituel pour un programme peu répandu. Tu peux voir les détails et choisir de l'exécuter si tu fais confiance à la source.
- **Defender qui met le fichier en quarantaine ou le signale comme virus** : ne force pas et ne l'exclus pas de l'analyse. Compile plutôt le programme toi-même (ci-dessous) : tu vois ainsi exactement ce qui tourne. Le code est entièrement dans ce dépôt, il n'utilise aucune connexion réseau, et il ne lit pas ce que tu tapes.

Tu peux aussi vérifier que le zip n'a pas été modifié : l'empreinte SHA-256 est indiquée sur la page de la release.

```powershell
Get-FileHash .\Cat-Cursor-Plus-Windows.zip -Algorithm SHA256
```

## Compiler soi-même

```powershell
winget install Microsoft.DotNet.SDK.8
winget install OpenJS.NodeJS.LTS
git clone https://github.com/xouuxi/cat-cursor-plus
cd cat-cursor-plus\webui
npm install
npm run build
cd ..\windows
dotnet build -c Release -o ..\sortie
..\sortie\"Cat Cursor.exe"
```

## Désinstaller

1. Clique sur l'icône près de l'horloge, puis **Quitter Cat Cursor**.
2. Si tu avais activé le lancement au démarrage, désactive-le d'abord dans Réglages.
3. Supprime le dossier du programme, et si tu veux aussi tes personnages et réglages : `%APPDATA%\Cat Cursor`.

Si la flèche de la souris reste un point après une fermeture brutale du programme, redémarre ta session Windows : les curseurs d'origine reviennent.
