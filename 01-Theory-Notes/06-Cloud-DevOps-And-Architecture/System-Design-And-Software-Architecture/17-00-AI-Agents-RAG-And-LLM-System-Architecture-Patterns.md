[⬅️ Предишна](16-04-Zero-Trust-Security-And-API-Security-Patterns-Java.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](17-01-AI-Agents-RAG-And-LLM-System-Architecture-Patterns-Python.md)

---

# 🤖 17-00. AI Agents, RAG & LLM System Architecture Patterns (Теория и Архитектура)

**Резюме:** Архитектурно ръководство за проектиране на надеждни, скалируеми и сигурни системи базирани на големи езикови модели (LLM). Разглежда **Retrieval-Augmented Generation (RAG)** архитектури (Hybrid Search, Chunking стратегии, Reciprocal Rank Fusion и Reranking), **Agentic Workflows & Tool Calling** (ReAct цикъл, Plan-and-Execute, State Machines, Human-in-the-Loop и Circuit Breakers срещу безкрайни цикли), **Structured Outputs & Schema Enforcement**, **Semantic Caching**, **LLM Guardrails (Prompt Injection & PII Redaction)** и **Evaluation Frameworks (RAG Triad & LLM-as-a-Judge)**.

---

## 1. Основна Идея: От Stateless Prompts към Compound AI Systems

В продукционна среда един изолиран LLM модел има три фундаментални ограничения:
1. **Knowledge Cutoff & Hallucinations:** Липсва му достъп до актуални частни данни и е склонен да генерира правдоподобни, но неверни факти.
2. **Statelessness & Context Window Limits:** Всеки API извикване е без памет (stateless), а подаването на огромни контексти увеличава латентността (TTFT — *Time To First Token*), цената и влошава качеството (*Lost in the Middle*).
3. **Невъзможност за директно действие:** Моделът генерира само текст/JSON, но не може сам да извиква бази данни, API-та или да изпълнява транзакции.

Решението е изграждането на **Compound AI Systems** — модулни архитектури, в които LLM служи като **Reasoning Engine (ядро за разсъждение)**, заобиколено от детерминистични компоненти: търсачки (Retrieval), инструменти (Tools), памет (Memory), предпазни филтри (Guardrails) и телеметрия.

---

## 2. Retrieval-Augmented Generation (RAG) Архитектура

### 2.1. Индексиране (Offline Ingestion Pipeline)
1. **Document Parsing & Cleaning:** Извличане на чист текст и метаданни (автор, дата, `tenant_id`, ACL права) от PDF, HTML, Markdown и таблици.
2. **Chunking Стратегии:**
   * *Recursive Character / Token Splitting:* Разделяне по параграфи/изречения с припокриване (`chunk_size = 512 tokens`, `overlap = 10–15%`), за да не се прекъсва смисълът на границите.
   * *Semantic / Layout-Aware Chunking:* Разделяне според логически секции (Markdown заглавия, клаузи в договори) или косинусово сходство между съседни изречения.
3. **Embeddings & Dual Indexing:** Генериране на плътни векторни представяния (Dense Embeddings) за семантично търсене и разредени индекси (BM25 / Sparse Vectors) за точно съвпадение на ключови думи, кодове и имена.

### 2.2. Извличане и Генериране (Online Query Pipeline)

```text
┌────────────┐   1. Query + Auth Context   ┌──────────────────────────┐
│    User    │ ──────────────────────────▶ │   Query Rewriter &       │
└────────────┘                             │   Semantic Cache Check   │
                                           └────────────┬─────────────┘
                                                        │ Cache Miss
                    ┌───────────────────────────────────┴───────────────────────────────────┐
                    ▼                                                                       ▼
         ┌─────────────────────┐                                                 ┌─────────────────────┐
         │   Vector Search     │                                                 │   Lexical Search    │
         │ (Dense Embeddings)  │                                                 │   (BM25 Keyword)    │
         └──────────┬──────────┘                                                 └──────────┬──────────┘
                    │ Top-K (e.g. 50)                                                       │ Top-K (e.g. 50)
                    └───────────────────────────────────┬───────────────────────────────────┘
                                                        ▼
                                           ┌──────────────────────────┐
                                           │  Reciprocal Rank Fusion  │
                                           │  (RRF) + ACL Filtering   │
                                           └────────────┬─────────────┘
                                                        │ Top-20
                                                        ▼
                                           ┌──────────────────────────┐
                                           │  Cross-Encoder Reranker  │
                                           └────────────┬─────────────┘
                                                        │ Top-5 High-Precision Chunks
                                                        ▼
                                           ┌──────────────────────────┐
                                           │  Grounded LLM Generation │
                                           │  (Citations + Guardrails)│
                                           └──────────────────────────┘
```

### 2.3. Reciprocal Rank Fusion (RRF)
При комбиниране на резултати от Vector Search (косинусово сходство `[0..1]`) и BM25 (неограничен score), директното събиране на оценките е некоректно. **RRF** обединява класациите по позиция (ранг), без да изисква нормализация:

$$\text{RRF}(d) = \sum_{r \in R} \frac{1}{k + \text{rank}_r(d)}$$

където $k$ е константа за изглаждане (стандартно $k = 60$), а $\text{rank}_r(d)$ е позицията на документ $d$ в класация $r$ (1-базирана).

---

## 3. Agentic Workflows & Tool Calling Patterns

### 3.1. ReAct (Reason + Act) Цикъл
Агентът работи в итеративен цикъл под контрола на **Orchestrator** с твърди ограничения за бюджет (`max_steps`, `max_tokens`, `timeout`):
1. **Thought (Разсъждение):** Анализира целта и наличния контекст.
2. **Action (Tool Call):** Избира дефиниран инструмент и генерира валидиран JSON аргумент (напр. `get_invoice(id="INV-402")`).
3. **Observation (Наблюдение):** Оркестраторът изпълнява инструмента (след проверка на правата!) и връща резултата обратно в контекста на модела.
4. **Final Answer:** Когато разполага с достатъчно факти, генерира структуриран отговор.

### 3.2. Архитектурни шаблони за агенти

| Шаблон | Принцип на работа | Кога се използва | Основен риск |
| :--- | :--- | :--- | :--- |
| **Router / Triage** | Класифицира заявката и я насочва към специализиран prompt или под-система. | Customer support, мулти-домейн асистенти с ясни категории. | Грешна първоначална класификация. |
| **ReAct Agent** | Динамичен цикъл `Thought -> Tool -> Observation` до постигане на целта. | Изследователски задачи, отстраняване на инциденти, ad-hoc заявки. | Безкрайни цикли (Loops) и висок разход на токени. |
| **Plan-and-Execute** | Първо създава стъпков план (DAG), след което изпълнява всяка стъпка отделно. | Сложни многостъпкови процеси (генериране на отчети, миграции). | Планът може да остарее при неочаквана грешка в стъпка 2. |
| **Human-in-the-Loop (HITL)** | Прекъсва изпълнението и изисква одобрение преди необратими действия (плащане, изтриване). | Финансови операции, промени в продукционна инфраструктура. | Увеличена латентност при чакане на човек. |

---

## 4. Сигурност, Надеждност и Оценка (Guardrails, Caching & Eval)

### 4.1. LLM Security & Guardrails (OWASP Top 10 for LLM)
* **ACL-Aware Retrieval (Защита срещу изтичане на данни в RAG):** Филтрирането по `tenant_id` и права на потребителя **задължително** се прилага *вътре* във векторната база данни (Pre-filtering), а не след извличането от LLM-а.
* **Prompt Injection Defense:** Разделяне на системните инструкции (`system`) от недоверените външни данни (имейли, уеб страници, документи) чрез ясно структуриране, санитизация на входния текст и строг принцип на минималните привилегии за инструментите (Tools).
* **PII Redaction (Маскиране на лични данни):** Откриване и замяна на ЕГН, IBAN, имейли и телефони с токени (`<EMAIL_1>`) преди изпращане към външен LLM доставчик.

### 4.2. Semantic Caching & Structured Outputs
* **Semantic Cache:** Съхранява вектора на заявката и генерирания отговор. При нова заявка с косинусово сходство над висок праг (напр. $\ge 0.95$) връща кеширания отговор за милисекунди, спестявайки 100% от LLM разходите.
* **Structured Outputs (Constrained Decoding):** Принуждава модела да генерира JSON, който гарантирано отговаря на дефинирана **JSON Schema**, елиминирайки грешките при парсване.

### 4.3. Evaluation: The RAG Triad
Качеството на RAG системата се измерва автоматизирано чрез три метрики (LLM-as-a-Judge):
1. **Context Relevance:** Дали извлечените фрагменти реално съдържат информация за въпроса?
2. **Groundedness (Faithfulness):** Дали всяко твърдение в отговора произтича директно от контекста (без халюцинации)?
3. **Answer Relevance:** Дали крайният отговор отговаря точно и пълно на въпроса на потребителя?

---

## 5. Навигация към Имплементациите по Езици

* 🐍 **Python 3.11+:** [17-01-AI-Agents-RAG-And-LLM-System-Architecture-Patterns-Python.md](17-01-AI-Agents-RAG-And-LLM-System-Architecture-Patterns-Python.md) — Hybrid Search + Reciprocal Rank Fusion (RRF), ReAct Agent Loop с Tool Registry & Budget Guard, Semantic Cache & PII Guardrail + `pytest` тестове.
* 🔷 **C# / .NET 8+:** [17-02-AI-Agents-RAG-And-LLM-System-Architecture-Patterns-CSharp.md](17-02-AI-Agents-RAG-And-LLM-System-Architecture-Patterns-CSharp.md) — Hybrid RRF Retriever, ReAct Agent Orchestrator, Semantic Cache & PII Guardrail + xUnit тестове.
* 🟨 **JavaScript / Node.js 20+:** [17-03-AI-Agents-RAG-And-LLM-System-Architecture-Patterns-JavaScript.md](17-03-AI-Agents-RAG-And-LLM-System-Architecture-Patterns-JavaScript.md) — Hybrid RRF Retriever, ReAct Agent Loop, Semantic Cache & PII Guardrail + `node:test` тестове.
* ☕ **Java 21+:** [17-04-AI-Agents-RAG-And-LLM-System-Architecture-Patterns-Java.md](17-04-AI-Agents-RAG-And-LLM-System-Architecture-Patterns-Java.md) — Hybrid RRF Retriever, ReAct Agent Loop, Semantic Cache & PII Guardrail + JUnit 5 тестове.

---

[⬅️ Предишна](16-04-Zero-Trust-Security-And-API-Security-Patterns-Java.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](17-01-AI-Agents-RAG-And-LLM-System-Architecture-Patterns-Python.md)

© 2026 Dev-Library / Software Architecture & Design Patterns
