# Servisní účty a offline ověřování

Lidé se nadále přihlašují veřejným klientem `demo-frontend` přes Authorization
Code s PKCE S256. Integrace bez uživatele používá samostatného klienta
`demo-import-service`: grant `client_credentials` a autentizaci `private_key_jwt`
s podpisem RS256. Klientský secret se nepoužívá. Oba druhy access tokenů
ověřuje stejné API; pravidla rolí a permissions zůstávají na endpointech.

## Dva režimy ověřování v API

Výchozí režim stahuje discovery a veřejné podpisové klíče z Keycloaku.
Konfiguraci `Authority`, `MetadataAddress`, `Audience` a `RequireHttpsMetadata`
popisuje [autentizace](Autentizace-a-autorizace.md). Compose používá tento režim.

Přítomnost `Keycloak:SigningKeys` výslovně zapíná offline režim. API používá
pouze dodané veřejné RSA JWK a nestahuje discovery ani JWKS. Příklad struktury
`appsettings.json` (zástupné hodnoty před spuštěním nahraďte skutečnými):

```json
{
  "Keycloak": {
    "Authority": "https://identity.example.cz/realms/verisoft",
    "Audience": "demo-api",
    "RequireHttpsMetadata": true,
    "SigningKeys": [
      {
        "kid": "realm-signing-key-id",
        "kty": "RSA",
        "n": "REPLACE_WITH_TRUSTED_REALM_PUBLIC_MODULUS_BASE64URL",
        "e": "AQAB",
        "alg": "RS256",
        "use": "sig"
      }
    ]
  }
}
```

Do pole `SigningKeys` vložte přímo veřejné podpisové klíče realmu (RSA alespoň
2048 bitů). Každý musí mít jedinečné neprázdné `kid`, `kty=RSA` a hodnoty `n`
a `e` v Base64url bez výplně a bez úvodních nulových bajtů. Volitelné jsou
pouze `alg=RS256` a `use=sig`. Další pole, například `x5c`, vynechte.
Klíč servisního klienta pro podpis assertion sem nepatří.

Offline režim přijímá pouze podpisy RS256 s odpovídajícím `kid`. Při neznámém
`kid` API klíče nestahuje. Chybná konfigurace klíčů zabrání spuštění API.
Pro návrat k discovery sekci `SigningKeys` odstraňte ze všech zdrojů konfigurace.
I v offline režimu se při startu kontroluje formát adresy `MetadataAddress`.
Pokud ji vynecháte, API ji odvodí z `Authority`.

Veřejné klíče převezměte z důvěryhodné správy realmu nebo jeho JWKS endpointu
zjištěného přes ověřené HTTPS discovery. Ověřte původ, realm a `kid` nezávisle
na předloženém tokenu; token sám není důvěryhodný zdroj klíčů. Distribuci
konfigurace chraňte proti neoprávněné změně. Soukromé parametry RSA (`d`, `p`,
`q` atd.) do této sekce nepatří.

Při plánované rotaci nejprve distribuujte starý i nový veřejný klíč s různými
`kid` všem instancím API. Poté přepněte podepisování v Keycloaku. Starý klíč
odstraňte až po vypršení všech jím vydaných tokenů včetně povolené časové
tolerance 30 sekund. Po každé změně klíčů restartujte všechny instance API.
Offline režim rotaci ani nouzové odvolání klíče sám nezjistí.

V obou režimech se kontroluje podpis, issuer, audience a časová platnost.
Offline ověřování platného vydaného tokenu může fungovat při výpadku Keycloaku.
Nové přihlášení člověka a vydání či obnova servisního tokenu stále potřebují
Keycloak a jeho token endpoint. Odhlášení nebo odebrání role samo o sobě
nezneplatní již vydaný JWT v API; počítejte s jeho zbývající platností.

## Servisní klient a pojmenovaný HttpClient

V Keycloaku povolte klientovi `demo-import-service` service accounts a klientskou
autentizaci Signed JWT s RS256. Zaregistrujte jeho veřejný klíč s `kid`
`demo-import-key`. Soukromý RSA klíč ve formátu PKCS8 PEM připojte jen do procesu
workeru jako `/run/keys/private.pem`, pouze ke čtení. Klíč vytvářejte mimo zdrojový
strom a image; soukromý klíč ani tokeny nevkládejte do Git, logů nebo konfigurace
API. Produkce potřebuje správu tajemství, omezený přístup a vlastní rotaci.

Worker čte proměnné prostředí a argumenty příkazové řádky. Následující JSON
ukazuje strukturu lokální konfigurace. Compose odděluje úrovně v názvech
proměnných dvojitým podtržítkem, například `Keycloak__ServiceAccounts__DemoApi__ClientId`.

```json
{
  "Keycloak": {
    "Authority": "http://localhost:8080/realms/verisoft",
    "ServiceAccounts": {
      "DemoApi": {
        "ClientId": "demo-import-service",
        "TokenEndpoint": "http://keycloak:8080/realms/verisoft/protocol/openid-connect/token",
        "AssertionAudience": "http://localhost:8080/realms/verisoft",
        "PrivateKeyPath": "/run/keys/private.pem",
        "KeyId": "demo-import-key",
        "ApiBaseUrl": "http://api/api/",
        "RequireHttps": false,
        "TokenRefreshBeforeExpiration": 30
      }
    }
  }
}
```

Interní `TokenEndpoint` musí být dosažitelný z workeru. `AssertionAudience`
je očekávaná audience klientské assertion pro daný Keycloak; zde veřejná adresa
realmu. Audience výsledného access tokenu je samostatně `demo-api`.
Při běhu na hostiteli upravte interní DNS adresy na publikované adresy služeb.
`RequireHttps=false` patří pouze k lokálnímu HTTP; v produkci použijte HTTPS
a `RequireHttps=true` bez vypínání validace certifikátů.

Registrace používá `IConfiguration` z DI a rozšíření z namespace
`Microsoft.Extensions.DependencyInjection`:

```csharp
services.AddHttpClient("demo-api", client =>
    client.BaseAddress = new Uri(configuration["Keycloak:ServiceAccounts:DemoApi:ApiBaseUrl"]!))
    .AddKeycloakServiceAccount("DemoApi");
```

`IHttpClientFactory.CreateClient("demo-api")` vrátí klienta s bearer access
tokenem. Handler získává token z token endpointu a obnovuje jej před expirací;
`TokenRefreshBeforeExpiration` je předstih v sekundách. Nepředávejte klientskou
assertion API jako access token. Nepřidávejte token ručně do logů.

## Oprávnění, audit a ověření

Servisní access token musí obsahovat `actor_type=service`,
`azp=demo-import-service`, audience `demo-api` a pouze permissions `ReadClient`
a `UpdateClient`. Nepřidělujte mu `Admin`, `Demo_Edit`, `Demo_Delete` ani
`DeleteClient`. Kontrola `[Authorize]` sama vyžaduje jen přihlášení; konkrétní
role a permission policy nadále rozhodují o operaci. Bez odpovídajícího
oprávnění API vrací 403, neplatný či chybějící token vede na 401.

API nastavte allowlist `Keycloak:ServiceAccountClientIds` na
`["demo-import-service"]`. Identitu zpřístupňuje `ICurrentActor`:
`IsUser`, `IsServiceAccount`, `SubjectId`, `ClientId` a `AuditName`.
Servisní auditní jméno má tvar `service:demo-import-service`.

Audit musí rozlišit servisní identitu od člověka pomocí `sub`, `actor_type`
a `azp`; servisní účet nesmí být vydáván za přihlášeného uživatele. Při kontrole
auditních záznamů ověřte, že je původce servisní operace dohledatelný a že
identita nevyžaduje lidský e-mail v aplikační databázi.

Ukázková Compose služba `demo-worker` používá build context `./src` a Dockerfile
`Verisoft.DemoApi/Verisoft.DemoApi.Worker/Dockerfile`. Před jejím spuštěním
Compose automaticky spouští `service-key-init` pro vytvoření klíčů v oddělených
Docker volumes a `service-key-register` pro registraci veřejné části.
Worker dostává soukromý klíč přes read-only volume; API ho nedostává.
Stav zkontrolujte příkazem `docker compose ps -a` a logy
`docker compose logs service-key-init service-key-register demo-worker`.

V Compose je zapnuto `SeedData__Enabled=true`. Při inicializaci dat API doplní
vyhrazeného klienta, pokud dosud neexistuje záznam s
`AccountingSystemClientId=demo-import-service-disposable`. Jakmile je API
dostupné, můžete worker spustit znovu bez zadávání ID:

```powershell
docker compose run --rm demo-worker
```

Worker vyhledá přes API v2 klienta s přesným názvem `Service account disposable demo`.
Pokud nenajde právě jednu přesnou shodu nebo filtr vrátí celkem více než 100
výsledků, skončí chybou. Podle nalezeného ID načte detail přes API v1 a před
úpravou znovu ověří název i hodnotu `AccountingSystemClientId`.

V logu ověřte úspěšné čtení a aktualizaci (stav 2xx). Worker nastaví
`ContactNote` na `Updated by service account demo`. Pokus o smazání přes API v1
používá ID `2147483647` a musí vrátit `Delete status 403`.

Existující importovaný realm nemusí nového klienta při dalším startu převzít.
Aktualizujte jeho konfiguraci cíleně a zachovejte data.
Zkontrolujte také původce v auditu a odděleně
přihlášení člověka přes PKCE. Pro offline režim použijte samostatné prostředí:
po načtení důvěryhodných veřejných klíčů ověřte platný token bez dostupného
discovery, odmítnutí nesprávného issueru/audience, expirovaného tokenu a neznámého
`kid`. Jde o postup ověření, nikoli záznam o provedeném testování.
