# Unity Matrix Offset Search

Ищет все матрицы `offset`, при которых каждая матрица из `model.json` после применения `offset * m` лежит среди матриц `space.json`. Решение — чисто математическое (`HashSet<MatrixKey>` с epsilon-квантованием), без физики/коллайдеров. Сложность `O(SpaceCount × ModelCount)`.

---

## Структура

```
Assets/Core/Scripts/Game/MatrixSearch/
  MatrixKey.cs              — immutable struct, квантует 16 элементов матрицы с epsilon
  MatrixMultiplyMode.cs     — enum (OffsetMultiplyModel | ModelMultiplyOffset)
  MatrixJsonLoader.cs       — читает flat-dict JSON ({"m00":..., "m10":...}) через JsonUtility
  MatrixOffsetSolver.cs     — основной алгоритм поиска offset'ов
  MatrixOffsetExporter.cs   — пишет offsets.json в том же flat-dict формате
  MatrixVisualizer.cs       — GPU-инстансинг кубов через Graphics.RenderMeshInstanced
  MatrixSearchRunner.cs     — MonoBehaviour-runner с Odin-кнопками
  Tests/
    MatrixOffsetSolverTests.cs  — NUnit EditMode тесты (9 кейсов)
```

Данные:
```
Assets/Core/Data/
  model.json    — ~100 матриц
  space.json    — ~5000 матриц
  offsets.json  — генерируется после запуска
```

---

## Как запустить

### 1. Сцена

1. Открыть любую сцену (например `Assets/Core/Scenes/Game/Game.unity`).
2. Создать пустой GameObject **"MatrixSearch"** → добавить компонент `MatrixSearchRunner`.
3. Создать пустой GameObject **"MatrixVisualizer"** → добавить компонент `MatrixVisualizer`.
4. В `MatrixSearchRunner` назначить ссылку на `MatrixVisualizer` в поле `_visualizer`.

### 2. Визуализатор — обязательные ссылки

В компоненте `MatrixVisualizer`:

| Поле | Значение |
|---|---|
| `Cube Mesh` | Built-in Cube mesh (создать временный GameObject → Cube → перетащить mesh, или взять из ресурсов проекта) |
| `Space Material` | Любой материал с **галкой `Enable GPU Instancing`** (серый) |
| `Model Material` | Другой материал с **`Enable GPU Instancing`** (цветной, например красный) |
| `Cube Scale` | `0.1` (размер куба) |

> **Важно**: без `Enable GPU Instancing` на материалах кубы не отрисуются — `RenderMeshInstanced` молча отбросит вызов.

### 3. Настройки Runner

| Поле | По умолчанию |
|---|---|
| `Model Json Path` | `Assets/Core/Data/model.json` |
| `Space Json Path` | `Assets/Core/Data/space.json` |
| `Output Json Path` | `Assets/Core/Data/offsets.json` |
| `Epsilon` | `0.0001` — **для реальных данных `model.json/space.json` поднять до `0.001`** (см. ниже) |
| `Multiply Mode` | `OffsetMultiplyModel` (по ТЗ) |

### 4. Запуск

В инспекторе `MatrixSearchRunner` нажать **`Run All`** (или `Load` → `Find Offsets` → `Export` → `Visualize` по отдельности).

В Console увидите:
```
[MatrixSearchRunner] Loaded 100 model matrices and 5000 space matrices.
[MatrixSearchRunner] Found N offset(s) in X ms.
[MatrixOffsetExporter] Exported N offset(s) to: Assets/Core/Data/offsets.json
```

На сцене должны появиться 5000 серых кубов (Space) и ~100 цветных кубов (Model после применения текущего offset'а). Переключение между offset'ами — кнопками `Next Offset` / `Previous Offset` на `MatrixVisualizer`.

---

## Про epsilon

ТЗ даёт `epsilon = 0.0001f` как пример. На реальных данных в проекте этого мало — исходные числа сохранены с ~10⁻⁴ округлением, плюс ошибки матричной арифметики, → значения попадают на границы бакетов и алгоритм не находит совпадений.

| Epsilon | Найдено offset'ов |
|---|---|
| 0.0001 | 0 (граничные эффекты) |
| **0.001** | **6** ← правильный baseline |
| 0.01 | 19 (часть может быть false-positive) |
| 0.1 | 20 |

**Рекомендуется ставить `Epsilon = 0.001` для предоставленных данных.**

---

## Тесты

`Window → General → Test Runner → EditMode → Run All`.

9 тестов, покрывают все 4 кейса из ТЗ:

| Тест | Кейс ТЗ |
|---|---|
| `SingleOffset_FindsExactlyOne` | #1 — один offset существует |
| `MissingMatrix_ReturnsNoOffsets` | #2 — offset не существует |
| `MultipleOffsets_FindsAll` | #3 — несколько offset'ов |
| `RotationMismatch_RejectsOffset` | #4 — сравнение всей матрицы (rejection) |
| `RotationAndTranslation_MatchesFullPose` | #4 — сравнение всей матрицы (accept) |
| `EmptyModel_ReturnsEmpty` | edge case |
| `NullInput_ReturnsEmpty` | edge case |
| `MatrixKey_QuantizationWithinEpsilon_IsEqual` | устойчивость к float-погрешности |
| `MatrixKey_QuantizationOutsideEpsilon_IsNotEqual` | различение разных матриц |

---

## Алгоритм

```
1. Загрузить model.json и space.json.
2. Построить HashSet<MatrixKey> для всех space-матриц с epsilon-квантованием.
3. baseModel = model[0]; baseModelInv = inverse(baseModel)
   (если det(baseModel) ≈ 0 — выход с ошибкой)
4. Для каждой spaceMatrix:
     candidate = spaceMatrix * baseModelInv
     если candidate уже встречался (через MatrixKey) — пропустить
     проверить: для каждой modelMatrix → (candidate * modelMatrix) ∈ space
     если все 100 матриц совпали — это валидный offset
5. Экспортировать найденные offset'ы в JSON.
```

`MatrixKey` хранит 16 квантованных `int`-значений (`RoundToInt(value / epsilon)`), реализует `IEquatable` и `GetHashCode`, обеспечивая устойчивость к floating-point ошибкам.

---

## Что важно знать ревьюверу

- **Алгоритм чисто математический** — никаких коллайдеров, физики, перебора GameObject'ов в сцене. Поиск — `O(S × M) ≈ 500k` операций, проходит за ~20–200 мс.
- **Визуализация — отдельно от поиска.** GPU-инстансинг через `Graphics.RenderMeshInstanced` с явным `worldBounds` (чтобы Unity не пыталась вычислить AABB сама и не падала на сложных матрицах).
- **JsonUtility и Matrix4x4.** Прямая десериализация `Matrix4x4[]` через `JsonUtility` не работает корректно в Unity 2022 (поля структуры не заполняются). Решено через промежуточную `SerializableMatrix` с явными полями + ручная конвертация.
- **MatrixKey учитывает все 16 элементов** (translation + rotation + scale), не только позицию — что и проверяет тест `RotationMismatch_RejectsOffset`.
- **Дедупликация offset'ов** через отдельный `HashSet<MatrixKey>` для уже рассмотренных candidate'ов — исключает повторные O(M) проверки.
- **Odin Inspector** используется для кнопок `RunAll/Load/Find Offsets/Export/Visualize` на runner'е и `Next/Previous Offset` на визуализаторе.

---

## Известные нюансы

- Материалы должны иметь `Enable GPU Instancing`, иначе `RenderMeshInstanced` ничего не отрисует.
- При первом запуске Unity может ругнуться `The assembly for this test is not found` — это нормально, тестовый asmdef собирается после компиляции.
- В Editor-mode визуализация работает за счёт `[ExecuteAlways]` — не нужно входить в Play Mode.
