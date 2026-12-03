# Azure deployment (App Service + Azure SQL)

Everything must live in **your own** Azure subscription (Azure for Students / free tier works). Replace names in `<>`.

```bash
az login
RG=rg-eventmgmt; LOC=centralindia; APP=<globally-unique-app-name>; SQLSRV=<unique-sql-server>; DB=EventMgmt
az group create -n $RG -l $LOC

# Database
az sql server create -g $RG -n $SQLSRV -l $LOC -u sqladmin -p '<StrongPassword!>'
az sql db create -g $RG -s $SQLSRV -n $DB --service-objective Basic
az sql server firewall-rule create -g $RG -s $SQLSRV -n AllowAzure --start-ip-address 0.0.0.0 --end-ip-address 0.0.0.0

# Web app (Linux, .NET 8)
az appservice plan create -g $RG -n plan-eventmgmt --sku B1 --is-linux
az webapp create -g $RG -p plan-eventmgmt -n $APP --runtime "DOTNETCORE:8.0"
az webapp config set -g $RG -n $APP --generic-configurations '{"healthCheckPath":"/health"}'

# Configuration (App Settings override appsettings.json - no secrets in the repo)
az webapp config appsettings set -g $RG -n $APP --settings \
  Database__Provider=SqlServer \
  Jwt__Key="<random-64-char-string>" \
  Seed__AdminEmail="<your-admin-email>" Seed__AdminPassword="<StrongAdminPassword!>"
az webapp config connection-string set -g $RG -n $APP -t SQLAzure \
  --settings Default="Server=tcp:$SQLSRV.database.windows.net,1433;Database=$DB;User ID=sqladmin;Password=<StrongPassword!>;Encrypt=True;"
```

## Optional extras (earn "good to have" marks)
- **Staging slot** (needs Standard tier+): `az webapp deployment slot create -g $RG -n $APP --slot staging`
- **Application Insights**: `az monitor app-insights component create -g $RG -a ai-eventmgmt -l $LOC` then set `APPLICATIONINSIGHTS_CONNECTION_STRING`.
- **Key Vault** references for `Jwt__Key` and the connection string; enable the app's **Managed Identity**.

## GitHub Actions -> Azure
1. Download the publish profile: App Service -> *Download publish profile* (or `az webapp deployment list-publishing-profiles`).
2. GitHub repo -> Settings -> Secrets and variables -> Actions: add **secret** `AZURE_WEBAPP_PUBLISH_PROFILE` and **variable** `AZURE_WEBAPP_NAME`.
3. Settings -> Environments -> `production` -> add yourself as a required reviewer (environment protection).
4. Merge to `main` -> `deploy.yml` builds the React app into `wwwroot`, runs tests, publishes, and deploys.

Before the first deploy, commit the EF migration (see README) so Azure SQL gets its schema. Verify at `https://<APP>.azurewebsites.net/health`.
Take screenshots of: resource group, App Service, SQL DB, Actions run, live site - they are a required deliverable.
