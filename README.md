# Оптимизация игровых проектов — практические работы № 1–5

Все работы выполнены в Unity 6 (6000.6.11f1), каждая — в отдельном проекте.

| № | Задание | Проект Unity | Отчёт |
|---|---|---|---|
| 1 | [first_lab.txt](first_lab.txt) | [Lab1_Profiling](Lab1_Profiling) | [ЛР1_Профилирование_Unity_Profiler.docx](reports/ЛР1_Профилирование_Unity_Profiler.docx) |
| 2 | [second_lab.txt](second_lab.txt) | [Lab2_Architecture](Lab2_Architecture) | [ЛР2_Архитектура_и_паттерны.docx](reports/ЛР2_Архитектура_и_паттерны.docx) |
| 3 | [third_lab.txt](third_lab.txt) | [Lab3_Graphics](Lab3_Graphics) | [ЛР3_Оптимизация_графики.docx](reports/ЛР3_Оптимизация_графики.docx) |
| 4 | [fourth_lab.txt](fourth_lab.txt) | [Lab4_Pathfinding](Lab4_Pathfinding) | [ЛР4_Оптимизация_алгоритмов.docx](reports/ЛР4_Оптимизация_алгоритмов.docx) |
| 5 | [fifth_lab.txt](fifth_lab.txt) | [Lab5_Memory](Lab5_Memory) | [ЛР5_Оптимизация_памяти_и_ресурсов.docx](reports/ЛР5_Оптимизация_памяти_и_ресурсов.docx) |

## Структура проекта Unity

- `Assets/Scripts` — код работы (игровая логика, бенчмарк).
- `Assets/Scripts/Editor/LabRunner.cs` — собирает тестовую сцену, сохраняет её в `Assets/Scenes`, входит в Play Mode и запускает замеры.
- `Results` — результаты замеров (CSV, скриншоты), на которых построен отчёт.

## Повторный запуск

Откройте проект в Unity Hub и запустите сохранённую сцену или выполните из командной строки:

```
"C:\Program Files\Unity\Hub\Editor\6000.6.11f1\Editor\Unity.exe" -batchmode -projectPath Lab3_Graphics -executeMethod LabRunner.Run -logFile run.log
```

Для ЛР № 1 используются методы `LabRunner.RunBad` и `LabRunner.RunGood`, для контрольного замера ЛР № 3 — `LabRunner.RunBakedCheck`.

Некоторые файлы в репозиторий не включены, они создаются заново при запуске `LabRunner`:

- записи Profiler (`*.raw`) и снимки Memory Profiler (`*.snap`) — каждый весит 100–240 МБ, а GitHub не принимает файлы больше 100 МБ;
- большие сгенерированные тестовые текстуры и аудио ЛР № 2 и № 5.

`reports/sources` — исходники отчётов (Markdown), графики и скрипты сборки `.docx`.

Замеры выполнены на машине без видеокарты (программный рендеринг WARP), поэтому абсолютные значения FPS занижены. Сравнительные выводы при этом корректны.
