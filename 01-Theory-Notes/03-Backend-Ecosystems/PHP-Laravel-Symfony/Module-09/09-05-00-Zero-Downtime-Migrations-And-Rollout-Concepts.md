[⬅️ 09-04-01. Multi-Stage Docker, PHP-FPM & Secrets Management CheatSheet](09-04-01-Multi-Stage-Docker-PHP-FPM-And-Secrets-CheatSheet.md) | [📂 Назад към 🐘 Module 09: Security Hardening, Auth & Deployment Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 09 — Security Hardening, Auth & Deployment](README.md) | [➡️ 09-05-01. Zero-Downtime Migrations & Rollout CheatSheet](09-05-01-Zero-Downtime-Migrations-And-Rollout-CheatSheet.md)

---

# 09-05-00. Zero-Downtime Migrations & Rollout: Концепции

**Цел:** Извършване на промени в схемата на **PostgreSQL** и пускане на нови версии на приложението без заключени таблици, прекъснати потребителски заявки или несъвместимост между старата и новата версия.

## 1. Четирите фази на Expand–Contract

```text
Фаза 1 (Expand):     Добавяш нова nullable колона / нова таблица (обратно съвместимо със стария код)
                     Новият код пише и в старата, и в новата колона, но чете старата.
   │
   ▼
Фаза 2 (Backfill):   Фонова задача попълва историческите редове на малки партиди (по 1 000 реда)
                     с кратка пауза между транзакциите, за да не натоварва репликацията и WAL.
   │
   ▼
Фаза 3 (Switch):     Новият код чете новата колона; добавяш NOT NULL чрез NOT VALID + VALIDATE CONSTRAINT.
   │
   ▼
Фаза 4 (Contract):   В отделен по-късен release (след потвърдена стабилност) изтриваш старата колона.
```

## 2. Безопасни срещу опасни DDL операции в PostgreSQL

| Операция | Опасен вариант | Безопасен вариант за продукция |
| :--- | :--- | :--- |
| **Нов индекс на голяма таблица** | `CREATE INDEX ...` (блокира записите) | `CREATE INDEX CONCURRENTLY ...` (извън транзакция) |
| **Ново `NOT NULL` / `CHECK` ограничение** | Директен `ALTER TABLE ... ADD CHECK` (сканира под `ACCESS EXCLUSIVE`) | `ADD CONSTRAINT ... NOT VALID`, после `VALIDATE CONSTRAINT` |
| **Преименуване на колона** | `ALTER TABLE ... RENAME COLUMN` | Expand–Contract на отделни deploy стъпки |
| **Всяка DDL миграция** | Без `lock_timeout` (опашка от чакащи заявки блокира цялата таблица) | `SET lock_timeout = '3s'; SET statement_timeout = '30s';` |

## 3. Ред на rolling rollout и бърз rollback
1. **Еднократен migration job преди новите реплики:** Изпълнява само обратно съвместими промени.
2. **Постепенна подмяна на pod-овете:** Новата реплика влиза в load balancer-а чак след успешен `/health/ready`; старата получава `preStop` пауза и `SIGQUIT`.
3. **Rollback само на кода при Expand фаза:** Тъй като старата колона и старите договори не са премахнати, връщането към предишния образ отнема секунди без възстановяване на бекъп.

---

[⬅️ 09-04-01. Multi-Stage Docker, PHP-FPM & Secrets Management CheatSheet](09-04-01-Multi-Stage-Docker-PHP-FPM-And-Secrets-CheatSheet.md) | [📂 Назад към 🐘 Module 09: Security Hardening, Auth & Deployment Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 09 — Security Hardening, Auth & Deployment](README.md) | [➡️ 09-05-01. Zero-Downtime Migrations & Rollout CheatSheet](09-05-01-Zero-Downtime-Migrations-And-Rollout-CheatSheet.md)

© 2026 Dev-Library / 09-05-00. Zero-Downtime Migrations & Rollout: Концепции
