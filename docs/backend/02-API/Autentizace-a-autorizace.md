# Autentizace a autorizace Demo API

Demo používá `Verisoft.Core.Keycloak`. Keycloak přihlašuje uživatele a vydává
access token; API ověřuje podpis, platnost, issuer a audience `demo-api`.
Frontend používá veřejného klienta `demo-frontend`, Authorization Code flow
s PKCE `S256`, bez klientského secretu. Heslo se zadává na stránce Keycloaku.
Do API patří access token v `Authorization: Bearer ...`, nikoli ID token.

## Konfigurace

```json
{
  "Keycloak": {
    "Authority": "http://localhost:8080/realms/verisoft",
    "MetadataAddress": "http://keycloak:8080/realms/verisoft/.well-known/openid-configuration",
    "Audience": "demo-api",
    "RequireHttpsMetadata": false
  }
}
```

`Authority` je veřejný issuer, shodný s `iss` v tokenu. `MetadataAddress`
umožňuje API v Compose stáhnout discovery přes interní DNS. Při spuštění API
na hostiteli použijte v metadata adrese `localhost:8080` místo `keycloak:8080`.
Interní DNS jméno nepatří do adresy přihlašování v prohlížeči.
HTTP adresy jsou určeny pro lokální vývoj; produkční konfigurace potřebuje HTTPS.
`RequireHttpsMetadata` má výchozí hodnotu `true`; pouze pro lokální HTTP
jej nastavte na `false`. Registrace v hostu používá
`services.AddVerisoftKeycloak(configuration)` z namespace
`Verisoft.Core.Keycloak.Extensions`.

## Role, oprávnění a identita

| Lokální účet | Privilegované realm role | Očekávané chování |
| --- | --- | --- |
| `admin` | `Admin` | Administrátorské operace v rozsahu controllerů |
| `editor` | `Demo_Edit` | Úpravy, bez oprávnění k mazání |
| `reader` | žádné z uvedených | Čtení klientů; bez přístupu k chráněným operacím uživatelů a dokumentů |

Všechny tři lokální účty mají heslo `Demo1234!`. Realm dále definuje roli
`Demo_Delete`. Role z `realm_access.roles` se mapují na role ASP.NET Core.
Zachovávají se kontroly `[Authorize]`, `[Authorize(Roles = ...)]` a
`[HasPermission(DemoApiPermissions.ReadClient)]` i oprávnění `UpdateClient`
a `DeleteClient`. Realm vydává claim `permission`: `ReadClient` všem třem
účtům, `UpdateClient` účtům `editor` a `admin`, `DeleteClient` pouze `admin`.
Tyto hodnoty používají permission policies klientského V1 controlleru.
Role a aplikační permissions nejsou totožné. Konkrétní povolené
operace vždy určuje endpoint, nikoli pouze skryté tlačítko ve frontendu.

Identita musí být dostupná přes `IUserContext` pro služby a audit: `sub`
identifikuje uživatele a mapuje se na `ClaimTypes.NameIdentifier`.
`preferred_username`, `given_name`, `family_name` a `email` se mapují na
odpovídající .NET claims jména, příjmení a e-mailu. Při zapnutém `SeedData`
obsahuje databáze účty s e-maily `admin@verisoft-demo.test`,
`editor@verisoft-demo.test` a `reader@verisoft-demo.test`, shodnými s realmem.
Chybějící či neplatný token znamená 401; přihlášený uživatel bez oprávnění
obdrží 403. Middleware `UseAuthentication()` předchází `UseAuthorization()`.

## Migrace ze starého Demo přihlášení

Demo již nevydává vlastní token přes `AuthController`, `ITokenService`,
`apiSecret` ani ukázkový endpoint `apikeytoken`. Klienti přejdou na Keycloak.
Registrace autentizace používá `Verisoft.Core.Keycloak`; nepřidávejte vedle
ní původní `AddVerisoftAuth` s lokálním symetrickým secretem.

U V2 `UserController` a `DocumentController` bylo odstraněno `[AllowAnonymous]`
a nahrazeno `[Authorize]`. Dřívější anonymní přístup tedy již nefunguje (401).
Zůstávají role na metodách: čtení včetně GET a stažení dokumentu vyžaduje
`Demo_Edit` nebo `Admin`, mazání `Demo_Delete` nebo `Admin`.
Účet `reader` zde obdrží 403 i při čtení; jeho `ReadClient` nezakládá
oprávnění číst uživatele a dokumenty.

Původní autentizační balíček zůstává dostupný ostatním konzumentům frameworku.
Migrace Demo není návodem na odstranění tohoto balíčku z celého řešení.
Azure Key Vault a jeho `AzureAd` přihlašovací konfigurace zůstávají samostatnou
infrastrukturou pro čtení tajemství, oddělenou od přihlášení uživatelů do Demo.

## Omezení

Lokální realm a známá hesla jsou vývojová data. Import při startu nemusí
přepsat již existující realm v uložených datech; při změně rolí a klientů
ověřte skutečnou konfiguraci Keycloaku. Viz [servisní účty a offline ověřování](Servisni-ucty-a-offline-overovani.md).

[Spuštění, obrazovky a kontrolní scénáře](../04-Infrastruktura/Kontejnerizace-a-lokální-prostředí.md)
