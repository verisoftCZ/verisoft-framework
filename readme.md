# Verisoft Framework

Lokální Demo používá Keycloak a Angular aplikaci Demo.Frontend.
Z kořene repozitáře spusťte:

```powershell
docker compose up --build
```

Otevřete http://localhost/demo/ (dokumentace komponent na http://localhost/). Účty `admin`, `editor` a `reader` mají pro
lokální vývoj heslo `Demo1234!`. Přihlášení probíhá přes Keycloak na
http://localhost:8080/realms/verisoft.

- [Lokální spuštění a ověření](docs/backend/04-Infrastruktura/Kontejnerizace-a-lokální-prostředí.md)
- [Autentizace a migrace na Keycloak](docs/backend/02-API/Autentizace-a-autorizace.md)
- [Servisní účty a offline ověřování](docs/backend/02-API/Servisni-ucty-a-offline-overovani.md)
- [Dokumentace frameworku](docs/readme.md)
