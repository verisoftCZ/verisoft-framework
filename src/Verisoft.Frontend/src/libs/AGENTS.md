# Angular knihovny
## Purpose
Sdílené kontrakty UI, implementace a demo.
## Ownership
src/Verisoft.Frontend/src/libs/
## Local Contracts
Společné chování udržuj v ui-core, specifika rendereru v ui-primeng nebo ui-govcz. Nezaváděj zpětnou závislost na demo aplikaci. Používej veřejné exporty knihoven.
## Work Guidance
Porovnej [veřejné API](ui-core/src/index.ts), odpovídající adaptér a použití v demo/documentation. Při změnách formulářů prověř hodnotu, disabled, touched a validaci. U událostí ověř přenos až do nadřazené komponenty.
## Verification
Otestuj skutečný adaptér v prohlížeči. Ověř počet událostí a API volání při změně i zrušení, zachování hodnoty 0 a vykreslení prázdného stavu.
## Child DOX Index
