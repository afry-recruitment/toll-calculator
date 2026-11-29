# Möjlig framtida utveckling

Tullavgiftskalkylatorn är en proof of concept (PoC), inte ett färdigt produktionssystem. Punkterna nedan är förslag att
utreda inför vidareutveckling, inte funktioner som finns i dag eller beslut om vad som ska byggas. Prioritering och
utformning beror på verksamhetens behov, säkerhetskrav och tillämpliga regler.

## Spårbar arkivering av passager

Ersätt möjligheten att ta bort passager med arkivering. Endast en systemadministratör ska kunna arkivera en passage och
måste ange varför den inte ska ingå i fakturaunderlaget. Spara vem som gjorde ändringen, när den gjordes och
motiveringen. Utred hur rättelser ska hanteras om passagen redan ingår i en faktura.

## Fakturering

Skapa och skicka fakturor automatiskt utifrån passager och beräknade avgifter för en period. Lägg till en fakturaflik
där användaren kan se fakturorna. Utred vilka uppgifter som behövs, hur mottagare identifieras och hur fakturor ska
hanteras och distribueras.

## Inloggning och behörigheter

Utred vilken säkerhetslösning som passar verksamheten, exempelvis en identitetsleverantör (IdP) med rollbaserad
åtkomstkontroll (RBAC) eller en lokal användardatabas. Definiera roller och rättigheter och kontrollera behörigheter i
backend. Om lokala lösenord används ska de aldrig sparas i klartext, utan med en lämplig lösenordshashningsmetod,
exempelvis Argon2id. Återställning via e-post kan använda tidsbegränsade engångslänkar.

## Ändringar och attest

En behörig person ska kunna föreslå en ändring av en faktura. Ändringen ska granskas och attesteras av en annan person
med rätt att attestera innan den genomförs. Förslaget, granskningen och beslutet ska dokumenteras i revisionsloggen.
Utred hur ändringar ska hanteras för redan skickade fakturor, exempelvis genom en kreditfaktura.

## Låsning av fakturaunderlag

Bevara vilka passager, avgifter och regler som ingick när en faktura skapades, så att senare ändringar inte förändrar
den färdiga fakturan. Utred hur efterföljande rättelser och eventuella kreditfakturor ska hanteras.

## Revisionslogg

Registrera vem som gjorde vad och när för viktiga händelser, exempelvis ändringar av avgifter och avgiftsbefrielser
eller arkivering av passager, samt förslag till och attest av fakturaändringar. Revisionsloggen ska vara
append-only: nya poster får läggas till, men befintliga poster får inte ändras, tas bort eller på annat sätt
manipuleras. Utred hur detta skydd ska säkerställas även mot administrativa ingrepp och hur länge loggen ska bevaras.

## Säkerhetskopiering och återläsning

Inför rutiner för säkerhetskopiering och testa regelbundet att data faktiskt går att återläsa. Utred hur kopiorna ska
skyddas och hur snabbt tjänsten behöver kunna återställas.

## Gallring

Utred vilka uppgifter som ska bevaras, hur länge och när de kan eller ska raderas. Ta hänsyn till tillämpliga
bevarandekrav, exempelvis för räkenskapsinformation, och dokumentera rutiner för gallring.

## Dataskydd

Utred vilka personuppgifter som behandlas, varför de behövs och vilken rättslig grund som gäller. Planera bland annat
åtkomstbegränsning, skydd av uppgifter och hantering av registrerades rättigheter. Bevarandekrav kan påverka rätten till
radering, men övriga dataskyddskrav gäller fortfarande.

## Import av passager

Utred möjligheten att ta emot passager från ett externt system i stället för att registrera dem manuellt, inklusive
validering, dubbletthantering och hantering av felaktiga uppgifter.
