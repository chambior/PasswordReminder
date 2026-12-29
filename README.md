# PasswordReminder

Petite appli Windows qui fait retaper régulièrement une passphrase, pour ne pas l'oublier.

Elle vit dans la zone de notification. Quand c'est l'heure, une petite fenêtre demande la passphrase :

- elle ne prend pas le focus, ne passe pas au premier plan de force, et attend la fin d'un jeu ou d'une vidéo en plein écran ;
- la fermer la réduit seulement dans la barre des tâches : c'est la bonne passphrase qui la fait partir.

## Rythme

| Palier | Pour passer au suivant |
|---|---|
| Tous les jours | 7 réussites d'affilée |
| Toutes les semaines | 4 réussites d'affilée |
| Tous les mois | 3 réussites d'affilée |
| Tous les 3 mois | dernier palier |

Une ou deux erreurs sur un rappel ne comptent pas. À partir de 3, retour au palier précédent. Le tout premier rappel arrive 10 minutes après l'enregistrement.

## Ce qui est stocké

Un seul fichier, `%LOCALAPPDATA%\PasswordReminder\state.json` : les 2 premiers octets du SHA-256 de la passphrase, le palier, les réussites d'affilée, le nombre d'erreurs sur le rappel en cours, la date du prochain rappel et l'heure à partir de laquelle il peut apparaître (`reminderHour`, 9 par défaut ; à modifier appli fermée).

**Pourquoi 2 octets ?** C'est assez pour repérer une faute de frappe (1 chance sur 65 536 d'en laisser passer une), et ça ne révèle que 16 bits à qui volerait le fichier. Un hash complet permettrait de tester des passphrases hors ligne jusqu'à trouver la bonne.

La passphrase n'est jamais écrite ni journalisée, et l'appli n'utilise pas le réseau. Coller est désactivé. Les tampons sont effacés après chaque vérification, au mieux : Windows peut garder des copies internes du champ de saisie.

## Installer

Il faut le [SDK .NET 11](https://dotnet.microsoft.com/download). Depuis ce dossier, dans PowerShell :

```powershell
dotnet publish src -c Release -o "$env:LOCALAPPDATA\Programs\PasswordReminder"
& "$env:LOCALAPPDATA\Programs\PasswordReminder\PasswordReminder.exe"
```

Au premier lancement, l'appli demande la passphrase deux fois. Pour qu'elle démarre avec la session : clic droit sur l'icône, « Lancer à l'ouverture de session ».

En cas d'oubli ou de changement : clic droit, « Réenregistrer… ».

## Désinstaller

Clic droit sur l'icône : décocher « Lancer à l'ouverture de session », puis « Quitter ». Ensuite :

```powershell
Remove-Item -Recurse "$env:LOCALAPPDATA\Programs\PasswordReminder", "$env:LOCALAPPDATA\PasswordReminder"
```

## Développer

```powershell
dotnet run --project tests                                    # tests
dotnet run --project src -- --state-dir "$env:TEMP\pr-test"   # essai avec une fausse phrase, état à part
```
