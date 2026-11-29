# Tullavgiftskalkylator

En applikation för att registrera fordon och simulera tullavgifter utifrån deras passager. Avgifter, avgiftsbefrielser
och dagstak kan administreras i gränssnittet. Historik sparas så att senare regeländringar inte ändrar beräkningen av
äldre passager.

Lösningen i katalogen `Java` består av ett REST-API i Java och Spring Boot, ett webbgränssnitt i React samt en
H2-databas. Backend och frontend körs i separata Docker-containrar.

Förslag på framtida vidareutveckling finns i [ROADMAP.md](ROADMAP.md).

## Gränssnittet

### Simulera trafik

Välj ett registrerat fordon och klicka på **Visa passage för fordon**. Ange vilken månad som ska visas i formatet
`ÅÅÅÅ-MM`. Med **Lägg till passage**
öppnas en dialog där datum och tid anges som `ÅÅÅÅ-MM-DD hh:mm`. En passage kan också tas bort från tabellen.

Tabellen visar den ordinarie avgiften för varje passage och en summa per dag med passager. Under tabellen visas månadens
totalsumma. Beloppen uppdateras automatiskt när passager laddas, läggs till eller tas bort.

För passager inom 60 minuter från den första avgiftsbelagda passagen i ett intervall tas bara den högsta avgiften ut.
En avgiftsfri passage startar inte ett intervall. Därefter börjar ett nytt intervall vid nästa avgiftsbelagda passage.
Dagssumman begränsas av det dagstak som gällde den dagen och kan därför vara lägre
än summan av de ordinarie passageavgifterna. Helger, helgdagar, dagen före en helgdag och juli är avgiftsfria enligt
beräkningens regler.

### Administration

Administrationssidan har tre flikar:

- **Avgifter:** Visa, lägg till och arkivera tullavgiftsperioder. En period börjar gälla när den skapas och slutar gälla
  när den arkiveras. Perioder överlappar inte; när ingen period gäller är avgiften 0 kr. Arkiverade perioder behålls för
  historiska beräkningar och kan inte tas bort via applikationen.
- **Fordon:** Registrera ett fordon med registreringsnummer och fordonstyp. Registrerade fordon kan väljas i
  trafiksimuleringen men kan inte tas bort via applikationen. Det bevarar kopplingen till fordonets passager för
  historiska beräkningar; se även avsnittet om bevarande och dataskydd nedan.
- **Inställningar:** Ändra maxavgiften per dag och avgiftsbefrielsen per fordonstyp. Ett nytt dagstak börjar gälla vid
  nästa dygns början, svensk tid. En ändrad avgiftsbefrielse gäller från tidpunkten då den sparas.

## Bygga, starta och utveckla

### Förutsättningar

- JDK 17 och Maven.
- Docker med en startad Docker-motor och Docker Compose v2.
- En Unix-liknande skalmiljö med `sh` och `bash`, exempelvis WSL på Windows.

Maven laddar de versioner av Node.js och npm som frontendbygget behöver; de behöver inte installeras globalt.

### Starta via menyn

Öppna en terminal i Git-repots rotkatalog och kör:

```sh
cd Java
sh start_tollcalculator.sh
```

eller

```sh
cd Java
./start_tollcalculator.sh
```

Menyn innehåller följande alternativ:

| Val                                  | Funktion                                                                                                                                     |
|--------------------------------------|----------------------------------------------------------------------------------------------------------------------------------------------|
| **Bygg**                             | Bygger alla moduler eller enbart backend respektive frontend, och bygger motsvarande Docker-avbildningar. Backendens tester körs vid bygget. |
| **Starta**                           | Startar båda tjänsterna eller en tjänst i taget. Bygg först.                                                                                 |
| **Se loggar**                        | Visar de senaste 100 loggraderna för alla tjänster, backend eller frontend och återgår sedan till menyn.                                     |
| **Stoppa**                           | Stoppar båda tjänsterna eller en tjänst i taget utan att ta bort databasvolymen.                                                             |
| **Rensa Docker**                     | Kör rensningsskriptet efter uttrycklig bekräftelse.                                                                                          |
| **Visa URL:er**                      | Visar de konfigurerade lokala adresserna.                                                                                                    |
| **Full Restart (inklusive ombygge)** | Stoppar båda tjänsterna, bygger Maven-modulerna och Docker-avbildningarna och startar dem igen om bygget lyckas.                             |

Vid utveckling kan **Full Restart** användas efter kodändringar. Databasvolymen behålls vid vanlig omstart och stopp. Om
bygget misslyckas startas tjänsterna inte automatiskt.

### Tester

Backend innehåller både enhetstester för beräkningsregler, tjänster, controllers och historikskyddet samt
integrationstester för API:er, H2 och Liquibase. Kör backendens tester och bygge från katalogen `Java` med:

```sh
mvn -pl backend -am verify
```

Kommandot kräver JDK och Maven men inte Docker. Byggmenyn kör också testerna när backend byggs.

**Varning:** Rensa Docker påverkar hela Docker-miljön, även andra projekt. Containrar, avbildningar, volymer inklusive
databaser, nätverk och byggcache kan tas bort. Säkerhetskopiera viktig data innan du använder alternativet.

När tjänsterna körs finns webbgränssnittet på
[http://127.0.0.1:5173](http://127.0.0.1:5173) och backend på
`http://127.0.0.1:8081`. Lösningen är avsedd för lokal användning och har ingen inloggning; den ska inte exponeras mot
nätverket i sitt nuvarande skick.

## Inloggning och behörighet

Lösningen är en **proof of concept (PoC)**. Inloggning har inte införts eftersom kraven inte anger hur användare ska
identifieras eller vilka behörigheter de behöver. Både gränssnittet och API:et saknar därför autentisering och
behörighetskontroll och är endast avsedda för lokal användning.

Inför en produktionslösning skulle en möjlig väg vara att använda företagets identitetsleverantör
(**Identity Provider**, IdP) för inloggning, exempelvis via OpenID Connect. API:et skulle då kunna ta emot en
åtkomsttoken i JWT-format och behöva validera bland annat signatur, utfärdare, mottagare och giltighetstid.
Val av lösning och tokenformat beror på verksamhetens krav och befintliga infrastruktur.

Behörigheter skulle exempelvis kunna hanteras med **RBAC (Role-Based Access Control)**, alltså rollbaserad
åtkomstkontroll. Roller och tillhörande rättigheter måste först definieras: exempelvis vilka som får administrera
avgifter och vilka som endast får se eller registrera passager. Backend måste kontrollera behörigheten för varje
skyddad API-åtgärd; att bara dölja funktioner i gränssnittet räcker inte.

## Databas och migrering

### Val av databas

För denna uppgift används **H2**: den är enkel att starta lokalt och kräver ingen separat databasserver. I Docker sparas
databasen i den namngivna volymen `h2-data`, så att data finns kvar när containrarna startas om.

I en produktionsmiljö skulle databasvalet i stället baseras på företagets befintliga plattform, riktlinjer och krav.
PostgreSQL, MariaDB, Oracle eller en annan etablerad databas skulle kunna vara lämplig.

### Liquibase

**Liquibase** hanterar databasens struktur, startdata och versionshistorik. XML-masterfilen finns i
`Java/backend/src/main/resources/db/changelog/db.changelog-master.xml` och läser ändringsfilerna i katalogen
`Java/backend/src/main/resources/db/changelog/changeset`. Nya databasändringar ska läggas till som nya changeset, inte
genom att ändra redan körda ändringar.

De flesta ändringarna uttrycks med Liquibase-taggar, exempelvis
`createTable`, `addColumn` och `insert`. Liquibase kan då generera SQL för databasen som används. Ett alternativ är
**Flyway**, där migreringar ofta skrivs som SQL-skript. SQL kan också vara portabel, men databasspecifik syntax i sådana
skript kan kräva anpassning vid byte av databas.

Liquibase gör inte automatiskt hela lösningen databasoberoende. Här finns fortfarande SQL för bland annat kopiering av
historik och kontroller vid initiering, samt H2-specifik hantering av tidskolumner. Vid ett databasbyte måste dessa
delar anpassas och migreringarna testas mot den nya databasen.

### Trigger i Liquibase vs H2 och andra databaser

H2-triggern skyddar historiska avgiftsperioder mot borttagning och otillåtna ändringar, men tillåter arkivering enligt
reglerna i `TollFeePeriodGuard` i paketet `repository`. H2 anropar Java-klassen via sitt `Trigger`-gränssnitt, och
triggern skapas därför med H2-specifik SQL i Liquibase. 

Liquibase har en [`createTrigger`-tagg](https://docs.liquibase.com/secure/reference-guide-5-0/change-types/createtrigger),
men den tillhör Liquibase Secure och kräver en licens. Triggerns logik behöver dessutom fortfarande anges som
databasspecifik kod; taggen gör inte automatiskt logiken portabel.

I exempelvis PostgreSQL skulle skyddet i stället kunna implementeras med en trigger och en funktion i databasen, utan
att anropa applikationens Java-kod. Den lösningen skulle dock vara anpassad till PostgreSQL och behöva testas och
eventuellt skrivas om vid ett nytt databasbyte. För denna PoC behålls H2-lösningen som ett medvetet undantag från
ambitionen att använda portabla Liquibase-taggar.

### Historik och säkerhetskopiering

Avgiftsperioder och avgiftsbefrielser historiseras, liksom dagstaket. Äldre inställningar vars ursprungliga startdatum
inte är känt behandlas som giltiga från 1900; tidigare ändringar som aldrig sparades kan inte återskapas. H2-triggern
skyddar mot vanliga uppdateringar och borttagningar av avgiftsperioder, men inte mot administrativa operationer som
`DROP TABLE`,
`DROP TRIGGER` eller `TRUNCATE`.

Säkerhetskopiera databasen före uppgradering eller annan större förändring.

### Bevarande av underlag och dataskydd

I en verklig verksamhet kan ett fakturaunderlag vara räkenskapsinformation som måste bevaras enligt
[bokföringslagen, 7 kap. 2 §](https://www.riksdagen.se/sv/dokument-och-lagar/dokument/svensk-forfattningssamling/bokforingslag-19991078_sfs-1999-1078/).
Huvudregeln är att informationen ska bevaras till och med det sjunde året efter utgången av det kalenderår då
räkenskapsåret avslutades – inte bara sju år från en enskild passage. Om räkenskapsåret avslutas under 2026 innebär det
normalt bevarande till och med den 31 december 2033.

Det innebär inte att bokföringslagen generellt upphäver GDPR. När personuppgifter måste bevaras för en rättslig
förpliktelse kan det finnas en rättslig grund för behandlingen och ett undantag från rätten till radering. GDPR:s övriga
krav gäller fortfarande, bland annat att inte spara personuppgifter längre än nödvändigt och att skydda dem.
Se [IMY om rättslig förpliktelse](https://www.imy.se/verksamhet/dataskydd/det-har-galler-enligt-gdpr/rattslig-grund/rattslig-forpliktelse/)
och [rätten till radering](https://www.imy.se/privatperson/dataskydd/dina-rattigheter/radering/).

Applikationen är en simulering och skapar inga fakturor. Att ett fordon inte kan tas bort här innebär därför inte att
uppgifterna automatiskt utgör räkenskapsinformation eller att lagkraven är uppfyllda. Enskilda passager kan dessutom tas
bort, och automatisk gallring saknas. Före produktionsanvändning behöver verksamheten bedöma vilka uppgifter som måste
bevaras, på vilken rättslig grund och hur länge, samt införa lämpligt skydd och gallring.
