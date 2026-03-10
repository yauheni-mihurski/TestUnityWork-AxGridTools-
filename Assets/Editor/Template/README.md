# Template Project Setup

Editor-скрипт для быстрой подготовки нового Unity-проекта под архитектуру:
**VContainer, Model+Presenter+View, R3, UniTask, UI Toolkit.**

## Меню

- **Template → Apply Project Setup** — применить настройки в текущем проекте (manifest, R3 из хранилища, папки и asmdef).
- **Template → Prepare Template Storage** — скопировать `Packages/com.cysharp.r3` в `Assets/TemplateStorage/` для последующего экспорта в .unitypackage.

## Как сделать один .unitypackage для новых проектов

1. В этом проекте выполните **Template → Prepare Template Storage**.
2. **Assets → Export Package** — выберите папки `Editor/Template` и `TemplateStorage`, экспортируйте как `TemplateProjectSetup.unitypackage`.
3. В любом новом проекте: **Assets → Import Package → Custom Package** → выберите `TemplateProjectSetup.unitypackage`.
4. Выполните **Template → Apply Project Setup**. После перекомпиляции проект готов.

## Альтернатива: шаблон проекта в Unity Hub

Чтобы в Hub при создании проекта появлялся свой шаблон:

1. Скопируйте готовый проект (с настроенными Packages и Assets) в отдельную папку.
2. Удалите из копии папки `Library`, `Logs`, `UserSettings`, `obj`.
3. В папке Unity Editor найдите:
   - Windows: `C:\Program Files\Unity\Hub\Editor\<VERSION>\Editor\Data\Resources\PackageManager\ProjectTemplates`
   - Создайте пакет шаблона (см. документацию Unity: Custom Project Templates): архив .tgz с `package.json` и папкой `ProjectData~` (Assets, ProjectSettings, Packages).
4. Либо поместите готовый проект в удобное место и создавайте новые проекты через **Duplicate** этой папки и открытие в Hub.

Подробнее: [Unity Custom Project Templates](https://docs.unity3d.com/Manual/project-templates.html).
