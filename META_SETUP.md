# Configurazione Meta Graph API Dashboard

Questa guida spiega come configurare le dashboard Meta per visualizzare i dati delle tue campagne pubblicitarie su Facebook e Instagram.

## 📋 Prerequisiti

1. **Account Meta Business Manager** con accesso alle campagne pubblicitarie
2. **Ad Account ID** dell'account pubblicitario che vuoi analizzare
3. **Access Token** di Meta Graph API con i permessi necessari

## 🔑 Ottenere le Credenziali Meta

### 1. Creare un'App Meta

1. Vai su [Meta for Developers](https://developers.facebook.com/)
2. Crea una nuova app o usa una esistente
3. Nella dashboard dell'app, vai su **Strumenti** → **Graph API Explorer**

### 2. Generare un Access Token

1. Nel **Graph API Explorer**:
   - Seleziona la tua app
   - Clicca su **Generate Access Token**
   - Seleziona i seguenti permessi:
     - `ads_read`
     - `ads_management`
     - `business_management`
   - Copia il token generato

2. **Importante**: Per un token di lunga durata:
   - Usa lo strumento [Access Token Debugger](https://developers.facebook.com/tools/debug/accesstoken/)
   - Converti il token short-lived in long-lived (60 giorni)

### 3. Trovare l'Ad Account ID

1. Vai su [Meta Business Manager](https://business.facebook.com/)
2. Naviga su **Impostazioni Business** → **Account pubblicitari**
3. Copia l'ID dell'account (formato: `act_XXXXXXXXX`)

## ⚙️ Configurazione dell'Applicazione

### Metodo 1: User Secrets (Consigliato per Sviluppo)

```bash
# Imposta l'Access Token
dotnet user-secrets set "Meta:AccessToken" "YOUR_ACCESS_TOKEN_HERE"

# Imposta l'Ad Account ID
dotnet user-secrets set "Meta:AdAccountId" "act_YOUR_AD_ACCOUNT_ID"
```

### Metodo 2: appsettings.json (Non Consigliato per Produzione)

Modifica il file `appsettings.json`:

```json
{
  "Meta": {
    "AccessToken": "YOUR_ACCESS_TOKEN_HERE",
    "AdAccountId": "act_YOUR_AD_ACCOUNT_ID",
    "ApiVersion": "v21.0",
    "BaseUrl": "https://graph.facebook.com"
  }
}
```

⚠️ **Attenzione**: Non committare mai file contenenti token o credenziali nel repository!

### Metodo 3: Variabili d'Ambiente (Consigliato per Produzione)

```bash
export Meta__AccessToken="YOUR_ACCESS_TOKEN_HERE"
export Meta__AdAccountId="act_YOUR_AD_ACCOUNT_ID"
```

Oppure in Windows PowerShell:

```powershell
$env:Meta__AccessToken="YOUR_ACCESS_TOKEN_HERE"
$env:Meta__AdAccountId="act_YOUR_AD_ACCOUNT_ID"
```

## 📊 Dashboard Disponibili

L'applicazione include 4 dashboard principali:

### 1. **Overview** (`/dashboard/overview`)
- KPI principali: Spesa, Impressioni, Click, CTR, Acquisti, ROAS, CPA, Reach
- Tabella campagne con performance dettagliate
- Confronto period-over-period

### 2. **Performance Temporale** (`/dashboard/performance`)
- Grafici trend per tutte le metriche chiave
- Analisi giornaliera o settimanale
- 6 grafici interattivi generati con Python/Matplotlib

### 3. **Demografia** (`/dashboard/demographics`)
- Distribuzione per età e genere
- Heatmap età x genere per ROAS
- Top 10 segmenti per performance
- CPA, CTR per fascia demografica

### 4. **Placements** (`/dashboard/placements`)
- Performance per piattaforma (Facebook, Instagram, Messenger, Audience Network)
- Analisi per posizione (Feed, Stories, Marketplace, ecc.)
- CTR e CPC per placement
- Distribuzione spesa

## 🚀 Avviare l'Applicazione

```bash
# Installa le dipendenze (se necessario)
dotnet restore

# Avvia l'applicazione
dotnet run
```

Naviga su `https://localhost:5001` e usa il menu laterale per accedere alle dashboard.

## 🔧 Risoluzione Problemi

### "Missing configuration: Meta:AccessToken"

**Soluzione**: Verifica di aver configurato correttamente le credenziali Meta usando uno dei metodi sopra.

### "Error fetching campaigns" / "Nessun dato disponibile"

**Possibili cause**:
1. **Access Token scaduto**: Genera un nuovo token
2. **Permessi insufficienti**: Assicurati che il token abbia i permessi `ads_read` e `ads_management`
3. **Ad Account ID errato**: Verifica che l'ID inizi con `act_`
4. **Nessuna campagna attiva**: La dashboard cerca solo campagne con status "ACTIVE"

### Le dashboard mostrano grafici vuoti

**Soluzione**:
1. **Installa Python 3.8 o superiore** da [python.org](https://www.python.org/)
2. **Installa le librerie necessarie**:

```bash
pip install matplotlib pandas numpy
```

3. **Configurazione Automatica**: L'applicazione cerca automaticamente Python sul sistema
4. **Configurazione Manuale** (opzionale): Se Python non viene rilevato, configura il percorso in `appsettings.json`:

```json
{
  "Python": {
    "Exe": "python",          // Windows: "python", "py", o percorso completo
    "Args": "",               // Opzionale: "-3.12" se usi py launcher
    "AutoDetect": true        // Abilita rilevamento automatico
  }
}
```

**Percorsi Python comuni**:
- Windows: `python`, `py`, `C:\Python312\python.exe`
- Linux/Mac: `python3`, `/usr/bin/python3`

L'applicazione proverà automaticamente questi percorsi se AutoDetect è abilitato.

## 📈 Metriche Supportate

L'integrazione supporta le seguenti metriche di Meta Ads:

- **Impressioni**: Numero di volte che gli annunci sono stati visualizzati
- **Click**: Numero di click sugli annunci
- **Spesa**: Budget speso in Euro (€)
- **Reach**: Numero di persone uniche raggiunte
- **Frequency**: Frequenza media di visualizzazione
- **CTR**: Click-Through Rate (%)
- **CPC**: Cost Per Click (€)
- **CPM**: Cost Per Mille impressioni (€)
- **Acquisti**: Conversioni di tipo "purchase"
- **ROAS**: Return On Ad Spend (revenue/spesa)
- **CPA**: Cost Per Acquisition (€)
- **Leads**: Conversioni di tipo "lead"

## 🔄 Aggiornamento Dati

I dati vengono cachati per 15 minuti per migliorare le performance. Per forzare l'aggiornamento:

1. Clicca il pulsante "🔄 Aggiorna" in ogni dashboard
2. Oppure riavvia l'applicazione

## 📖 API di Meta

Per maggiori informazioni sulle API di Meta:

- [Meta Marketing API Documentation](https://developers.facebook.com/docs/marketing-apis)
- [Meta Insights API](https://developers.facebook.com/docs/marketing-api/insights)
- [Meta Graph API Explorer](https://developers.facebook.com/tools/explorer/)

## 🛡️ Sicurezza

**Best Practices**:

1. ✅ Usa User Secrets per sviluppo locale
2. ✅ Usa variabili d'ambiente per produzione
3. ✅ Non committare mai credenziali nel repository
4. ✅ Rigenera il token regolarmente
5. ✅ Usa token con permessi minimi necessari
6. ✅ Abilita l'autenticazione per l'applicazione in produzione

## 🎨 Personalizzazione

### Modificare il Periodo di Cache

Modifica `MetaInsightsService.cs`:

```csharp
private readonly TimeSpan _cacheExpiration = TimeSpan.FromMinutes(30); // Cambia qui
```

### Aggiungere Nuove Metriche

1. Aggiungi campi in `MetaInsights.cs`
2. Aggiorna i metodi in `MetaGraphApiClient.cs`
3. Modifica le dashboard per visualizzare le nuove metriche

### Personalizzare i Grafici

I grafici sono generati con Python/Matplotlib. Modifica i metodi `Generate*ChartAsync()` nelle dashboard per personalizzare stili e colori.

## 📞 Supporto

Per problemi o domande:

1. Controlla la console dell'applicazione per errori dettagliati
2. Verifica i log in `Logging` (configurabile in appsettings.json)
3. Consulta la documentazione ufficiale Meta

---

**Buona analisi dei tuoi dati Meta! 🚀**
