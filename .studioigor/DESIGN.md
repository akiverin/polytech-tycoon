# Design — Polytech Tycoon

A living document. Changes after playtests — with a line in "Changelog".

## Mechanics
<!-- Statuses: idea → spec → gym → playtest → locked, or cut. tier: mvp — needed
for the vertical slice; full — later. Before a mechanic — research research/mech-<id>.md. -->
| id | mechanic | tier | pillar | status | scene | notes |
|---|---|---|---|---|---|---|

| M01 | Приход группы, очередь и рассадка | mvp | Видимая очередь | idea | — | Один студент занимает одно место. |
| M02 | Проведение пары и оплата | mvp | Доход за занятие | idea | — | Один студент оплачивается один раз за завершённое занятие. |
| M03 | Улучшения аудитории и открытие помещений | mvp | Свободный темп | idea | — | Цена и прирост вместимости видны до покупки. |
| M04 | Примерка парты | mvp | Видимая очередь | cut | — | Заменено меню улучшений по решению пользователя. |

| M05 | Назначение преподавателя, управление этажами и корпусами | mvp | Рост полномочий | gym | concepts/campus-map/ | Лифт связывает доступные этажи. Один преподаватель закреплён за одной аудиторией. |

## Game designer ideas
<!-- references/gamedesigner.md. Statuses: proposed → approved → M## | rejected (why) | deferred.
Do not propose rejected ideas again. Do not implement unapproved ones. -->
| id | idea | why it's fun | cost S/M/L | point (phase) | status |
|---|---|---|---|---|---|

| I01 | Примерка парты | До покупки видны студенты, которым хватит новых мест. | S | 1 | cut · изменён замысел |
| I02 | Пленэр у пруда | Пара в аудитории и менее доходная практика у воды идут одновременно. | M | 1 | deferred |
| I03 | Аудитория-трансформер | Выбор между большой лекцией и небольшим доходным практикумом. | M | 1 | deferred |

## Content
<!-- phase 8 (references/production.md): one line per unit. Statuses: sketch → blockout → art → final. -->
| id | new | signature moment | difficulty 1–10 | axes of difference from the neighbor | story beat | status |
|---|---|---|---|---|---|---|

## Progression and meta
- Первый поток завершён, когда все восемь студентов прошли занятие.

## Economy
<!-- resource: sources → sinks, rate (a guess is fine) -->

## Difficulty
- Очередь переносится на следующую пару. В первом дне нет таймера и банкротства.

Доход за пару = число прошедших занятие × тариф. Игрок открывает помещения и оплачивает уровни вместимости и интерьера через меню. Значения для баланса будут проверены в игре.

## Mechanic specs
<!-- ### M01 — Name
what · why (pillar) · controls · rules · parameters (in data files) ·
acceptance criteria · "feel" (targets) · research: research/mech-M01.md -->

## Changelog
| date | what | why |
|---|---|---|
| 2026-12-01 | Приняты правила первого потока. | Ответы пользователя на карточку дня. |
| 2026-12-01 | Старт заместителем ректора с закрытыми комнатами. Управление через меню аудитории. | Новое задание пользователя. |
| 2026-12-01 | Осенний парк у Большого Садового пруда. Корпус I у воды, Т-образный корпус II в глубине. В планах сохранены видимые подписи помещений, включая 2206 и 2110А. | Карта и поэтажные схемы пользователя. |
| 2026-12-01 | Кампус и поэтажное управление перенесены в Unity. 48 фоновых прохожих гуляют и отдыхают, отдельно от первой учебной группы из восьми человек. | Пользователь выбрал Unity Web и попросил населённую пиксельную карту. |
