# Gestionnaire des tâches 98

Un gestionnaire des tâches simple pour Windows, avec une interface au style Windows 98.

> **Projet en cours de développement.**
> ~~L'application comporte encore **BEAUCOUP de bugs**.~~

![Interface principale](docs/interface.png)

## Fonctionnalités

- Instance unique : relancer l'application remet la fenêtre déjà ouverte au premier plan.
- Liste des processus en cours : nom, PID, mémoire utilisée et priorité.
- Rafraîchissement automatique, vitesse réglable (Affichage > Vitesse de rafraîchissement : haute, normale, basse ou suspendue).
- Affichage > Arborescence des processus : chaque processus est rangé sous son parent, avec une indentation (les enfants sont triés par PID).
- Tri en cliquant sur l'en-tête d'une colonne (un second clic inverse l'ordre ; cliquer sur un en-tête quitte l'arborescence).
- Champ Rechercher de l'onglet Processus : filtre la liste sur le nom du processus au fil de la saisie, sans tenir compte des majuscules.
- Touche Suppr : terminer le processus sélectionné (avec confirmation).
- Menu contextuel au clic droit sur un processus :
  - terminer le processus (avec confirmation) ;
  - afficher le chemin d'accès de l'exécutable ;
  - ouvrir l'emplacement du fichier dans l'Explorateur ;
  - afficher les arguments de la ligne de commande ;
  - changer la priorité (Temps réel, Haute, Supérieure à la normale, Normale, Inférieure à la normale, Basse).

![Menu contextuel](docs/menu-contextuel.png)

- Barre de menus :
  - Fichier > Exécuter : lance un programme, un dossier ou un document, comme la fenêtre Exécuter de Windows 98 ;
  - Fichier > Relancer en administrateur : redémarre l'application avec les droits administrateur (confirmation UAC).
  - Options > Toujours visible : garde la fenêtre au premier plan ;
  - Aide > About me : version, numéro de build, lien vers le dépôt et version de Windows.

![Fenêtre About me](docs/about.png)

- Onglet Applications : uniquement les fenêtres ouvertes (comme la barre des tâches), avec leur icône et leur état
  (en cours d'exécution ou pas de réponse) ; double-clic pour basculer vers la fenêtre, clic droit pour basculer vers,
  fin de tâche (fermeture normale de la fenêtre) ou aller au processus.
- Onglet Services : nom, description, état et type de démarrage de chaque service Windows ;
  clic droit pour le démarrer, l'arrêter ou le redémarrer (droits administrateur nécessaires pour la plupart des services).
- Onglet Démarrage : programmes lancés au démarrage de Windows, lus dans les clés `Run` du registre (utilisateur, machine, 32 bits)
  et dans les dossiers Démarrage du menu Démarrer, avec leur état (activé ou désactivé dans Windows) ;
  clic droit pour ouvrir l'emplacement du fichier, afficher la commande complète ou activer / désactiver un programme
  (comme le Gestionnaire des tâches de Windows : l'entrée du registre ou le raccourci n'est ni déplacé ni supprimé,
  droits administrateur nécessaires pour les programmes de la machine).
- Barre d'état : nombre de processus, usage total du CPU et de la mémoire, modèle du processeur.

## Interface Windows 98

Toute l'interface est redessinée en XAML, sans bibliothèque externe : fenêtre et barre de titre personnalisées, boutons en relief,
barres de défilement en damier, en-têtes de colonnes, onglets, menus et boîtes de dialogue.

## Détails techniques

- **C# / WPF** sur **.NET 10**, Windows uniquement.
- Appels à l'API Windows (P/Invoke), car .NET ne donne pas accès à certaines informations des autres processus :
  - `QueryFullProcessImageName` pour le chemin de l'exécutable ;
  - `NtQueryInformationProcess` pour la ligne de commande ;
  - `GetPriorityClass` pour la priorité, avec un accès limité qui fonctionne aussi sur la plupart des processus protégés ;
  - `DwmSetWindowAttribute` pour désactiver les coins arrondis de Windows 11.

## TODO

- [ ] ~~Afficher l'usage du CPU de chaque processus~~
- [ ] ~~Afficher l'usage total du CPU et de la mémoire dans la barre d'état~~
- [ ] ~~Onglet Services : liste, état, démarrer / arrêter~~
- [ ] ~~Onglet Applications : uniquement les fenêtres ouvertes~~
- [ ] ~~Onglet Démarrage : programmes lancés au démarrage de Windows~~
- [ ] ~~Recherche / filtre par nom de processus~~
- [ ] ~~Arborescence des processus (parent / enfants)~~
- [ ] Terminer l'arborescence d'un processus
- [ ] Colonnes supplémentaires : threads, handles, utilisateur
- [ ] ~~Barre de menus (Fichier, Options, Affichage, Aide)~~
- [ ] ~~Touche Suppr pour terminer le processus sélectionné~~
- [ ] ~~Pouvoir relancer l'application en administrateur~~

## Compilation

Prérequis : Windows 10 ou 11 et le SDK .NET 10.

```
dotnet build
dotnet run
```

Ou ouvrir `GestionnaireDesTaches98.slnx` dans Visual Studio.

Certaines actions (terminer ou modifier un processus système, priorité « Temps réel ») nécessitent de lancer l'application en administrateur.

## Licence

Distribué sous licence MIT. Voir le fichier [LICENSE](LICENSE).
