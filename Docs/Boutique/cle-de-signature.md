# Créer ta clé de signature, puis le fichier pour Google

La clé prouve à Google que les mises à jour viennent bien de toi. Tu la crées **une seule fois**, et tu t'en sers à chaque envoi.

## Avant de commencer : 3 règles
- **Le mot de passe est à toi.** Ne le donne à personne, ne l'écris ni à Claude, ni dans le projet, ni sur Discord. Range-le dans un gestionnaire de mots de passe ou sur papier.
- **La clé ne va jamais dans le dossier du jeu**, car il est public sur GitHub. Range-la par exemple dans `Documents\Cles`.
- **Fais une copie** de la clé sur une clé USB ou dans un espace privé.

## 1. Créer la clé (une seule fois)
1. Dans Unity : **Edit > Project Settings > Player**, puis l'onglet avec le logo **Android**.
2. Ouvre **Publishing Settings**, puis clique sur **Keystore Manager…**
3. **Keystore… > Create New > Anywhere…** Choisis `Documents\Cles` et le nom `supernova`.
4. En haut, tape un mot de passe dans **Password** et **Confirm password**.
5. Dans **New Key Values** :
   - **Alias** : `supernova`
   - **Password** et **Confirm password** : un mot de passe, le même ou un autre
   - **Validity (years)** : laisse 50
   - **First and Last Name** : `Xylomes`. Le reste peut rester vide.
6. Clique sur **Add Key** en bas.
7. Unity demande s'il doit utiliser cette clé pour le projet : réponds **Yes**.

## 2. Fabriquer le fichier (à chaque envoi)
1. Vérifie dans **Publishing Settings** que **Custom Keystore** est coché, que ta clé est choisie et que les 2 mots de passe sont tapés. Il faut le refaire à chaque fois : la case se décoche toute seule après la fabrication (voir plus bas).
2. Menu **Supernova TCG > Fabriquer le fichier Google Play (AAB)**.
3. Attends quelques minutes. Si Unity demande d'enregistrer la scène, réponds, sinon il reste bloqué.
4. Le dossier s'ouvre : le fichier est `Builds/GooglePlay/SupernovaTCG_v1.xx.aab`. C'est lui qu'on envoie sur Google Play.

Ce fichier ne s'installe pas directement sur un téléphone. Pour ça, il y a l'APK.

## Bon à savoir
- **Un envoi = une nouvelle version.** Google refuse un numéro déjà envoyé. Le numéro vient de la version du jeu (1.21 donne 1021), donc il faut passer à 1.22 avant l'envoi suivant.
- **Pourquoi la case se décoche :** si elle restait cochée, les APK normales seraient signées avec ta vraie clé et ne s'installeraient plus par-dessus ton jeu actuel.
- **Clé ou mot de passe perdu :** ce n'est pas la fin. Ta clé sert seulement à envoyer ; Google garde celle qui signe le jeu pour les joueurs. Tu peux [demander une nouvelle clé d'envoi](https://support.google.com/googleplay/android-developer/answer/9842756) dans la Play Console.
- **Le jeu installé depuis Google Play ne remplace pas l'APK publique** envoyée par WhatsApp : la signature est différente. Il faudra désinstaller l'APK, donc **garde d'abord ton code de sauvegarde** (Réglages, « Sauvegarder ma partie »).
