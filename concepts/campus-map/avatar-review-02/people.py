"""Original candidates for the second Polytech avatar selection."""
from dataclasses import dataclass


@dataclass(frozen=True)
class Person:
    name: str
    group: str
    role: str
    age: int
    height: int
    build: str
    skin: int
    hair: str
    hair_colour: str
    face: str
    jacket: str
    colour: str
    detail: str
    trousers: str
    prop: str
    note: str


PEOPLE = (
    Person('Кира Савельева', 'student', 'Материаловедение', 20, 155, 'compact', 1,
           'dip', '6a3539', 'round', 'worker', '4e6892', 'bd7970', '634f42', 'swatches',
           'Короткое каре с бирюзовыми концами, джинсовая куртка и веер образцов.'),
    Person('Давид Саакян', 'student', 'Радиотехника', 23, 190, 'slender', 3,
           'undercut', '282935', 'angular', 'quilt', '87664e', 'eab17c', '3b4b55', 'circuit',
           'Высокий, с выбритым виском и платой на антистатическом поддоне.'),
    Person('Эльмира Садыкова', 'student', 'Архитектурная графика', 22, 169, 'average', 2,
           'headwrap', '343943', 'almond', 'duster', 'a14c45', 'e6ad58', '54495e', 'blueprint',
           'Горчичный платок, кирпичный плащ и свёрнутый чертёж под локтем.'),
    Person('Марк Лебедев', 'student', 'Робототехника', 19, 174, 'heavy', 0,
           'softcurl', '724936', 'freckles', 'training', '527d68', 'd6a959', '4c4a60', 'parts',
           'Тёмно-рыжие завитки, веснушки и коробка с колёсами для робота.'),
    Person('Линь Чжао', 'student', 'Прикладная математика', 25, 167, 'slender', 2,
           'longpart', '353039', 'narrow', 'turtleneck', '845d8a', 'dba8c0', '4e575c', 'slide_rule',
           'Длинная чёлка, фиолетовая водолазка и вычислительная линейка.'),
    Person('Варя Островская', 'student', 'Промышленный дизайн', 21, 179, 'athletic', 0,
           'shaved', '825137', 'piercing', 'overalls', 'b58143', '557a87', '4b6269', 'shape',
           'Короткая стрижка, серьга и трёхгранный макет под рукой.'),
    Person('Алекс Белов', 'student', 'Саунд-дизайн', 24, 160, 'compact', 4,
           'locs', '302733', 'round', 'sweater', '4b7f81', 'd68a5f', '524552', 'sampler',
           'Собранные локоны, геометрический свитер и карманный семплер.'),
    Person('Лида Руднева', 'student', 'Экология среды', 27, 175, 'average', 1,
           'topknot', 'a96d38', 'freckles', 'waistcoat', '60794b', 'e7bb72', '705155', 'fieldbook',
           'Рыжий узел, жилет с карманами и атлас с гербарием.'),
    Person('Рустам Нуриев', 'student', 'Транспортное проектирование', 36, 185, 'broad', 3,
           'shortwave', '463b3b', 'stubble', 'worker', '9d5740', 'd7c68b', '626152', 'caliper',
           'Взрослый студент с щетиной, рабочей рубашкой и штангенциркулем.'),
    Person('Майя Ветрова', 'student', 'Вечерняя магистратура', 43, 162, 'heavy', 1,
           'sidestreak', '514650', 'glasses', 'duster', '566c8c', 'cba46c', '5a4855', 'thermos',
           'Седая прядь, очки в янтарной оправе и термос в тканевой сумке.'),
    Person('Борис Шеин', 'faculty', 'Инженерная механика', 38, 183, 'athletic', 2,
           'brush', '54382d', 'beard', 'chore', '3f7777', 'ccab64', '4d4f61', 'stator',
           'Короткая борода, куртка лаборатории и разрезанный электродвигатель.'),
    Person('Мария Зимина', 'faculty', 'Типографика', 45, 170, 'slender', 0,
           'wave', '9e573f', 'angular', 'wrap', 'a35464', 'e3bba4', '663d4f', 'type_block',
           'Рыжая волна, двухцветный жакет и наборная литерная касса.'),
    Person('Талгат Аюпов', 'faculty', 'Энергетика', 52, 177, 'broad', 3,
           'parted', '5f5653', 'moustache', 'suit', '5e667c', 'd6a56c', '4a4b55', 'meter',
           'Седые виски, усы, костюм и стрелочный прибор в кожаном футляре.'),
    Person('Вера Погодина', 'faculty', 'История печати', 59, 165, 'compact', 1,
           'braid_crown', '857a6b', 'lined', 'knit', '5d7650', 'd2a480', '5d4651', 'folio',
           'Коса венком, фактурный кардиган и раскрытая книга в тканевом переплёте.'),
    Person('Лев Чернов', 'faculty', 'Акустика', 65, 188, 'slender', 0,
           'receding', '9e9a98', 'long_beard', 'suit', '744e55', 'ceb789', '494955', 'tuning_fork',
           'Высокий, с заострённой седой бородой, вишнёвым пиджаком и камертоном.'),
    Person('Эмма Берг', 'faculty', 'Полиграфические технологии', 68, 173, 'broad', 1,
           'silver_fan', 'a9a2a3', 'glass_lined', 'worker', '927442', 'd9a955', '505c5b', 'loupe',
           'Серебряная стрижка веером, крупные очки и складная лупа печатника.'),
    Person('Галина Коваль', 'faculty', 'Физика материалов', 72, 152, 'heavy', 2,
           'white_roll', 'c1b6ab', 'soft_lined', 'wrap', '6d5f83', 'bda574', '665161', 'crystal',
           'Невысокая, с белыми буклями, лиловой шалью и образцом кристалла.'),
    Person('Семён Окунев', 'faculty', 'Прикладная геометрия', 74, 164, 'compact', 1,
           'bald', 'afa097', 'sideburns', 'knit', '824f3c', 'd5b86d', '555e52', 'compass',
           'Бакенбарды, кирпичный вязаный жилет и большой чертёжный циркуль.'),
    Person('Наталья Ильина', 'faculty', 'Транспортные системы', 33, 180, 'athletic', 4,
           'coils', '3f3540', 'almond', 'waistcoat', '827b3e', 'e5b968', '51536a', 'route_map',
           'Объёмные кудри, оливковый жилет и складная схема путей.'),
    Person('Анатоль Герш', 'faculty', 'Аэродинамика', 63, 180, 'heavy', 2,
           'sidesweep', '7b7771', 'hook', 'quilt', '4a6b90', 'c9a677', '5d524e', 'glider',
           'Зачёсанная седина, широкие плечи и деревянный планер.'),
)
