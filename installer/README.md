# Установщик VREEL 23 Soft

Установка в `%LOCALAPPDATA%\Programs\VREEL 23 Soft` для текущего пользователя. Профиль хранится отдельно в `%LOCALAPPDATA%\VREEL`. Установщик загружает Flow Preview 2 для новой установки или обновляет установленную Soft Preview 1 из встроенных DLL. Повторный запуск открывает установленную версию.

Для установки без сети положите рядом с установщиком [архив сборки](https://raw.githubusercontent.com/ksacsa/VREEL-23/fffa86e425799f9dea6e0731e2f8a4180e69ecf0/VREEL-23-Flow-win-x64.zip) с исходным именем. При несовпадении SHA-256 установка остановится. Переместите повреждённый архив из папки и повторите попытку с доступом к GitHub.

## Сборка

Сначала выполните python build.py в корне проекта. Затем в каталоге installer с Go 1.26.12, Bash и доступом к Go Modules выполните

```bash
mkdir -p payload
cp ../preview/VREEL.dll ../preview/Vreel.Soft.dll payload/
go install github.com/tc-hib/go-winres@v0.3.3
"$(go env GOPATH)/bin/go-winres" make --arch amd64
GOOS=windows GOARCH=amd64 go build -trimpath -ldflags="-s -w -H windowsgui" -o VREEL-Setup.exe .
VREEL_ZIP=/path/to/VREEL-23-Flow-win-x64.zip go test -v
```

При смене версии обновите URL, размер и SHA-256 в package.go и список файлов в files.txt. Список используется для удаления. Временная копия деинсталлятора может остаться в системном каталоге временных файлов.
