# Angular a Nx
## Purpose
Workspace aplikace a publikovaných knihoven.
## Ownership
src/Verisoft.Frontend/
## Local Contracts
Respektuj verze z package.json a lockfile. V konzumentovi ověř instalovanou verzi a jeho vlastní adaptéry. Před přímým použitím knihovny třetí strany zkontroluj sdílenou komponentu.
## Work Guidance
Spouštěj příkazy z adresáře src/Verisoft.Frontend. Zjisti cíle v project.json a závislosti přes `npx nx graph`. U veřejné změny zkontroluj export a použití v demo aplikaci.
## Verification
Použij `npm run lint`, `npm test` a `npm run build`. Pro změněné knihovny ověř vlastní Nx test target, pokud existuje. V prohlížeči zkontroluj chování, klávesnici, síťové požadavky a chybové stavy.
## Child DOX Index
- [Angular knihovny](src/libs/AGENTS.md)
