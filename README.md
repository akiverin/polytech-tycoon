# Polytech Tycoon

Экономический симулятор университета в осеннем 3D-пиксельном кампусе. Начните с аудитории 1301, развивайте кафедры и обустраивайте набережную.

[Страница игры на itch.io](https://andkiv.itch.io/polytech-tycoon)

## Запуск из исходников

Откройте папку `UnityGame` в Unity Hub с редактором 6000.6.11f1. В редакторе откройте сцену `Assets/Scenes/Campus.unity` и нажмите Play. Для браузерной сборки установите модуль Web Build Support.

Для сборки и запуска через Unity CLI выполните команды из корня репозитория.

```sh
unity build "$PWD/UnityGame" --target WebGL --execute-method CampusBuild.Web -o "$PWD/UnityGame/Builds/Web"
python3 -m http.server 8774 --bind 127.0.0.1 --directory UnityGame/Builds/Web
```

[Локальная веб-сборка](http://127.0.0.1:8774/)

## Ветки

`main` содержит стабильную версию. Для новых функций используют тематические ветки с короткими именами, например `campus-growth-and-mobility`. Изменения проходят проверку веб-сборки перед слиянием через pull request.

[Авторы и лицензии графики, шрифтов и музыки](UnityGame/ArtCredits.md)
