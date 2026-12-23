# PopQuiz

PopQuiz est une application WPF .NET 8 qui reste dans la zone de notification Windows et affiche périodiquement une question à choix multiples. Le projet est configuré pour produire un exécutable autonome Windows x64 en fichier unique.

Pour le guide complet d'utilisation et la description du format des packs, consultez [INSTRUCTIONS.md](INSTRUCTIONS.md).

## Fonctionnement

- Aucun écran principal n'est ouvert au démarrage. Une petite fenêtre d'accueil indique que PopQuiz tourne près de l'horloge; « Compris » la ferme sans quitter l'application. L'icône PopQuiz personnalisée reste dans la zone de notification.
- Le minuteur utilise `DispatcherTimer` et se déclenche toutes les 10 minutes par défaut.
- La question est choisie aléatoirement sans reprendre immédiatement la question précédente, sauf si le pack ne contient qu'une seule question.
- La fenêtre est toujours au premier plan, sans bordure, avec un thème sombre. Elle apparaît en bas à droite par défaut; le menu permet de choisir le haut à droite.
- L'overlay utilise `ShowActivated="False"`, `WS_EX_NOACTIVATE` et le retour `MA_NOACTIVATE` sur `WM_MOUSEACTIVATE`. L'apparition ne demande donc pas l'activation de la fenêtre et n'envoie pas le focus au quiz. Les boutons restent cliquables si l'utilisateur choisit de les utiliser.
- Après une réponse, la bonne réponse apparaît en vert, une réponse incorrecte en rouge, puis la fenêtre se ferme après 1,5 seconde. « +5 min / Ignorer » ferme la question et reporte le prochain affichage de cinq minutes. « × » ferme seulement la question.
- L'intervalle et le coin d'affichage sont réglables dans le menu et conservés dans `%LocalAppData%\PopQuiz\settings.json`.

L'absence de vol de focus ne signifie pas que l'overlay peut s'afficher dans tous les modes graphiques : le plein écran exclusif peut le masquer. Les jeux avec anti-cheat peuvent bloquer ou déconseiller les fenêtres superposées; respecter les règles du jeu concerné.

## Format `.pquiz`

Un fichier `.pquiz` est du JSON UTF-8 standard portant une extension personnalisée. L'objet racine comporte `packName`, `version` et `questions`. Chaque question possède un `id` unique, une `category`, un `question`, de 2 à 4 chaînes dans `choices`, et un `correctIndex` qui est l'index de la bonne réponse, à partir de zéro.

Exemple (les commentaires sont expliqués ici et ne doivent pas être insérés dans le JSON, car JSON ne prend pas en charge les commentaires) :

```json
{
  "packName": "Réseaux",
  "version": "1.0",
  "questions": [
    {
      "id": "net-001",
      "category": "Réseau",
      "question": "Quel port est utilisé par défaut pour HTTPS ?",
      "choices": ["21", "53", "80", "443"],
      "correctIndex": 3
    }
  ]
}
```

`correctIndex: 3` désigne la quatrième valeur de `choices`. Les métadonnées, identifiants, catégories, énoncés et réponses doivent être non vides. Les identifiants doivent être distincts. Un fichier vide, mal formé ou invalide est refusé avec un message explicite ou une notification, sans arrêter l'application.

## Utilisation

Cliquez droit sur l'icône de la zone de notification pour afficher une question, mettre en pause ou reprendre le minuteur, charger un pack, ouvrir le fichier actif dans l'éditeur associé, recharger le pack, modifier l'intervalle ou choisir la position. Un double-clic sur l'icône affiche également une question.

L'import ouvre une fenêtre PopQuiz personnalisée : parcourez les dossiers dans le navigateur intégré ou déposez un `.json`/`.pquiz` dans la zone prévue. Le contenu est validé et le nom du pack ainsi que le nombre de questions sont affichés avant de confirmer le chargement. Les fichiers JSON standard sont acceptés même si leur extension n'est pas `.pquiz`.

Au premier lancement, PopQuiz utilise `default.pquiz` à côté de l'exécutable. Si le fichier est absent, il le crée; si le dossier n'est pas accessible en écriture, il le crée dans `%LocalAppData%\PopQuiz`. Un chemin `.pquiz` ou `.json` transmis en argument de ligne de commande est chargé en priorité, ce qui permet notamment « Ouvrir avec ».

## Compilation et publication

Prérequis : .NET 8 SDK et Windows (WPF n'est pas pris en charge comme application native sur les autres systèmes).

Depuis le dossier contenant `PopQuiz.csproj` :

```powershell
dotnet restore .\PopQuiz.csproj -r win-x64 --source https://api.nuget.org/v3/index.json
dotnet publish .\PopQuiz.csproj -c Release -r win-x64 --self-contained true /p:PublishSingleFile=true --no-restore
```

L'exécutable publié se trouve dans `bin\Release\net8.0-windows\win-x64\publish\PopQuiz.exe`. `default.pquiz` est copié dans le dossier publié; il peut être modifié ou remplacé par vos propres packs. Pour publier pour une autre architecture Windows, adaptez le runtime (`win-arm64` par exemple) dans la commande et dans `RuntimeIdentifier` du projet.

## Limites connues

- Les fenêtres superposées ne sont pas garanties en plein écran exclusif; le fenêtré sans bordure est le mode recommandé.
- Un jeu exécuté avec des privilèges plus élevés que PopQuiz peut empêcher l'affichage ou les clics dans l'overlay.
- Certains anti-cheats interdisent les overlays ou les considèrent comme suspects. PopQuiz ne s'injecte pas dans le jeu, mais il faut vérifier les conditions du jeu et de son anti-cheat.
- L'option « un seul fichier » est configurée pour `win-x64`; le fichier de données `.pquiz` reste externe afin de pouvoir être édité.