# Tester LOOMA sur iPhone sans Mac

> **Gratuit, tout de suite : la version navigateur.** On peut jouer à LOOMA dans Safari, sans compte Apple et sans payer :
> voir [TEST_IPHONE_NAVIGATEUR.md](TEST_IPHONE_NAVIGATEUR.md). La suite de cette page concerne la **vraie app** iPhone (TestFlight), qui est payante.

Apple impose qu'une app iPhone soit compilée avec Xcode, qui ne tourne que sur Mac.
Sans Mac, on fait compiler le jeu **dans le cloud** par un Mac loué à la minute, puis on l'installe sur l'iPhone avec **TestFlight**.

## Ce qu'il faut

| Élément | Coût | Pourquoi |
|---|---|---|
| **Apple Developer Program** | 99 $/an | Obligatoire pour installer une app de test sur un iPhone (TestFlight) et publier sur l'App Store. |
| **Unity Build Automation** (recommandé) | 100 minutes Mac gratuites par mois, puis à la minute | Compile le projet iPhone dans le cloud. Fonctionne avec la licence Unity Personal. |
| Dépôt GitHub du projet | gratuit | Unity Build Automation récupère le code depuis GitHub. |
| L'app **TestFlight** sur l'iPhone | gratuit | Pour installer les versions de test. |

Sources : [prix Unity Build Automation](https://docs.unity.com/en-us/build-automation/pricing-and-usage),
[100 minutes Mac gratuites renouvelées chaque mois (réponse Unity, février 2026)](https://discussions.unity.com/t/is-mac-build-100-free-minutes-for-unity-build-after-q1-of-2026-every-month-or-only-once/1696004).

Alternative : **Codemagic** (service de build mobile). Son guide Unity indique qu'il faut une licence **Unity Plus ou Pro**
([source](https://docs.codemagic.io/yaml-quick-start/building-a-unity-app/)) : moins adapté tant qu'on est en Unity Personal.

## Étapes (une fois)

1. **S'inscrire à l'Apple Developer Program** (https://developer.apple.com/programs/) avec l'identifiant Apple de Stony AI.
   Compter 1 à 2 jours de validation (plus si inscription en tant qu'entreprise : numéro D-U-N-S).
2. **Créer l'app** dans App Store Connect avec l'identifiant `com.stonyai.looma`.
3. **Créer le certificat de signature sans Mac** :
   - sur Windows, générer une demande de certificat (CSR) avec OpenSSL (fourni avec Git pour Windows) ;
   - l'envoyer sur developer.apple.com → Certificates → **Apple Distribution** ;
   - convertir le certificat reçu en fichier **.p12** avec OpenSSL ;
   - créer un **profil de provisionnement** « App Store » pour `com.stonyai.looma` et le télécharger (.mobileprovision).
   Claude peut préparer les commandes exactes le moment venu.
4. **Unity Cloud** (https://cloud.unity.com) → DevOps → **Build Automation** → relier le dépôt GitHub `looma`.
5. Créer une **configuration iOS** : Unity 6.3 LTS, branche `main`, ajouter le `.p12`, son mot de passe et le profil `.mobileprovision`.
6. Lancer un build. Le fichier **.ipa** obtenu s'envoie sur App Store Connect (Build Automation peut le faire automatiquement),
   puis apparaît dans **TestFlight**.
7. Sur l'iPhone : installer **TestFlight**, accepter l'invitation, installer LOOMA.

## Ensuite, à chaque nouvelle version

On pousse le code sur GitHub → Build Automation compile → TestFlight propose la mise à jour sur l'iPhone.

## À savoir

- Chaque build iPhone consomme ~15 à 30 minutes Mac : les 100 minutes gratuites permettent ~4 builds par mois.
- Les contenus mis à jour par l'espace admin (serveur de contenu) n'auront pas besoin de nouveau build.

## Coût total, en résumé

| Étape | Coût |
|---|---|
| Version navigateur dans Safari | **0 €** |
| Apple Developer Program, obligatoire pour TestFlight et l'App Store | **99 $ par an** (environ 92 €) |
| Unity Build Automation (Mac dans le cloud) | 100 minutes gratuites par mois. Un build iPhone de LOOMA prend environ 20 à 40 minutes, donc 2 à 4 builds gratuits par mois. Au-delà, c'est facturé à la minute. |
| TestFlight, GitHub | 0 € |

Rien n'a été créé ni payé. Il faut l'accord d'Elie avant toute inscription.
