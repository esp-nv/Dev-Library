[⬅️ 09-02-01. JWT, OAuth2 & Refresh Token Rotation CheatSheet](09-02-01-JWT-OAuth2-And-Refresh-Token-Rotation-CheatSheet.md) | [📂 Назад към 🐘 Module 09: Security Hardening, Auth & Deployment Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 09 — Security Hardening, Auth & Deployment](README.md) | [➡️ 09-03-01. Input Hardening, SQLi, XSS, SSRF & File Uploads CheatSheet](09-03-01-Input-Hardening-SQLi-XSS-SSRF-And-Uploads-CheatSheet.md)

---

# 09-03-00. Input Hardening, SQLi, XSS, SSRF & File Uploads: Концепции

**Цел:** Изграждане на строги защитни граници за всеки външен вход — SQL заявки с динамично сортиране, контекстно екраниране срещу XSS, изходящи HTTP заявки срещу SSRF (включително DNS rebinding) и безопасно приемане на качени файлове.

## 1. Карта на векторите и правилната защита

| Вектор | Как възниква | Надеждна защита |
| :--- | :--- | :--- |
| **SQL Injection (SQLi)** | Конкатенация на потребителски низ в заявката или в `ORDER BY` / имена на колони | Истински prepared statements (`ATTR_EMULATE_PREPARES => false`) + `match` allowlist за идентификатори |
| **XSS (Reflected / Stored)** | Вкарване на недоверени данни в HTML, атрибут, URL или `<script>` без контекстно кодиране | Автоматично екраниране в Twig (`html`, `html_attr`, `js`) + строг `Content-Security-Policy` |
| **SSRF** | Сървърът извлича потребителски URL и достъпва `127.0.0.1`, RFC1918 или `169.254.169.254` | Allowlist на схема (`https`), резолване + проверка за публичен IP, фиксиране чрез `CURLOPT_RESOLVE` и забрана на редиректи |
| **Небезопасни файлове** | Доверие в оригиналното име и `$_FILES['file']['type']`, запис в `public/` | Проверка на размер + реален MIME чрез `finfo`, UUID име и запис извън web root / в object storage |

## 2. Защита срещу SSRF и DNS Rebinding

```text
Потребител подава https://partner.example
   │
   ▼
1. parse_url() ──► само scheme === 'https', без user/pass в URL, порт 443
   │
   ▼
2. Резолване на IP адреси ──► отхвърля private, loopback, link-local и reserved диапазони
   │
   ▼
3. cURL заявка с CURLOPT_RESOLVE = ["hooks.partner.example:443:<провереният IP>"]
   + CURLOPT_FOLLOWLOCATION = false (предотвратява 302 редирект към 169.254.169.254!)
```

## 3. Контекстно кодиране при XSS
* **HTML тяло:** `htmlspecialchars($value, ENT_QUOTES | ENT_SUBSTITUTE, 'UTF-8')`.
* **Вграждане на данни в JavaScript:** `json_encode($value, JSON_THROW_ON_ERROR | JSON_HEX_TAG | JSON_HEX_AMP | JSON_HEX_APOS | JSON_HEX_QUOT)`.
* **Потребителски линкове (`href`):** Разрешавай само `https://`, `http://` или относителен път започващ с единичен `/`; отхвърляй `javascript:` и `data:`.

---

[⬅️ 09-02-01. JWT, OAuth2 & Refresh Token Rotation CheatSheet](09-02-01-JWT-OAuth2-And-Refresh-Token-Rotation-CheatSheet.md) | [📂 Назад към 🐘 Module 09: Security Hardening, Auth & Deployment Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 09 — Security Hardening, Auth & Deployment](README.md) | [➡️ 09-03-01. Input Hardening, SQLi, XSS, SSRF & File Uploads CheatSheet](09-03-01-Input-Hardening-SQLi-XSS-SSRF-And-Uploads-CheatSheet.md)

© 2026 Dev-Library / 09-03-00. Input Hardening, SQLi, XSS, SSRF & File Uploads: Концепции
