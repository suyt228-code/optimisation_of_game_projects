# Оптимизация игровых проектов — практические работы № 1–5 (вариант 2)

Все работы выполнены в **Unity 6000.4.6f1** (встроенный конвейер рендеринга), каждая — в отдельном проекте.

| № | Задание | Проект Unity | Сцена / прототип | Отчёт |
|---|---|---|---|---|
| 1 | [first_lab.txt](first_lab.txt) | [Lab1_ProfilerStudy](Lab1_ProfilerStudy) | Поле астероидов: 600 астероидов, 150 кораблей, взрывы | [ЛР1](reports/ЛР1_Анализ_производительности_Unity_Profiler.docx) |
| 2 | [second_lab.txt](second_lab.txt) | [Lab2_TowerDefense](Lab2_TowerDefense) | Tower Defense: Service Locator, Factory + ObjectPool, Event Channel, State, Awaitable | [ЛР2](reports/ЛР2_Архитектура_Tower_Defense.docx) |
| 3 | [third_lab.txt](third_lab.txt) | [Lab3_RenderOptimization](Lab3_RenderOptimization) | Древний город: 576 колонн, LOD ×4 + Cross Fade, GPU Instancing, Occlusion, Shadowmask | [ЛР3](reports/ЛР3_Оптимизация_графики_LOD_освещение.docx) |
| 4 | [fourth_lab.txt](fourth_lab.txt) | [Lab4_WeightedPathfinding](Lab4_WeightedPathfinding) | Стратегическая карта: местность с весами, 8 направлений, 5 алгоритмов, поле потока | [ЛР4](reports/ЛР4_Поиск_пути_на_взвешенной_карте.docx) |
| 5 | [fifth_lab.txt](fifth_lab.txt) | [Lab5_MemoryPools](Lab5_MemoryPools) | Пулы снарядов (3 варианта), утечки миникарт, стриминг с LRU-бюджетом, компрессия | [ЛР5](reports/ЛР5_Пулы_утечки_стриминг.docx) |

## Запуск экспериментов

В каждом проекте редакторский скрипт (папка `Assets/Scripts/Editor`) строит сцену, сохраняет её в `Assets/Scenes`
и запускает Play Mode с замерами; результаты пишутся в `Results`.

| Проект | Метод |
|---|---|
| Lab1_ProfilerStudy | `SceneFactory.Naive`, `SceneFactory.Tuned` |
| Lab2_TowerDefense | `LabSetup.Run` |
| Lab3_RenderOptimization | `CityBuilder.Realtime`, `CityBuilder.Baked` |
| Lab4_WeightedPathfinding | `MapSetup.Run` |
| Lab5_MemoryPools | `MemorySetup.Run` |

```
"C:\Program Files\Unity\Hub\Editor\6000.4.6f1\Editor\Unity.exe" -batchmode -projectPath Lab3_RenderOptimization -executeMethod CityBuilder.Realtime -logFile run.log
```

Логи Unity Profiler (`*.raw`), снимки Memory Profiler (`*.snap`) и большие сгенерированные текстуры/звуки ЛР2 и ЛР5
в репозиторий не включены — они создаются заново при запуске скриптов.

Замеры выполнены на компьютере без видеокарты (программный растеризатор WARP), поэтому абсолютные значения FPS занижены;
сравнения «до/после» корректны. Исходники отчётов и графиков — `reports/sources`.
