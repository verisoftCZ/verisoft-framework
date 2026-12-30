# API Contracts
## Purpose
Vstupy, výstupy a filtry veřejného API.
## Ownership
src/Verisoft.DemoApi/Verisoft.DemoApi.Contracts/
## Local Contracts
Zachovej serializované názvy, typy, povinnost polí a význam null. Nevracej EF entity ani interní auditní údaje bez výslovného kontraktu.
## Work Guidance
Porovnej Models/Client a Filters s mapováním v Application a výsledkem ve verzovaném controlleru. Rozliš vynechanou hodnotu, null a nulu.
## Verification
Ověř serializaci vzorového požadavku i odpovědi, kompatibilitu klienta a publikované API schéma.
## Child DOX Index
