# Environment — Polytech Tycoon

## Installed
Unity Hub, Unity CLI 1.0.1, Unity 6000.6.11f1 ARM64 и модуль Web Build Support. Проект UnityGame зарегистрирован в Hub.

## Commands
EDITOR: unity open UnityGame
BUILD: unity build UnityGame --target WebGL --execute-method CampusBuild.Web -o "$PWD/concepts/campus-map/unity"
RUN: python3 -m http.server 8774 --bind 127.0.0.1 --directory concepts/campus-map
TEST: unity projects verify UnityGame

## Playtest
Открыть http://127.0.0.1:8774/unity/. Кнопка «Яхт-клуб» приближает пристань. Первый корпус ведёт на третий этаж. Откройте 1301, откройте столовую и назначьте Е. Волкову. После звонка можно проследить за группой от аудитории до раздачи. Авторы графики и музыки доступны в настройках на вкладке «Камера». Предыдущий прототип доступен по адресу /prototype.html того же сервера.
