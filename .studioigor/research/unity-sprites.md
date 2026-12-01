# Пиксельный кампус в Unity Web
2026-12-01

* В OpenRCT2 отрисовщик посетителя выбирает изображение по действию, направлению и кадру. В Polytech Tycoon похожий принцип применяется к четырём направлениям ходьбы, ожиданию и чтению на скамейке. [Исходник OpenRCT2](https://github.com/OpenRCT2/OpenRCT2/blob/develop/src/openrct2/paint/entity/Paint.Peep.cpp)
* OpenGFX демонстрирует читаемые изометрические силуэты при небольшом разрешении. Для свободного вращения камеры в Unity спрайты привязаны к координатам трёхмерной сцены. [Описание OpenGFX](https://wiki.openttd.org/en/Basesets/OpenGFX)
* Unity SpriteRenderer отображает кадры листа персонажей. Камера ортографическая, текстуры читаются с фильтром Point, листья слегка смещаются в вершинном шейдере. [Документация Unity](https://docs.unity.com/en-us/engine/6000.6/manual/unity2d/sprite/sprite-renderer-reference)
* Для растительности выбран LPC Trees Mega-Pack, для людей — LPC Revised. Исходные авторы, лицензии и изменения перечислены в UnityGame/ArtCredits.md. [LPC Trees](https://opengameart.org/content/lpc-trees)
* Unity Hub управляет установленным ARM64-редактором и Web Build Support. Сборка вызывается через unity build. [Unity CLI](https://docs.unity.com/en-us/unity-cli/reference/migrate-hub-cli)
