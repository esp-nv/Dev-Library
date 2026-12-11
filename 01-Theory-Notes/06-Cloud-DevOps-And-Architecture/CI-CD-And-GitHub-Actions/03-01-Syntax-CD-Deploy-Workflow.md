[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🔄 CI/CD & GitHub Actions](README.md) | [⬅️ Предишна: 03-00. Continuous Deployment (CD), Среди и Approval Gates](03-00-Continuous-Deployment-Strategies.md) | [➡️ Следваща: 04-00. Сигурност на CI/CD, GitHub Secrets & OIDC](04-00-CICD-Security-And-Secrets.md)

---

# 🔄 03-01. Автоматичен Deploy в Kubernetes & Azure — Syntax

> **Резюме:** Пълен пример за **CD (Continuous Deployment)** Workflow в GitHub Actions, който първо обновява тестовата среда **`staging`**, чака одобрение през **GitHub Environments** и след това обновява **`production`** клъстера в Kubernetes с автоматичен Smoke Test.

---

## 1. Пълен Код на `.github/workflows/cd-deploy.yml` с Коментари

```yaml
# Файл: .github/workflows/cd-deploy.yml
name: CD — Deploy to Staging & Production

on:
  # Стартира автоматично ВЕДНАГА след като CI Workflow-ът ("CI — Test & Push Docker Image")
  # приключи успешно за клон 'main'!
  workflow_run:
    workflows: ["CI — Test & Push Docker Image"]
    types: [completed]
    branches: [main]

jobs:
  # ============================================================================
  # JOB 1: Автоматично качване в STAGING (Тестова среда)
  # ============================================================================
  deploy-staging:
    name: Deploy to Staging
    # Изпълнява се САМО ако предишният CI Workflow е завършил със статус 'success'
    if: \${{ github.event.workflow_run.conclusion == 'success' }}
    runs-on: ubuntu-latest

    # Активира GitHub Environment 'staging' (зарежда тайните за Staging!)
    environment:
      name: staging
      url: https://myshop.bg

    steps:
      # Стъпка 1: Свързване към Kubernetes клъстера (чрез KUBECONFIG записан в Secrets)
      - name: 1. Set Kubernetes context
        uses: azure/k8s-set-context@v4
        with:
          method: kubeconfig
          kubeconfig: \${{ secrets.KUBE_CONFIG }}

      # Стъпка 2: Обновява образа в Kubernetes Deployment-а с точния SHA на комита!
      - name: 2. Update Kubernetes Deployment image
        run: |
          IMAGE_TAG="sha-\${GITHUB_SHA::7}"
          kubectl set image deployment/shop-api-deployment \
            shop-api-container=ghcr.io/ github.repository :{IMAGE_TAG} \
            -n shop-staging

          # Изчаква Rolling Update-а да приключи успешно (до 2 минути)
          kubectl rollout status deployment/shop-api-deployment -n shop-staging --timeout=120s

      # Стъпка 3: Smoke Test (Проверява дали сайтът реално отговаря след качването!)
      - name: 3. Run Smoke Test
        run: |
          curl --fail --retry 5 --retry-delay 5 https://myshop.bg

  # ============================================================================
  # JOB 2: Качване в PRODUCTION (Чака Staging + Ръчно одобрение!)
  # ============================================================================
  deploy-production:
    name: Deploy to Production
    needs: deploy-staging            # Тръгва чак след като Staging е минал и Smoke Test-ът е зелен!
    runs-on: ubuntu-latest

    # В GitHub Settings -> Environments -> production сте сложили "Required reviewers",
    # затова GitHub ще спре тук и ще чака човек да натисне "Approve"!
    environment:
      name: production
      url: https://myshop.bg

    steps:
      - name: 1. Set Kubernetes context
        uses: azure/k8s-set-context@v4
        with:
          method: kubeconfig
          kubeconfig: \${{ secrets.KUBE_CONFIG }}

      - name: 2. Deploy to Production with Automatic Rollback on failure
        run: |
          IMAGE_TAG="sha-\${GITHUB_SHA::7}"
          kubectl set image deployment/shop-api-deployment \
            shop-api-container=ghcr.io/ github.repository :{IMAGE_TAG} \
            -n shop-prod

          # Ако новият Deploy не успее до 2 минути, автоматично връщаме старата версия!
          if ! kubectl rollout status deployment/shop-api-deployment -n shop-prod --timeout=120s; then
            echo "Deployment failed! Rolling back to previous version..."
            kubectl rollout undo deployment/shop-api-deployment -n shop-prod
            exit 1
          fi
```

---

## 2. Алтернатива: Бърз Deploy към Azure App Service (Без Kubernetes)

Ако хоствате .NET приложението си в **Azure App Service** вместо в Kubernetes, стъпката за качване изглежда още по-кратко:

```yaml
      - name: Deploy Docker Container to Azure Web App
        uses: azure/webapps-deploy@v3
        with:
          app-name: 'myshop-api-prod'
          images: 'ghcr.io/ github.repository :sha-{{ github.sha }}'
```

---

[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🔄 CI/CD & GitHub Actions](README.md) | [⬅️ Предишна: 03-00. Continuous Deployment (CD), Среди и Approval Gates](03-00-Continuous-Deployment-Strategies.md) | [➡️ Следваща: 04-00. Сигурност на CI/CD, GitHub Secrets & OIDC](04-00-CICD-Security-And-Secrets.md)

© 2026 Dev-Library / 🔄 CI/CD & GitHub Actions
