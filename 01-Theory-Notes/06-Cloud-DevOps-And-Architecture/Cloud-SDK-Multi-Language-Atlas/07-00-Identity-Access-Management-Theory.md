[⬅️ Предишна](06-04-PubSub-Event-Routing-Java.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](07-01-Identity-Access-Management-Python.md)

---

# 🛡️ Тема 07: Identity & Access Management (Теория и Архитектура)

**Identity and Access Management (IAM)** е фундаменталният слой за сигурност в облака. В модерните облачни архитектури идентичността замества мрежовия периметър (*Identity is the new perimeter*). Вместо статични потребителски имена и дълготрайни ключове, приложенията използват временни криптографски токени (STS / OAuth 2.0 / OIDC), за да доказват кой са (*Authentication*) и какви действия имат право да извършват (*Authorization*).

---

## 1. Фундаментални концепции

* **Authentication (AuthN) vs. Authorization (AuthZ):**
  * **AuthN** потвърждава идентичността на субекта (потребител, сървър, контейнер или функция).
  * **AuthZ** определя кои ресурси и операции са разрешени за тази идентичност чрез политики и роли.
* **Short-Lived Credentials (Временни идентификационни данни):** Вместо статични *Access Keys* или *Client Secrets*, услугите изискват временни токени с ограничен живот (напр. 15–60 минути) чрез **AWS STS** (*Security Token Service*) или **Microsoft Entra ID** (OAuth 2.0 Bearer Tokens).
* **AssumeRole & Cross-Account Access:** Позволява на дадено приложение временно да поеме роля с конкретни права (в същия или в друг AWS акаунт) и да получи временен троен ключ (`AccessKeyId`, `SecretAccessKey`, `SessionToken`).
* **Managed Identities & Workload Identity Federation:** Позволява на облачни ресурси (EC2, ECS, Lambda, Azure VM, AKS, App Service) автоматично да получават токени от локалната метаданна услуга (*IMDS*), без да се съхраняват каквито и да е тайни в конфигурацията.

---

## 2. Архитектурно сравнение: AWS IAM & STS vs. Microsoft Entra ID

| Характеристика | Amazon Web Services (AWS IAM & STS) | Microsoft Azure (Microsoft Entra ID & Azure RBAC) |
| :--- | :--- | :--- |
| **Обхват на услугата** | Изолиран на ниво AWS акаунт (или AWS Organization) | Глобален облачен директориен тенант (*Tenant*), обхващащ Azure, Microsoft 365 и SaaS приложения |
| **Основни обекти** | IAM Users, IAM Groups, **IAM Roles**, IAM Policies | Users, Groups, **Service Principals**, **Managed Identities**, App Registrations |
| **Модел на оторизация** | JSON Identity-Based & Resource-Based Policies (Explicit Deny винаги има приоритет) | **Azure RBAC** (Role Assignments върху обхват: Management Group -> Subscription -> Resource Group -> Resource) |
| **Услуга за токени** | **AWS STS** (`AssumeRole`, `GetCallerIdentity`, `AssumeRoleWithWebIdentity`) | **Microsoft Entra ID** (OAuth 2.0 / OpenID Connect endpoints) |
| **SDK верига за достъп** | *Default Credential Provider Chain* (Env -> WebIdentity -> ECS -> EC2 IMDSv2 -> Profile) | *DefaultAzureCredential* (Env -> Workload Identity -> Managed Identity -> Azure CLI -> VS Code) |

---

## 3. Добри практики (Best Practices) в продукционна среда

1. **Елиминирайте статичните ключове:** Никога не генерирайте постоянни IAM Access Keys или Entra Client Secrets за код, работещ в облака. Използвайте **IAM Roles** и **Managed Identities**.
2. **Принцип на най-малките привилегии (Least Privilege):** Ограничавайте правата до конкретни действия (напр. `s3:GetObject` вместо `s3:*`) и конкретни ресурси (*ARN* или *Resource Scope*).
3. **Условия за сигурност (Conditions & ABAC):** Използвайте атрибути и условия (напр. изискване на `aws:PrincipalTag`, `aws:SourceVpce` или *Conditional Access* политики в Entra ID), за да ограничите достъпа само от доверени мрежи.
4. **Одит на активната идентичност при стартиране:** В сложни среди (CI/CD, мулти-акаунт) проверявайте коя идентичност е заредена в момента чрез `sts:GetCallerIdentity` или декодиране на Entra ID токена.

---

[⬅️ Предишна](06-04-PubSub-Event-Routing-Java.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](07-01-Identity-Access-Management-Python.md)

© 2026 Dev-Library / Cloud-SDK-Multi-Language-Atlas
