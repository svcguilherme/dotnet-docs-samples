# GitHub Actions -> GKE - Como funciona e o que falta configurar

Arquivo: `.github/workflows/deploy.yml`

## O que o pipeline faz, passo a passo

1. **Trigger** (`on: push branches: [master]`) — roda automaticamente a cada push na `master`.
2. **Checkout** — baixa o código do repositório na máquina virtual do runner.
3. **Authenticate on GCP** — autentica no Google Cloud usando **Workload Identity Federation (WIF)**, sem nenhuma chave de service account salva como secret. O GitHub prova sua identidade via OIDC e o GCP confia nisso.
4. **Setup gcloud** — instala o `gcloud` CLI no runner.
5. **Configure Docker** — autoriza o `docker` a fazer push no Artifact Registry.
6. **Build and push image** — builda a imagem a partir do `Dockerfile` e envia com a tag `github.sha` (o hash do commit) — tag imutável, nunca `:latest`, pra saber exatamente qual código está rodando em produção e poder reverter com precisão.
7. **Get GKE credentials** — conecta o `kubectl` do runner ao seu cluster GKE.
8. **Deploy to GKE** — troca a imagem do Deployment (`kubectl set image`) e espera o rollout terminar (`kubectl rollout status`). Se o rollout falhar (crash loop, probe falhando), o job falha e você fica sabendo na hora, em vez de descobrir em produção.

## O que já está preenchido

| Variável | Valor |
|---|---|
| `PROJECT_ID` | `dotnetapp-506612` |
| `REGION` (Artifact Registry) | `us-central1` *(assumido — confirme se seu repo está mesmo aqui)* |
| `REPO` | `meu-repo` |
| `IMAGE` | `gke_app` |
| `NAMESPACE` | `app-gke` (já usado no `k8s/deployment.yaml`) |

## O que falta você configurar antes do pipeline funcionar

### 1. `CLUSTER` e `CLUSTER_LOCATION`
Troque `NOME_DO_CLUSTER` pelo nome real do seu cluster GKE. Se ainda não criou um cluster:
```bash
gcloud container clusters create-auto NOME_DO_CLUSTER \
  --project dotnetapp-506612 \
  --region us-central1
```

### 2. Service account de deploy
Crie uma service account dedicada (nunca use sua conta pessoal nem a `default` do projeto):
```bash
gcloud iam service-accounts create sa-deploy \
  --project dotnetapp-506612 \
  --display-name "GitHub Actions Deploy"

# Permissão pra dar push no Artifact Registry
gcloud projects add-iam-policy-binding dotnetapp-506612 \
  --member "serviceAccount:sa-deploy@dotnetapp-506612.iam.gserviceaccount.com" \
  --role "roles/artifactregistry.writer"

# Permissão pra fazer deploy no GKE
gcloud projects add-iam-policy-binding dotnetapp-506612 \
  --member "serviceAccount:sa-deploy@dotnetapp-506612.iam.gserviceaccount.com" \
  --role "roles/container.developer"
```

### 3. Workload Identity Federation (autenticação sem chave/secret)
```bash
# Pool de identidade
gcloud iam workload-identity-pools create github-pool \
  --project dotnetapp-506612 \
  --location global \
  --display-name "GitHub Actions Pool"

# Provider OIDC apontando pro GitHub, restrito ao seu repositório
gcloud iam workload-identity-pools providers create-oidc github-provider \
  --project dotnetapp-506612 \
  --location global \
  --workload-identity-pool github-pool \
  --display-name "GitHub Provider" \
  --attribute-mapping "google.subject=assertion.sub,attribute.repository=assertion.repository" \
  --attribute-condition "assertion.repository == 'svcguilherme/dotnet-docs-samples'" \
  --issuer-uri "https://token.actions.githubusercontent.com"

# Autoriza SOMENTE workflows desse repositório a personificar a service account
gcloud iam service-accounts add-iam-policy-binding \
  sa-deploy@dotnetapp-506612.iam.gserviceaccount.com \
  --project dotnetapp-506612 \
  --role "roles/iam.workloadIdentityUser" \
  --member "principalSet://iam.googleapis.com/projects/607362226127/locations/global/workloadIdentityPools/github-pool/attribute.repository/svcguilherme/dotnet-docs-samples"
```

> `607362226127` é o **número do projeto** `dotnetapp-506612` (obtido com `gcloud projects describe dotnetapp-506612 --format="value(projectNumber)"`) — é diferente do `PROJECT_ID` em texto, o WIF exige especificamente o número.

O `deploy.yml` já está atualizado com `CLUSTER: cluster-1` e o número do projeto acima.

Nenhum secret precisa ser cadastrado no GitHub — é essa a vantagem do WIF sobre uma chave JSON de service account.

## Por que assim, e não com uma chave de service account (JSON)?

- Uma chave JSON é um segredo de **longa duração**: se vazar (log, commit acidental, repositório público), alguém tem acesso ao seu GCP até você revogar manualmente.
- Com WIF, o GitHub Actions recebe um token de **curta duração**, gerado só durante a execução do workflow, e só funciona pra esse repositório específico (por causa do `attribute-condition` acima). É o método recomendado atualmente pelo Google.

## Depois de configurado

Todo push na `master` builda, publica a imagem no Artifact Registry com a tag do commit, e atualiza o Deployment no GKE automaticamente. Pra acompanhar uma execução: aba **Actions** no GitHub, ou:
```bash
kubectl rollout history deployment/my-deploy -n app-gke
```
