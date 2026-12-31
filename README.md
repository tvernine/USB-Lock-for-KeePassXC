# Verrou USB pour KeePassXC

Petite appli Windows qui verrouille [KeePassXC](https://keepassxc.org) dès que tu retires la clé USB choisie.

Projet non officiel, sans lien avec l'équipe de KeePassXC.

## Installation

1. Lance `VerrouUSB-installateur-x.y.z.exe`. Il s'installe pour ton compte, sans droits administrateur.
2. Branche ta clé USB, coche-la dans la liste, puis clique sur **Enregistrer**.
3. L'appli reste près de l'horloge : cadenas vert si la clé est branchée, gris sinon.

Pour changer de clé USB, relance l'appli depuis le menu Démarrer.

L'installateur n'est pas signé : Windows peut afficher un avertissement au premier lancement.

Il faut Windows 10 ou 11 avec .NET Framework 4.8.

## Fonctionnement

- La clé USB est reconnue par le numéro de série de son volume, même si sa lettre change. Si tu la formates, il faut la choisir à nouveau.
- Au retrait d'une clé cochée, l'appli lance `KeePassXC.exe --lock`. Avec plusieurs clés cochées et branchées, en retirer une seule suffit.
- Elle lit ensuite le titre de la fenêtre de KeePassXC pour savoir s'il est verrouillé. S'il l'était déjà, aucun message ; s'il reste ouvert, elle te prévient. Rebrancher la clé n'affiche rien.
- L'appli n'ouvre aucun fichier de la clé USB et n'utilise pas le réseau.
- Les réglages sont dans `%APPDATA%\VerrouUSB\reglages.json`.

## Limites

- **Fiche en cours de modification :** KeePassXC demande s'il faut abandonner les changements, et reste ouvert jusqu'à ta réponse.
- **État de KeePassXC :** reconnu en français et en anglais, pour l'onglet affiché seulement. Sinon, l'appli dit juste que l'ordre a été envoyé.
- **Instance unique :** cette option de KeePassXC doit rester activée (c'est le cas par défaut), sinon `--lock` n'a aucun effet.
- **Déverrouillage rapide (Windows Hello) :** s'il est activé, la base peut se rouvrir sans la clé USB.
- L'appli verrouille KeePassXC, elle ne remplace pas un fichier clé ni un mot de passe. Le numéro de série d'un volume peut être copié.
- Si l'appli est fermée, retirer la clé ne verrouille rien.

## Compiler

Avec le SDK .NET 8 et NSIS, sous Linux ou Windows :

```
dotnet test tests/VerrouUSB.Tests
dotnet build -c Release src/VerrouUSB
mkdir dist
makensis -DVERSION=0.2.0 installer/installateur.nsi
```

`tests/FauxKeePassXC` est un faux KeePassXC qui note les ordres reçus, pour essayer l'appli sans toucher à une vraie base.

## Licence

MIT, voir [LICENSE](LICENSE).
