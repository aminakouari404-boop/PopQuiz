# Guide d'utilisation et format des packs PopQuiz

## Utiliser PopQuiz

PopQuiz fonctionne en arrière-plan depuis la zone de notification Windows.
L'icône près de l'horloge donne accès au menu qui permet d'afficher une
question immédiatement, de mettre en pause ou de reprendre le minuteur, de
charger un pack, de recharger le pack actif et de modifier la fréquence ou la
position des questions. Un double-clic sur l'icône affiche également une
question.

Par défaut, une question apparaît toutes les 10 minutes. PopQuiz choisit une
question au hasard et évite de répéter immédiatement la précédente lorsqu'il y
a plusieurs questions. Répondre affiche la bonne réponse; l'overlay se ferme
ensuite automatiquement. « +5 min / Ignorer » ferme la question et reporte
l'affichage suivant de cinq minutes. « × » ferme seulement la question.

Les réglages sont conservés dans
`%LocalAppData%\PopQuiz\settings.json`. Ce fichier est distinct d'un fichier de
questions : il contient les préférences de l'application, pas le contenu d'un
pack.

### Choisir ou charger un pack

Au premier lancement, PopQuiz cherche `default.pquiz` à côté de l'exécutable.
S'il n'existe pas, l'application crée un pack de démonstration. Si le dossier
de l'exécutable n'est pas accessible en écriture, ce pack est créé dans
`%LocalAppData%\PopQuiz`.

Pour charger un autre pack, utilisez l'option d'import du menu de l'icône, puis
parcourez les dossiers ou déposez un fichier dans la fenêtre d'import. Le pack
est vérifié avant son chargement; son nom, sa version et le nombre de questions
sont affichés. L'import ne modifie pas le fichier choisi. Un chemin de fichier
`.pquiz` ou `.json` passé en argument au démarrage peut aussi être utilisé pour
ouvrir directement ce pack.

L'option permettant d'ouvrir le pack actif dans l'éditeur associé ouvre le
fichier sur disque. Après modification, utilisez « Recharger le pack » pour
prendre en compte les changements.

## `.pquiz`, `.json` et `settings.json`

Un fichier `.pquiz` est un fichier texte JSON UTF-8. L'extension `.pquiz`
indique simplement qu'il s'agit d'un pack PopQuiz; elle ne désigne ni un format
binaire, ni un fichier compressé. Vous pouvez donc l'ouvrir et le modifier
avec un éditeur de texte.

Un fichier `.json` standard peut contenir exactement le même format de pack et
être importé de la même façon. L'extension ne change pas la structure des
données : `.pquiz` est l'extension prévue pour les packs, tandis que `.json`
est une extension générique acceptée par l'import et l'ouverture au démarrage.

À ne pas confondre avec `%LocalAppData%\PopQuiz\settings.json` : ce dernier
est créé et géré par PopQuiz pour mémoriser les préférences. Ce n'est pas un
pack de questions.

## Structure d'un pack

Le document doit être un objet JSON avec les propriétés suivantes :

| Propriété | Type | Règle |
| --- | --- | --- |
| `packName` | chaîne | Obligatoire et non vide; nom affiché dans l'import. |
| `version` | chaîne | Obligatoire et non vide; version déclarée du pack. |
| `questions` | tableau | Obligatoire et doit contenir au moins une question. |

Chaque élément de `questions` doit contenir :

| Propriété | Type | Règle |
| --- | --- | --- |
| `id` | chaîne | Obligatoire et unique dans ce pack. |
| `category` | chaîne | Obligatoire et non vide. |
| `question` | chaîne | Obligatoire et non vide; texte de la question. |
| `choices` | tableau de chaînes | De 2 à 4 réponses; aucune ne doit être vide. |
| `correctIndex` | entier | Index de la bonne réponse dans `choices`, à partir de zéro. |

Exemple complet :

```json
{
  "packName": "Réseaux",
  "version": "1.0",
  "questions": [
    {
      "id": "reseau-001",
      "category": "Réseau",
      "question": "Quel port est utilisé par défaut pour HTTPS ?",
      "choices": ["21", "53", "80", "443"],
      "correctIndex": 3
    }
  ]
}
```

Dans cet exemple, `correctIndex` vaut `3` : les index commencent à zéro, donc
la quatrième réponse (`443`) est la bonne. Si vous ajoutez, supprimez ou
réordonnez les réponses, vérifiez que cet index pointe toujours vers la bonne
réponse.

Les noms de propriétés sont écrits en camelCase comme dans l'exemple. Le JSON
doit être valide : n'ajoutez pas de commentaires, n'omettez pas de virgules
entre les propriétés et utilisez des guillemets doubles autour des noms et des
chaînes. Enregistrez le fichier en UTF-8 afin de préserver les accents et les
autres caractères.

## Validation et erreurs

Avant le chargement, PopQuiz vérifie que le JSON peut être lu, que les
métadonnées et le tableau de questions sont présents, que chaque question a
des champs requis, que les identifiants ne sont pas répétés, que chaque liste
de réponses contient de 2 à 4 textes non vides et que `correctIndex` désigne
une réponse existante.

Un fichier vide, un JSON mal formé ou un pack qui ne respecte pas ces règles
est refusé et un message indique le problème. Corrigez le fichier, puis
sélectionnez-le ou utilisez « Recharger le pack ».
