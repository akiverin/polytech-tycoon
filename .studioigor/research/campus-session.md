# Стартовый экран, пауза и сохранение кампуса

4 декабря 2026. Состояние учебного процесса, экономики и календаря записывается единым снимком в существующий слот PlayerPrefs. Unity Web хранит слот в IndexedDB браузера. Прежние файлы читаются со старым временем и преобразуются при продолжении игры. [Unity PlayerPrefs](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/PlayerPrefs.html).

Пауза останавливает масштабируемое время и шаги симуляции, зависящие от реального времени. Стартовый экран использует обзорную камеру сцены с дневным светом. Возврат на стартовый экран и подтверждённая новая игра асинхронно создают сцену заново. [Unity Time.timeScale](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Time-timeScale.html), [Unity SceneManager.LoadSceneAsync](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/SceneManagement.SceneManager.LoadSceneAsync.html).
