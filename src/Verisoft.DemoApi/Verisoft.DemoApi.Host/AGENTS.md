# HTTP a DI
## Purpose
Verzované endpointy, autentizace, oprávnění a sestavení aplikace.
## Ownership
src/Verisoft.DemoApi/Verisoft.DemoApi.Host/
## Local Contracts
Udržuj kontrolu přístupu na hranici API. Ověř konkrétní oprávnění akce a omezení dat uživatele. Nepřebírej identitu volajícího z těla požadavku. Zachovej směrování a deklarované odpovědi.
## Work Guidance
Porovnej [V1](Controllers/V1/ClientController.cs) a [V2](Controllers/V2/ClientController.cs). Registrace viz [InstallExtensions](InstallExtensions/InstallExtensions.cs), například TryAddScoped<IClientRepository, ClientRepository>(). Zkontroluj životnost všech závislostí.
## Verification
Otestuj povolené volání, chybějící přihlášení, nedostatečná oprávnění, chybu validace a kompatibilitu starší verze. Ověř skutečné sestavení grafu služeb.
## Child DOX Index
