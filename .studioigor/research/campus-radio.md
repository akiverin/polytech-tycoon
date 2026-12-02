# Радио кампуса

2026-12-02

- Официальная подборка «Орла и решки» публикует музыку для прослушивания. У проверенных записей не найдено открытой лицензии на распространение в игре. [Подборка «Чудеса света»](https://www.youtube.com/watch?v=56IrlyTJNwQ) · [Сайт программы](https://orelireshka.tv/)
- Для лёгкого трэвел-звучания и спокойного фона выбраны шесть отдельных записей под CC BY 4.0 и CC0. Авторы, ссылки на точные записи и преобразования внесены в `UnityGame/ArtCredits.md` и видны из библиотеки плеера.
- В Unity Web API поддерживаются позиция, пауза и возобновление AudioSource. Загружаем одну запись за раз, ждём первого ввода перед воспроизведением, плейлисты сохраняем через существующую систему настроек. [Unity Audio in Web](https://docs.unity.com/en-us/engine/6000.0/manual/platform-specific/webgl/develop/audio)
- Новые треки входят в сборку отдельно от основного пакета и загружаются по мере выбора. [Unity StreamingAssets](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Application-streamingAssetsPath.html)
