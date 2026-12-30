# Lokální prostředí

Integrované prostředí definuje [docker-compose.yml](../../../docker-compose.yml).
Potřebujete Docker s Compose a volné porty uvedené v tomto souboru.

```powershell
docker compose config --quiet
docker compose up --build
```

První start stahuje obrazy, sestavuje aplikace a inicializuje závislosti.
Stav a chyby zkontrolujte pomocí `docker compose ps` a
`docker compose logs router api keycloak frontend demo-frontend service-key-register`.

## Adresy a přihlášení

- Dokumentace komponent: http://localhost/
- Demo.Frontend: http://localhost/demo/
- Veřejný Keycloak issuer: `http://localhost:8080/realms/verisoft`
- Interní realm pro API: `http://keycloak:8080/realms/verisoft`

Používejte `localhost`, aby odpovídaly issuer a redirect URI veřejného klienta
`demo-frontend`. Přihlaste se účtem `admin`, `editor` nebo `reader`, heslo je
pro všechny lokální účty `Demo1234!`. Frontend používá Authorization Code
s PKCE S256 bez klientského secretu.

### Směrování v Docker Compose

```text
                         localhost:80
                              |
                         Nginx router
                              |
       +--------------+-------+-------+------------------+
       |              |               |                  |
       /            /demo/          /api/         /api/codebook/
       |              |               |                  |
  frontend:80   demo-frontend:80    api:80         codebookapi:80
  dokumentace   ukázková aplikace   Demo API       číselníky
```

Router publikuje port 80 na adrese `127.0.0.1`. Z dokumentace přejdete do
aplikace odkazem **Demo aplikace**. Router přesměruje `/demo` na `/demo/`
a před předáním požadavku do kontejneru odstraní prefix `/demo/`.
Angular používá v Dockeru základní cestu `/demo/`, takže i obnovení stránky
http://localhost/demo/Client načte demo. Obě aplikace volají API přes
`/api/` na stejném hostiteli. Router zachová celou cestu požadavku.

Keycloak běží samostatně na portu 8080. Při startu služba
`service-key-register` doplní povolené adresy pro přihlášení a odhlášení
i do existujícího klienta `demo-frontend`. Port 4200 zůstává pro lokální
vývoj Angularu mimo Docker Compose.

Backend používá prostředí `DevelopmentDocker`, SQL Server, RabbitMQ,
Azure Key Vault emulator a Azurite. Key Vault nadále poskytuje aplikační
konfiguraci. Jeho `AzureAd` údaje jsou oddělené od přihlášení přes Keycloak.

## Obrazovky a ruční ověření

Navigace obsahuje Klienti, Uživatelé a Dokumenty (V1/V2), Soubory, Číselníky,
Konfigurace a Test výjimek (V2), Generování PDF a MassTransit (V1).
V obrazovce vyberte verzi a akci. Formulář ukazuje metodu a API cestu,
umožňuje zadat parametry, JSON či soubor a zobrazuje stav odpovědi a data.
Jde o ukázku operací controllerů; dostupné akce se liší podle obrazovky a verze.

1. Otevřete Demo.Frontend a přihlaste se přes Keycloak. Po návratu ověřte
   zobrazení přihlášené identity a možnost odhlášení.
2. Projděte obrazovky klientů, uživatelů a dokumentů. Ověřte seznam a detail,
   filtrování či stránkování tam, kde je controller podporuje.
3. Jako `admin` ověřte vytvoření, úpravu a odstranění vlastního zkušebního
   záznamu. Nepoužívejte sdílená ukázková data pro destruktivní kontroly.
4. Po odhlášení se přihlaste jako `editor`: ověřte úpravy a zamítnutí mazání.
   Jako `reader` ověřte čtení klientů a zamítnutí privilegovaných změn.
   U V2 uživatelů a dokumentů očekávejte 403 také pro GET: tyto metody
   vyžadují `Demo_Edit` nebo `Admin`. Bez přihlášení očekávejte 401;
   původní `[AllowAnonymous]` bylo odstraněno.
5. V síťovém panelu ověřte bearer access token u `/api` požadavků.
   Chráněný endpoint bez tokenu musí vrátit 401, s nedostatečnou rolí 403.
   Kontrolujte i odpověď API, nikoli jen dostupnost ovládacích prvků.

Tyto kroky jsou ověřovací postup, nikoli záznam o provedeném testování.
Automatizované testy autentizace mají používat deterministická lokální testovací
data a ověřit validaci tokenů, mapování identity, rolí a permissions i 401/403
bez závislosti na běžícím Keycloaku. Sestavení hostu a Angular aplikace ověřuje
kompilaci; funkčnost přihlášení a obrazovek vyžaduje také výše uvedenou kontrolu.

## Samostatný frontend

Příkazy spouštějte z `src/Verisoft.Frontend`; Docker build používá Node 24.

```powershell
npm ci --no-audit --no-fund
npx nx build Demo.Frontend
npx nx test Demo.Frontend
npx nx serve Demo.Frontend
```

Build zapisuje do `dist/demo/browser`. Testovací target spouští
`node --experimental-strip-types --test Demo.Frontend/test.mjs`.
Vývojový server používá port 4200 a `Demo.Frontend/proxy.json`, který předává
`/api/**` na samostatné API `http://localhost:6389`. Keycloak musí také běžet.
Kořenové `npm start` a `npm test` cílí na jiný projekt `Verisoft.Frontend`;
pro toto Demo používejte výše uvedené explicitní Nx targety.

## Samostatné API

```powershell
dotnet build src/Verisoft.DemoApi.sln
dotnet run --project src/Verisoft.DemoApi/Verisoft.DemoApi.Host
```

Musí být dostupné závislosti a konfigurace, zejména `Database:ConnectionString`,
RabbitMQ, případně Key Vault a sekce `Keycloak`. Metadata musí používat adresu
dosažitelnou z hostitele; issuer zůstává veřejný. Podrobnosti popisuje
[autentizace](../02-API/Autentizace-a-autorizace.md).

Dockerfile backendu je v
`src/Verisoft.DemoApi/Verisoft.DemoApi.Host/Dockerfile`, build context je `src`.

## Omezení a diagnostika

HTTP, známá hesla a vývojové účty jsou určeny pouze pro lokální prostředí.
Při potížích s přesměrováním kontrolujte veřejný issuer a redirect URI,
při 401 také audience `demo-api`, metadata a dostupnost veřejných klíčů.
Při 403 zkontrolujte role a mapování permissions pro konkrétní endpoint.
Nemažte databázové svazky jako běžný krok diagnostiky: obsahují lokální data.
