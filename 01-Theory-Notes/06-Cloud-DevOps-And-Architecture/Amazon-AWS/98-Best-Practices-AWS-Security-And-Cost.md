[⬅️ Предишна: 97-Troubleshooting. Чести Грешки в AWS (AccessDenied, Security Groups, Billing)](97-Troubleshooting-AWS-Errors.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🟠 Amazon Web Services](README.md) | [➡️ Следваща: 99-Interview-Questions. Въпроси за Интервю по AWS & Cloud Архитектура](99-Interview-Questions-Amazon-AWS.md)

---

# 🟠 98-Best-Practices. Сигурност, Cost Optimization и Well-Architected

> **Резюме:** Продукционен чеклист по стандарта **AWS Well-Architected Framework** — как да предпазите акаунта си от пробиви и от неочаквани месечни сметки (Bill Shock).

---

## 1. Златни Правила за Сигурност (Security Pillar)

1. **Заключете Root акаунта:** Активирайте хардуерен или мобилен **MFA (Multi-Factor Authentication)** на Root потребителя, не му създавайте Access Keys и никога не го използвайте за ежедневна работа.
2. **Нула ключове в Git и `appsettings.json`:** Използвайте **IAM Roles** за EC2/ECS/Lambda и **AWS Secrets Manager** за пароли към бази данни.
3. **Block Public Access на S3:** Дръжте всички S3 кофи изцяло частни по подразбиране. Споделяйте файлове само чрез **Pre-Signed URLs** или през **CloudFront OAC** *(Origin Access Control)*.
4. **Базите данни винаги в Private Subnet:** RDS и ElastiCache не трябва никога да имат публичен IP адрес.
5. **Включете AWS CloudTrail:** Записва кой потребител или роля коя API команда е изпълнил в акаунта (пълен одит при инцидент).

---

## 2. Оптимизация на Разходите (Cost Optimization Pillar)

1. **AWS Budgets & Billing Alarms (Първата стъпка в нов акаунт!):** Създайте бюджет с аларма при достигане на **50%**, **80%** и **100%** от месечния лимит (напр. \$10 или \$50), за да получите имейл веднага при грешка в цикъл или забравен ресурс.
2. **S3 Lifecycle Rules:** Настройте автоматични правила — например логове и стари бекъпи да се местят в **S3 Glacier** след 30 дни и да се изтриват след 365 дни.
3. **Fargate Spot / EC2 Spot Instances:** За Dev/Test среди и фонови Worker-и използвайте **Spot капацитет** за до **70% отстъпка** от стандартната цена.
4. **NAT Gateway капанът:** Един NAT Gateway в VPC струва ~\$32/месец + трафик. За малки Dev/Test среди използвайте безплатните **VPC Endpoints** за S3 и DynamoDB.
5. **Tagging на всички ресурси:** Добавяйте тагове (`Environment=Prod`, `Project=StudentAPI`, `Owner=TeamA`) към всеки ресурс, за да виждате в **AWS Cost Explorer** точно кой проект колко харчи.

---

[⬅️ Предишна: 97-Troubleshooting. Чести Грешки в AWS (AccessDenied, Security Groups, Billing)](97-Troubleshooting-AWS-Errors.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🟠 Amazon Web Services](README.md) | [➡️ Следваща: 99-Interview-Questions. Въпроси за Интервю по AWS & Cloud Архитектура](99-Interview-Questions-Amazon-AWS.md)

© 2026 Dev-Library / 🟠 Amazon Web Services
