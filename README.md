# signals-generator-app

WPF-приложение `SignalGenerator.App` для генерации, отображения, фильтрации, сохранения и анализа одномерных сигналов.

## Требования

- .NET Framework 4.8
- Пакет `ScottPlot.WPF` версии `5.1.57` (восстанавливается через NuGet)
- Visual Studio 2022 (или совместимая версия)

## Состав решения

- `SignalGenerator.sln` — решение приложения (включает проект `SignalGenerator.App` и ссылку на проект `SignalProcessing.Core`).
- `SignalGenerator.App` — графический интерфейс пользователя на WPF и отображение графиков средствами ScottPlot.

## Связанные репозитории

Приложение использует библиотеку из репозитория:
https://github.com/ghukjmbnv/signals-core

Оба репозитория клонируются в один родительский каталог рядом друг с другом под своими именами:

```text
<рабочий каталог>\
├── signals-core\
└── signals-generator-app\
```

Решение `SignalGenerator.sln` ссылается на проект библиотеки по относительному пути `..\signals-core\SignalProcessing.Core\SignalProcessing.Core.csproj`, поэтому имена каталогов и их расположение изменять нельзя. При переименовании или переносе каталога `signals-core` решение не сможет загрузить проект библиотеки.
