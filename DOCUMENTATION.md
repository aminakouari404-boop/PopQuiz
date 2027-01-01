# PopQuiz - Documentation

## Utilisation quotidienne

PopQuiz reste dans la zone de notification Windows. Un clic droit sur l'icône permet d'afficher une question immédiatement, suspendre ou reprendre le minuteur, charger un pack, recharger le pack actif, modifier l'intervalle ou la position de la fenêtre. Un double-clic affiche aussi une question.

L'intervalle est réglable de 5 à 60 minutes. Les préférences sont enregistrées séparément dans `%LocalAppData%\PopQuiz\settings.json`. Ce fichier ne contient pas les questions.

Au premier lancement, l'application utilise `default.pquiz` à côté de l'exécutable. Un `.pquiz` ou `.json` passé en ligne de commande est prioritaire.

## Charger et réévaluer un pack

Utilisez **Charger un fichier .pquiz...** dans le menu de l'icône. La fenêtre de récapitulatif s'affiche après chaque chargement ou rechargement. Elle indique le nom, la version, le nombre de questions, le type déclaré, l'état du `.pcfg`, le profil résolu, les diagnostics et le mode actif.

Un `.pquiz` invalide n'est pas chargé. Un `.pcfg` invalide ou absent ne bloque jamais un `.pquiz` valide : PopQuiz revient au QCM pur.

## Format `.pquiz` / `.json`

```json
{
  "packName": "Allemand - Évaluation",
  "version": "1.0",
  "type": "Langues",
  "questions": [
    {
      "id": "de-p1-009",
      "category": "Page 1 - Wortschatz",
      "question": "Comment dit-on « tout en haut » en allemand ?",
      "choices": ["ganz unten", "ganz oben", "im Vordergrund", "nach hinten"],
      "correctIndex": 1,
      "reverse": {
        "question": "Que signifie « ganz oben » ?",
        "choices": ["tout en bas", "tout en haut", "au premier plan", "en arrière"],
        "correctIndex": 1
      }
    }
  ]
}
```

`packName`, `version` et `questions` sont obligatoires. Chaque question doit avoir un `id` unique, une `category`, un `question`, de 2 à 4 choix non vides et un `correctIndex` valide. `type` est facultatif. `reverse` est facultatif et reprend un énoncé, des choix et un index correct inversés.

## Catalogue `.pcfg`

Placez `default.pcfg` à côté de l'exécutable ou dans `%LocalAppData%\PopQuiz\`. Le champ racine `type` du pack est recherché dans `profiles`.

```json
{
  "version": "1.0",
  "profiles": {
    "Maths": {
      "answerMode": "mcq_only",
      "directionMode": "forward_only",
      "scheduler": {
        "mode": "weighted_coverage",
        "coveragePenalty": 0.5,
        "resetOnComplete": true
      }
    },
    "Langues": {
      "answerMode": "adaptive_writing",
      "writingStreakThreshold": 3,
      "resetStreakOnWrong": true,
      "typoTolerance": {
        "enabled": true,
        "mode": "adaptive_by_length",
        "algorithm": "damerau_levenshtein",
        "ignoreAccents": true,
        "caseInsensitive": true,
        "germanFoldings": true,
        "brackets": [
          { "maxLength": 3, "maxEdits": 0 },
          { "maxLength": 8, "maxEdits": 1 },
          { "maxLength": 14, "maxEdits": 2 },
          { "maxLength": null, "maxEdits": 3 }
        ],
        "showCorrectionOnTypo": true
      },
      "directionMode": "bidirectional",
      "scheduler": {
        "mode": "weighted_coverage_with_transitions",
        "coveragePenalty": 0.5,
        "transitionBoost": 0.2,
        "transitionCap": 0.5,
        "resetOnComplete": true
      }
    }
  }
}
```

Les modes de réponse sont `mcq_only`, `adaptive_writing` et `writing_only`. Après trois bonnes réponses consécutives en mode adaptatif, une question peut passer en saisie écrite. Une erreur remet le streak à zéro si `resetStreakOnWrong` vaut `true`.

La tolérance utilise Damerau-Levenshtein : une inversion voisine, comme « oebn » pour « oben », compte comme une faute. Les accents, la casse, les espaces périphériques et les doublesments allemands peuvent être normalisés. Les paliers `brackets` définissent le nombre maximal de fautes selon la longueur.

Le mode bidirectionnel utilise d'abord `reverse`. Sans bloc `reverse`, l'inversion automatique peut être activée dans l'éditeur. Les distracteurs sont dédupliqués et insuffisants basculent automatiquement en saisie écrite ou désactivent l'inversion. Un identifiant de question n'est jamais posé deux fois à la suite.

Le planificateur réduit le poids des questions déjà vues. Les transitions déjà observées peuvent recevoir un bonus plafonné, sans priver la couverture prioritaire.

## Créateur graphique de `.pcfg`

Dans le menu de l'icône, choisissez **Créer / éditer un fichier .pcfg...**. Sélectionnez un preset, ajoutez, renommez, dupliquez ou supprimez des profils, puis configurez les contrôles. L'aperçu JSON se met à jour et indique les erreurs. **Enregistrer...** écrit un fichier UTF-8 et propose son rechargement dans le pack actif.

**Ouvrir un fichier .pcfg...** charge directement un catalogue existant.

## Exemple pack bidirectionnel

```json
{
  "packName": "Aliments",
  "version": "1.0",
  "type": "Langues",
  "questions": [{
    "id": "food-001",
    "category": "Alimentation",
    "question": "bâtiment",
    "choices": ["Gebäude", "Haus", "Immobilie", "Bau"],
    "correctIndex": 0,
    "reverse": {
      "question": "Que signifie « Gebäude » ?",
      "choices": ["bâtiment", "immeuble", "maison", "construction"],
      "correctIndex": 0
    }
  }]
}
```

## Persistance

Le streak, les compteurs de passage et la matrice de transitions sont sauvegardés sous `%LocalAppData%\PopQuiz\` avec une clé basée sur le nom, la version et les identifiants du pack. Ils ne modifient jamais le fichier `.pquiz`.
