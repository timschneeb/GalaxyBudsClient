<p align="center">
  <a href="../README.md">English</a> | <a href="/docs/README_chs.md">中文(简体)</a> | <a href="/docs/README_cht.md">中文(繁體)</a> | <a href="/docs/README_rus.md">Русский</a> | <a href="/docs/README_jpn.md">日本語</a> | <a href="/docs/README_ukr.md">Українська</a> | <a href="/docs/README_kor.md">한국어</a> | <a href="/docs/README_cze.md">Česky</a> | <a href="/docs/README_tr.md">Türkçe</a> | <a href="/docs/README_gr.md">Ελληνικά</a> | <a href="/docs/README_pt.md">Português</a> | <a href="/docs/README_vnm.md">Tiếng Việt</a> | Italiano <br>
    <sub>Attenzione: i file readme sono mantenuti dai traduttori e possono risultare non aggiornati nel tempo. Per le informazioni più recenti fai riferimento alla versione in inglese.</sub>
</p>
<h1 align="center">
  Galaxy Buds Client
  <br>
</h1>
<h4 align="center">Un gestore non ufficiale per dispositivi Galaxy Buds</h4>
<p align="center">
  <a href="https://github.com/timschneeb/GalaxyBudsClient/releases">
    <img alt="GitHub downloads count" src="https://img.shields.io/github/downloads/thepbone/galaxybudsclient/total">
  </a>
  <a href="https://github.com/timschneeb/GalaxyBudsClient/releases">
   <img alt="GitHub release (latest by date)" src="https://img.shields.io/github/v/release/thepbone/galaxybudsclient">
  </a>
  <a href="https://github.com/timschneeb/GalaxyBudsClient/blob/master/LICENSE">
      <img alt="License" src="https://img.shields.io/github/license/thepbone/galaxybudsclient">
  </a>
  <a href="https://github.com/timschneeb/GalaxyBudsClient/releases">
    <img alt="Platform" src="https://img.shields.io/badge/platform-Windows/macOS/Linux/Android-yellowgreen">
  </a>
</p>
<p align="center">
  <a href="#funzionalità-principali">Funzionalità principali</a> •
  <a href="#download">Download</a> •
  <a href="#come-funziona">Come funziona</a> •
  <a href="#contribuire">Contribuire</a> •
  <a href="#riconoscimenti">Riconoscimenti</a> •
  <a href="#licenza">Licenza</a>
</p>

<p align="center">
  <span><a href="https://ko-fi.com/H2H83E5J3"><img alt="Supporta su Ko-fi" src="https://ko-fi.com/img/githubbutton_sm.svg"></a>
  <a href="#"><img alt="Screenshot" src="https://github.com/timschneeb/GalaxyBudsClient/raw/master/screenshots/app_dark.png"></a></span>
</p>

## Funzionalità principali

Configura e controlla qualsiasi dispositivo Samsung Galaxy Buds e integralo nel tuo desktop.

Oltre alle funzionalità standard presenti nell'app ufficiale Android, questo progetto ti aiuta a sfruttare appieno il potenziale dei tuoi auricolari e introduce nuove funzioni come:

* Statistiche dettagliate sulla batteria
* Diagnostica e autoverifiche di fabbrica
* Numerose informazioni di debug nascoste
* Azioni personalizzabili per il tocco prolungato
* Flash e downgrade del firmware (Buds+, Buds Pro)
* e molto altro...

Se cerchi file binari di firmware precedenti, dai un'occhiata qui: [https://github.com/timschneeb/galaxy-buds-firmware-archive](https://github.com/timschneeb/galaxy-buds-firmware-archive#galaxy-buds-firmware-archive)

## Download

Sono disponibili diversi pacchetti per Linux:
* [Flatpak (tutte le distribuzioni Linux)](#flatpak)
* [Pacchetto AUR (Arch Linux)](#pacchetto-aur)

Scarica i binari per Windows nella sezione [release](https://github.com/timschneeb/GalaxyBudsClient/releases). Leggi le note di rilascio prima dell'installazione.

Scarica qui la versione desktop:
<p align="center">
    <a href="https://github.com/timschneeb/GalaxyBudsClient/releases"><img alt="Download" src="https://github.com/timschneeb/GalaxyBudsClient/raw/master/screenshots/download.png"></a>
</p>

Scarica qui la versione mobile per Android (a pagamento):
<p align="center">
  <a href='https://play.google.com/store/apps/details?id=me.timschneeberger.galaxybudsclient&utm_source=github&pcampaignid=pcampaignidMKT-Other-global-all-co-prtnr-py-PartBadge-Mar2515-1'>
    <img width="300" alt='Disponibile su Google Play' src='https://play.google.com/intl/en_us/badges/static/images/badges/en_badge_web_generic.png'/>
  </a>
</p>

### Flatpak

Pacchetti binari universali per tutte le distribuzioni Linux. L'avvio automatico può essere abilitato nell'app in Impostazioni > Lancia all'avvio. Per configurarlo manualmente, usa `flatpak run me.timschneeberger.GalaxyBudsClient /StartMinimized` per avviare l'app in modo silenzioso all'avvio del sistema.

Disponibile su Flathub: https://flathub.org/apps/me.timschneeberger.GalaxyBudsClient
```
flatpak install me.timschneeberger.GalaxyBudsClient
```

<a href='https://flathub.org/apps/me.timschneeberger.GalaxyBudsClient'><img width='240' alt='Scarica su Flathub' src='https://dl.flathub.org/assets/badges/flathub-badge-en.png'/></a>

> **Nota**: i pacchetti Flatpak sono eseguiti in sandbox. Questa applicazione può accedere per impostazione predefinita solo a `~/.var/app/me.timschneeberger.GalaxyBudsClient/`.

### Pacchetto AUR

È disponibile anche un [pacchetto AUR](https://aur.archlinux.org/packages/galaxybudsclient-bin/) per Arch Linux mantenuto da @joscdk:
```
yay -S galaxybudsclient-bin
```

### winget

Il pacchetto Windows è disponibile anche tramite Windows Package Manager (winget):

```
winget install timschneeb.GalaxyBudsClient
```

## Come funziona

Per utilizzare la tecnologia wireless Bluetooth, un dispositivo deve saper interpretare specifici profili Bluetooth che consentono ai dispositivi di comunicare efficacemente tra loro.

I Galaxy Buds definiscono due profili Bluetooth: A2DP (Advanced Audio Distribution Profile) per lo streaming e il controllo audio e SPP (Serial Port Profile) per la trasmissione di flussi binari. I produttori utilizzano spesso questo profilo (che si basa sul protocollo RFCOMM) per scambiare dati di configurazione, eseguire aggiornamenti firmware o inviare altri comandi al dispositivo Bluetooth.

Sebbene il profilo A2DP sia standardizzato e documentato, il formato dei dati binari scambiati tramite questo protocollo RFCOMM è solitamente proprietario.

Per effettuare il reverse engineering di questo formato dati, ho iniziato analizzando la struttura del flusso binario inviato dagli auricolari. Successivamente ho anche disassemblato le app ufficiali Galaxy Buds per Android per approfondire il funzionamento interno di questi dispositivi. Di seguito trovi alcuni appunti (incompleti) che ho raccolto. Consulta il codice sorgente per informazioni più dettagliate sulla struttura del protocollo.

<p align="center">
  <a href="https://github.com/timschneeb/GalaxyBudsClient/blob/master/GalaxyBudsRFCommProtocol.md">Appunti Galaxy Buds (2019)</a> •
  <a href="https://github.com/timschneeb/GalaxyBudsClient/blob/master/Galaxy%20Buds%20Plus%20RFComm%20Protocol%20Notes.md">Appunti Galaxy Buds Plus</a>
</p>

Esaminando più da vicino i Galaxy Buds Plus, ho notato anche alcune funzionalità insolite, come una modalità di debug del firmware, una modalità di accoppiamento inutilizzata e un estrattore di chiavi Bluetooth. Ho documentato queste scoperte qui:

<p align="center">
  <a href="https://github.com/timschneeb/GalaxyBudsClient/blob/master/GalaxyBudsPlus_HiddenDebugFeatures.md">Galaxy Buds Plus: funzionalità insolite</a>
</p>

Attualmente sto lavorando alla modifica e al reverse engineering del firmware per i Buds+. Al momento ho creato due strumenti per scaricare e analizzare i binari firmware ufficiali. Dai un'occhiata qui:

<p align="center">
  <a href="https://github.com/timschneeb/GalaxyBudsFirmwareDownloader">Firmware Downloader</a> •
  <a href="https://github.com/timschneeb/GalaxyBudsFirmwareExtractor">Firmware Extractor</a>
</p>

Trasmetti in tempo reale i dati di tracciamento della testa dai tuoi Buds Pro usando questo script: [timschneeb/BudsPro-Headtracking](https://github.com/timschneeb/BudsPro-Headtracking)

## Contribuire

Richieste di funzionalità, segnalazioni di bug e pull request di qualsiasi tipo sono sempre benvenute.

Se vuoi segnalare bug o proporre idee per questo progetto, puoi [aprire una nuova issue](https://github.com/timschneeb/GalaxyBudsClient/issues/new/choose) utilizzando il modello appropriato. [Visita la wiki](https://github.com/timschneeb/GalaxyBudsClient/wiki/2.-How-to-submit-issues) per una spiegazione dettagliata.

Se vuoi aiutarci a tradurre questa app, [consulta le istruzioni nella nostra wiki](https://github.com/timschneeb/GalaxyBudsClient/wiki/3.-How-to-help-with-translations). Non sono richieste conoscenze di programmazione: puoi testare le tue traduzioni personalizzate senza installare alcuno strumento di sviluppo prima di inviare una pull request.
Puoi trovare i report di avanzamento generati automaticamente per le traduzioni esistenti [qui](https://github.com/timschneeb/GalaxyBudsClient/blob/master/meta/translations.md).

Se vuoi contribuire con del codice, puoi semplicemente aprire una pull request spiegando le tue modifiche. Per contributi più grandi e complessi sarebbe utile aprire una issue (o scrivermi su Telegram [@thepbone](https://t.me/thepbone)) prima di iniziare a lavorarci.

## Riconoscimenti

### Collaboratori

* [@nift4](https://github.com/nift4) - supporto macOS e correzioni di bug
* [@ArthurWolfhound](https://github.com/ArthurWolfhound) - template per issue, wiki e traduzioni
* [@AndriesK](https://github.com/AndriesK) - correzione bug Buds Live
* [@TheLastFrame](https://github.com/TheLastFrame) - icone Buds Pro
* [@githubcatw](https://github.com/githubcatw) - base della finestra di connessione
* [@GaryGadget9](https://github.com/GaryGadget9) - pacchetto WinGet
* [@joscdk](https://github.com/joscdk) - pacchetto AUR

### Traduttori

* [@ArthurWolfhound](https://github.com/ArthurWolfhound) - traduzione russa e ucraina
* [@PlasticBrain](https://github.com/fhalfkg) - traduzione coreana e giapponese
* [@cozyplanes](https://github.com/cozyplanes) - traduzione coreana
* [@corydalis10](https://github.com/corydalis10) - traduzione coreana
* [@erenbektas](https://github.com/erenbektas) e [@Eta06](https://github.com/Eta06) - traduzione turca
* [@kakkk](https://github.com/kakkk), [@KevinZonda](https://github.com/KevinZonda), [@ssenkrad](https://github.com/ssenkrad), [@pseudor](https://github.com/pseudor), [@YexuanXiao](https://github.com/YexuanXiao) e [@mediateeee](https://github.com/mediateeee) - traduzione cinese
* [@YiJhu](https://github.com/YiJhu) e [@mediateeee](https://github.com/mediateeee) - traduzione cinese tradizionale
* [@efrenbg1](https://github.com/efrenbg1) e Andrew Gonza - traduzione spagnola
* [@giovankabisano](https://github.com/giovankabisano) - traduzione indonesiana
* [@lucasskluser](https://github.com/lucasskluser) e [@JuanFariasDev](https://github.com/juanfariasdev) - traduzione portoghese
* [@alb-p](https://github.com/alb-p), [@mario-donnarumma](https://github.com/mario-donnarumma), [@AleBenUni](https://github.com/AleBenUni) - traduzione italiana
* [@Buashei](https://github.com/Buashei) - traduzione polacca
* [@KatJillianne](https://github.com/KatJillianne) e [@thelegendaryjohn](https://github.com/thelegendaryjohn) - traduzione vietnamita
* [@joskaja](https://github.com/joskaja) e [@Joedmin](https://github.com/Joedmin) - traduzione ceca
* [@Benni0109](https://github.com/Benni0109), [@TheLastFrame](https://github.com/TheLastFrame), [@timschneeb](https://github.com/timschneeb) - traduzione tedesca
* [@nikossyr](https://github.com/nikossyr) - traduzione greca
* [@grigorem](https://github.com/grigorem) - traduzione rumena
* [@tretre91](https://github.com/tretre91) - traduzione francese
* [@Sigarya](https://github.com/Sigarya) - traduzione ebraica
* [@domroaft](https://github.com/domroaft) - traduzione ungherese
* [@lampi8426](https://github.com/lampi8426) - traduzione olandese
* [@bluday](https://github.com/bluday) - traduzione svedese
* [@i3BSKA](https://github.com/i3BSKA) - traduzione araba

### Servizi

* [Cloudflare](https://www.cloudflare.com/) - protegge le API backend di GalaxyBudsClient e ha fornito una licenza Pro

### Risorse

* Grafica dell'auricolare usata nell'icona Android creata da [Archival](https://www.flaticon.com/authors/archival) su [Flaticon](https://www.flaticon.com/)

## Licenza

Questo progetto è distribuito con licenza [GPLv3](https://github.com/timschneeb/GalaxyBudsClient/blob/master/LICENSE). Non è affiliato a Samsung né supervisionato da Samsung in alcun modo.

```
THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR IMPLIED,
INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT.
IN NO EVENT SHALL THE AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY,
WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE OR
THE USE OR OTHER DEALINGS IN THE SOFTWARE.
```
