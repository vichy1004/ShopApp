# 🛒 ShopApp 
Prototipo per la gestione di un catalogo di prodotti e delle loro recensioni

<br>

## 📍 Indice
- [📌 Descrizione](#-descrizione)
- [✨ Funzionalità principali](#-funzionalità-principali)
- [🛠️ Stack Tecnologico](#-stack-tecnologico)
- [🧩 Architettura](#-architettura)
- [📦 Installazione](#-installazione)

<br>

## 📌 Descrizione
**ShopApp** è un prototipo che permette di gestire un catalogo di prodotti e le loro recensioni.

È stato progettato per testare le funzionalità di **Aspire .NET**.

<br>


## ✨ Funzionalità principali

L'applicativo permette di:
- **aggiungere nuovi prodotti** all'interno del catalogo
- **aggiungere nuove recensioni** relative ai prodotti presenti nel catalogo
- visualizzare le varie informazioni e per i prodotti calcolare anche la **media delle recensioni**

<br>

## 🛠️ Stack Tecnologico
* **🌐 Frontend:** Angular
* **⚙️ Backend:** ASP.NET Core  
* **🗄️ Database:**
    - SQLServer: gestione catalogo prodotti
    - MongoDB: gestione recensioni prodotti
* **⚡ Cache:** Redis
    - Utilizzata per cachare il catalogo dei prodotti
* **📩 Messagging:** RabbitMQ + Elsa
    - Utilizzato per invalidare la cache all'aggiunta di ogni nuova recensione (dato che andrebbe ricalcolata la media del prodotto)
* **🔑 Autenticazione:** Keycloak
* **📝 Logging:** Seq
* **🐳 Container & Deploy:** Docker, Docker Compose

<br>

## 🧩 Architettura
* ShopApp.**AppHost** — orchestratore Aspire
* ShopApp.**ApiService** — backend API
* ShopApp.**Web** — frontend Angular
* ShopApp.**ServiceDefaults** — configurazioni condivise (telemetria, health checks)

<br>

## 📦 Installazione

### 1. 🔧 Prerequisiti
   Per eseguire il progetto in locale è necessario aver installato:
   1. .NET 10 SDK (https://dotnet.microsoft.com/it-it/download/dotnet/10.0)
   2. Docker Desktop (https://www.docker.com/products/docker-desktop/)
   3. Aspire CLI (https://aspire.dev/it/get-started/install-cli/)

### 2. ⚙️ Utilizzo

Per poter avviare e testare il progetto (Modalità sviluppo):
``` bash
aspire run
```
Per poter testare il deploy in locale, tramite Docker Desktop (Modalità produzione):
``` bash
aspire deploy
```

